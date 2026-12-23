using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The charge mark (2026-12-21, his note: "what are those < < < < bars ... I keep seeing it popping, but unsure what it
    // does"). Each charger carries its own mark from the moment it stands at its mark and winds up, never before:
    //  - a path grows out of its feet along its own way in to the masks, and runs on, one line, into a ring round the mask it
    //    will hit (whichever mask that is: the line is drawn to that mask's own place, not along the lane);
    //  - chevrons on the path light up from the monster on at one steady pace (the wind-up's clock, not its body), so the
    //    light reaches the gold end exactly when the charger comes in reach;
    //  - in reach the light runs on along the line into the ring and closes it, and the gold end, its chevrons and the ring
    //    beat bright: the moment to click a big enough group. The ring never fills on a clock of its own (2026-12-21: a half
    //    full ring was read as the mask's own meter).
    // The mark is tied to its monster (one per actor), so two chargers never swap one mark between them. Drawing only.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>One charger's mark, drawn on the HUD in one piece with soft (anti-aliased) strokes.</summary>
        sealed class ChargeMark : VisualElement
        {
            public readonly List<Vector2> Path = new List<Vector2>();
            // Where the reach starts on the path and where its gold (perfect) end starts: indices into Path, each part
            // running on to the next (the gold end to the last point).
            public int GateAt = -1, PerfectAt = -1;
            public readonly List<(Vector2 at, Vector2 dir, int state)> Chevrons = new List<(Vector2, Vector2, int)>();
            public Vector2 Head, HeadDir;
            public bool HasHead;
            // The line on from the path's end into the ring (HUD points, the last one on the ring), the ring round the
            // target mask, where the line meets it (degrees, clockwise from +x), how far the line has grown into it and how
            // far the light has run along it in reach (0 to 1 each).
            public readonly List<Vector2> Tail = new List<Vector2>();
            public float TailLength, Entry, Grow, Flow;
            public Vector2 Ring;
            public float RingRadius, Alpha = 1, Beat, Width = 14;
            public bool Hot, Perfect, HasRing;
            public Color InkLine, Lit, GoldDim, GoldHot;
            // In the paper places (2026-12-22): the way as arrows cut through the floor, the light coming up through them one after
            // another. The lane of each point of the path, and the lane the light has come to.
            public bool Cut;
            public readonly List<float> Lane = new List<float>();
            public float Sweep;

            public ChargeMark()
            {
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = style.top = 0;
                style.width = 1280;
                style.height = 720;
                generateVisualContent += Draw;
            }

            static Color A(Color c,float a) => new Color(c.r,c.g,c.b,c.a*a);

            void Draw(MeshGenerationContext ctx)
            {
                if (Path.Count < 2 || Alpha <= .01f) return;
                var p = ctx.painter2D;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                int gate = GateAt < 0 ? Path.Count-1 : Mathf.Clamp(GateAt,0,Path.Count-1);
                int best = PerfectAt < 0 ? Path.Count-1 : Mathf.Clamp(PerfectAt,gate,Path.Count-1);
                if (Cut) { Arrows(p,gate,best); return; }
                // The line on into the ring round the mask it will hit, under the path's own end: the path's ink, thinner;
                // whole and closed once grown; in reach the light runs along it and round both sides of the ring.
                if (HasRing && Grow > .005f)
                {
                    float thin = Mathf.Max(6,Width*.5f);
                    p.lineCap = LineCap.Butt;
                    // Thinner than the path, so a little darker to read as the same ink.
                    var ink = A(InkLine,Alpha*1.5f);
                    if (Grow >= 1)
                    {
                        p.strokeColor = ink;
                        p.lineWidth = thin;
                        p.BeginPath();
                        if (Tail.Count > 0) { p.MoveTo(Tail[0]); for (int i = 1; i < Tail.Count; i++) p.LineTo(Tail[i]); }
                        else p.MoveTo(Ring+Dir(Entry)*RingRadius);
                        // Two halves: one arc from an angle back to itself can come out empty.
                        p.Arc(Ring,RingRadius,Entry,Entry+180);
                        p.Arc(Ring,RingRadius,Entry+180,Entry+360);
                        p.Stroke();
                    }
                    else Along(p,Grow,ink,thin);
                    p.lineCap = LineCap.Round;
                    if (Flow > .005f) Along(p,Flow,A(Perfect ? GoldHot : Lit,Alpha),thin+(Perfect ? 2+2*Beat : 1+Beat));
                }
                // The way in: a soft ink strip from the monster to the gold end.
                if (gate > 0)
                {
                    p.strokeColor = A(InkLine,Alpha);
                    p.lineWidth = Width;
                    p.BeginPath();
                    p.MoveTo(Path[0]);
                    for (int i = 1; i <= gate; i++) p.LineTo(Path[i]);
                    p.Stroke();
                }
                // In reach, where a group turns it: the accent, bright once it is there.
                if (best > gate)
                {
                    p.strokeColor = A(Hot ? Lit : new Color(Lit.r,Lit.g,Lit.b,.45f),Alpha);
                    p.lineWidth = Width+(Hot && !Perfect ? 2+2*Beat : 0);
                    p.BeginPath();
                    p.MoveTo(Path[gate]);
                    for (int i = gate+1; i <= best; i++) p.LineTo(Path[i]);
                    p.Stroke();
                }
                // The gold end, the perfect catch: bright and beating once the charge is on it.
                if (best < Path.Count-1)
                {
                    p.strokeColor = A(Perfect ? GoldHot : GoldDim,Alpha);
                    p.lineWidth = Width+(Perfect ? 3+3*Beat : 0);
                    p.BeginPath();
                    p.MoveTo(Path[best]);
                    for (int i = best+1; i < Path.Count; i++) p.LineTo(Path[i]);
                    p.Stroke();
                }
                // The chevrons, pointing on to the masks: unlit faint, lit in the accent, the gold end's dark on gold.
                foreach (var (at,dir,state) in Chevrons)
                {
                    // 0 ahead, unlit; 1 lit by the run-up; 2 on the gold end; 3 bright (in reach or perfect); 4 in reach, not yet.
                    var c = state == 1 ? Lit : state == 2 || state == 4 ? InkLine : state == 3 ? Color.white : A(InkLine,.9f);
                    float size = Width*.5f*(state == 3 ? 1.15f+.15f*Beat : 1);
                    Chevron(p,at,dir,size,A(c,Alpha*(state == 0 ? .55f : 1)),state == 0 ? 2.6f : 3.6f);
                }
                // The steady light running ahead of the monster: one bold chevron.
                if (HasHead) Chevron(p,Head,HeadDir,Width*.75f,A(Lit,Alpha),5);
            }

            /// <summary>The way in as arrows, one step apart: holes while it winds up, lit one after another up to the gate; from
            /// there on orange, the last ones gold, bright once the charge is there; then on up to the ring on its mask.</summary>
            void Arrows(Painter2D p,int gate,int best)
            {
                float gap = Width*2.3f, next = gap*.8f, run = 0;
                for (int i = 1; i < Path.Count; i++)
                {
                    Vector2 a = Path[i-1], b = Path[i];
                    float len = (b-a).magnitude;
                    if (len < 1e-3f) continue;
                    for (; run+len >= next; next += gap)
                    {
                        float t = (next-run)/len, lane = Lane.Count > i ? Mathf.Lerp(Lane[i-1],Lane[i],t) : 0;
                        bool gold = i > best, reach = i > gate, on = gold ? Perfect : reach ? Hot : Hot || lane >= Sweep;
                        // The newest one lit is the largest: the run-up is a light that moves.
                        float fresh = on && !reach && !Hot ? Mathf.Clamp01(1-(lane-Sweep)/60) : on && reach ? .6f*Beat : 0;
                        Arrow(p,Vector2.Lerp(a,b,t),(b-a)/len,Width*(1.02f+.30f*fresh),gold ? on ? GoldHot : GoldDim : Lit,on ? 1 : gold ? .5f : reach ? .34f : 0);
                    }
                    run += len;
                }
                if (Grow <= .01f || Tail.Count < 2) return;
                float along = 0, far = TailLength*Grow;
                next -= run;
                for (int i = 1; i < Tail.Count; i++)
                {
                    Vector2 a = Tail[i-1], b = Tail[i];
                    float len = (b-a).magnitude;
                    if (len < 1e-3f) continue;
                    for (; along+len >= next && next < far-gap*.5f; next += gap)
                    {
                        bool on = Flow*TailLength >= next;
                        Arrow(p,Vector2.Lerp(a,b,(next-along)/len),(b-a)/len,Width*(.92f+(on ? .16f*Beat : 0)),Perfect ? GoldHot : Lit,on ? 1 : 0);
                    }
                    along += len;
                }
            }

            static readonly Color Hole = new Color(.16f,.07f,.13f,.62f), Lip = new Color(1,.95f,.84f,.75f);

            /// <summary>One arrow cut out of the floor, lying on it; `lit` 0 a dark hole, 1 the light coming up through it.</summary>
            void Arrow(Painter2D p,Vector2 at,Vector2 dir,float size,Color light,float lit)
            {
                float Flat = PaperLight.Squash;
                // Its own way on the floor, seen from above; then laid down again.
                var d = new Vector2(dir.x,dir.y/Flat).normalized;
                var n = new Vector2(-d.y,d.x);
                void Path(float s,Vector2 off)
                {
                    Vector2 F(float along,float across) { var v = d*(along*s)+n*(across*s); return at+off+new Vector2(v.x,v.y*Flat); }
                    p.BeginPath();
                    p.MoveTo(F(1.05f,0));
                    p.LineTo(F(-.72f,.92f));
                    p.LineTo(F(-.22f,0));
                    p.LineTo(F(-.72f,-.92f));
                    p.ClosePath();
                }
                if (lit > .9f)
                    for (int i = 2; i > 0; i--)
                    {
                        p.fillColor = A(light,Alpha*.17f);
                        Path(size*(1+.42f*i),Vector2.zero);
                        p.Fill();
                    }
                // The far lip lies in its own shade, the near one catches the light.
                p.fillColor = A(Lip,Alpha);
                Path(size,new Vector2(0,1.4f));
                p.Fill();
                p.fillColor = A(Color.Lerp(Hole,new Color(light.r,light.g,light.b,1),lit),Alpha);
                Path(size,Vector2.zero);
                p.Fill();
                if (lit <= .9f) return;
                p.fillColor = A(Color.Lerp(light,Color.white,.55f),Alpha);
                Path(size*.52f,Vector2.zero);
                p.Fill();
            }

            static Vector2 Dir(float degrees) =>
                new Vector2(Mathf.Cos(degrees*Mathf.Deg2Rad),Mathf.Sin(degrees*Mathf.Deg2Rad));

            /// <summary>The line into the ring and the ring drawn to a share of their run (0 to 1): along the line first,
            /// then round both sides of the ring at once from where the line meets it, closing on the far side.</summary>
            void Along(Painter2D p,float share,Color c,float width)
            {
                float half = Mathf.PI*RingRadius, run = Mathf.Clamp01(share)*(TailLength+half);
                var entry = Ring+Dir(Entry)*RingRadius;
                p.strokeColor = c;
                p.lineWidth = width;
                p.BeginPath();
                if (Tail.Count > 0)
                {
                    p.MoveTo(Tail[0]);
                    float left = run;
                    for (int i = 1; i < Tail.Count; i++)
                    {
                        float d = (Tail[i]-Tail[i-1]).magnitude;
                        if (d >= left) { p.LineTo(Vector2.Lerp(Tail[i-1],Tail[i],d > 0 ? left/d : 1)); break; }
                        left -= d;
                        p.LineTo(Tail[i]);
                    }
                }
                else p.MoveTo(entry);
                float round = run-TailLength;
                if (round <= 0) { p.Stroke(); return; }
                float sweep = Mathf.Min(180,round/half*180);
                p.Arc(Ring,RingRadius,Entry,Entry+sweep);
                p.Stroke();
                p.BeginPath();
                p.MoveTo(entry);
                p.Arc(Ring,RingRadius,Entry,Entry-sweep,ArcDirection.CounterClockwise);
                p.Stroke();
            }

            static void Chevron(Painter2D p,Vector2 at,Vector2 dir,float size,Color c,float width)
            {
                var n = new Vector2(-dir.y,dir.x);
                p.strokeColor = c;
                p.lineWidth = width;
                p.BeginPath();
                p.MoveTo(at-dir*size*.5f+n*size*.8f);
                p.LineTo(at+dir*size*.5f);
                p.LineTo(at-dir*size*.5f-n*size*.8f);
                p.Stroke();
            }
        }

        // Chevrons at fixed distances on the way in, from the front mark to the charge's mark (the steady light passes each).
        const int ChevronCount = 9;
        const float MarkGrowTime = .3f, MarkFadeTime = .18f, TurnFadeTime = .08f, RingGrowTime = .16f, RingFlowTime = .14f;
        const int TailSteps = 12;
        readonly List<float> lanes = new List<float>();

        /// <summary>A charger's mark, every frame from Pose: shown from its wind-up at its mark (or the Thornheart backing
        /// off) until it lands or is turned, grown out of its feet and faded out, never popped.</summary>
        /// <summary>How a charge shows now, one source for its path, its ring, NOW! and the row (2026-12-21): 0 no mark,
        /// 1 winding up (dim orange), 2 in reach (bright orange), 3 in the perfect catch (white hot). A charge turned (its group's shot on the
        /// way), dead or between waves shows nothing.</summary>
        int ChargeShown(Foe e)
        {
            if (e == null || e.Hp <= 0 || e.Aimed || Run.Break > 0 || Run.State != Phase.Fighting) return 0;
            if (!((e.Rushing && e.Winding > 0) || e.Pulling)) return 0;
            if (!e.InReach) return 1;
            return e.RushPrecision >= MaskClimb.Perfect ? 3 : 2;
        }

        /// <summary>The charge's inks in the look: the path's, the reach's, the perfect end dim and bright. All orange to white
        /// hot (2026-12-22): on a block a gold edge says "best size", and the tan and gold of before looked the same.</summary>
        static void ChargeInks(bool paper,out Color ink,out Color lit,out Color goldDim,out Color goldHot)
        {
            ink = paper ? new Color(.23f,.14f,.07f,.42f) : new Color(.78f,.33f,.13f,.62f);
            lit = Design.Hex(paper ? 0xd86b14 : 0xff7d2e);
            goldDim = Design.Hex(paper ? 0xe7a93e : 0xe8b48a,.9f);
            goldHot = Design.Hex(paper ? 0xffc21a : 0xfff3e2);
        }

        /// <summary>The ring's colour at a ChargeShown state, opaque (the path's ink is see-through on the floor; on a block's
        /// outline the same ink is drawn solid): what the row's answering groups carry.</summary>
        static Color ChargeColor(int shown,bool paper)
        {
            if (shown == ShieldMark) return ShieldInk;
            ChargeInks(paper,out var ink,out var lit,out _,out var goldHot);
            return shown >= 3 ? goldHot : shown == 2 ? lit : new Color(ink.r,ink.g,ink.b,1);
        }

        /// <summary>The row's state while no charge is on but a shield bearer walks in: the pieces that break it carry the shield's colour.</summary>
        const int ShieldMark = 4;

        void StepCharge(Foe e,Actor a,float dt)
        {
            int shown = ChargeShown(e);
            bool on = shown > 0;
            var m = a.Charge;
            if (!on)
            {
                if (m == null || m.style.display == DisplayStyle.None) { a.MarkGrow = 0; return; }
                // Fades where it was (a turned body flies off; its mark does not follow it). Turned or killed, it is gone
                // within a tenth of a second, with NOW! and the row's colour (they end the same frame).
                bool turned = e.Aimed || e.Hp <= 0;
                m.Alpha = Mathf.Max(0,m.Alpha-dt/(turned ? TurnFadeTime : MarkFadeTime));
                if (m.Alpha <= 0) { m.style.display = DisplayStyle.None; a.MarkGrow = 0; }
                m.MarkDirtyRepaint();
                return;
            }
            if (m == null)
            {
                a.Charge = m = new ChargeMark();
                bars.Add(m);
                // Under the bars and words, over the floor.
                m.SendToBack();
            }
            if (m.style.display == DisplayStyle.None) { m.style.display = DisplayStyle.Flex; a.MarkGrow = 0; m.Grow = m.Flow = 0; }
            m.Alpha = 1;
            a.MarkGrow = Mathf.Min(1,a.MarkGrow+dt/MarkGrowTime);
            ChargeInks(PaperLook,out m.InkLine,out m.Lit,out m.GoldDim,out m.GoldHot);
            m.Cut = place != null;
            m.Hot = shown >= 2;
            m.Perfect = shown == 3;
            m.Beat = Mathf.Abs(Mathf.Sin(maskClock*12));
            // The wind-up's clock: 0 as it sets itself, 1 the moment it comes in reach (a chill slows both alike).
            float clock = e.Pulling ? 0 : Mathf.Clamp01(e.Winding/Windup*e.RushDuration/Mathf.Max(.01f,e.RushDuration-RushWindow));
            var spot = SpotOf(e);
            float from = e.X, to = Front;
            float end = from-(from-to)*Mathf.SmoothStep(0,1,a.MarkGrow);
            m.Width = 15*Mathf.Clamp(view.Live/.8f,.7f,1.3f);
            float under = m.Width*.6f;
            Vector2 P(float lane) { var h = Hud(view.Floor(lane,spot)); return new Vector2(h.x,h.y+under); }
            // Lane distances from the monster's feet to the grown end, with the gate itself among them.
            lanes.Clear();
            const float Step = 18;
            for (float lane = from; lane > end; lane -= Step) lanes.Add(lane);
            lanes.Add(end);
            // The perfect catch starts where the charge's precision reaches Perfect.
            float best = Gate-(Gate-Front)*MaskClimb.Perfect;
            for (int c = 0; c < 2; c++)
            {
                float cut = c == 0 ? Gate : best;
                if (from <= cut || end >= cut) continue;
                int at = 0;
                while (at < lanes.Count && lanes[at] > cut) at++;
                lanes.Insert(at,cut);
            }
            m.Path.Clear();
            m.Lane.Clear();
            m.GateAt = m.PerfectAt = -1;
            foreach (float lane in lanes)
            {
                if (m.GateAt < 0 && lane <= Gate) m.GateAt = m.Path.Count;
                if (m.PerfectAt < 0 && lane <= best) m.PerfectAt = m.Path.Count;
                m.Path.Add(P(lane));
                m.Lane.Add(lane);
            }
            // The steady light: from the charge's mark to the gate on the wind-up's clock.
            float sweep = RushFrom-(RushFrom-Gate)*clock;
            m.Sweep = e.Pulling ? float.MaxValue : sweep;
            m.Chevrons.Clear();
            for (int k = 1; k < ChevronCount; k++)
            {
                float lane = Front+(RushFrom-Front)*k/ChevronCount;
                // Only on the part of the way still ahead of the monster and already grown.
                if (lane > from-26 || lane < end) continue;
                var at = P(lane);
                var dir = P(lane-6)-P(lane+6);
                dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.left;
                bool gold = lane <= best, reach = lane <= Gate;
                int state = gold ? (m.Perfect ? 3 : 2) : reach ? (m.Hot ? 3 : 4) : !e.Pulling && lane >= sweep ? 1 : 0;
                m.Chevrons.Add((at,dir,state));
            }
            m.HasHead = !e.Pulling && !m.Hot && sweep < from-10 && sweep >= end;
            if (m.HasHead)
            {
                m.Head = P(sweep);
                var d = P(sweep-6)-P(sweep+6);
                m.HeadDir = d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.left;
            }
            // The line on into the ring round the mask it will hit, once the way has grown to the front: drawn to that mask's
            // own place (it need not be the nearest), grown after the path, and lit along its run in reach.
            var mask = e.Target >= 0 && !Run.Broken(e.Target) ? masks[e.Target] : null;
            m.HasRing = mask != null && a.MarkGrow >= 1;
            if (!m.HasRing) { m.Grow = m.Flow = 0; m.Tail.Clear(); }
            else
            {
                m.Ring = Hud(mask.At);
                m.RingRadius = (Hud(mask.At+new Vector2(MaskSide*.72f,0))-m.Ring).magnitude;
                m.Grow = Mathf.Min(1,m.Grow+dt/RingGrowTime);
                m.Flow = m.Hot ? Mathf.Min(1,m.Flow+dt/RingFlowTime) : 0;
                LineToRing(m);
            }
            m.MarkDirtyRepaint();
        }

        /// <summary>The line from the path's end (at the front) to the ring: a gentle curve that leaves the path the way it
        /// was going and meets the ring on the side facing it. None when the path already ends on the ring.</summary>
        static void LineToRing(ChargeMark m)
        {
            m.Tail.Clear();
            m.TailLength = 0;
            if (m.Path.Count < 2) return;
            var from = m.Path[m.Path.Count-1];
            var back = m.Path[m.Path.Count-2];
            var way = from-back;
            way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector2.left;
            var toward = from-m.Ring;
            float far = toward.magnitude;
            var side = far > 1e-3f ? toward/far : -way;
            m.Entry = Mathf.Atan2(side.y,side.x)*Mathf.Rad2Deg;
            if (far <= m.RingRadius+2) return;
            var end = m.Ring+side*m.RingRadius;
            var bend = from+way*Mathf.Min(40,(far-m.RingRadius)*.3f);
            var last = from;
            for (int i = 0; i <= TailSteps; i++)
            {
                float t = (float)i/TailSteps, u = 1-t;
                var at = u*u*from+2*u*t*bend+t*t*end;
                if (i > 0) m.TailLength += (at-last).magnitude;
                m.Tail.Add(at);
                last = at;
            }
        }

        /// <summary>For the drivers: what a charge shows now: NOW! over it, its mark's strength (0 to 1, 0 when hidden) and
        /// the row's charge state (ChargeShown of the charger the row answers).</summary>
        public (bool now, float mark, int row) ChargeSeen(Foe e)
        {
            if (e == null || !actors.TryGetValue(e,out var a)) return (false,0,shownCharge);
            var m = a.Charge;
            float mark = m == null || m.style.display == DisplayStyle.None ? 0 : m.Alpha;
            return (a.Status != null && a.Status.text == "NOW!",mark,shownCharge);
        }

        static void DropCharge(Actor a)
        {
            a.Charge?.RemoveFromHierarchy();
            a.Charge = null;
        }
    }
}
