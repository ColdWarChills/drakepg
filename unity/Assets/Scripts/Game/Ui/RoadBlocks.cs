using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What a hero can do, under the road he stands on (2026-12-24): his blocks as they lie in the row, one, two and three joined and
    /// the round one, with one line of words for the one the pointer is on; and beside them his two weapons, the one in his
    /// hand on light card. He shows whatever is pointed at right above it (RoadHeroes).
    /// </summary>
    internal sealed class RoadBlocks
    {
        const float In = 40, Head = 560, BlocksY = 576, PieceW = 46, PieceH = 58, Apart = 18, SaysY = 665, TileX = 470, TileW = 150, TileH = 98, Between = 12;

        readonly RoadGains gains;
        readonly Action<int> points, press, weapon;
        readonly VisualElement root;
        VisualElement body;
        Label says;
        /// <summary>The middle of his single block.</summary>
        public static readonly Vector2 Single = new Vector2(In + PieceW * .5f, BlocksY + PieceH * .5f);
        readonly VisualElement[] marks = new VisualElement[RoadFight.Round], lying = new VisualElement[RoadFight.Round];
        /// <summary>How far it is in landing there, 0 to 1; under 0: it lies still.</summary>
        float lands = -1;
        readonly Tile[] tiles = new Tile[2];
        int kind, arm, steps, pick;
        float turn = 1, side;
        /// <summary>The block the line speaks of: 1 to 3 joined, 4 the round one.</summary>
        public int Told { get; private set; } = 3;

        /// <summary>`points`: the pointer is on a block of this size (0: on none any longer); `press`: it is pressed; `weapon`: this weapon is.</summary>
        public RoadBlocks(VisualElement parent, RoadGains gains, Action<int> points, Action<int> press, Action<int> weapon)
        {
            this.gains = gains;
            this.points = points;
            this.press = press;
            this.weapon = weapon;
            root = RoadCut.Part(parent, 0, 0, RoadPage.X, 720);
            // Under them it is dark, whatever grows at the road's near edge.
            RoadCut.Part(root, 0, 530, 1280, 190, ctx =>
            {
                Color none = RoadCut.Night, full = RoadCut.Night;
                none.a = 0;
                full.a = .72f;
                ClimbSkin.Quad(ctx, new Rect(-4, 0, 1288, 44), none, none, full, full);
                ClimbSkin.Quad(ctx, new Rect(-4, 44, 1288, 150), full, full, full, full);
            });
        }

        /// <summary>They are his from now on. `from`: the side he comes from.</summary>
        public void Turn(int kind, int arm, int steps, int pick, int from)
        {
            this.kind = kind;
            this.arm = arm;
            this.steps = steps;
            this.pick = pick;
            body?.RemoveFromHierarchy();
            body = RoadCut.Part(root, 0, 0, RoadPage.X, 720);
            body.usageHints = UsageHints.DynamicTransform;
            side = from;
            turn = from == 0 ? 1 : 0;
            Heading(In, "Blocks");
            float x = In;
            for (int n = 1; n <= 3; n++) { Joined(n, x); x += PieceW * n + Apart; }
            Round(x);
            says = RoadCut.Lamp(body, In, SaysY, "", 19, RoadCut.Cream);
            RoadCut.Fit(says, TileX - In - 24, 19);
            tiles[0] = tiles[1] = null;
            lands = -1;
            if (RoadKits.Of(kind).Arms > 1)
            {
                Heading(TileX, "Weapon");
                for (int i = 0; i < 2; i++) tiles[i] = new Tile(this, i, TileX + i * (TileW + Between));
            }
            Tell(3);
            Step(0);
        }

        void Heading(float x, string text) => RoadCut.Lamp(body, x, Head, text, 16, new Color(RoadCut.Cream.r, RoadCut.Cream.g, RoadCut.Cream.b, .80f));

        /// <summary>He has another weapon, level or card: the words and the weapons as they are now, the round block if it came.</summary>
        public void Say(int arm, int steps, int pick)
        {
            bool came = this.steps == 0 != (steps == 0);
            this.arm = arm;
            this.steps = steps;
            this.pick = pick;
            if (came) { int told = Told; Turn(kind, arm, steps, pick, 0); Tell(told); return; }
            foreach (var t in tiles) t?.Say();
            Tell(Told);
        }

        // --- His blocks ---

        void Joined(int n, float x)
        {
            float w = PieceW * n;
            var lies = Lies(n, x, w);
            for (int i = 0; i < n; i++)
            {
                new PaperPiece(lies, i * PieceW, 0, PieceW, PieceH, kind).Set(kind, i == 0, i == n - 1, false, 1.8f);
                new ClimbMask(lies, (i + .5f) * PieceW, PieceH * .5f, 33, kind) { OnBlock = true };
            }
        }

        void Round(float x)
        {
            var lies = Lies(RoadFight.Round, x, PieceH);
            if (steps > 0) { new RoadRound(lies, 0, 0, PieceH, PieceH, kind); return; }
            // It comes with his second level: a dashed ring as big as it will be.
            var light = MaskClimbScreen.Light(kind);
            light.a = .7f;
            RoadCut.Part(lies, 0, 0, PieceH, PieceH, ctx =>
            {
                var p = ctx.painter2D;
                var mid = new Vector2(PieceH * .5f, PieceH * .5f);
                RoadCut.Fill(ctx, RoadCut.Circle(mid, PieceH * .5f - 1), new Color(.02f, .02f, .06f, .6f));
                p.strokeColor = light;
                p.lineWidth = 1.8f;
                p.lineCap = LineCap.Butt;
                const int Dashes = 18;
                for (int i = 0; i < Dashes; i++)
                {
                    p.BeginPath();
                    p.Arc(mid, PieceH * .5f - 2, new Angle(i * 360f / Dashes), new Angle((i + .56f) * 360f / Dashes));
                    p.Stroke();
                }
            });
            RoadCut.Lamp(lies, PieceH * .5f, PieceH * .5f - 7, "Level", 13.5f, RoadCut.Cream, .5f);
            RoadCut.Lamp(lies, PieceH * .5f, PieceH * .5f + 8, "2", 17, RoadCut.Cream, .5f);
        }

        /// <summary>Where a block lies: it feels the pointer, and a line under it says that the words are about this one.</summary>
        VisualElement Lies(int size, float x, float w)
        {
            var hit = RoadCut.Feels(body, x - Apart * .5f, BlocksY - 6, w + Apart, PieceH + 22, "road-block-" + size, on =>
            {
                if (on) { Sfx.Once("tap", 1.2f, .05f); Tell(size); }
                points(on ? size : 0);
            }, () => { Tell(size); press(size); });
            hit.usageHints = UsageHints.None;
            var lies = lying[size - 1] = RoadCut.Part(body, x, BlocksY, w, PieceH);
            lies.usageHints = UsageHints.DynamicTransform;
            var ink = MaskClimbScreen.Light(kind);
            marks[size - 1] = RoadCut.Part(body, x, BlocksY + PieceH + 6, w, 5, ctx => RoadCut.Line(ctx, ink, 3, new Vector2(4, 2), new Vector2(w - 4, 2)));
            return lies;
        }

        /// <summary>The line speaks of this block. `card`: as it would be with this one of his two skills, while the pointer is on it.</summary>
        public void Tell(int size, int card = 0)
        {
            Told = size;
            for (int i = 0; i < marks.Length; i++) marks[i].style.opacity = i == size - 1 ? 1 : 0;
            says.text = RoadTold.Does(kind, arm, size, RoadKits.Of(kind).Might * RoadGains.Power(steps), card > 0 ? card : pick);
        }

        // --- His weapons ---

        sealed class Tile
        {
            readonly RoadBlocks of;
            readonly int arm;
            readonly VisualElement card, art;
            readonly Label name, price;
            readonly float high;
            bool over;

            public Tile(RoadBlocks of, int arm, float x)
            {
                this.of = of;
                this.arm = arm;
                RoadCut.Feels(of.body, x - 3, BlocksY - 3, TileW + 6, TileH + 8, "road-weapon-" + arm, on =>
                {
                    over = on && arm != of.arm;
                    if (over) Sfx.Once("tap", 1.2f, .05f);
                    card.MarkDirtyRepaint();
                }, () => of.weapon(arm));
                card = RoadCut.Part(of.body, x, BlocksY, TileW, TileH + 6, Draw);
                string key = RoadTold.WeaponArt(of.kind, arm);
                var picture = Art.Get(key);
                if (picture != null)
                {
                    float wide = picture.rect.width / picture.rect.height, air = RoadBody.CutAir;
                    high = Mathf.Min(60, 112 / wide);
                    var tex = RoadBody.Cut(key, high);
                    art = RoadCut.Part(card, (TileW - high * wide) * .5f - air, 0, high * wide + 2 * air, high + 2 * air);
                    if (tex != null) art.style.backgroundImage = tex; else art.style.backgroundImage = new StyleBackground(picture);
                }
                name = RoadCut.Word(card, TileW * .5f, 0, RoadTold.Weapon(of.kind, arm), 17, RoadCut.Ink, .5f, false, true);
                price = RoadCut.Word(card, TileW * .5f, TileH - 12, "", 15, RoadCut.Ink, .5f, false, true);
                Say();
            }

            public void Say()
            {
                bool his = arm == 0 || of.gains.Arms[of.kind] > 0;
                int thing = RoadThing.Arm(of.kind);
                var where = of.gains.Where(thing);
                int cost = where == RoadWhere.Bud ? 0 : RoadThing.Price(thing);
                price.text = his ? "" : where == RoadWhere.Grows ? RoadTold.Grows(of.gains, thing) : cost == 0 ? "Free" : $"{cost} paper";
                bool can = !his && where != RoadWhere.Grows && of.gains.Paper >= cost;
                price.style.color = can ? RoadCut.Calls : RoadCut.Faint;
                float foot = his ? TileH - 15 : TileH - 29;
                Ui.Place(name, TileW * .5f, foot, .5f, .5f);
                if (art != null)
                {
                    // It has the room over its name: with a price there is less.
                    float room = foot - 14;
                    art.style.top = 3 + room * .5f - high * .5f - RoadBody.CutAir;
                    art.style.scale = new Scale(Vector3.one * Mathf.Min(1, (room - 3) / high));
                }
                card.MarkDirtyRepaint();
            }

            void Draw(MeshGenerationContext ctx)
            {
                if (arm == of.arm)
                {
                    RoadCut.Sheet(ctx, RoadCut.Box(0, 0, TileW, TileH, 6), 4, .5f, true);
                    RoadCut.Rim(ctx, RoadCut.Box(1.5f, 1.5f, TileW - 3, TileH - 3, 5.2f), RoadCut.Of(of.kind), 3);
                    return;
                }
                RoadCut.Slot(ctx, 0, 0, TileW, TileH, 6);
                if (over) RoadCut.Fill(ctx, RoadCut.Box(1, 1, TileW - 2, TileH - 2, 5.4f), new Color(1, .98f, .90f, .5f));
            }
        }

        /// <summary>The block that stopped the blow is back (Stone's first card).</summary>
        public void Lands() => lands = 0;

        public void Step(float dt)
        {
            if (lands >= 0)
            {
                lands = Mathf.Min(1, lands + dt / .32f);
                float big = 1 + .30f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(lands));
                lying[0].style.scale = new Scale(new Vector3(big, big, 1));
                if (lands >= 1) lands = -1;
            }
            if (turn >= 1 && dt > 0) return;
            turn = Mathf.MoveTowards(turn, 1, dt * 5.5f);
            float u = MaskClimbScreen.Smooth(0, 1, turn);
            body.style.opacity = u;
            body.style.translate = new Translate(side * 22 * (1 - u), 0);
        }
    }
}
