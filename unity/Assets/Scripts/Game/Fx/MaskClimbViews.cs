using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // Four ways to draw the same fight (2026-12-20): from the side (today's stage), all around the hero, upward through a
    // shaft, and along a road to a den guarded by the masks on posts. The rules keep one distance per monster (X, along
    // the lane); a view says where a distance is on the stage for each monster's spot (its angle round the hero, its
    // place left or right in the shaft). Heights stay straight up the screen in every view. Drawing only: switching never
    // touches the rules. The choice is kept for the session (F1 to F4, or the four buttons under the slow meter).
    public sealed partial class MaskClimbScreen
    {
        public static readonly string[] ViewNames = { "Side", "Ring", "Up", "Road" };
        static int chosenView = 1;
        StageView view;
        readonly StageView[] views = new StageView[4];
        readonly Transform[] grounds = new Transform[4];
        readonly List<Renderer> sideGround = new List<Renderer>();
        readonly VisualElement[] viewButtons = new VisualElement[4];
        Transform backdrop;

        /// <summary>Where a monster walks in a view: its angle round the hero (all around), its place left or right (up),
        /// and the small step back that staggers feet (side, road).</summary>
        struct Spot { public float Angle, Lateral, Offset, Push; }
        readonly Dictionary<Foe, Spot> spots = new Dictionary<Foe, Spot>();
        int groups, inGroup;
        // Each new group comes from its own side; its followers fan out round its leader.
        static readonly float[] RingBases = { -12, -168, -90, -48, -132, 8, 172 };
        static readonly float[] UpBases = { 0, -150, 150 };

        bool SideView => view == null || view.Side;

        int SlotOf(int kind)
        {
            for (int i = 0; i < 3; i++) if (Run.Worn[i] == kind) return i;
            return -1;
        }

        // All around (2026-12-21): a wave comes from both sides. Its places round the hero, low right and low left (the
        // row covers the bottom); none over the top, where the three masks hang and a body would stand on them and their
        // aim rings (the masks fill the whole upper arc at the front ring).
        // 2026-12-21: the top spots a little lower (-26 and -154 were -20 and -160 apart from the side masks' bars).
        static readonly float[] RingSlots = { 24, 12, 0, -10, -20, -160, -170, 180, 168, 156 };
        // Where each wave's first monster stands, so waves don't all start on one side.
        static readonly int[] RingStarts = { 2, 7, 4, 0, 9, 5, 3, 8 };
        int ringWaves;

        /// <summary>The views' spots for every monster in the pack, given once, in pack order (so a group is known).</summary>
        void GiveSpots()
        {
            bool batch = false;
            for (int i = 0; i < Run.Pack.Count; i++)
            {
                var e = Run.Pack[i];
                if (spots.ContainsKey(e)) continue;
                var prev = i > 0 ? Run.Pack[i-1] : null;
                bool fresh = prev == null || e.X-prev.X > 260;
                if (fresh) { groups++; inGroup = 0; }
                else inGroup++;
                var s = MakeSpot(e,groups-1,inGroup);
                float prefer = RingSlots[RingStarts[(ringWaves-(batch ? 1 : 0))%RingStarts.Length]];
                if (!batch) { batch = true; ringWaves++; }
                // Its side comes from the rules (Foe.Side, balanced at line-up), which aim its swing from there.
                s.Angle = FreeAngle(prefer,e.Side < 0 ? -1 : 1);
                spots[e] = s;
            }
        }

        /// <summary>The place round the hero farthest from every monster standing (the wave's first: its start side).</summary>
        float FreeAngle(float prefer,int side = 0)
        {
            float best = prefer, score = float.MinValue;
            foreach (float slot in RingSlots)
            {
                if (side != 0 && (Mathf.Cos(slot*Mathf.Deg2Rad) >= 0 ? 1 : -1) != side) continue;
                float near = 360;
                foreach (var o in Run.Pack)
                    if (o.Hp > 0 && spots.TryGetValue(o,out var os)) near = Mathf.Min(near,Mathf.Abs(Mathf.DeltaAngle(slot,os.Angle)));
                // Farthest from the others first; between equals, nearest the wave's start side.
                float s = near-.01f*Mathf.Abs(Mathf.DeltaAngle(slot,prefer));
                if (s > score) { score = s; best = slot; }
            }
            return best;
        }

        static Spot MakeSpot(Foe e,int group,int index)
        {
            float step = index == 0 ? 0 : ((index & 1) == 1 ? 1 : -1)*((index+1)/2);
            float bas = RingBases[Mathf.Abs(group)%RingBases.Length];
            float angle = Mathf.DeltaAngle(0,bas+step*34);
            // The row covers the bottom of the screen: nobody comes from straight below; one pushed out of there stays
            // on its group's side (farther or nearer along the same line as a neighbour, never on top of one).
            if (angle > 25 && angle < 155) angle = Mathf.Cos(bas*Mathf.Deg2Rad) >= 0 ? 25 : 155;
            float lateral = Mathf.Clamp(UpBases[Mathf.Abs(group)%UpBases.Length]+step*150,-420,420);
            return new Spot { Angle = angle, Lateral = lateral, Offset = -(e.Id%3)*9 };
        }

        Spot SpotOf(Foe e)
        {
            if (e == null) return default;
            return Placed(e,spots.TryGetValue(e,out var s) ? s : MakeSpot(e,0,0));
        }

        // Fighters at the masks told apart (2026-12-21): each place stands at its own spot, by its rank (0 to 2 the places,
        // 3 the waiting line). Side: a diagonal, the place nearest the masks deepest, so each one's face (they face the masks)
        // shows past the back of the one ahead; the one waiting deeper still, behind the third. All around: each place on
        // its own line in and a little farther out. Up: each place in its own column. Eased in by distance over the last
        // stretch of the walk, so nobody hurries or jumps; drawing only (the rules keep one distance per monster).
        static readonly float[] SideDepth = { -46, -23, 0, -62 };
        static readonly float[] RingTurn = { 0, 21, -19, 8 }, RingPush = { 0, 34, 70, 96 };
        static readonly float[] UpLateral = { 0, -195, 195, 0 };
        const float PlaceEase = 600;

        Spot Placed(Foe e,Spot s)
        {
            if (Run.Setup == null || view == null || e.Rushing || e.Pulling || e.Delay > 0) return s;
            int rank = e.Place >= 0 ? e.Place : MaskClimb.Places;
            float stop = e.Place >= 0 ? Front + e.Place * PlaceGap : WaitLine;
            float k = Mathf.SmoothStep(0,1,Mathf.Clamp01(1-(e.X-stop)/PlaceEase));
            if (k <= 0) return s;
            if (view.Side) s.Offset = Mathf.Lerp(s.Offset,SideDepth[rank],Mathf.SmoothStep(0,1,Mathf.Clamp01(1-(e.X-stop)/220)));
            else if (view is RingView)
            {
                float to = e.Side < 0 ? 180-RingTurn[rank] : RingTurn[rank];
                s.Angle += Mathf.DeltaAngle(s.Angle,to)*k;
                s.Push = RingPush[rank]*k;
            }
            else if (view is UpView) s.Lateral = Mathf.Lerp(s.Lateral,UpLateral[rank],k);
            return s;
        }

        // --- Where things are, asked of the view ---

        float HudX(float x) => view.HudX(x);
        float HudY(float y) => view.HudY(y);
        Vector2 Hud(Vector2 p) => new Vector2(view.HudX(p.x),view.HudY(p.y));
        Vector2 FloorOf(Foe e) => view.Floor(e.X,SpotOf(e));
        Vector2 FeetOf(Foe e) => view.Feet(e.X,SpotOf(e));
        int Under => view.Under;

        // The floor and the outward way of the hit being drawn, for debris, kicks and payoffs (side: the ledge, to the right).
        float hitFloor = Ground;
        Vector2 hitOut = Vector2.right;

        void KickAlong(float push,float dy) => GameRoot.I.Kick(hitOut.x*push,dy+hitOut.y*push);

        // --- Switching ---

        public int ViewIndex => chosenView;
        /// <summary>The view the next fight opens in (the frame log sets it and puts it back).</summary>
        public static int ChosenView { get => chosenView; set => chosenView = Mathf.Clamp(value,0,3); }

        /// <summary>Show the fight another way at once; the rules and the climb carry on.</summary>
        public void SetView(int index)
        {
            index = Mathf.Clamp(index,0,3);
            chosenView = index;
            if (World == null || !staged) return;
            ApplyView();
        }

        StageView ViewFor(int i) => views[i] ??= i switch
        {
            1 => new RingView(),
            2 => new UpView(),
            3 => new RoadView(),
            _ => new SideStage()
        };

        void ApplyView()
        {
            int index = Mathf.Clamp(chosenView,0,3);
            view = ViewFor(index);
            view.Cam = 1;
            // All around, a monster from the left meets the row's left end first: the rules aim by the view shown.
            Run.TwoSided = view is RingView;
            GameRoot.I.View(view.Centre.x,view.Centre.y,view.Zoom,0);
            if (backdrop != null)
            {
                // With the zooming camera the room covers its widest frame, so pulling out never shows its edge.
                backdrop.localScale = Vector3.one*(Steered ? 1.06f/Wide : 1/view.Zoom);
                backdrop.position = Design.World(view.Centre.x,view.Centre.y);
            }
            foreach (var r in sideGround) if (r != null) r.enabled = view.Side;
            for (int i = 1; i < 4; i++)
            {
                if (i == index && grounds[i] == null)
                {
                    var root = new GameObject(ViewNames[i]+" ground").transform;
                    root.SetParent(World,false);
                    root.position = Design.World(0,0);
                    grounds[i] = root;
                    views[i].Build(root);
                }
                if (grounds[i] != null) grounds[i].gameObject.SetActive(i == index);
            }
            for (int slot = 0; slot < 3; slot++)
            {
                var m = masks[Run.Worn[slot]];
                if (m == null) continue;
                m.Home = view.MaskHome(slot);
                m.At = m.Home;
                int order = view.MaskOrder(slot);
                m.Glow.sortingOrder = order;
                m.Rim.sortingOrder = order+1;
                m.Face.sortingOrder = order+2;
                m.Flash.sortingOrder = order+5;
                for (int i = 0; i < m.Cracks.Count; i++) m.Cracks[i].sortingOrder = order+3+(i < m.Cracks.Count/2 ? 0 : 1);
            }
            // The lane strip is laid along each charge's own path; it starts level and hidden.
            Show(lane,false);
            Show(footMarker,false);
            lane.style.translate = new Translate(0,0);
            lane.style.rotate = new Rotate(0);
            lane.style.scale = new Scale(Vector3.one);
            laneState = -1;
            foreach (var a in actors.Values) a.Facing = 0;
            // Nothing carries the last view's floor or way over: the next blow sets them again.
            hitFloor = view.Floor(Front,default).y;
            hitOut = view.Out(Front,default);
            // Shots in flight start over from their mask in this view, at the same point of their flight.
            var flying = new List<Shot>(bolts.Keys);
            foreach (var s in flying)
            {
                var b = bolts[s];
                b.Started = false;
                b.Next = null;
                b.Distance = 0;
                if (!view.Side) b.Muzzle = MuzzleOf(s.Caster != null ? Dead : s.Kind,s.Aim ?? Run.Attacker);
                else if (s.Caster != null)
                {
                    b.Muzzle = MuzzleOf(Dead);
                    b.Distance = Mathf.Max(Front,Run.Attacker?.X ?? Front)-s.From;
                    b.Arch = .065f*Mathf.Min(440,b.Distance);
                }
                else b.Muzzle = MuzzleOf(s.Kind);
                bolts[s] = b;
            }
            int dead = SlotOf(Dead);
            foreach (var pip in soulPips) if (pip != null && dead >= 0) pip.sortingOrder = view.MaskOrder(dead)+4;
            MarkViewButtons();
            // The paper look starts a fresh sheet in this view: paint round the row and the monsters, nothing of the last.
            RepaintPaper(!paperOpened);
            // The zooming camera starts at the fixed view's framing and follows the fight from there (later floors open
            // wide: it eases out behind the cards).
            if (Steered) CamStart();
        }

        /// <summary>Four small buttons under the slow meter, and F1 to F4.</summary>
        void ViewButtons()
        {
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var b = Ui.Rect(Root,20+i*74,54,68,26,Design.Hex(0x080b12,.66f),7,1,Design.Hex(0x4a5260));
                b.name = "climb-view-"+i;
                var label = Ui.Text(b,34,13,$"F{i+1} {ViewNames[i]}",12,Cream,true,.5f,.5f);
                label.pickingMode = PickingMode.Ignore;
                Click(b,() => SetView(index));
                viewButtons[i] = b;
            }
            MarkViewButtons();
        }

        void MarkViewButtons()
        {
            for (int i = 0; i < 4; i++)
            {
                if (viewButtons[i] == null) continue;
                MarkSmall(viewButtons[i],i == chosenView);
            }
        }

        void ViewKeys(Keyboard keys)
        {
            if (keys == null) return;
            if (keys.f1Key.wasPressedThisFrame) SetView(0);
            else if (keys.f2Key.wasPressedThisFrame) SetView(1);
            else if (keys.f3Key.wasPressedThisFrame) SetView(2);
            else if (keys.f4Key.wasPressedThisFrame) SetView(3);
            else if (keys.f5Key.wasPressedThisFrame) SetPaper(!PaperLook);
            else if (keys.f6Key.wasPressedThisFrame) SetZoomCam(!ZoomCam);
        }

        /// <summary>The charge strip and its gold end along the charger's own path from the front mark to the gate.</summary>
        void LayLane(Foe target)
        {
            if (view.Side) return;
            var spot = SpotOf(target);
            var a = Hud(view.Floor(Front,spot));
            var b = Hud(view.Floor(Gate,spot));
            var d = b-a;
            float width = Zoom*(Gate-Front);
            lane.style.translate = new Translate(a.x-Zoom*Front,a.y-Ground);
            lane.style.rotate = new Rotate(new Angle(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,AngleUnit.Degree));
            lane.style.scale = new Scale(new Vector3(d.magnitude/width,1,1));
        }

        // --- The views ---

        abstract class StageView
        {
            public virtual bool Side => false;
            public abstract float Zoom { get; }
            /// <summary>The camera's centre, in stage px.</summary>
            public abstract Vector2 Centre { get; }
            /// <summary>The zooming camera (F6, MaskClimbCamera.cs) on top of the view's zoom: 1 is the fixed view. Only
            /// the screen's places (bars, words, numbers) follow it; the paint keeps the view's own zoom.</summary>
            public float Cam = 1;
            public float Live => Zoom*Cam;
            public virtual float HudX(float x) => 640+Live*(x-Centre.x);
            public virtual float HudY(float y) => 360+Live*(y-Centre.y);
            public float Top => Centre.y-360/Zoom;
            /// <summary>The ground under a lane distance on a monster's path.</summary>
            public abstract Vector2 Floor(float a,Spot s);
            /// <summary>Where a monster's feet stand (side: a small stagger behind the ground line).</summary>
            public virtual Vector2 Feet(float a,Spot s) => Floor(a,s);
            /// <summary>The way a larger distance goes on the screen: away from the hero.</summary>
            public virtual Vector2 Out(float a,Spot s)
            {
                var d = Floor(a+4,s)-Floor(a-4,s);
                return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right;
            }
            /// <summary>1 faces right, -1 left (the art faces left).</summary>
            public virtual int Facing(float a,Spot s) => Out(a,s).x >= 0 ? -1 : 1;
            /// <summary>The floor under the middle of the masks' row (where the hero stood before 2026-12-21).</summary>
            public abstract Vector2 Hero { get; }
            /// <summary>A worn mask's place in the row: slot 0 nearest the monsters (all around: on the right).</summary>
            public abstract Vector2 MaskHome(int slot);
            public virtual int MaskOrder(int slot) => Design.Depth(Hero.y+6)+60;
            /// <summary>The floor under a mask, for its debris.</summary>
            public virtual float MaskFloor(int slot) => Hero.y;
            /// <summary>Below every figure: floor lights, sigils, mist.</summary>
            public virtual int Under => -4000;
            public virtual int FigureOrder(float feetY,int id) => Design.Depth(feetY)-id;
            public virtual int BitOrder(float floor) => Design.Depth(floor)+40;
            public virtual int DustOrder(float feetY) => Design.Depth(feetY)-50;
            /// <summary>Clamp for damage numbers on the HUD (side: the band above the ledge).</summary>
            public virtual float NumberTop => 60;
            public virtual void Build(Transform root) { }
            public virtual void Step(float dt) { }
            public virtual void Climb() { }
        }

        /// <summary>Today's stage: the masks in a row on the left, the first worn in front; the monsters walk in along one
        /// ground line from the right.</summary>
        sealed class SideStage : StageView
        {
            // Close enough that the front mask's shots still leave forward of the rules' hand line (HandX).
            static readonly Vector2[] Homes = { new Vector2(304,Ground-150), new Vector2(186,Ground-150), new Vector2(68,Ground-150) };
            public override bool Side => true;
            public override float Zoom => MaskClimbScreen.Zoom;
            public override Vector2 Centre => new Vector2(Edge*.5f,Ground-(Ground-360)/MaskClimbScreen.Zoom);
            public override float HudX(float x) => MaskClimbScreen.Zoom*x;
            public override float HudY(float y) => Ground+MaskClimbScreen.Zoom*(y-Ground);
            // The floor under a monster is where its feet stand (a fighter's place is a step deeper: its hits land on it).
            public override Vector2 Floor(float a,Spot s) => new Vector2(a,Ground+s.Offset);
            public override Vector2 Feet(float a,Spot s) => new Vector2(a,Ground+s.Offset);
            public override Vector2 Out(float a,Spot s) => Vector2.right;
            public override int Facing(float a,Spot s) => -1;
            public override Vector2 Hero => new Vector2(HeroX,Ground);
            public override Vector2 MaskHome(int slot) => Homes[slot];
            public override int MaskOrder(int slot) => Design.Depth(Ground)+60;
            public override float MaskFloor(int slot) => Ground;
            public override int Under => Design.Depth(Ground);
            // Deeper feet behind (a place's step is 23 px, more than the id's tie-break), all within the old band.
            public override int FigureOrder(float feetY,int id) => Design.Depth(Ground)-Mathf.RoundToInt(Ground-feetY)-(id&3);
            public override int BitOrder(float floor) => Design.Depth(Ground)+40;
            public override int DustOrder(float feetY) => Design.Depth(Ground)-50;
            public override float NumberTop => 292;
        }

        /// <summary>All around: the hero in the middle of a round arena, every monster on its own line in to him.</summary>
        sealed class RingView : StageView
        {
            const float Squash = .55f, R0 = 330, K = .588f;
            static readonly Vector2 C = new Vector2(800,330);
            public override float Zoom => .6f;
            public override Vector2 Centre => new Vector2(800,300);
            // Straight inside the front ring; beyond it farther packs in, so the far edge stays on the screen.
            static float R(float a) => a <= Front ? Mathf.Max(24,R0+(a-Front)*K) : R0+808*(1-Mathf.Exp(-(a-Front)/1500));
            static Vector2 Dir(float degrees) => new Vector2(Mathf.Cos(degrees*Mathf.Deg2Rad),Squash*Mathf.Sin(degrees*Mathf.Deg2Rad));
            public override Vector2 Floor(float a,Spot s) => C+(R(a)+s.Push)*Dir(s.Angle);
            public override Vector2 Out(float a,Spot s) => Dir(s.Angle).normalized;
            // The left half faces right, the rest left: everyone looks in at the hero.
            public override int Facing(float a,Spot s) => Mathf.Cos(s.Angle*Mathf.Deg2Rad) < -.02f ? 1 : -1;
            public override Vector2 Hero => C;
            // A row through the middle, left to right worn[2], worn[1], worn[0]: a monster from the right meets worn[0]
            // first, one from the left worn[2].
            public override Vector2 MaskHome(int slot) => C+new Vector2((1-slot)*150,-118);
            /// <summary>The masks room still has the hero with the three masks round his head (the old all-around places).</summary>
            internal static Vector2 RoomMaskHome(int slot) => slot == 0 ? C+new Vector2(0,-285) : slot == 1 ? C+new Vector2(178,-118) : C+new Vector2(-178,-118);

            public override void Build(Transform root)
            {
                float far = R(1250);
                Soft(root,C.x,C.y,0x000000,.55f,far*2.5f,far*2.5f*Squash,LedgeOrder-6,false);
                Ring(root,C,0,far,Squash,0x161925,0x30354a,.05f,.9f,LedgeOrder-5);
                Soft(root,C.x,C.y-10,0xffc58a,.14f,1300,1300*Squash,LedgeOrder-4,true);
                foreach (float a in new float[] { 900, 1250 }) Ring(root,C,R(a)-2.5f,R(a)+2.5f,Squash,0x6a6c82,0x6a6c82,0,.32f,LedgeOrder-3);
                // The front mark, where they stand to swing, and the gate, where a charge can be turned.
                Ring(root,C,R(Gate)-4,R(Gate)+4,Squash,0xe7a93e,0xe7a93e,0,.42f,LedgeOrder-2);
                Ring(root,C,R0-5,R0+5,Squash,0xf6c776,0xfff3dc,.3f,.55f,LedgeOrder-1);
            }
        }

        /// <summary>Upward: the monsters come down a shaft from the top to the hero at the bottom; the shaft climbs between floors.</summary>
        sealed class UpView : StageView
        {
            // The hero stands low; the masks fan over his head; the front line is above them; farther packs in.
            const float HeroY = 590, Mid = 800, FrontY = 210, G = 300, L = 500, Inner = 560;
            public override float Zoom => .6f;
            public override Vector2 Centre => new Vector2(800,300);
            // Between the hero and the front line straight; beyond it a little perspective up the shaft.
            static float Y(float a) => a <= Front ? Mathf.LerpUnclamped(HeroY,FrontY,(a-HeroX)/(Front-HeroX)) : FrontY-G*(1-Mathf.Exp(-(a-Front)/L));
            public override Vector2 Floor(float a,Spot s) => new Vector2(Mid+s.Lateral,Y(a));
            public override Vector2 Out(float a,Spot s) => Vector2.down;
            public override int Facing(float a,Spot s) => s.Lateral < -1 ? 1 : -1;
            public override Vector2 Hero => new Vector2(Mid,HeroY);
            // A row down the shaft, stepped aside so each bar stays clear of the next mask: worn[0] nearest the front line.
            public override Vector2 MaskHome(int slot) => new Vector2(Mid+150-150*slot,290+95*slot);

            readonly List<Transform> seams = new List<Transform>();
            float climb, offset;
            const float Brick = 132;

            public override void Build(Transform root)
            {
                float top = Top-60, bottom = HeroY+140;
                float left = Mid-Inner, right = Mid+Inner;
                Backdrop.Rect(root,Mid,(top+bottom)/2,Inner*2,bottom-top,Design.Hex(0x141722,.86f),LedgeOrder-6);
                Soft(root,Mid,HeroY-120,0xffc58a,.13f,1100,700,LedgeOrder-5,true);
                foreach (int side in new[] { -1,1 })
                {
                    float edge = side < 0 ? left : right;
                    Backdrop.Rect(root,edge+side*400,(top+bottom)/2,800,bottom-top,Design.Hex(0x0b0d14),LedgeOrder-4);
                    Backdrop.Rect(root,edge+side*2,(top+bottom)/2,4,bottom-top,Design.Hex(0x6a6c82),LedgeOrder-2);
                    Backdrop.Rect(root,edge+side*7,(top+bottom)/2,6,bottom-top,Design.Hex(0x05060a),LedgeOrder-2);
                    // Stones in the walls, which slide down as the view climbs.
                    for (int row = 0; row < 12; row++)
                    {
                        var seam = new GameObject("seam").transform;
                        seam.SetParent(root,false);
                        float stagger = row%2 == 0 ? 0 : 90;
                        Backdrop.Rect(seam,edge+side*220,0,440,4,Design.Hex(0x1d2130),LedgeOrder-3);
                        Backdrop.Rect(seam,edge+side*(60+stagger),Brick*.5f,4,Brick-4,Design.Hex(0x1d2130),LedgeOrder-3);
                        Backdrop.Rect(seam,edge+side*(240+stagger),Brick*.5f,4,Brick-4,Design.Hex(0x1d2130),LedgeOrder-3);
                        seams.Add(seam);
                    }
                }
                // Faint steps across the shaft floor, also climbing.
                for (int row = 0; row < 12; row++)
                {
                    var seam = new GameObject("step").transform;
                    seam.SetParent(root,false);
                    Backdrop.Rect(seam,Mid,0,Inner*2-16,3,Design.Hex(0x232838,.7f),LedgeOrder-5);
                    seams.Add(seam);
                }
                // The front mark and the gate across the shaft.
                float front = Y(Front), gate = Y(Gate);
                Backdrop.Rect(root,Mid,gate,Inner*2-16,7,Design.Hex(0xe7a93e,.42f),LedgeOrder-1);
                Backdrop.Rect(root,Mid,front,Inner*2-16,9,Design.Hex(0xf6c776,.55f),LedgeOrder-1);
                Place();
            }

            void Place()
            {
                float top = Top-60;
                for (int i = 0; i < seams.Count; i++)
                {
                    int row = i%12;
                    float y = top+Mathf.Repeat(row*Brick+offset,12*Brick);
                    seams[i].position = Design.World(0,y-Brick*.5f);
                    seams[i].localPosition = new Vector3(0,seams[i].localPosition.y,0);
                }
            }

            public override void Climb() => climb = 1.3f;

            public override void Step(float dt)
            {
                if (climb <= 0) return;
                float before = climb;
                climb = Mathf.Max(0,climb-dt);
                // Fast in the middle, easing at both ends: one wall's height and a half.
                float Ease(float t) { float u = 1-t/1.3f; return u*u*(3-2*u); }
                offset += (Ease(climb)-Ease(before))*Brick*3;
                Place();
            }
        }

        /// <summary>A road winds across the screen to the den; the masks stand on posts beside it and shoot what comes.</summary>
        sealed class RoadView : StageView
        {
            const float Scale = 2.7f, Half = 46;
            static readonly Vector2 FrontAt = new Vector2(640,540);
            public override float Zoom => .6f;
            public override Vector2 Centre => new Vector2(800,300);
            static readonly List<Vector2> path = new List<Vector2>();
            static readonly List<float> length = new List<float>();

            static void MakePath()
            {
                if (path.Count > 0) return;
                path.Add(FrontAt);
                path.Add(new Vector2(1500,540));
                for (int i = 1; i <= 36; i++)
                {
                    float t = (90-i*5)*Mathf.Deg2Rad;
                    path.Add(new Vector2(1500+180*Mathf.Cos(t),360+180*Mathf.Sin(t)));
                }
                path.Add(new Vector2(-900,180));
                length.Add(0);
                for (int i = 1; i < path.Count; i++) length.Add(length[i-1]+Vector2.Distance(path[i-1],path[i]));
            }

            /// <summary>The point `s` px along the road from the front mark (before it: on toward the den).</summary>
            static Vector2 At(float s)
            {
                MakePath();
                if (s <= 0) return FrontAt+new Vector2(s,0);
                for (int i = 1; i < path.Count; i++)
                    if (s <= length[i])
                        return Vector2.Lerp(path[i-1],path[i],(s-length[i-1])/Mathf.Max(1e-4f,length[i]-length[i-1]));
                int n = path.Count-1;
                return path[n]+(path[n]-path[n-1]).normalized*(s-length[n]);
            }

            public override Vector2 Floor(float a,Spot s) => At((a-Front)*Scale);
            public override Vector2 Feet(float a,Spot s) => Floor(a,s)+new Vector2(0,s.Offset);
            public override int Facing(float a,Spot s) => Out(a,s).x > -.3f ? -1 : 1;
            public override Vector2 Hero => new Vector2(70,548);
            // A row of posts along the road, worn[0] nearest the front mark.
            static readonly Vector2[] Posts = { new Vector2(540,350), new Vector2(390,350), new Vector2(240,350) };
            public override Vector2 MaskHome(int slot) => Posts[slot];
            public override int MaskOrder(int slot) => Design.Depth(500)+60;
            public override float MaskFloor(int slot) => 500;

            public override void Build(Transform root)
            {
                MakePath();
                var pts = new List<Vector2>();
                for (float s = -560; s < length[length.Count-1]; s += 18) pts.Add(At(s));
                pts.Add(path[path.Count-1]);
                Soft(root,900,380,0x000000,.4f,2600,1100,LedgeOrder-7,false);
                Strip(root,pts,Half+10,0x0b0d14,0x0b0d14,0x0b0d14,0,.8f,LedgeOrder-6);
                Strip(root,pts,Half,0x22263a,0x262b40,0x6a6c82,.1f,1,LedgeOrder-5);
                Soft(root,700,520,0xffc58a,.12f,1300,260,LedgeOrder-4,true);
                // Marks across the road: the front, where they stand to swing, and the gate, where a charge can be turned.
                Across(root,At((Gate-Front)*Scale),0xe7a93e,.5f,6);
                Across(root,At(0),0xf6c776,.65f,9);
                // The den: a dark hut with a warm window, its door on the road.
                Backdrop.Rect(root,-30,460,360,200,Design.Hex(0x121520),LedgeOrder-3);
                Backdrop.Rect(root,-30,356,392,22,Design.Hex(0x2a2e40),LedgeOrder-2);
                Backdrop.Rect(root,-30,346,392,3,Design.Hex(0x6a6c82),LedgeOrder-2);
                Backdrop.Rect(root,128,505,64,110,Design.Hex(0x07080c),LedgeOrder-2);
                Backdrop.Rect(root,128,449,70,4,Design.Hex(0x6a6c82),LedgeOrder-2);
                Soft(root,10,430,0xffc58a,.45f,110,60,LedgeOrder-1,true);
                Backdrop.Rect(root,10,430,54,34,Design.Hex(0xffc98f,.5f),LedgeOrder-1);
                // The masks' posts, standing behind the road's near end.
                foreach (var p in Posts)
                {
                    float foot = 500, top = p.y+64;
                    Backdrop.Rect(root,p.x,(foot+top)/2,14,foot-top,Design.Hex(0x2a2e40),LedgeOrder-1);
                    Backdrop.Rect(root,p.x-5,(foot+top)/2,3,foot-top,Design.Hex(0x4a5068),LedgeOrder-1);
                    Backdrop.Rect(root,p.x,top,62,10,Design.Hex(0x6a6c82),LedgeOrder-1);
                    Soft(root,p.x,foot+2,0x000000,.6f,70,16,LedgeOrder-1,false);
                }
            }

            static void Across(Transform root,Vector2 at,long color,float alpha,float width)
            {
                var r = Backdrop.Rect(root,at.x,at.y,width,Half*2-8,Design.Hex(color,alpha),LedgeOrder-4);
                r.transform.localScale = new Vector3(width,Half*2-8,1);
            }
        }

        // --- Ground pieces: soft lights and flat strips with soft (fwidth) edges ---

        static Material groundMaterial;

        static SpriteRenderer Soft(Transform root,float x,float y,long color,float alpha,float w,float h,int order,bool add)
        {
            var go = new GameObject("ground light");
            go.transform.SetParent(root,false);
            go.transform.position = Design.World(x,y);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Fx.Get(Fx.Tex.Soft);
            r.sharedMaterial = add ? Fx.AdditiveMaterial : Fx.AlphaMaterial;
            Fx.BindTexture(r);
            r.color = Design.Hex(color,alpha);
            r.sortingOrder = order;
            Stretch(r,w,h);
            return r;
        }

        static MeshRenderer GroundMesh(Transform root,string name,List<Vector3> verts,List<Vector2> uvs,List<int> tris,
            long fill,long band,long rim,float rimWidth,float alpha,int order,bool sym)
        {
            if (groundMaterial == null)
            {
                var shader = Resources.Load<Shader>("Fx/BlockRibbon");
                if (shader == null) return null;
                groundMaterial = new Material(shader) { name = "Climb ground", hideFlags = HideFlags.DontSave };
            }
            var go = new GameObject(name);
            go.transform.SetParent(root,false);
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0,uvs);
            mesh.SetTriangles(tris,0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = groundMaterial;
            mr.sortingOrder = order;
            var block = new MaterialPropertyBlock();
            block.SetColor("_ColorA",Design.Hex(fill));
            block.SetColor("_ColorB",Design.Hex(band));
            block.SetColor("_ColorC",Design.Hex(rim));
            block.SetFloat("_CoreLo",-.12f);
            block.SetFloat("_CoreHi",.12f);
            block.SetFloat("_Rim",rimWidth);
            block.SetFloat("_Sym",sym ? 1 : 0);
            block.SetFloat("_Alpha",alpha);
            mr.SetPropertyBlock(block);
            return mr;
        }

        /// <summary>A flat ring on the floor between radii rIn and rOut (rIn 0: a disc), squashed into the floor's plane.</summary>
        static void Ring(Transform root,Vector2 c,float rIn,float rOut,float squash,long fill,long rim,float rimWidth,float alpha,int order)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            const int n = 160;
            for (int i = 0; i <= n; i++)
            {
                float t = i*Mathf.PI*2/n;
                var d = new Vector2(Mathf.Cos(t),squash*Mathf.Sin(t));
                var a = c+d*rIn;
                var b = c+d*rOut;
                verts.Add(Design.World(a.x,a.y));
                verts.Add(Design.World(b.x,b.y));
                uvs.Add(new Vector2(i/(float)n,-1));
                uvs.Add(new Vector2(i/(float)n,1));
                if (i > 0)
                {
                    int k = i*2;
                    tris.Add(k-2); tris.Add(k-1); tris.Add(k);
                    tris.Add(k-1); tris.Add(k+1); tris.Add(k);
                }
            }
            // A disc keeps its rim on the outside only; a line gets a soft edge both sides.
            GroundMesh(root,"ground ring",verts,uvs,tris,fill,fill,rim,rimWidth,alpha,order,rIn > 0);
        }

        /// <summary>A flat strip `half` px each side of the points, its rim on both edges.</summary>
        static void Strip(Transform root,List<Vector2> pts,float half,long fill,long band,long rim,float rimWidth,float alpha,int order)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int n = pts.Count;
            for (int i = 0; i < n; i++)
            {
                var a = pts[Mathf.Max(0,i-1)];
                var b = pts[Mathf.Min(n-1,i+1)];
                var tan = (b-a).normalized;
                var nor = new Vector2(tan.y,-tan.x);
                var p = pts[i];
                verts.Add(Design.World(p.x+nor.x*half,p.y+nor.y*half));
                verts.Add(Design.World(p.x-nor.x*half,p.y-nor.y*half));
                uvs.Add(new Vector2(i/(float)(n-1),1));
                uvs.Add(new Vector2(i/(float)(n-1),-1));
                if (i > 0)
                {
                    int k = i*2;
                    tris.Add(k-2); tris.Add(k-1); tris.Add(k);
                    tris.Add(k-1); tris.Add(k+1); tris.Add(k);
                }
            }
            GroundMesh(root,"ground strip",verts,uvs,tris,fill,band,rim,rimWidth,alpha,order,true);
        }
    }
}
