using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The charge mark (2026-12-21, his note: "what are those < < < < bars ... I keep seeing it popping, but unsure what it
    // does"). Each charger carries its own mark from the moment it stands at its mark and winds up, never before:
    //  - a path grows out of its feet along its own way in to the masks, and ends on a ring round the mask it will hit;
    //  - chevrons on the path light up from the monster on at one steady pace (the wind-up's clock, not its body), so the
    //    light reaches the gold end exactly when the charger comes in reach; the ring round the mask fills on the same clock;
    //  - in reach the gold end, its chevrons and the ring beat bright: the moment to click a big enough group.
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
            public Vector2 Ring;
            public float RingRadius, Fill, Alpha = 1, Beat, Width = 14;
            public bool Hot, Perfect, HasRing;
            public Color InkLine, Lit, GoldDim, GoldHot, RingBack;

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
                // The ring round the mask it will hit: faint all round, filling on the same clock, whole and gold in reach.
                if (HasRing)
                {
                    p.lineWidth = 4;
                    p.strokeColor = A(RingBack,Alpha*.5f);
                    p.BeginPath();
                    p.Arc(Ring,RingRadius,0,360);
                    p.Stroke();
                    float fill = Hot ? 1 : Fill;
                    if (fill > .005f)
                    {
                        p.lineWidth = Perfect ? 7+3*Beat : 6;
                        p.strokeColor = A(Perfect ? GoldHot : Lit,Alpha);
                        p.BeginPath();
                        p.Arc(Ring,RingRadius,-90,-90+360*fill);
                        p.Stroke();
                    }
                }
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
        const float MarkGrowTime = .3f, MarkFadeTime = .18f;
        readonly List<float> lanes = new List<float>();

        /// <summary>A charger's mark, every frame from Pose: shown from its wind-up at its mark (or the Thornheart backing
        /// off) until it lands or is turned, grown out of its feet and faded out, never popped.</summary>
        void StepCharge(Foe e,Actor a,float dt)
        {
            bool on = e.Hp > 0 && !e.Aimed && Run.Break <= 0 && Run.State == Phase.Fighting &&
                ((e.Rushing && e.Winding > 0) || e.Pulling);
            var m = a.Charge;
            if (!on)
            {
                if (m == null || m.style.display == DisplayStyle.None) { a.MarkGrow = 0; return; }
                // Fades where it was (a turned body flies off; its mark does not follow it).
                m.Alpha = Mathf.Max(0,m.Alpha-dt/MarkFadeTime);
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
            if (m.style.display == DisplayStyle.None) { m.style.display = DisplayStyle.Flex; a.MarkGrow = 0; }
            m.Alpha = 1;
            a.MarkGrow = Mathf.Min(1,a.MarkGrow+dt/MarkGrowTime);
            bool paper = PaperLook;
            m.InkLine = paper ? new Color(.23f,.14f,.07f,.42f) : new Color(.66f,.53f,.31f,.5f);
            m.Lit = Design.Hex(paper ? 0xd86b14 : 0xff9a3c);
            m.GoldDim = Design.Hex(paper ? 0xe7a93e : 0xc9922e,.9f);
            m.GoldHot = Design.Hex(paper ? 0xffc21a : 0xffd84a);
            m.RingBack = paper ? new Color(.23f,.14f,.07f,.6f) : Cream;
            m.Hot = e.InReach;
            m.Perfect = e.InReach && e.RushPrecision >= MaskClimb.Perfect;
            m.Beat = Mathf.Abs(Mathf.Sin(maskClock*12));
            // The wind-up's clock: 0 as it sets itself, 1 the moment it comes in reach (a chill slows both alike).
            float clock = e.Pulling ? 0 : Mathf.Clamp01(e.Winding/Windup*e.RushDuration/Mathf.Max(.01f,e.RushDuration-RushWindow));
            m.Fill = clock;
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
            foreach (float cut in new[] { Gate, best })
                if (from > cut && end < cut)
                {
                    int at = 0;
                    while (at < lanes.Count && lanes[at] > cut) at++;
                    lanes.Insert(at,cut);
                }
            m.Path.Clear();
            m.GateAt = m.PerfectAt = -1;
            foreach (float lane in lanes)
            {
                if (m.GateAt < 0 && lane <= Gate) m.GateAt = m.Path.Count;
                if (m.PerfectAt < 0 && lane <= best) m.PerfectAt = m.Path.Count;
                m.Path.Add(P(lane));
            }
            // The steady light: from the charge's mark to the gate on the wind-up's clock.
            float sweep = RushFrom-(RushFrom-Gate)*clock;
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
            // The ring round the mask it will hit, once the way has grown to the masks.
            var mask = e.Target >= 0 && !Run.Broken(e.Target) ? masks[e.Target] : null;
            m.HasRing = mask != null && a.MarkGrow >= 1;
            if (m.HasRing)
            {
                m.Ring = Hud(mask.At);
                m.RingRadius = (Hud(mask.At+new Vector2(MaskSide*.72f,0))-m.Ring).magnitude;
            }
            m.MarkDirtyRepaint();
        }

        static void DropCharge(Actor a)
        {
            a.Charge?.RemoveFromHierarchy();
            a.Charge = null;
        }

        // --- Defend against a charge: a struck-out shield, not words ---

        VisualElement noGuard;
        VisualElement noGuardShield, noGuardCharge, noGuardSlash;

        /// <summary>The sign on the Defend button while a charge comes (Defend can't stop it): the charge's chevrons
        /// running into a shield struck through.</summary>
        void MakeNoGuard()
        {
            noGuard = Ui.Rect(guard,0,0,236,116,Color.clear);
            noGuard.pickingMode = PickingMode.Ignore;
            noGuardCharge = Image(noGuard,ClimbGlyphs.Of(ClimbGlyphs.Glyph.Charge),44,22,44);
            noGuardShield = Image(noGuard,ClimbGlyphs.Of(ClimbGlyphs.Glyph.Shield),104,14,60);
            noGuardSlash = Ui.Rect(noGuard,131,8,7,72,Design.Hex(0xb8281c),3.5f);
            noGuardSlash.pickingMode = PickingMode.Ignore;
            noGuardSlash.style.rotate = new Rotate(new Angle(42,AngleUnit.Degree));
            noGuard.style.display = DisplayStyle.None;
        }

        void ShowNoGuard(bool on)
        {
            if (noGuard == null) return;
            noGuard.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            guardText.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            if (!on) return;
            bool paper = PaperLook;
            noGuardShield.style.unityBackgroundImageTintColor = paper ? Tone.Ink : Cream;
            noGuardCharge.style.unityBackgroundImageTintColor = Design.Hex(paper ? 0xd86b14 : 0xff9a3c);
        }
    }
}
