using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The way on, at the foot of the town (2026-12-24, his "need a clear way to progress", then "I still feel like I see too much info in city ... I
    /// see 1 2 3 4, don't know what that means"): one sign that never leaves its place, "Fight 5 of 10", and beside it the monster that waits there. Both are
    /// pressed to go. A fight won: the sign hops and counts on, the next monster stands up. It is gold when going is the next thing to do (RoadTown),
    /// else warm card with a gold rim, and can always be pressed. The fights he has won are in the menu (RoadTownPanel), and what level a fight is made for stands on the
    /// heroes' screen, where levels are had.
    /// </summary>
    internal sealed class RoadTownWay : VisualElement
    {
        const int N = 10, Thorn = 4, Bog = 9;
        static readonly string[] Names = { "Sprouts", "Mosslings", "Bandits", "Boar", "Thornheart", "Tadpoles", "Toads", "Lurkers", "Revenant", "Bogmother" };
        /// <summary>The sign's board: its left edge, how wide with its point, how high, how long the point is, how high over the road its top is.</summary>
        const float SignX = 526, SignW = 268, SignH = 90, Tip = 32, SignUp = 114;
        /// <summary>When the sign leaves the ground and when it is back on it, seconds after he has come home with a fight won.</summary>
        const float Leaves = .45f, Lands = 1.05f;
        /// <summary>The road is all wood, or all fen.</summary>
        const float Wood = 1500, Fen = -300;

        readonly RoadTownStage stage;
        readonly VisualElement sign, lifts, board, who;
        readonly Label which, of;
        readonly RoadTownFoe giant;
        readonly RoadTownParty party;
        readonly int before, won, next;
        readonly float foeX;
        float time, over, gold, drawn = -1, foeUp, poke;
        bool signOver, foeOver, called;

        /// <summary>Going is the next thing to do.</summary>
        public bool Calls;
        /// <summary>The light it throws on what is behind it, when it is gold: its middle, half its size.</summary>
        public Vector4 Light { get; private set; }

        /// <summary>`before`: how many fights were won when he last saw it, `won`: now. `go`: he goes to the next one.</summary>
        public RoadTownWay(VisualElement parent, RoadTownStage stage, int before, int won, Action go)
        {
            this.stage = stage;
            this.before = before;
            this.won = won;
            next = Mathf.Min(won, N - 1);
            name = "road-way";
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, 0, 0);
            Ui.Size(this, 1280, 720);
            style.transformOrigin = new TransformOrigin(0, 0);
            parent.Add(this);

            bool big = next == Thorn || next == Bog;
            int face = RoadKits.Road[next].Face;
            foeX = big ? 956 : 892;
            if (big) giant = new RoadTownFoe(this, RoadKits.Foes[face].Art, next == Thorn ? 228 : 218, true);
            else party = new RoadTownParty(this, face, 156, 116);
            float w = giant?.Wide ?? 156, h = giant?.Tall ?? 116, y = RoadTownStage.RoadY(foeX) + 6;
            RoadCut.Feels(this, foeX - w * .46f, y - h, w * .92f, h, "road-foe", on => { foeOver = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, go);
            RoadCut.Strip(this, foeX, y - h - 16, Names[face], 20, RoadCut.Cream, out who);
            who.style.opacity = 0;

            sign = RoadCut.Feels(this, 0, 0, SignW, SignUp, "road-go", on => { signOver = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, go);
            sign.usageHints = UsageHints.DynamicTransform;
            sign.style.transformOrigin = new TransformOrigin(SignW * .5f, SignUp);
            lifts = RoadCut.Part(sign, 0, 0, SignW, SignUp);
            lifts.usageHints = UsageHints.DynamicTransform;
            board = RoadCut.Part(lifts, 0, 0, SignW, SignUp + 12, Draw);
            var row = RoadCut.Row(lifts, 0, SignH * .5f - 1, SignW - Tip * .6f, SignH, Justify.Center);
            which = RoadCut.Beside(row, "", 50, RoadCut.Brown, 0, true);
            // In the plain face: the other one's small 10 reads like two letters.
            of = RoadCut.Beside(row, "", 25, RoadCut.Brown, 10);
            of.style.marginTop = 14;
            Say(before);
            time = before == won ? 9 : 0;
            foeUp = before == won ? 1 : 0;
            Step(0);
        }

        /// <summary>What stands on it with so many fights won.</summary>
        void Say(int won)
        {
            which.text = $"Fight {Mathf.Min(won, N - 1) + 1}";
            of.text = won < N ? $"of {N}" : "again";
        }

        /// <summary>A press beside everything: here it goes on.</summary>
        public void Wink() => poke = 1;

        static Vector2[] Board() => new[]
        {
            new Vector2(4, 0), new Vector2(SignW - Tip, 0), new Vector2(SignW - 1, SignH * .5f), new Vector2(SignW - Tip, SignH), new Vector2(4, SignH), new Vector2(0, SignH - 4), new Vector2(0, 4)
        };

        void Draw(MeshGenerationContext ctx)
        {
            Color wood = Design.Hex(0x7d4f37), deep = Design.Hex(0x5c3826);
            foreach (float x in new[] { 40f, SignW - Tip - 28 })
            {
                ClimbRack.Glow(ctx, new Vector2(x + 3, SignUp + 1), 19, 5, new Color(.03f, .02f, .09f, .65f));
                RoadCut.Fill(ctx, RoadCut.Box(x - 4.6f, SignH - 4, 9.2f, SignUp - SignH + 5, 1.2f), wood);
                RoadCut.Fill(ctx, RoadCut.Box(x + 1.4f, SignH - 4, 3.2f, SignUp - SignH + 5, 1), deep);
            }
            var b = Board();
            Color top = Color.Lerp(Design.Hex(0xfcf1d6), Design.Hex(0xffe290), gold), foot = Color.Lerp(Design.Hex(0xefd7a4), Design.Hex(0xefb646), gold);
            RoadCut.Soft(ctx, b, 1.5f, 11, 10, new Color(.03f, .02f, .09f, .6f));
            RoadCut.Fill(ctx, RoadCut.Moved(b, 0, 7), Color.Lerp(Design.Hex(0x8f7750), Design.Hex(0xa06c20), gold));
            RoadCut.Fill(ctx, b, Color.Lerp(top, Color.white, .45f * over), Color.Lerp(foot, top, .7f * over));
            RoadCut.Rim(ctx, b, Color.Lerp(Design.Hex(0xe3a63a), new Color(1, .96f, .80f, .8f), gold), Mathf.Lerp(3, 1.6f, gold));
        }

        /// <summary>A moment of the scene in which the way goes on has just been passed.</summary>
        bool Past(float at, float dt) => time >= at && time - dt < at;

        public void Step(float dt)
        {
            time += dt;
            bool moves = before != won, big = giant != null;
            if (moves && Past(Leaves, dt)) { Say(won); Sfx.Once("tap", .8f, .05f); }
            if (moves && Past(.6f, dt)) Sfx.Play("glint");
            if (moves && Past(Lands, dt)) { Sfx.Once("tap", .62f, .05f); if (next != before) Sfx.Once("page", 1.2f, .05f); }
            // The first giant is down: the fen begins, and the wood is wiped away.
            stage.Seam = moves && won == Thorn + 1 ? Mathf.Lerp(Wood, Fen, MaskClimbScreen.Smooth(.5f, 1.7f, time)) : won > Thorn ? Fen : Wood;

            over = dt <= 0 ? 0 : Mathf.MoveTowards(over, signOver || foeOver ? 1 : 0, dt * 8);
            gold = dt <= 0 ? Calls ? 1 : 0 : Mathf.MoveTowards(gold, Calls ? 1 : 0, dt * 4);
            poke = Mathf.Max(0, poke - dt * 2.4f);
            float hop = (moves ? .42f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - Leaves) / (Lands - Leaves))) : 0) + .3f * Mathf.Sin(Mathf.PI * poke);
            float stand = RoadTownStage.RoadY(SignX + SignW * .5f) + 3;
            sign.style.translate = new Translate(SignX, stand - SignUp - 46 * hop);
            sign.style.rotate = new Rotate(new Angle(5 * hop));
            lifts.style.translate = new Translate(0, -3 * over);
            if (Mathf.Abs(over + 2 * gold - drawn) > .01f) { drawn = over + 2 * gold; board.MarkDirtyRepaint(); }
            Light = new Vector4(SignX + SignW * .47f, stand - SignUp + SignH * .5f - 46 * hop, SignW * .42f, SignH * .40f);

            // Who waits there stands up when the sign has come.
            if (time > Lands) foeUp = Mathf.MoveTowards(foeUp, 1, dt / .32f);
            float rises = foeUp >= 1 ? 1 : foeUp <= 0 ? 0 : 1 + 2.2f * Mathf.Pow(foeUp - 1, 3) + 1.2f * Mathf.Pow(foeUp - 1, 2), y = RoadTownStage.RoadY(foeX);
            party?.Step(foeX, y + 9, rises, time, over);
            if (big)
            {
                giant.At(foeX, y + 4 - 3 * over, .2f + .8f * rises, .008f * Mathf.Sin(time * 1.5f));
                giant.Much = Mathf.Clamp01(foeUp * 4);
                // His turn has come: one hears him.
                if (moves && !called && time > Lands + .1f && next != before) { called = true; Sfx.Play("boss_call"); }
            }
            if (dt > 0) who.style.opacity = Mathf.MoveTowards(who.resolvedStyle.opacity, foeOver ? 1 : 0, dt * 7);
        }

        /// <summary>How much of the sign is to be seen: something else has been opened over the town.</summary>
        public float Seen { set { if (!Mathf.Approximately(seen, value)) sign.style.opacity = seen = value; } }
        float seen = 1;

        /// <summary>He goes, since so many seconds: the view goes in to (x, y) of the picture, and the sign clears the road before they walk through it.</summary>
        public void Zoom(float zoom, float x, float y, float since)
        {
            sign.style.opacity = who.style.opacity = 1 - MaskClimbScreen.Smooth(.03f, .17f, since);
            style.scale = new Scale(new Vector3(zoom, zoom, 1));
            style.translate = new Translate(640 - zoom * x, 360 - zoom * y);
        }
    }
}
