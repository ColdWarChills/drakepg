using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Glyph = Drakepg.ClimbGlyphs.Glyph;

namespace Drakepg
{
    // The cast preview (2026-12-21, his note after playing: "I can't properly plan out ice putting and stuff like that,
    // skills should be predictable and I should be able to use them to my advantage"). With the pointer on a block or a
    // group of the row, the stage shows what that cast would do if clicked now, as the rules answer it (MaskClimb.Preview):
    //  - the shot's way from its mask, dashed, the same line the real shot flies (side view: along the lane, dipping
    //    under a lifted leader; the other views: from monster to monster); with reach left it runs on out and fades;
    //  - a ring at the feet of each monster it will strike, one round the small ones of a pack (it takes them in one
    //    strike); one it passes under gets a faint broken ring;
    //  - Frost: the ring in ice with one dot per second of chill, and the snowflake chip it will get, faint, where its
    //    chips are; the L3 group's stop the ice chip; a single's lift a small arrow up; a single off armour a grey ring.
    //  - a gold piece's helpers (2026-12-22): each one's small face over the monster it will strike with a thin ring in its
    //    colour at the feet, or its sign (a plus, a shield) on the mask it will mend or ward.
    //  - a leaping shot (2026-12-23): its first leaps, fading, and a mark at the feet of everybody it will strike: a thin
    //    ring for one it hurts, a full disc for one it fells.
    // Quieter than the charge mark (thin, dashed, under it). Drawing only; the query allocates nothing.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>Drivers: the row slot to preview as if the pointer were on it (-1: the real pointer).</summary>
        public static int DriveAim = -1;

        sealed class AimMark : VisualElement
        {
            public struct Ring
            {
                public Vector2 At;
                public float Rx, Ry, Width;
                public Color Color;
                public int Dots;
                public bool Broken, Lift, Small, Falls;
            }
            public readonly List<Vector2> Path = new List<Vector2>();
            // From this point of the path on, the shot flies on out: the dashes fade.
            public int FadeFrom = int.MaxValue;
            public readonly List<Ring> Rings = new List<Ring>();
            public Color Line, Under;
            public float Alpha;
            // In the paper places: strips of card, a pale border round the colour and their shade on the floor.
            public bool Card;
            static readonly Color Shade = new Color(.05f,.02f,.06f,.42f);
            static readonly Vector2 Fall = new Vector2(1.2f,3.2f);
            int Passes => Card ? 3 : 2;
            Vector2 Off(int pass) => Card && pass == 0 ? Fall : Vector2.zero;
            Color Of(int pass,Color own) => Card ? (pass == 0 ? Shade : pass == 1 ? Under : own) : pass == 0 ? Under : own;

            public AimMark()
            {
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = style.top = 0;
                style.width = 1280;
                style.height = 720;
                generateVisualContent += Draw;
            }

            static Color A(Color c,float a) => new Color(c.r,c.g,c.b,c.a*a);
            const int Steps = 40;

            // One of many: a thin ring for one that is hurt, a strong one for one that falls. Only outlines (2026-12-23, the second
            // critic: "target discs cover monsters"). Drawn light, for there may be forty.
            void Foot(Painter2D p,Ring r)
            {
                const int Few = 16;
                void Oval(float grow,Vector2 off)
                {
                    p.BeginPath();
                    for (int s = 0; s < Few; s++)
                    {
                        float ang = s/(float)Few*Mathf.PI*2;
                        var q = r.At+off+new Vector2(Mathf.Cos(ang)*(r.Rx+grow),Mathf.Sin(ang)*(r.Ry+grow*.6f));
                        if (s == 0) p.MoveTo(q); else p.LineTo(q);
                    }
                    p.ClosePath();
                }
                if (r.Falls)
                {
                    p.lineWidth = r.Width+2.6f;
                    p.strokeColor = A(Under,Alpha);
                    Oval(0,Vector2.zero);
                    p.Stroke();
                    p.lineWidth = r.Width;
                    p.strokeColor = A(r.Color,Alpha);
                    Oval(0,Vector2.zero);
                    p.Stroke();
                    return;
                }
                p.lineWidth = r.Width+2.6f;
                p.strokeColor = A(Shade,Alpha);
                Oval(0,Fall*.5f);
                p.Stroke();
                p.lineWidth = r.Width;
                p.strokeColor = A(r.Color,Alpha);
                Oval(0,Vector2.zero);
                p.Stroke();
            }

            void Draw(MeshGenerationContext ctx)
            {
                if (Alpha <= .01f) return;
                var p = ctx.painter2D;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                // The way: short dashes, a soft underlay first so it reads on any floor.
                for (int pass = 0; pass < Passes && Path.Count > 1; pass++)
                {
                    float dash = 11, gap = Card ? 9 : 8, run = 0;
                    bool on = true;
                    p.lineWidth = Card ? (pass < 2 ? 6.4f : 3.4f) : pass == 0 ? 6.5f : 3.2f;
                    var off = Off(pass);
                    for (int i = 1; i < Path.Count; i++)
                    {
                        Vector2 a = Path[i-1], b = Path[i];
                        float len = (b-a).magnitude;
                        if (len < 1e-3f) continue;
                        float fade = i <= FadeFrom ? 1 : Mathf.Clamp01(1-(i-FadeFrom)/(float)Mathf.Max(1,Path.Count-1-FadeFrom));
                        float t = 0;
                        while (t < len)
                        {
                            float step = Mathf.Min(len-t,(on ? dash : gap)-run);
                            if (on && fade > .02f)
                            {
                                p.strokeColor = A(Of(pass,Line),Alpha*fade);
                                p.BeginPath();
                                p.MoveTo(Vector2.Lerp(a,b,t/len)+off);
                                p.LineTo(Vector2.Lerp(a,b,(t+step)/len)+off);
                                p.Stroke();
                            }
                            t += step;
                            run += step;
                            if (run >= (on ? dash : gap) - 1e-3f) { run = 0; on = !on; }
                        }
                    }
                }
                foreach (var r in Rings)
                {
                    if (r.Small)
                    {
                        Foot(p,r);
                        if (!r.Lift) continue;
                    }
                    else
                    // An ellipse round the feet (a ground ring), broken into dashes for the one the shot passes under.
                    for (int pass = 0; pass < Passes; pass++)
                    {
                        p.lineWidth = pass < Passes-1 ? r.Width+(Card ? 3 : 3.5f) : r.Width;
                        p.strokeColor = A(Of(pass,r.Color),Alpha*(r.Broken ? .7f : 1));
                        var off = Off(pass);
                        if (r.Broken)
                        {
                            for (int k = 0; k < 12; k++)
                            {
                                p.BeginPath();
                                for (int s = 0; s <= 3; s++)
                                {
                                    float ang = (k+s/3f*.5f)/12f*Mathf.PI*2;
                                    var q = r.At+off+new Vector2(Mathf.Cos(ang)*r.Rx,Mathf.Sin(ang)*r.Ry);
                                    if (s == 0) p.MoveTo(q); else p.LineTo(q);
                                }
                                p.Stroke();
                            }
                            continue;
                        }
                        p.BeginPath();
                        for (int s = 0; s <= Steps; s++)
                        {
                            float ang = s/(float)Steps*Mathf.PI*2;
                            var q = r.At+off+new Vector2(Mathf.Cos(ang)*r.Rx,Mathf.Sin(ang)*r.Ry);
                            if (s == 0) p.MoveTo(q); else p.LineTo(q);
                        }
                        p.ClosePath();
                        p.Stroke();
                    }
                    // How long the chill holds: one dot a second, along the ring's near edge.
                    for (int d = 0; d < r.Dots; d++)
                    {
                        float ang = Mathf.PI*(.5f+(d-(r.Dots-1)*.5f)*.17f);
                        var q = r.At+new Vector2(Mathf.Cos(ang)*r.Rx,Mathf.Sin(ang)*r.Ry);
                        if (Card)
                        {
                            p.fillColor = A(Shade,Alpha);
                            p.BeginPath();
                            p.Arc(q+Fall,5.8f,0,360);
                            p.Fill();
                        }
                        p.fillColor = A(Under,Alpha);
                        p.BeginPath();
                        p.Arc(q,5.8f,0,360);
                        p.Fill();
                        p.fillColor = A(r.Color,Alpha);
                        p.BeginPath();
                        p.Arc(q,4f,0,360);
                        p.Fill();
                    }
                    // A single's lift: a small arrow up, in front of the ring.
                    if (r.Lift)
                    {
                        var tip = r.At+new Vector2(r.Rx+14,-10);
                        for (int pass = 0; pass < Passes; pass++)
                        {
                            p.lineWidth = pass < Passes-1 ? 7 : 3.4f;
                            p.strokeColor = A(Of(pass,r.Color),Alpha);
                            tip = r.At+new Vector2(r.Rx+14,-10)+Off(pass);
                            p.BeginPath();
                            p.MoveTo(tip+new Vector2(-7,7));
                            p.LineTo(tip);
                            p.LineTo(tip+new Vector2(7,7));
                            p.MoveTo(tip);
                            p.LineTo(tip+new Vector2(0,18));
                            p.Stroke();
                        }
                    }
                }
            }
        }

        // A faint chip: the status a monster will get, shown where its chips are.
        sealed class GhostChip { public VisualElement Chip, Rim, Mark; public int Key = -1; }

        AimMark aim;
        // The small ones the cast strikes, pack by pack: the box round their feet, and one one's own ring.
        struct PackBox { public int Pack; public Vector2 Min, Max; public float R; }
        readonly PackBox[] packBoxes = new PackBox[CastPreview.Cap];
        int packsAimed;
        readonly CastPreview preview = new CastPreview();
        // The mask whose gold piece is under the pointer: the others lean in to answer it (-1: none).
        int calling = -1;
        // Fewer than a cast can hit: a small one gets none (it falls to any block).
        readonly GhostChip[] ghostChips = new GhostChip[17];
        VisualElement ghostLayer;
        // The two helpers' marks: a cream disc with the helper's face, and its sign when it helps a mask.
        sealed class HelperMark { public VisualElement At; public ClimbMask Face; public VisualElement Shield; public Label Plus; public int Key = -1; }
        readonly HelperMark[] helperMarks = new HelperMark[2];
        const float HelperSide = 38;
        // Under a worn mask's bar while a block is under the pointer: what the cast does for it ("+5", "Shield").
        sealed class CareTag { public ClimbPlate At; public Label Word; public string Said; }
        readonly CareTag[] careTags = new CareTag[3];
        float aimShown;
        int aimHash;
        // The hover the preview set itself from the pointer's place (after a cast), and on which slot.
        bool pointerHover;
        int pointerSlot = -1;

        void MakeAim()
        {
            aim = new AimMark();
            bars.Add(aim);
            aim.SendToBack();
            ghostLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            ghostLayer.style.position = Position.Absolute;
            ghostLayer.style.left = ghostLayer.style.top = 0;
            bars.Add(ghostLayer);
            for (int i = 0; i < ghostChips.Length; i++)
            {
                var g = ghostChips[i] = new GhostChip();
                g.Chip = Image(ghostLayer,ClimbGlyphs.Disc,0,0,ChipSize);
                g.Chip.usageHints = UsageHints.DynamicTransform;
                g.Rim = Image(g.Chip,ClimbGlyphs.Rim,0,0,ChipSize);
                g.Mark = Image(g.Chip,ClimbGlyphs.Of(Glyph.Snow),3,3,ChipSize-6);
                g.Chip.style.display = DisplayStyle.None;
            }
            for (int i = 0; i < helperMarks.Length; i++)
            {
                var m = helperMarks[i] = new HelperMark { At = Ui.Rect(ghostLayer,0,0,HelperSide,HelperSide,Color.clear) };
                m.At.pickingMode = PickingMode.Ignore;
                m.At.usageHints = UsageHints.DynamicTransform;
                new ClimbBox(m.At,0,0,HelperSide,HelperSide,HelperSide*.5f).Set(new Color(PaperCream.r,PaperCream.g,PaperCream.b,.94f),InkBrown,2);
                m.Face = new ClimbMask(m.At,HelperSide*.5f,HelperSide*.5f,HelperSide-9,0);
                m.Shield = Image(m.At,ClimbGlyphs.Of(Glyph.Shield),HelperSide-15,HelperSide-15,19);
                m.Plus = Ui.Text(m.At,HelperSide-5,HelperSide-7,"+",27,Design.Hex(0x2f7d2a),true,.5f,.5f);
                Fonts.Heavy(m.Plus);
                m.Plus.style.unityTextOutlineWidth = .32f;
                m.Plus.style.unityTextOutlineColor = PaperCream;
                Show(m.At,false);
            }
            for (int i = 0; i < careTags.Length; i++)
            {
                var t = careTags[i] = new CareTag { At = new ClimbPlate(ghostLayer,0,0,29) };
                t.At.usageHints = UsageHints.DynamicTransform;
                t.Word = t.At.Word("",19,Color.white);
                Show(t.At,false);
            }
        }

        // What the cast does for his own masks, said under each one it helps.
        void MarkCare(CastPreview pv)
        {
            for (int i = 0; i < careTags.Length; i++)
            {
                int k = Run.Worn[i];
                bool mends = pv.Mends == k, shields = (pv.Shields & 1 << k) != 0;
                var t = careTags[i];
                Show(t.At,mends || shields);
                if (!mends && !shields) continue;
                string says = mends && shields ? "+"+pv.MendBy+"  Shield" : mends ? "+"+pv.MendBy : "Shield";
                if (t.Said != says)
                {
                    t.Word.text = t.Said = says;
                    t.Word.style.color = Design.Hex(mends ? 0x9cf08e : 0x8fe8d2);
                }
                t.At.style.left = HudX(masks[k].Home.x);
                t.At.style.top = HudY(masks[k].Home.y+MaskSide*.5f+4)+16;
                t.At.style.opacity = aimShown;
            }
        }

        // Whom the helpers go for: the same monsters and masks the rules hold them to (MaskClimb.Team.cs).
        void MarkHelpers(CastPreview pv,bool paper)
        {
            for (int h = 0; h < helperMarks.Length; h++)
            {
                var m = helperMarks[h];
                int kind = h < pv.Helpers ? pv.HelperKind[h] : -1;
                var foe = kind >= 0 ? pv.Helper[h] : null;
                int helped = kind >= 0 ? pv.HelperMask[h] : -1;
                Actor a = null;
                bool on = foe != null ? actors.TryGetValue(foe,out a) : helped >= 0;
                Show(m.At,on);
                if (!on) continue;
                float x, y;
                if (foe != null)
                {
                    // Over its health bar; two on one monster stand side by side.
                    bool both = pv.Helpers == 2 && pv.Helper[0] == pv.Helper[1];
                    x = a.MeterX+47-HelperSide*.5f+(both ? (h == 0 ? -1 : 1)*(HelperSide*.5f+2) : 0);
                    y = a.MeterY-HelperSide-5;
                    var tint = paper ? Color.Lerp(Design.Hex(Tints[kind]),InkBrown,.3f) : Design.Hex(Tints[kind]);
                    var ring = RingAt(foe);
                    float grow = 1.24f+(both && h == 1 ? .2f : 0);
                    ring.Rx *= grow;
                    ring.Ry *= grow;
                    ring.Color = tint;
                    ring.Width = 2.6f;
                    aim.Rings.Add(ring);
                }
                else
                {
                    // At the top right of the mask it helps.
                    x = HudX(masks[helped].Home.x+MaskSide*.5f)-HelperSide*.55f;
                    y = HudY(masks[helped].Home.y-MaskSide*.5f)-HelperSide*.35f;
                }
                m.At.style.translate = new Translate(x,Mathf.Max(4,y));
                m.At.style.opacity = aimShown;
                m.At.style.scale = new Scale(Vector3.one*(.96f+.06f*Mathf.Sin(maskClock*6+h)));
                if (m.Key == kind) continue;
                m.Key = kind;
                m.Face.Kind = kind;
                Show(m.Shield,kind == Shell);
                m.Shield.style.unityBackgroundImageTintColor = Design.Hex(0x146f60);
                Show(m.Plus,kind == Stone);
            }
        }

        void HideHelpers()
        {
            foreach (var m in helperMarks) if (m != null) Show(m.At,false);
            foreach (var t in careTags) if (t != null) Show(t.At,false);
        }

        /// <summary>The row slot the pointer is on now (-1 none), from where it is, so a still mouse after a cast still counts.</summary>
        int PointedSlot()
        {
            var pointer = Pointer.current;
            if (pointer == null || Root.panel == null) return -1;
            var at = pointer.position.ReadValue();
            return PlaceAt(RuntimePanelUtils.ScreenToPanel(Root.panel,new Vector2(at.x,Screen.height-at.y)),hover);
        }

        /// <summary>The block at a point of the panel (-1: none). The row's places stand still, whatever its blocks do (lift under
        /// the pointer, slide shut), and at a seam the block he was on stays the one (2026-12-23, the second critic: "between two
        /// blocks the preview flips back and forth").</summary>
        int PlaceAt(Vector2 world,int held)
        {
            var p = tray.WorldToLocal(world);
            if (p.y < 18 || p.y > 142 || p.x < 130 || p.x > 142+Pitch*Slots) return -1;
            float from = p.x-136;
            int k = Mathf.Clamp(Mathf.FloorToInt(from/Pitch),0,Slots-1);
            float into = from-Pitch*k;
            if (held == k-1 && into < 9 || held == k+1 && into > Pitch-9) k = held;
            return k < Run.Row.Count ? k : -1;
        }

        void StepAim(float dt)
        {
            if (aim == null) MakeAim();
            // Under every charge mark, whenever one was made since.
            if (bars.IndexOf(aim) != 0) aim.SendToBack();
            int slot = -1;
            if (TakesBlocks && Run.Break <= 0 && slideTime <= 0)
            {
                // The row's own hover first. A cast clears it and slides the row under a still pointer (no new enter
                // event): then the block the pointer rests on is found from where it is, and lifted, until it moves off.
                if (pointerHover && hover == pointerSlot)
                {
                    int now = PointedSlot();
                    if (now != hover) { hover = pointerSlot = now; pointerHover = now >= 0; }
                }
                else pointerHover = false;
                if (DriveAim >= 0) slot = DriveAim;
                else if (hover >= 0) slot = hover;
                else if ((slot = PointedSlot()) >= 0) { hover = pointerSlot = slot; pointerHover = true; }
            }
            bool on = slot >= 0 && Run.Preview(slot,preview);
            calling = on && preview.Big ? CallAll : on && Run.CallsTeam(preview.Kind,preview.Size) ? preview.Kind : -1;
            aimShown = Mathf.MoveTowards(aimShown,on ? 1 : 0,dt*(on ? 14 : 9));
            if (!on)
            {
                HideGhosts(0);
                HideThings(0);
                HideHelpers();
                if (aim.Alpha != aimShown) { aim.Alpha = aimShown; aim.MarkDirtyRepaint(); }
                if (aimShown <= 0) { aim.Path.Clear(); aim.Rings.Clear(); }
                return;
            }
            BuildAim();
            int hash = aim.Path.Count*31+aim.Rings.Count;
            foreach (var q in aim.Path) hash = hash*17+(int)(q.x*2)+(int)(q.y*2)*7919;
            foreach (var r in aim.Rings) hash = hash*13+(int)(r.At.x*2)+(int)(r.At.y*2)*104729+r.Dots;
            hash = hash*7+(int)(aimShown*100);
            if (hash != aimHash) { aimHash = hash; aim.MarkDirtyRepaint(); }
        }

        // A mask's colour in its aim: full in the paper places, where it lies between a pale border and the lit floor.
        static readonly long[] AimCard = { 0x1597d8, 0xee4a24, 0x7f4fd0, 0x4aa526, 0xeaa30c, 0x3aa7e8, 0x8d7c62, 0x14a585, 0xdd5226, 0x4c7fc8 };
        static Color AimTint(int kind) => !PaperLook ? Design.Hex(AimCard[kind]) :
            kind == Frost ? Design.Hex(0x2f78b8) : Color.Lerp(Design.Hex(Tints[kind]),InkBrown,.45f);

        void BuildAim()
        {
            var pv = preview;
            bool paper = PaperLook;
            int kind = pv.Kind;
            var tint = AimTint(kind);
            aim.Alpha = aimShown*(paper ? .9f : .96f);
            aim.Line = tint;
            aim.Card = !paper;
            aim.Under = paper ? new Color(PaperCream.r,PaperCream.g,PaperCream.b,.85f) : Design.Hex(0xfff6e6);
            aim.Path.Clear();
            aim.Rings.Clear();
            aim.FadeFrom = int.MaxValue;
            // The way the shot flies (none for a smash: it goes straight to its mark, and a charge's own mark owns that way).
            if (pv.Smash == null && !pv.Big)
            {
                Foe last = pv.Count > 0 ? pv.Hits[pv.Count-1] : null;
                if (pv.Hangs && view is FieldView) HangPath(pv);
                else if (pv.Ways > 0) LeapPath(pv);
                else if (SideView) SidePath(pv,last);
                else ThreadPath(pv);
            }
            int ghosts = 0;
            packsAimed = 0;
            for (int i = 0; i < pv.Count; i++)
            {
                var e = pv.Hits[i];
                var m = pv.Marks[i];
                if (pv.Ways > 0)
                {
                    // One still far out in the dark has no figure yet, and so no mark.
                    if (!actors.ContainsKey(e)) continue;
                    var foot = RingAt(e);
                    foot.Color = (m & CastPreview.Mark.Bounce) != 0 ? new Color(.50f,.52f,.55f) : tint;
                    foot.Width = e.Small ? 2.6f : 3.4f;
                    foot.Small = true;
                    foot.Falls = (m & CastPreview.Mark.Kill) != 0;
                    foot.Lift = (m & CastPreview.Mark.Lift) != 0;
                    aim.Rings.Add(foot);
                    continue;
                }
                if (e.Small) { AimPack(e); continue; }
                bool chill = (m & CastPreview.Mark.Chill) != 0, bounce = (m & CastPreview.Mark.Bounce) != 0;
                var ring = RingAt(e);
                ring.Color = bounce ? (paper ? new Color(.35f,.3f,.26f) : new Color(.50f,.52f,.55f)) : tint;
                ring.Width = (m & CastPreview.Mark.Smash) != 0 ? 4.4f : 3.2f;
                // The big block strikes everyone in sight: gold rings, a thick one where it fells.
                if (pv.Big)
                {
                    ring.Color = Design.Hex(paper ? 0xc98a08 : 0xf5ac12);
                    if ((m & CastPreview.Mark.Kill) != 0) { ring.Width = 7; ring.Rx *= 1.12f; ring.Ry *= 1.12f; }
                }
                ring.Dots = chill ? Mathf.RoundToInt(pv.ChillSeconds) : 0;
                ring.Lift = (m & CastPreview.Mark.Lift) != 0;
                aim.Rings.Add(ring);
                // The snowflake it will get (stopped: the ice), unless it is chilled already and stays so.
                if (chill && e != pv.Stunned && e.Chill <= 0 && e.Stun <= 0) ShowGhost(ghosts++,e,Glyph.Snow,paper);
            }
            for (int i = 0; i < packsAimed; i++)
            {
                var b = packBoxes[i];
                float rx = (b.Max.x-b.Min.x)*.5f+b.R;
                aim.Rings.Add(new AimMark.Ring { At = (b.Min+b.Max)*.5f, Rx = rx, Ry = Mathf.Max((b.Max.y-b.Min.y)*.5f+b.R*.42f,rx*.3f),
                    Color = pv.Big ? Design.Hex(paper ? 0xc98a08 : 0xf5ac12) : tint, Width = 3.2f });
            }
            if (pv.Passed != null && pv.Passed.Hp > 0)
            {
                var ring = RingAt(pv.Passed);
                ring.Color = tint;
                ring.Width = 2.6f;
                ring.Broken = true;
                aim.Rings.Add(ring);
            }
            if (pv.Stunned != null && !pv.Stunned.Small && pv.Stunned.Stun <= 0) ShowGhost(ghosts++,pv.Stunned,Glyph.Ice,paper);
            // The bolts the cast calls down at the click: a small one beside each monster they strike.
            for (int i = 0; i < pv.Bolts; i++)
            {
                bool shot = System.Array.IndexOf(pv.Hits,pv.Bolt[i],0,pv.Count) >= 0;
                if (!pv.Bolt[i].Small && pv.Bolt[i] != pv.Stunned && !(shot && pv.ChillSeconds > 0)) ShowGhost(ghosts++,pv.Bolt[i],Glyph.Bolt,paper);
                if (shot) continue;
                var ring = RingAt(pv.Bolt[i]);
                ring.Color = paper ? Color.Lerp(Design.Hex(Tints[Storm]),InkBrown,.35f) : AimTint(Storm);
                ring.Width = 2.6f;
                aim.Rings.Add(ring);
            }
            HideGhosts(ghosts);
            // What it leaves on the road (MaskClimbThings.cs).
            int left = 0;
            if (view is FieldView)
            {
                if (pv.Leaves >= 0) AimThing(left++,pv.Leaves,pv.Road);
                if (pv.LeavesToo >= 0) AimThing(left++,pv.LeavesToo,pv.Road);
            }
            HideThings(left);
            MarkHelpers(pv,paper);
            MarkCare(pv);
        }

        // One more of a pack: its box grows round it.
        void AimPack(Foe e)
        {
            int pack = e.Id-e.File, i = 0;
            var r = RingAt(e);
            while (i < packsAimed && packBoxes[i].Pack != pack) i++;
            if (i == packBoxes.Length) return;
            if (i == packsAimed) packBoxes[packsAimed++] = new PackBox { Pack = pack, Min = r.At, Max = r.At, R = r.Rx };
            else
            {
                packBoxes[i].Min = Vector2.Min(packBoxes[i].Min,r.At);
                packBoxes[i].Max = Vector2.Max(packBoxes[i].Max,r.At);
                packBoxes[i].R = Mathf.Max(packBoxes[i].R,r.Rx);
            }
        }

        AimMark.Ring RingAt(Foe e)
        {
            var feet = FeetOf(e);
            float r = (e.Boss ? 62 : e.Mass >= 1.6f ? 52 : e.Small ? 25 : 44)*view.Near(feet.y);
            var c = Hud(feet);
            float rx = (Hud(feet+new Vector2(r,0))-c).magnitude;
            return new AimMark.Ring { At = c, Rx = rx, Ry = rx*.3f };
        }

        // The side view: the shot's own line (MaskClimbStage.Paint), from its mask along the lane to its last strike, or
        // on to the edge, fading, with reach left.
        void SidePath(CastPreview pv,Foe last)
        {
            var muzzle = MuzzleOf(pv.Kind);
            float from = HandX, range = Lit+40-from;
            float arc = pv.Kind == Bow ? 25 : 48, rise = -49;
            float end = last != null ? Mathf.Max(from+40,last.X) : Lit+80;
            float offX = muzzle.x-from, offY = muzzle.y-(Ground-118);
            var skip = pv.Passed;
            const float Step = 14;
            for (float x = from;; x = Mathf.Min(end,x+Step))
            {
                float u = (x-from)/range;
                float y = Ground-118-rise*u-Mathf.Sin(u*Mathf.PI)*arc;
                if (skip != null)
                {
                    float down = Mathf.Max(80,skip.X-from);
                    float low = Mathf.Min(1,(x-from)/down);
                    float up = Mathf.Clamp01((x-skip.X)/235);
                    y = Ground-118+91*low-52*up;
                }
                float along = Mathf.Clamp01((x-from)/140);
                float w = 1-along*along*(3-2*along);
                aim.Path.Add(Hud(new Vector2(x+offX*w,y+offY*w)));
                if (x >= end) break;
            }
            if (pv.FliesOn)
            {
                // With reach left it flies on: the dashes fade past its last strike (or from the start, hitting nobody).
                if (last != null)
                {
                    aim.FadeFrom = aim.Path.Count-1;
                    for (float x = end+Step; x <= Mathf.Min(Lit+80,end+420); x += Step)
                    {
                        float u = (x-from)/range;
                        float y = skip != null ? Ground-118+91-52*Mathf.Clamp01((x-skip.X)/235) : Ground-118-rise*u-Mathf.Sin(u*Mathf.PI)*arc;
                        aim.Path.Add(Hud(new Vector2(x,y)));
                    }
                }
                else aim.FadeFrom = Mathf.Min(aim.Path.Count-1,(int)(380/Step));
            }
        }

        // The other views: from the mask to each monster struck in turn (as FlyThreaded flies it), then out.
        void ThreadPath(CastPreview pv)
        {
            var first = pv.Count > 0 ? pv.Hits[0] : Run.Attacker;
            var at = MuzzleOf(pv.Kind,first);
            float fromX = HandX;
            var way = SpotOf(first);
            aim.Path.Add(Hud(at));
            for (int i = 0; i < pv.Count; i++)
            {
                var e = pv.Hits[i];
                var feet = FeetOf(e);
                float body = LiftOf(e)+(actors.TryGetValue(e,out var a) && a.Fig != null ? a.Fig.TopY*.52f : 100);
                var to = feet-new Vector2(0,body);
                Bend(at,to,pv.Kind);
                at = to;
                fromX = e.X;
                way = SpotOf(e);
            }
            if (!pv.FliesOn) return;
            aim.FadeFrom = pv.Count > 0 ? aim.Path.Count-1 : 1;
            var outTo = at+view.Out(Mathf.Max(Front,fromX),way)*500*.75f;
            Bend(at,outTo,pv.Kind);
        }

        // A leaping shot's way: to the first one as it flies there, then its first leaps from body to body, fading: how it
        // goes on is seen, not a net over the whole crowd.
        const int LeapsShown = 7;
        void LeapPath(CastPreview pv)
        {
            var way = pv.Way[0];
            if (way.Count == 0) return;
            var first = way[0];
            var at = SideView ? MuzzleOf(pv.Kind) : MuzzleOf(pv.Kind,first);
            aim.Path.Add(Hud(at));
            for (int i = 0; i < way.Count && i <= LeapsShown; i++)
            {
                if (!actors.ContainsKey(way[i])) break;
                if (i == 1) aim.FadeFrom = aim.Path.Count-1;
                var to = BodyOf(way[i],out _);
                if (i == 0) Bend(at,to,pv.Kind);
                else
                {
                    float high = Mathf.Clamp(Vector2.Distance(at,to)*.24f,14,90);
                    var leg = new Leg { From = at, To = to, High = high };
                    for (int s = 1; s <= 8; s++) aim.Path.Add(Hud(OnLeg(leg,s/8f)));
                }
                at = to;
            }
        }

        void Bend(Vector2 from,Vector2 to,int kind)
        {
            float arc = (kind == Bow ? 16 : 28)*Mathf.Clamp01(Vector2.Distance(from,to)/400);
            const int Steps = 16;
            for (int s = 1; s <= Steps; s++)
            {
                float u = s/(float)Steps;
                aim.Path.Add(Hud(from+(to-from)*u-new Vector2(0,Mathf.Sin(u*Mathf.PI)*arc)));
            }
        }

        void ShowGhost(int i,Foe e,Glyph glyph,bool paper)
        {
            if (i >= ghostChips.Length || !actors.TryGetValue(e,out var a)) return;
            var g = ghostChips[i];
            int shown = a.Chip?.Shown ?? 0;
            float x = a.MeterX+98+shown*(ChipSize+ChipGap);
            if (x+ChipSize > 1268) x = a.MeterX-4-(shown+1)*(ChipSize+ChipGap);
            g.Chip.style.display = DisplayStyle.Flex;
            g.Chip.style.translate = new Translate(x,a.MeterY+6-ChipSize*.5f);
            // Not got yet: no chip under it, only its rim and glyph, breathing softly.
            g.Chip.style.opacity = (.62f+.2f*Mathf.Sin(maskClock*5))*aimShown;
            int key = (int)glyph*2+(paper ? 1 : 0);
            if (g.Key == key) return;
            g.Key = key;
            g.Mark.style.backgroundImage = new StyleBackground(ClimbGlyphs.Of(glyph));
            g.Mark.style.unityBackgroundImageTintColor = GlyphTint(glyph,paper,false);
            g.Chip.style.unityBackgroundImageTintColor = Color.clear;
            var rim = GlyphTint(glyph,paper,false);
            g.Rim.style.unityBackgroundImageTintColor = new Color(rim.r,rim.g,rim.b,.8f);
        }

        void HideGhosts(int from)
        {
            for (int i = from; i < ghostChips.Length; i++)
                if (ghostChips[i] != null && ghostChips[i].Chip.style.display != DisplayStyle.None) ghostChips[i].Chip.style.display = DisplayStyle.None;
        }
    }
}
