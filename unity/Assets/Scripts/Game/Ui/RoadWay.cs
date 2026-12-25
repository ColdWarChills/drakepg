using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The top of the picture in a fight: which one it is, how much of it is done, a bar that fills with every monster that falls, and at its end the head
    /// of who waits there. Once a giant is there his own board takes its place (RoadFoeBoard).
    /// </summary>
    internal sealed class RoadWay : VisualElement
    {
        const float X = 452, Y = 14, W = 376, H = 46, BarX = 108, BarY = 14, BarW = 206, BarH = 18;
        readonly RoadFight fight;
        readonly VisualElement way;
        readonly RoadKit.Meter bar;
        readonly RoadFoeBoard foe;
        readonly int whole;
        float at, all = 1, comes;

        public RoadWay(VisualElement parent, RoadFight fight, int number)
        {
            this.fight = fight;
            name = "road-way";
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 110);
            parent.Add(this);
            bool giant = RoadKits.Foes[fight.Stop.Face].Boss;
            // Where each wave ends, a big one counted for ten small ones; a giant's fight fills up to him.
            var waves = fight.Stop.Waves;
            int n = waves.Length - (giant ? 1 : 0), sum = 0;
            var marks = new float[Mathf.Max(0, n - 1)];
            for (int i = 0; i < n; i++)
            {
                foreach (var (kind, many) in waves[i]) sum += many * RoadKits.Foes[kind].Share;
                if (i < n - 1) marks[i] = sum;
            }
            whole = sum;
            way = RoadKit.Frame(this, X, Y, W, H, plates: false, rim: 4);
            way.usageHints = UsageHints.DynamicTransform;
            RoadKit.Mid(way, 8, 10, BarX - 12, $"Fight {number + 1}", 21, RoadKit.Text, true);
            bar = new RoadKit.Meter(way, BarX, BarY, BarW, BarH, 0, Design.Hex(0xf0b33c), Design.Hex(0xffdc85));
            RoadCut.Part(way, BarX, BarY, BarW, BarH, ctx =>
            {
                foreach (float u in marks)
                {
                    float x = 3 + (BarW - 6) * u / sum;
                    RoadCut.Line(ctx, RoadKit.Ink, 2, new Vector2(x, 3), new Vector2(x, BarH - 3));
                }
            });
            float s = giant ? 74 : 56;
            RoadKit.Pic(way, RoadDock.FoeArt(number), W - 32 - s * .5f, H * .5f - s * .5f, s, s);
            if (!giant) return;
            foe = new RoadFoeBoard(this, 640 - RoadFoeBoard.W * .5f, 10, number, true) { Shown = 0 };
            foe.Resists(fight.Stop, fight.Heroes);
            // Its bar in its own red from the start, so that nothing of it is made only when he comes.
            foe.Set(1, 0);
        }

        /// <summary>`boss`: the giant is there. `over`: the last words stand there now.</summary>
        public void Step(float dt, RoadUnit boss, bool over)
        {
            all = Mathf.MoveTowards(all, boss != null || over ? 0 : 1, dt * 4);
            way.style.opacity = all;
            if (foe != null)
            {
                comes = Mathf.MoveTowards(comes, boss != null && !over ? 1 : 0, dt * 2.5f);
                foe.Shown = comes;
                if (boss != null && comes > 0) foe.Set((float)(boss.Hp / boss.MaxHp), dt);
            }
            float to = Mathf.Clamp01(fight.Felled / (float)whole);
            at = Mathf.MoveTowards(at, to, dt * Mathf.Max(.25f, (to - at) * 6));
            // Drawn anew only when one sees it.
            if (Mathf.Abs(at - bar.Part) * BarW >= .3f || at >= 1) bar.Part = at;
        }
    }

    /// <summary>One of them on a small board: his head, his name, and his health or how many are left. Over a giant's fight, and beside the board after a lost one.</summary>
    internal sealed class RoadFoeBoard
    {
        public const float W = 356, H = 82;
        /// <summary>Without a bar of health it is shorter.</summary>
        public static float Wide(bool health) => health ? W : 262;
        static readonly Color Light = Design.Hex(0x5b3a68), Dark = Design.Hex(0x432850), Blood = Design.Hex(0xd8353f);
        readonly VisualElement box;
        readonly RoadBar bar;
        readonly Label left;

        public RoadFoeBoard(VisualElement on, float x, float y, int fight, bool health)
        {
            float w = Wide(health);
            box = RoadKit.Frame(on, x, y, w, H);
            box.usageHints = UsageHints.DynamicTransform;
            RoadCut.Part(box, 16, 15, 52, 52, ctx => RoadKit.PaintTile(ctx, 52, 52, Light, Dark));
            RoadKit.Pic(box, RoadDock.FoeArt(fight), 16, 15, 52, 52);
            RoadKit.Say(box, 80, 12, RoadDock.Foes[fight], 21, RoadKit.Text, true);
            left = RoadKit.Right(box, 80, health ? 15 : 42, w - 80 - 20, "", 17, RoadKit.Text, true);
            if (!health) { left.style.unityTextAlign = TextAnchor.UpperLeft; return; }
            RoadKit.Icon(box, "heart", 79, 42, 24);
            bar = new RoadBar(box, W - 108 - 20, 18);
            bar.At(new Vector2(108 + (W - 128) * .5f, 45));
        }

        /// <summary>Under it, whose blows he resists.</summary>
        public void Resists(RoadStop stop, System.Collections.Generic.List<RoadUnit> heroes)
        {
            var dull = RoadResist.Of(stop, heroes.ConvertAll(h => h.Kind));
            if (dull.Count > 0 && stop.Hard == stop.Face) RoadResist.Plate(box, W * .5f, H - 7, "resists", dull);
        }

        /// <summary>What is left, in words.</summary>
        public string Left { set => left.text = value; }

        /// <summary>His health, 0 to 1.</summary>
        public void Set(float part, float dt) => bar.Set(part, Blood, dt);

        /// <summary>Not display None at 0: it is laid out and drawn before he comes, not in that moment.</summary>
        public float Shown { set => box.style.opacity = value; }
    }
}
