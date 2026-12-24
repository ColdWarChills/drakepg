using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The page of somebody in the town (2026-12-24, his "recruit, upgrade, equip, inspect things"): it opens on the right when he
    /// is pressed. His level and health, his blocks one, two, three joined and the round one, and under them one line for the block
    /// the pointer is on; he shows it on the square in the same moment (RoadTownShow). At its foot what he can be given here: a
    /// weapon in his hand, or the one thing that costs paper. Everything of him in one place, and nothing to press but pictures and gold.
    /// </summary>
    internal sealed class RoadTownPage
    {
        /// <summary>What it says of him, and what can be done here.</summary>
        public sealed class About
        {
            public int Kind, Arm, Steps;
            public double Might, Hp;
            /// <summary>It is about this weapon, seen at the smith's: its name stands at the top.</summary>
            public bool Smith;
            /// <summary>Both his weapons lie at its foot, he takes the one that is pressed.</summary>
            public bool Weapons;
            /// <summary>The gold button's words (null: none), and whether there is enough paper for it.</summary>
            public string Gold;
            public Func<bool> Can;
            /// <summary>Words in its place: what is asked elsewhere now.</summary>
            public string Asks;
        }

        const float X = 920, Top = 62, Wide = 344, In = 20, PieceW = 36, PieceH = 46, Apart = 14, BlocksY = 82, SaysY = 151, FootY = 176;
        static readonly Color GoldRim = Design.Hex(0xe2a432);

        public readonly About Of;
        public float High { get; private set; } = FootY;
        readonly VisualElement root;
        readonly Label says;
        readonly VisualElement[] marks = new VisualElement[RoadFight.Round];
        readonly Action<int> show;
        readonly Action press, close;
        readonly Action<int> hold;
        VisualElement gold;
        Label goldWord;
        bool can, goldOver, gone;
        float open, shake;
        /// <summary>The block the line under them speaks of, 1 to 3 joined, 4 the round one.</summary>
        public int Told { get; private set; }

        /// <summary>`told`: the block it speaks of first. `still`: it was open already and only says something new.</summary>
        public RoadTownPage(VisualElement parent, About of, int told, bool still, Action<int> show, Action press, Action<int> hold, Action close)
        {
            Of = of;
            this.show = show;
            this.press = press;
            this.hold = hold;
            this.close = close;
            root = Ui.Rect(parent, X, Top, Wide, 10, Color.clear);
            root.name = "road-page";
            // A press on the page itself means nothing, and above all not "close".
            root.pickingMode = PickingMode.Position;
            root.usageHints = UsageHints.DynamicTransform;
            root.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
            root.generateVisualContent += ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, Wide, High, 7), 4);

            string name = ClimbBook.MaskNames[of.Kind];
            Fit(RoadCut.Word(root, In, 30, of.Smith ? RoadTold.Weapon(of.Kind, of.Arm) : name, 31, RoadCut.Of(of.Kind), 0, true), Wide - In - 54, 31);
            RoadCut.Word(root, In, 60, of.Smith ? $"For {name}" : $"Level {of.Steps + 1}", 17.5f, RoadCut.Ink, 0, false, true);
            if (!of.Smith) RoadCut.Word(root, In + 82, 60, $"Health {(int)Math.Round(of.Hp)}", 17.5f, RoadCut.Ink, 0, false, true);
            Cross();
            float x = In;
            for (int n = 1; n <= 3; n++) { Blocks(n, x); x += PieceW * n + Apart; }
            Round(x);
            says = RoadCut.Word(root, In, SaysY, "", 17, RoadCut.Ink, 0, false, true);
            Told = Mathf.Clamp(told, 1, RoadFight.Round);
            Tell(Told, false);
            Foot();
            Ui.Size(root, Wide, High + 4);
            open = still ? 1 : 0;
            Step(0);
        }

        static VisualElement Part(VisualElement parent, float x, float y, float w, float h, Action<MeshGenerationContext> draw)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(e, x, y);
            Ui.Size(e, w, h);
            if (draw != null) e.generateVisualContent += draw;
            parent.Add(e);
            return e;
        }

        /// <summary>Words that would run over their place are set a little smaller.</summary>
        static void Fit(Label l, float wide, float size)
        {
            l.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                float w = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x, now = l.resolvedStyle.fontSize;
                if (w <= 0 || now <= 0) return;
                float fits = Mathf.Min(size, Mathf.Floor(now * wide / w * 4) / 4);
                if (Mathf.Abs(fits - now) > .3f) l.style.fontSize = fits;
            });
        }

        VisualElement Feels(float x, float y, float w, float h, string id, Action<bool> over, Action down)
        {
            var hit = Ui.Rect(root, x, y, w, h, Color.clear);
            hit.name = id;
            hit.pickingMode = PickingMode.Position;
            hit.RegisterCallback<PointerEnterEvent>(_ => { if (!gone) over(true); });
            hit.RegisterCallback<PointerLeaveEvent>(_ => { if (!gone) over(false); });
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                if (!gone) down();
            });
            return hit;
        }

        void Cross()
        {
            bool lit = false;
            VisualElement hit = null;
            hit = Feels(Wide - 44, 7, 40, 40, "road-close", on => { lit = on; hit.MarkDirtyRepaint(); }, close);
            hit.generateVisualContent += ctx =>
            {
                var c = lit ? RoadCut.Ink : RoadCut.Quiet;
                float r = lit ? 9 : 8;
                RoadCut.Line(ctx, c, 2.2f, new Vector2(20 - r, 20 - r), new Vector2(20 + r, 20 + r));
                RoadCut.Line(ctx, c, 2.2f, new Vector2(20 + r, 20 - r), new Vector2(20 - r, 20 + r));
            };
        }

        // --- His blocks ---

        void Blocks(int n, float x)
        {
            float w = PieceW * n;
            Marked(n, x, w, out var lies);
            for (int i = 0; i < n; i++)
            {
                var piece = new PaperPiece(lies, i * PieceW, 0, PieceW, PieceH, Of.Kind);
                piece.Set(Of.Kind, i == 0, i == n - 1, false, 1.6f);
                new ClimbMask(lies, (i + .5f) * PieceW, PieceH * .5f, 25, Of.Kind) { OnBlock = true };
            }
        }

        void Round(float x)
        {
            Marked(RoadFight.Round, x, PieceH, out var lies);
            if (Of.Steps > 0) { new RoadRound(lies, 0, 0, PieceH, PieceH, Of.Kind, true); return; }
            // With his first level it comes: a hole as big as it will be.
            Part(lies, 0, 0, PieceH, PieceH, ctx =>
            {
                var at = new Vector2(PieceH * .5f, PieceH * .5f);
                RoadCut.Hole(ctx, at, PieceH * .5f - 1, MaskClimbScreen.Light(Of.Kind));
                RoadCut.HoleShade(ctx, at, PieceH * .5f - 1);
            });
        }

        /// <summary>Where a block lies: it feels the pointer, and a line under it says that the words are about this one.</summary>
        void Marked(int size, float x, float w, out VisualElement lies)
        {
            Feels(x - Apart * .5f, BlocksY - 10, w + Apart, PieceH + 24, "road-block-" + size, on => { if (on && Told != size) Tell(size, true); }, () => Tell(size, true));
            lies = Part(root, x, BlocksY, w, PieceH, null);
            marks[size - 1] = Part(root, x, BlocksY + PieceH + 5, w, 4, ctx => RoadCut.Line(ctx, RoadCut.Of(Of.Kind), 3, new Vector2(3, 1.5f), new Vector2(w - 3, 1.5f)));
        }

        void Tell(int size, bool shows)
        {
            Told = size;
            for (int i = 0; i < marks.Length; i++) if (marks[i] != null) marks[i].style.opacity = i == size - 1 ? 1 : 0;
            bool later = size >= RoadFight.Round && Of.Steps == 0;
            says.style.fontSize = 17;
            says.text = later ? "Comes at level 2: " + RoadTold.Own(Of.Kind).ToLowerInvariant() : RoadTold.Does(Of.Kind, Of.Arm, size, Of.Might);
            float w = says.MeasureTextSize(says.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            if (w > Wide - 2 * In) says.style.fontSize = Mathf.Floor(17 * (Wide - 2 * In) / w * 4) / 4;
            if (!shows) return;
            Sfx.Once("tap", 1.2f, .05f);
            if (!later) show(size);
        }

        /// <summary>He is pressed once more: the same block again.</summary>
        public void Again() => Tell(Told, true);

        // --- What he can be given ---

        void Foot()
        {
            if (Of.Weapons)
            {
                const float w = (Wide - 2 * In - 12) * .5f, h = 92;
                for (int arm = 0; arm < 2; arm++) Weapon(arm, In + arm * (w + 12), FootY, w, h);
                High = FootY + h + 18;
                return;
            }
            if (Of.Asks != null)
            {
                RoadCut.Word(root, Wide * .5f, FootY + 17, Of.Asks, 24, RoadCut.Ink, .5f, true);
                High = FootY + 48;
                return;
            }
            if (Of.Gold == null) return;
            const float gw = Wide - 2 * In, gh = 40;
            Feels(In, FootY, gw, gh, "road-pay", on => { goldOver = on; if (on) Sfx.Once("tap", 1.2f, .05f); gold.MarkDirtyRepaint(); gold.style.translate = new Translate(0, on && can ? -2 : 0); },
                () => press());
            gold = Part(root, In, FootY, gw, gh, ctx =>
            {
                if (can) { RoadCut.GoldPiece(ctx, 0, 0, gw, gh, 6, goldOver ? 1 : 0, .35f); return; }
                var box = RoadCut.Box(0, 0, gw, gh, 6);
                RoadCut.Fill(ctx, box, new Color(.30f, .20f, .10f, .10f));
                RoadCut.Rim(ctx, box, new Color(.36f, .26f, .15f, .42f), 1.2f);
            });
            goldWord = RoadCut.Word(gold, gw * .5f, gh * .5f - 1, Of.Gold, 23, RoadCut.Brown, .5f, true);
            can = Of.Can == null || Of.Can();
            goldWord.style.color = can ? RoadCut.Brown : RoadCut.Faint;
            High = FootY + gh + 20;
        }

        /// <summary>There is not enough paper for it.</summary>
        public void No() => shake = 1;

        void Weapon(int arm, float x, float y, float w, float h)
        {
            bool held = arm == Of.Arm, lit = false;
            VisualElement card = null;
            Feels(x, y, w, h, "road-weapon-" + arm, on => { lit = on && !held; card.MarkDirtyRepaint(); if (lit) Sfx.Once("tap", 1.2f, .05f); }, () => { if (!held) hold(arm); });
            card = Part(root, x, y, w, h, ctx =>
            {
                if (held)
                {
                    RoadCut.Sheet(ctx, RoadCut.Box(0, 0, w, h, 5), 3, .8f, true);
                    RoadCut.Rim(ctx, RoadCut.Box(1.5f, 1.5f, w - 3, h - 3, 4.4f), GoldRim, 3);
                    return;
                }
                RoadCut.Slot(ctx, 0, 0, w, h, 5);
                if (lit) RoadCut.Fill(ctx, RoadCut.Box(1, 1, w - 2, h - 2, 4.6f), new Color(1, .98f, .90f, .45f));
            });
            string key = RoadTold.WeaponArt(Of.Kind, arm);
            var art = Art.Get(key);
            if (art != null)
            {
                float wide = art.rect.width / art.rect.height, high = Mathf.Min(62, 112 / wide), air = RoadBody.CutAir;
                var tex = RoadBody.Cut(key, high);
                var e = Ui.Rect(card, (w - high * wide) * .5f - air, 37 - high * .5f - air, high * wide + 2 * air, high + 2 * air, Color.clear);
                if (tex != null) e.style.backgroundImage = tex; else e.style.backgroundImage = new StyleBackground(art);
            }
            Fit(RoadCut.Word(card, w * .5f, h - 14, RoadTold.Weapon(Of.Kind, arm), 16, RoadCut.Ink, .5f, false, true), w - 14, 16);
        }

        /// <summary>One frame; false: it is closed and gone.</summary>
        public bool Step(float dt)
        {
            open = Mathf.MoveTowards(open, gone ? 0 : 1, dt * 7);
            shake = Mathf.Max(0, shake - dt * 3.2f);
            float u = MaskClimbScreen.Smooth(0, 1, open);
            root.style.opacity = u;
            root.style.translate = new Translate(26 * (1 - u) + 9 * shake * Mathf.Sin(shake * 22), 0);
            if (gone && open <= 0) { root.RemoveFromHierarchy(); return false; }
            if (gold == null) return true;
            // Gold as soon as the count has enough: paper may still be flying to it.
            bool now = Of.Can == null || Of.Can();
            if (now == can) return true;
            can = now;
            goldWord.style.color = can ? RoadCut.Brown : RoadCut.Faint;
            gold.MarkDirtyRepaint();
            return true;
        }

        /// <summary>It closes (Step says when it is gone). `now`: another one takes its place.</summary>
        public void Close(bool now = false)
        {
            gone = true;
            root.pickingMode = PickingMode.Ignore;
            if (now) root.RemoveFromHierarchy();
        }
    }
}
