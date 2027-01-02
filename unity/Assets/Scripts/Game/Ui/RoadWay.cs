using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The top of the picture in a fight: which one it is, how much of it is done, a bar that fills with every monster that falls, and at its end the head
    /// of who waits there. It stands on the picture itself, without a board round it (2026-12-25, evening, his "still very mobiley": a box in each upper corner and
    /// one between them is a phone's). Once a giant is there his own name and health take its place (RoadFoeBoard).
    /// </summary>
    internal sealed class RoadWay : VisualElement
    {
        // (What stands in it, from "Fight 5" to the head, has its middle at 640.)
        const float X = 436, Y = 11, W = 400, H = 40, BarX = 104, BarY = 14, BarW = 222, BarH = 12;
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
                if (i == fight.SackWave) sum += RoadKits.Foes[RoadKits.Bandit].Share;
                if (i < n - 1) marks[i] = sum;
            }
            whole = sum;
            way = RoadCut.Part(this, X, Y, W, H);
            way.usageHints = UsageHints.DynamicTransform;
            RoadKit.Hard(RoadKit.Name(way, 0, 6, $"Fight {number + 1}", 23, RoadKit.Text, BarX - 12, TextAnchor.UpperRight));
            RoadCut.Part(way, BarX - 2, BarY - 2, BarW + 4, BarH + 4, ctx => RoadKit.Flat(ctx, 0, 0, BarW + 4, BarH + 4, RoadKit.Ink));
            bar = new RoadKit.Meter(way, BarX, BarY, BarW, BarH, 0, RoadKit.Gold, RoadKit.Bronze);
            RoadCut.Part(way, BarX, BarY, BarW, BarH, ctx =>
            {
                // To be seen on the gold and in the empty part.
                foreach (float u in marks) RoadKit.Flat(ctx, 1.4f + (BarW - 2.8f) * u / sum - .9f, 1.4f, 1.8f, BarH - 2.8f, Design.Hex(0x7a5836));
            });
            float s = giant ? 50 : 46;
            RoadKit.Pic(way, RoadDock.FoeArt(fight.Stop), BarX + BarW + 8, BarY + BarH * .5f - s * .5f, s, s);
            if (!giant) return;
            foe = new RoadFoeBoard(this, 640 - RoadFoeBoard.Bare * .5f, 4, fight.Stop, true, true) { Shown = 0 };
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

    /// <summary>One of them: his head, his name, and his health or how many are left. On a small board of slate beside the one after a lost fight; over a giant's fight
    /// (`bare`) on the picture itself, and wider.</summary>
    internal sealed class RoadFoeBoard
    {
        public const float W = 356, H = 82, Bare = 440;
        /// <summary>Without a bar of health it is shorter; what a whole crowd is called is a longer word.</summary>
        public static float Wide(RoadStop stop, bool health) => health ? W : RoadCrowd.Name(stop) != null ? 304 : 262;
        static readonly Color Light = Design.Hex(0x4a3a58), Dark = Design.Hex(0x332842), Blood = Design.Hex(0xb8362e);
        readonly VisualElement box;
        readonly RoadBar bar;
        readonly Label left;
        /// <summary>The middle of what he resists, and its top.</summary>
        readonly Vector2 under;

        public RoadFoeBoard(VisualElement on, float x, float y, RoadStop fight, bool health, bool bare = false)
        {
            float w = bare ? Bare : Wide(fight, health);
            box = bare ? RoadCut.Part(on, x, y, w, H) : RoadKit.Frame(on, x, y, w, H);
            box.usageHints = UsageHints.DynamicTransform;
            if (bare)
            {
                const float at = 66, wide = 360;
                RoadKit.Pic(box, RoadDock.FoeArt(fight), 0, 0, 60, 60);
                RoadKit.Hard(RoadKit.Name(box, at, 2, RoadDock.Foe(fight), 25, RoadKit.Text));
                // The same line of bronze round it as round the bar it takes the place of.
                RoadCut.Part(box, at - 3.4f, 35 - 3.4f, wide + 6.8f, 14 + 6.8f, ctx =>
                {
                    RoadKit.Flat(ctx, 0, 0, wide + 6.8f, 14 + 6.8f, RoadKit.Ink);
                    RoadKit.Flat(ctx, 2, 2, wide + 2.8f, 14 + 2.8f, RoadKit.Bronze);
                });
                bar = new RoadBar(box, wide, 14);
                bar.At(new Vector2(at + wide * .5f, 35));
                under = new Vector2(at + wide * .5f, 57);
                return;
            }
            RoadCut.Part(box, 15, 14, 54, 54, ctx => RoadKit.PaintTile(ctx, 54, 54, Light, Dark));
            RoadKit.Pic(box, RoadDock.FoeArt(fight), 17, 16, 50, 50);
            RoadKit.Name(box, 82, 13, (health ? null : RoadCrowd.Name(fight)) ?? RoadDock.Foe(fight), 24, RoadKit.Text);
            left = RoadKit.Right(box, 82, health ? 18 : 45, w - 82 - 18, "", 17, health ? RoadKit.Text : RoadKit.Dim, health);
            if (!health) { left.style.unityTextAlign = TextAnchor.UpperLeft; return; }
            bar = new RoadBar(box, w - 82 - 18, 14);
            bar.At(new Vector2(82 + (w - 100) * .5f, 50));
        }

        /// <summary>Under it, whose blows he resists.</summary>
        public void Resists(RoadStop stop, System.Collections.Generic.List<RoadUnit> heroes)
        {
            var dull = RoadResist.Of(stop, heroes.ConvertAll(h => h.Kind));
            if (dull.Count > 0 && stop.Hard == stop.Face) RoadResist.Plate(box, under.x, under.y, "Resists", dull);
        }

        /// <summary>What is left, in words.</summary>
        public string Left { set { if (left != null) left.text = value; } }

        /// <summary>His health, 0 to 1.</summary>
        public void Set(float part, float dt) => bar.Set(part, Blood, dt);

        /// <summary>Not display None at 0: it is laid out and drawn before he comes, not in that moment.</summary>
        public float Shown { set => box.style.opacity = value; }
    }
}
