using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What a hero can do, under the road he stands on (2026-12-24): his blocks as they lie in the row, one, two and three joined and
    /// the round one, with one line of words for the one the pointer is on; and beside them his two weapons, the one in his
    /// hand on light card. He shows whatever is pointed at right above it (RoadHeroes). The round one before his second level and the weapon that is not his
    /// are shapes of dark paper (RoadShape); of the weapon only its price is said, and before the shop is open nothing at all.
    /// </summary>
    internal sealed class RoadBlocks
    {
        const float In = 40, Head = 565, BlocksY = 576, PieceW = 46, PieceH = 58, Apart = 18, SaysY = 665, TileX = 470, TileW = 150, TileH = 98, Between = 12;

        readonly RoadGains gains;
        readonly Action<int> points, press, weapon;
        readonly Action soon;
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

        /// <summary>`points`: the pointer is on a block of this size (0: on none any longer); `press`: it is pressed; `weapon`: this weapon is; `soon`: the round one is,
        /// and he has not got it yet.</summary>
        public RoadBlocks(VisualElement parent, RoadGains gains, Action<int> points, Action<int> press, Action<int> weapon, Action soon)
        {
            this.gains = gains;
            this.points = points;
            this.press = press;
            this.weapon = weapon;
            this.soon = soon;
            root = RoadCut.Part(parent, 0, 0, RoadPage.X, 720);
            // They lie on night paper, whatever grows at the road's near edge.
            RoadCut.Part(root, 0, 0, 1280, 720, ctx => RoadCut.Sheets(ctx, 548, 730, false));
        }

        /// <summary>They are his from now on. `from`: the side he comes from. `came`: he has just got his round one.</summary>
        public void Turn(int kind, int arm, int steps, int pick, int from, bool came = false)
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
            Round(x, came);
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
            if (came) { int told = Told; Turn(kind, arm, steps, pick, 0, steps > 0); Tell(told); return; }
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

        /// <summary>It comes with his second level (his page says so): until then it is a dark shape that tells nothing.</summary>
        void Round(float x, bool came)
        {
            var disc = RoadCut.Part(Lies(RoadFight.Round, x, PieceH), 0, 0, PieceH, PieceH);
            VisualElement dark = null, bright = null;
            if (steps <= 0 || came) dark = RoadCut.Part(disc, 0, 0, PieceH, PieceH, ctx => RoadShape.Round(ctx, new Vector2(PieceH * .5f, PieceH * .5f), PieceH * .5f - 1));
            if (dark != null) RoadShape.Face(dark, PieceH * .5f, PieceH * .5f, PieceH * .56f, kind);
            if (steps > 0) bright = new RoadRound(disc, 0, 0, PieceH, PieceH, kind);
            if (steps > 0 && came) RoadShape.Turn(disc, dark, bright, RoadPage.Grows);
        }

        /// <summary>Where a block lies: it feels the pointer, and a line under it says that the words are about this one.</summary>
        VisualElement Lies(int size, float x, float w)
        {
            bool blank = size == RoadFight.Round && steps <= 0;
            var hit = RoadCut.Feels(body, x - Apart * .5f, BlocksY - 6, w + Apart, PieceH + 22, "road-block-" + size, on =>
            {
                if (blank) return;
                if (on) { Sfx.Once("tap", 1.2f, .05f); Tell(size); }
                points(on ? size : 0);
            }, () => { if (blank) { soon(); return; } Tell(size); press(size); });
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
            readonly VisualElement card, art, turns, dark, bright;
            readonly Label name, price;
            readonly float high;
            bool over, said, shape;

            /// <summary>It is his: in his hand, or he could take it.</summary>
            bool His => arm == 0 || of.gains.Arms[of.kind] > 0;
            /// <summary>One can do something with it. Before the shop is open nothing is said of what lies there.</summary>
            bool Known => His || of.gains.Shops;

            public Tile(RoadBlocks of, int arm, float x)
            {
                this.of = of;
                this.arm = arm;
                RoadCut.Feels(of.body, x - 3, BlocksY - 3, TileW + 6, TileH + 8, "road-weapon-" + arm, on =>
                {
                    over = on && Known && arm != of.arm;
                    if (over) Sfx.Once("tap", 1.2f, .05f);
                    card.MarkDirtyRepaint();
                }, () => { if (Known) of.weapon(arm); });
                card = RoadCut.Part(of.body, x, BlocksY, TileW, TileH + 6, Draw);
                string key = RoadTold.WeaponArt(of.kind, arm);
                var picture = Art.Get(key);
                if (picture != null)
                {
                    float wide = picture.rect.width / picture.rect.height, air = RoadBody.CutAir;
                    high = Mathf.Min(60, 112 / wide);
                    float w = high * wide + 2 * air, h = high + 2 * air;
                    VisualElement Face(Texture2D tex, Color ink)
                    {
                        var face = RoadCut.Part(turns, 0, 0, w, h);
                        if (tex != null) face.style.backgroundImage = tex;
                        else { face.style.backgroundImage = new StyleBackground(picture); face.style.unityBackgroundImageTintColor = ink; }
                        return face;
                    }
                    art = RoadCut.Part(card, (TileW - high * wide) * .5f - air, 0, w, h);
                    turns = RoadCut.Part(art, 0, 0, w, h);
                    if (!His) dark = Face(RoadBody.Cut(key, high, dark: true), RoadShape.Dark);
                    bright = Face(RoadBody.Cut(key, high), Color.white);
                }
                name = RoadCut.Word(card, TileW * .5f, 0, RoadTold.Weapon(of.kind, arm), 17, RoadCut.Ink, .5f, false, true);
                price = RoadCut.Word(card, TileW * .5f, TileH - 12, "", 15, RoadCut.Ink, .5f, false, true);
                Say();
            }

            public void Say()
            {
                // Its price, and what it is called as soon as it is his or he tries it. Whose hero is not his yet has no price: that is said where the gold is.
                bool his = His, sold = Known && of.gains.Sells(of.kind), named = his || arm == of.arm;
                int cost = RoadKits.Of(of.kind).ArmPrice;
                price.text = his || !sold ? "" : $"{cost} paper";
                bool can = !his && sold && of.gains.Paper >= cost;
                price.style.color = can ? RoadCut.Dear : RoadCut.Faint;
                name.style.display = named ? DisplayStyle.Flex : DisplayStyle.None;
                bool both = named && price.text != "";
                float foot = both ? TileH - 29 : TileH - 15;
                Ui.Place(name, TileW * .5f, foot, .5f, .5f);
                price.style.top = both ? TileH - 12 : TileH - 15;
                if (dark != null)
                {
                    // Bought before his eyes, it turns over.
                    if (said && his && shape) RoadShape.Turn(turns, dark, bright, 0, "equip");
                    else if (!said || !his)
                    {
                        dark.style.display = his ? DisplayStyle.None : DisplayStyle.Flex;
                        bright.style.display = his ? DisplayStyle.Flex : DisplayStyle.None;
                    }
                    shape = !his;
                    said = true;
                }
                if (art != null)
                {
                    // It has the room over its name: with a price there is less, and all of it as long as nothing is said.
                    float room = named || price.text != "" ? foot - 14 : TileH - 6;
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
