using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // The big block on the screen (2026-12-22, rules in MaskClimb.Big.cs): a small gold gauge under NEXT fills with every
    // block cast; full, it pops and a gold block with the three worn masks lands in the row. Pointed at, all three masks
    // lean in and everyone it will strike wears a gold ring (a thick one: it falls). Clicked, the masks make their big
    // moves one after another, each with its giant face: the one moment the middle of the screen is theirs.
    public sealed partial class MaskClimbScreen
    {
        const int CallAll = 99;
        BigBlock bigFace, gaugeBack, gaugeFill;
        VisualElement gauge, gaugeClip;
        const float GaugeW = 46, GaugeH = 50;
        // The slot drawn as the big block now (-1: none).
        int bigShown = -1;
        float gaugeShown, gaugePop;
        int bigKind, bigStruck;

        void MakeBig()
        {
            bigFace = new BigBlock(tray, 0, 0, 87, 114, Run.Worn);
            Show(bigFace, false);
            gauge = Ui.Rect(tray, 51, 123, GaugeW, GaugeH, Color.clear);
            gauge.pickingMode = PickingMode.Position;
            gaugeBack = new BigBlock(gauge, 0, 0, GaugeW, GaugeH, null);
            gaugeClip = Ui.Rect(gauge, 0, 0, GaugeW, GaugeH, Color.clear);
            gaugeClip.pickingMode = PickingMode.Ignore;
            gaugeClip.style.overflow = Overflow.Hidden;
            gaugeFill = new BigBlock(gaugeClip, 0, 0, GaugeW, GaugeH, null) { Gold = true };
            var words = new System.Text.StringBuilder("Fills with every block you cast, twice as fast in a chain. Full, it drops a block with all three masks:");
            foreach (int k in Run.Worn) words.Append($"\n{Names[k]}: {ClimbBook.BigWords[k]}");
            Tooltip.Attach(gauge, "All out", words.ToString());
            Show(gauge, false);
        }

        /// <summary>RefreshRow: slot i shows the big block in place of a mask's piece (or shows its piece again).</summary>
        void PaintBig(int i, bool big, bool hot)
        {
            Show(pieces[i], PaperLook && !big);
            Show(faces[i], PaperLook && !big);
            Show(cards[i], !PaperLook && !big);
            if (!big) return;
            var tile = tiles[i];
            tile.style.backgroundColor = Color.clear;
            tile.style.overflow = Overflow.Visible;
            Ui.Border(tile, 0, Color.clear);
            if (bigFace.parent != tile) tile.Add(bigFace);
            bigFace.Hot = hot;
            Show(bigFace, true);
            bigShown = i;
        }

        void StepBig(float dt)
        {
            bool on = Run.HasBig && Run.State != Phase.Choosing;
            Show(gauge, on);
            if (Run.BigSlot < 0) { bigShown = -1; Show(bigFace, false); }
            if (!on) return;
            bool waits = Run.BigSlot >= 0;
            gaugeShown = Mathf.MoveTowards(gaugeShown, waits ? 1 : Run.Built, dt * (waits ? 6 : 1.6f));
            float h = GaugeH * Mathf.Clamp01(gaugeShown);
            gaugeClip.style.top = GaugeH - h;
            gaugeClip.style.height = h;
            gaugeFill.style.top = h - GaugeH;
            gaugePop = Mathf.Max(0, gaugePop - dt * 3);
            // Nearly there: it beats a little.
            float near = Run.Built > .8f && !waits ? .05f * Mathf.Sin(rowClock * 9) : 0;
            gauge.style.scale = new Scale(Vector3.one * (1 + .35f * gaugePop * gaugePop + near));
            gauge.style.opacity = waits ? .55f : 1;
            if (waits && bigFace.style.display != DisplayStyle.None) bigFace.style.scale = new Scale(Vector3.one * (1 + .025f * Mathf.Sin(rowClock * 4)));
        }

        void PlayBigBlock(int start)
        {
            float x = 139 + Pitch * start + 43 + offsetX[start];
            int stayed = Run.Row.Count - 1;
            if (!Run.Play(start)) return;
            Learn(ClimbLesson.Big);
            CloseRow(start, 1, stayed, false, Run.Worn[1]);
            shownCount = -1;
            castX = x;
            castKind = Run.Worn[1];
            Flare(x, 82, 3);
            Star(x, 82, 0, 0, 130, .3f);
            Sync(0);
        }

        void ReactBig(Effect effect, int amount, Foe foe)
        {
            switch (effect)
            {
                case Effect.BigBlock:
                {
                    gaugePop = 1;
                    int at = Run.BigSlot;
                    if (at >= 0) { bounce[at] = 1; Flare(139 + Pitch * at + 43, 82, 3); }
                    shownCount = Mathf.Min(shownCount, Run.Row.Count - 1);
                    Sfx.Play("levelup", 1.15f);
                    break;
                }
                case Effect.Big:
                    foreach (int k in Run.Worn) if (masks[k] != null && !Run.Broken(k)) masks[k].Ready = 1;
                    Stamp("ALL OUT!", Design.Hex(0xffd35a), 84, null, .5f);
                    Fx.Shockwave(World, view.Centre.x, view.Centre.y, 0xffd35a, 4.2f, .9f);
                    KickAlong(5, -4);
                    Sfx.Play("crit", .8f);
                    answered = 0;
                    break;
                case Effect.BigMove:
                {
                    bigKind = amount;
                    bigStruck = 0;
                    castAt = null;
                    FireMask(amount, 3, CastTarget());
                    var at = MaskAt(amount);
                    MaskGhost(amount, 1.55f);
                    Fx.Shockwave(World, at.x, at.y, Tints[amount], 3.4f, 1);
                    answered++;
                    Sfx.Play(CastSounds(amount).Item2, .82f + .1f * answered);
                    KickAlong(6, -3);
                    break;
                }
                case Effect.BigHit:
                {
                    actors.TryGetValue(foe, out var a);
                    var under = FloorOf(foe);
                    hitFloor = under.y;
                    hitOut = view.Out(foe.X, SpotOf(foe));
                    float x = under.x, y = hitFloor - (a?.Fig.TopY ?? 155) * .52f - foe.Height;
                    PaperHit(Effect.Hit, foe, x, y);
                    if (a != null) { a.Hurt = 1; a.Weight.Speed += Mathf.Min(440, 200 + amount * 2) / foe.Mass; }
                    FlashWhite(a, .07f);
                    Fx.HitSparks(World, x, y, foe.Cursed, true);
                    // The mask's own triple on the first ones struck; past those the sparks and numbers carry it.
                    if (bigStruck == 0 && bigKind == Bow) SkyVolley(x, true);
                    else if (bigStruck < 5 && bigKind != Bow)
                    {
                        if (bigKind == Fire) FirePayoff(x, y, false);
                        else if (bigKind == Dead) SigilPayoff(x, false);
                        else NewPayoff(bigKind, x, y, bigStruck == 0);
                    }
                    if (bigStruck++ == 0) Sfx.Play("hit", .8f);
                    Damage(HudX(x), HudY(y), amount, false, false, 3, false, bigKind);
                    break;
                }
            }
        }
    }

    /// <summary>The big block's paper: gold, three round heads side by side, an ink edge; with `worn` the three masks on
    /// it. The gauge is the same shape, small and pale, with a gold one filling it.</summary>
    internal sealed class BigBlock : VisualElement
    {
        static readonly Color Paper = Design.Hex(0xf2b51c), Pale = Design.Hex(0xe6d3a4), Ink = Design.Hex(0x4a2d00), Cream = Design.Hex(0xfff4dc);
        readonly bool faces;
        bool gold, hot;
        public bool Gold { set { if (gold != value) { gold = value; MarkDirtyRepaint(); } } }
        public bool Hot { set { if (hot != value) { hot = value; MarkDirtyRepaint(); } } }

        public BigBlock(VisualElement parent, float x, float y, float w, float h, IReadOnlyList<int> worn)
        {
            pickingMode = PickingMode.Ignore;
            Ui.Place(this, x, y);
            Ui.Size(this, w, h);
            parent.Add(this);
            faces = gold = worn != null;
            if (faces)
            {
                new ClimbMask(this, w * .5f, h * .29f, w * .47f, worn[0]);
                new ClimbMask(this, w * .27f, h * .68f, w * .43f, worn[1]);
                new ClimbMask(this, w * .73f, h * .68f, w * .43f, worn[2]);
            }
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var box = contentRect;
            if (box.width <= 0) return;
            var p = ctx.painter2D;
            float w = box.width, h = box.height, s = w * .19f, m = w * .235f, r = w * .1f;
            void Shape(float inset)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(inset, h - r - inset));
                p.LineTo(new Vector2(inset, h * .14f + s));
                p.Arc(new Vector2(s, h * .14f + s), s - inset, 180, 305);
                p.Arc(new Vector2(w * .5f, m), m - inset, 205, 335);
                p.Arc(new Vector2(w - s, h * .14f + s), s - inset, 235, 360);
                p.LineTo(new Vector2(w - inset, h - r - inset));
                p.Arc(new Vector2(w - r, h - r), r - Mathf.Min(inset, r * .5f), 0, 90);
                p.Arc(new Vector2(r, h - r), r - Mathf.Min(inset, r * .5f), 90, 180);
                p.ClosePath();
            }
            p.lineJoin = LineJoin.Round;
            Shape(0);
            p.fillColor = gold ? Paper : Pale;
            p.Fill();
            p.strokeColor = gold ? Ink : new Color(Ink.r, Ink.g, Ink.b, .55f);
            p.lineWidth = faces ? hot ? 5 : 3.4f : 2;
            p.Stroke();
            if (!faces) return;
            // A cream disc behind each face.
            foreach (var (x, y, d) in new[] { (w * .5f, h * .29f, w * .235f), (w * .27f, h * .68f, w * .22f), (w * .73f, h * .68f, w * .22f) })
            {
                p.BeginPath();
                p.Arc(new Vector2(x, y), d, 0, 360);
                p.fillColor = Cream;
                p.Fill();
                p.strokeColor = new Color(Ink.r, Ink.g, Ink.b, .7f);
                p.lineWidth = 1.6f;
                p.Stroke();
            }
        }
    }
}
