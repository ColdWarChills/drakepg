using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The paper theatre test (docs/PLANS.md "Paper theatre test"): 2D pictures standing in 3D, seen through a low-angle
    /// perspective camera. Switch: `On` (off: the game is exactly as before). Only Brindlemoor and the Thornheart fight
    /// build a stage; everything else stays flat even with the switch on.
    ///
    /// How it works: the game keeps laying out in the flat 1280x720 design space with its orthographic camera. Just
    /// before our one camera draws, the stage moves what it knows into 3D (scene parts to their depth, figures onto a
    /// ground plane, card turns and bends), turns the camera into a 28 degree perspective one and puts everything back
    /// after the frame is drawn. So positions read by the game (feet, clicks, labels) never change.
    ///
    /// Depth: a design point on the ground at row y lies at depth k(y) = (yRef - yHorizon) / (y - yHorizon) times the
    /// reference distance, moved out from the resting eye; at rest that projects to exactly where the flat game drew it.
    /// The reference plane (k = 1: the fighters' line in a fight, the front of the walk band in a room) fills the frame
    /// as the flat view does: the camera stands `Distance` from it.
    /// </summary>
    public class Stage3D : MonoBehaviour
    {
        /// <summary>The test switch (set from a chat through the Unity MCP, e.g. Editor/Stage3DTest.cs; no in-game toggle). Off by default: nothing below runs.</summary>
        public static bool On = false;
        /// <summary>The stage of the screen on now (null: flat).</summary>
        public static Stage3D Current { get; private set; }
        public static bool Active => Current != null;

        public const float Fov = 28;
        const float Ppu = Design.PixelsPerUnit;
        /// <summary>World units from the eye to the reference plane: its 720 design px fill the 28 degree view.</summary>
        public static readonly float Distance = Design.Height / 2 / Ppu / Mathf.Tan(Fov / 2 * Mathf.Deg2Rad);

        static readonly int GroundId = Shader.PropertyToID("_Stage3DGround"), LightId = Shader.PropertyToID("_Stage3DLight");

        /// <summary>Design rows: the reference line (depth 1) and the horizon (above the screen: the camera looks down).</summary>
        float yRef, yHorizon;
        /// <summary>The resting eye (world), for the reference x the stage is laid out about.</summary>
        Vector3 eye;
        /// <summary>A room: the camera keeps the hero where the flat game shows him (it slides by his depth).</summary>
        public Func<Figure> Hero;
        /// <summary>The light's direction (world, pointing the way it travels: down, to the left and a little toward the camera, so shadows fall on the open path in front).</summary>
        public Vector3 LightDir = new Vector3(-0.65f, -1f, -0.25f);

        /// <summary>Extra camera turn (degrees, about the stage's middle) and dolly (1 = none), for crits, sway, the room's lead.</summary>
        public float Yaw, Pitch, Dolly = 1;
        /// <summary>A slow sway so the depth reads while nothing moves (fight only; off for stills).</summary>
        public bool Sway;
        /// <summary>The room: the camera turns a little toward where the hero walks.</summary>
        public bool Lead;
        float lead, leadVel, lastHeroX = float.NaN;

        public float GroundWorldY => (Design.Height / 2 - yRef) / Ppu;
        public float YRef => yRef;
        public float YHorizon => yHorizon;
        public Vector3 Eye => eye;

        /// <summary>Depth of ground row y (1 at the reference row).</summary>
        public float K(float y) => (yRef - yHorizon) / Mathf.Max(1f, y - yHorizon);

        /// <summary>The ground row at depth k.</summary>
        public float RowOf(float k) => yHorizon + (yRef - yHorizon) / Mathf.Max(0.01f, k);

        /// <summary>The resting eye for a part laid out about design x `refX`.</summary>
        public Vector3 EyeAt(float refX) => new Vector3((refX - Design.Width / 2) / Ppu, eye.y, eye.z);

        /// <summary>A flat-world point (z ignored) moved to depth k, seen from the resting eye `from`: projects to the same spot at rest.</summary>
        public static Vector3 AtDepth(Vector3 flat, float k, Vector3 from)
        {
            flat.z = 0;
            return from + (flat - from) * k;
        }

        /// <summary>
        /// Build the stage for `screen` (null when the switch is off). `yRef`: the design row at depth 1; `yHorizon`: the
        /// horizon's row (negative: above the screen); `refX`: the design x the stage is laid out about.
        /// </summary>
        public static Stage3D Begin(GameScreen screen, float yRef, float yHorizon, float refX)
        {
            if (!On || screen?.World == null) return null;
            var go = new GameObject("stage 3d");
            go.transform.SetParent(screen.World, false);
            var s = go.AddComponent<Stage3D>();
            s.yRef = yRef;
            s.yHorizon = yHorizon;
            s.eye = new Vector3((refX - Design.Width / 2) / Ppu, (Design.Height / 2 - yHorizon) / Ppu, -Distance);
            Current = s;
            s.bits = new Stage3DBits(s, screen.World);
            return s;
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeginRender;
            RenderPipelineManager.endCameraRendering += EndRender;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeginRender;
            RenderPipelineManager.endCameraRendering -= EndRender;
            Restore();
            if (Current == this) Current = null;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            bits?.Clear();
        }

        // --- What stands where ---

        /// <summary>A scene part: a picture standing at depth k (scaled so it looks the same at rest).</summary>
        class Part
        {
            public Transform T;
            public float K;
            public Vector3 From;
        }

        readonly List<Part> parts = new List<Part>();

        /// <summary>Stand `t` (a scene part's root) at depth k, laid out about design x `refX`.</summary>
        public void AddPart(Transform t, float k, float refX)
        {
            if (t != null) parts.Add(new Part { T = t, K = k, From = EyeAt(refX) });
        }

        /// <summary>
        /// A paper figure on the stage: where it stands (a room's actor: its ground row and true size), how it turns and
        /// bends (the card motions, driven by Anim), and its cast shadow.
        /// </summary>
        public class Card
        {
            public Func<Figure> Get;
            /// <summary>Its ground row (design y); NaN: on the reference line (fighters).</summary>
            public float GroundY = float.NaN;
            /// <summary>Size on the stage over its flat size (a room undoes the flat game's own small depth shrink).</summary>
            public float Size = 1;
            /// <summary>Turn about its upright axis, tilt back into the stage, lean sideways (degrees, about the feet).</summary>
            public float Yaw, Tilt, Lean;
            public Stage3DShadow Shadow;
            public Figure Shown;
            public Anim.Handle Flip, Spring;
        }

        readonly List<Card> cards = new List<Card>();

        public Card AddFigure(Func<Figure> get)
        {
            var c = new Card { Get = get };
            cards.Add(c);
            return c;
        }

        Card CardOf(Figure f)
        {
            foreach (var c in cards) if (c.Get() == f) return c;
            return null;
        }

        /// <summary>A room actor's ground row and its flat game's size factor (undone on the stage: true perspective).</summary>
        public void Ground(Figure f, float y, float flatScale)
        {
            if (f == null) return;
            var c = CardOf(f) ?? AddFigure(() => f);
            c.GroundY = y;
            c.Size = 1 / Mathf.Max(0.01f, flatScale);
        }

        // --- Labels that name figures (room): kept on their figures ---

        VisualElement labelLayer;
        readonly List<VisualElement> screenAnchored = new List<VisualElement>();

        /// <summary>The room's label layer (its children sit at room coordinates) and elements at screen x (the talk prompt).</summary>
        public void FollowLabels(VisualElement layer, params VisualElement[] onScreen)
        {
            labelLayer = layer;
            screenAnchored.AddRange(onScreen);
        }

        // --- The camera ---

        float swayT;

        /// <summary>The loose bits' step (Stage3DBits), on Anim's clock.</summary>
        public Action<float> TickBits;

        void Update()
        {
            // Anim's clock: battle speed and hit pauses reach the sway and the bits too.
            var dt = Time.deltaTime * Anim.TimeScale * Anim.Speed;
            swayT += dt;
            TickBits?.Invoke(dt);
            if (Lead && Hero?.Invoke() is Figure h)
            {
                var x = Design.FromWorld(h.transform.position).x;
                var v = float.IsNaN(lastHeroX) || Time.deltaTime <= 0 ? 0 : (x - lastHeroX) / Time.deltaTime;
                lastHeroX = x;
                // Toward where he walks (about 1.6 degrees at a walk), eased in and out.
                var target = Mathf.Clamp(v / 260f, -1, 1) * 1.6f;
                lead = Mathf.SmoothDamp(lead, target, ref leadVel, 0.45f);
            }
        }

        /// <summary>The stage camera for the flat camera's state now: its pose and projection.</summary>
        void CameraFor(Camera cam, out Vector3 pos, out Quaternion rot, out Matrix4x4 proj, out float dist, out float eyeOff)
        {
            var o = cam.transform.position;
            var size = cam.orthographicSize;
            var roll = cam.transform.eulerAngles.z;
            var zoom = Dolly;
            dist = Distance * size / (Design.Height / 2 / Ppu) / zoom;
            eyeOff = eye.y * dist / Distance;
            var track = 1f;
            if (Hero?.Invoke() is Figure h && CardOf(h) is Card hc && !float.IsNaN(hc.GroundY)) track = K(hc.GroundY);
            var x = eye.x + (o.x - eye.x) * track;
            pos = new Vector3(x, o.y + eyeOff, -dist);
            var yaw = Yaw + (Lead ? lead : 0) + (Sway ? Mathf.Sin(swayT * 0.9f) * 2f : 0);
            var pitch = Pitch + (Sway ? Mathf.Sin(swayT * 0.63f + 1.1f) * 0.7f : 0);
            var turn = Quaternion.Euler(pitch, yaw, 0);
            // Turn about the middle of the stage: the reference line under the frame's middle.
            var pivot = new Vector3(x, Mathf.Min(o.y, GroundWorldY + 1.2f), 0);
            pos = pivot + turn * (pos - pivot);
            rot = turn * Quaternion.Euler(0, 0, roll);
            const float near = 0.3f, far = 4000f;
            var halfH = size / zoom;
            var halfW = halfH * cam.aspect;
            var s = near / dist;
            proj = Matrix4x4.Frustum(-halfW * s, halfW * s, (-halfH - eyeOff) * s, (halfH - eyeOff) * s, near, far);
        }

        /// <summary>
        /// Where a world point on the stage shows, as the flat world point at that spot of the screen (so a label's
        /// design position can be moved by the difference). Uses the camera as it is this frame.
        /// </summary>
        Vector3 SeenAt(Camera cam, Vector3 p)
        {
            CameraFor(cam, out var pos, out var rot, out _, out var dist, out var eyeOff);
            var v = Quaternion.Inverse(rot) * (p - pos);
            if (v.z <= 0.01f) return p;
            // On the window at `dist` (its middle `eyeOff` under the eye), back to the flat camera's frame.
            var o = cam.transform.position;
            var sx = v.x / v.z * dist;
            var sy = v.y / v.z * dist + eyeOff;
            return new Vector3(o.x + sx * Dolly, o.y + sy * Dolly, 0);
        }

        void LateUpdate()
        {
            var cam = GameRoot.I != null ? GameRoot.I.Camera : null;
            if (cam == null) return;
            Shader.SetGlobalFloat(GroundId, GroundWorldY);
            Shader.SetGlobalVector(LightId, LightDir.normalized);
            if (labelLayer != null) MoveLabels(cam);
        }

        /// <summary>The room's name labels and talk prompt: moved (by their margins) to where their figure shows on the stage.</summary>
        void MoveLabels(Camera cam)
        {
            var viewX = Design.FromWorld(cam.transform.position).x - Design.Width / 2;
            foreach (var e in labelLayer.Children()) MoveLabel(cam, e, 0);
            foreach (var e in screenAnchored) MoveLabel(cam, e, viewX);
        }

        void MoveLabel(Camera cam, VisualElement e, float addX)
        {
            if (e.style.display == DisplayStyle.None) return;
            var lx = e.style.left.value.value + addX;
            var ly = e.style.top.value.value;
            // Its figure: the nearest one standing under it.
            Card best = null;
            var bestD = 140f;
            foreach (var c in cards)
            {
                var f = c.Get();
                if (f == null || float.IsNaN(c.GroundY)) continue;
                var feet = Design.FromWorld(f.transform.position);
                var d = Mathf.Abs(feet.x - lx);
                if (d < bestD && ly < feet.y + 10) { best = c; bestD = d; }
            }
            var flat = Design.World(lx, ly);
            var at = best != null ? StagePoint(best, best.Get(), flat) : AtDepth(flat, 1, eye);
            var seen = SeenAt(cam, at);
            var d2 = (seen - flat) * Ppu;
            e.style.marginLeft = d2.x;
            e.style.marginTop = -d2.y;
        }

        /// <summary>A flat-world point on figure f (its card), placed on the stage.</summary>
        Vector3 StagePoint(Card c, Figure f, Vector3 flat)
        {
            var feet = f.transform.position;
            if (float.IsNaN(c.GroundY)) return new Vector3(flat.x, flat.y, 0);
            var ground = Design.World(Design.FromWorld(feet).x, c.GroundY);
            var at = AtDepth(ground, K(c.GroundY), eye);
            return at + (flat - ground) * c.Size;
        }

        // --- Draw: into 3D, and back after ---

        struct Saved
        {
            public Transform T;
            public Vector3 Pos, Scale;
            public Quaternion Rot;
        }

        readonly List<Saved> saved = new List<Saved>();
        readonly List<Renderer> hidden = new List<Renderer>();
        bool applied;
        Vector3 camPos;
        Quaternion camRot;
        readonly List<(Transform t, Vector3 pos)> barsSaved = new List<(Transform, Vector3)>();

        void Save(Transform t) => saved.Add(new Saved { T = t, Pos = t.position, Rot = t.rotation, Scale = t.localScale });

        void BeginRender(ScriptableRenderContext ctx, Camera cam)
        {
            if (applied || GameRoot.I == null || cam != GameRoot.I.Camera) return;
            applied = true;
            camPos = cam.transform.position;
            camRot = cam.transform.rotation;
            CameraFor(cam, out var pos, out var rot, out var proj, out var dist, out var eyeOff);

            // The letterbox bars (camera children at 1 unit): out to the frame's distance, under the eye.
            barsSaved.Clear();
            var bars = GameRoot.I.Bars;
            if (bars != null)
                foreach (var b in bars)
                {
                    if (b == null) continue;
                    var t = b.transform;
                    barsSaved.Add((t, t.localPosition));
                    t.localPosition = new Vector3(t.localPosition.x, t.localPosition.y - eyeOff, dist);
                }

            cam.orthographic = false;
            cam.fieldOfView = Fov;
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.projectionMatrix = proj;

            foreach (var p in parts)
            {
                if (p.T == null) continue;
                Save(p.T);
                p.T.position = AtDepth(p.T.position, p.K, p.From);
                p.T.localScale *= p.K;
            }
            foreach (var c in cards)
            {
                var f = c.Get();
                if (f == null || !f.isActiveAndEnabled) continue;
                if (c.Shown != f)
                {
                    c.Shown = f;
                    c.Shadow = Stage3DShadow.For(f);
                }
                var t = f.transform;
                Save(t);
                var flatRot = t.rotation;
                if (!float.IsNaN(c.GroundY))
                {
                    var feetFlat = t.position;
                    var ground = Design.World(Design.FromWorld(feetFlat).x, c.GroundY);
                    var at = AtDepth(ground, K(c.GroundY), eye);
                    t.position = at + (feetFlat - ground) * c.Size;
                    t.localScale *= c.Size;
                }
                // Turned, tilted and leaned about the feet (world axes: the turn upright, the tilt back into the stage).
                t.rotation = Quaternion.Euler(0, c.Yaw, 0) * Quaternion.AngleAxis(c.Tilt, Vector3.right) * Quaternion.AngleAxis(c.Lean, Vector3.forward) * t.rotation;
                // The flat soft blob stays as the contact shadow under the feet (the cast shadow is thin where the
                // soles meet the ground), kept level: it doesn't turn, tilt or lean with the card.
                foreach (var r in f.Renderers)
                    if (r != null && r.name == "shadow" && r.enabled)
                    {
                        Save(r.transform);
                        r.transform.rotation = flatRot * Quaternion.Inverse(t.rotation) * r.transform.rotation;
                    }
                c.Shadow?.Sync();
                // Turned past edge-on, the card shows its back: plain paper in its own outline (never the picture
                // mirrored, so the weapon is never seen in the wrong hand).
                var yaw = Mathf.Repeat(c.Yaw, 360);
                if (yaw > 90 && yaw < 270) Back(f);
            }
        }

        /// <summary>The back of the paper: a light grey-cream, a little shaded, under the room's light.</summary>
        static readonly Color PaperBack = new Color(0.86f, 0.82f, 0.74f);
        static readonly int FillId = Shader.PropertyToID("_Fill");
        readonly List<(SpriteRenderer r, Material m, Color c, MaterialPropertyBlock b)> backs = new List<(SpriteRenderer, Material, Color, MaterialPropertyBlock)>();
        readonly Stack<MaterialPropertyBlock> blocks = new Stack<MaterialPropertyBlock>();

        void Back(Figure f)
        {
            foreach (var r in f.Renderers)
            {
                if (r == null || !r.enabled || r.name == "shadow") continue;
                // The hand copies drawn over the grip would show as patches: the outline is the body and the weapon.
                if (r.name == "fist" || r.name == "fingers" || r.name.EndsWith(" grip"))
                {
                    r.enabled = false;
                    hidden.Add(r);
                    continue;
                }
                var saved = blocks.Count > 0 ? blocks.Pop() : new MaterialPropertyBlock();
                r.GetPropertyBlock(saved);
                backs.Add((r, r.sharedMaterial, r.color, saved));
                var fill = new MaterialPropertyBlock();
                r.GetPropertyBlock(fill);
                fill.SetFloat(FillId, 1);
                r.sharedMaterial = Fx.AlphaMaterial;
                r.SetPropertyBlock(fill);
                var light = f.Light;
                r.color = new Color(PaperBack.r * light.r, PaperBack.g * light.g, PaperBack.b * light.b, r.color.a);
            }
        }

        void EndRender(ScriptableRenderContext ctx, Camera cam)
        {
            if (!applied || GameRoot.I == null || cam != GameRoot.I.Camera) return;
            Restore();
        }

        void Restore()
        {
            if (!applied) return;
            applied = false;
            for (int i = saved.Count - 1; i >= 0; i--)
            {
                var s = saved[i];
                if (s.T == null) continue;
                s.T.SetPositionAndRotation(s.Pos, s.Rot);
                s.T.localScale = s.Scale;
            }
            saved.Clear();
            foreach (var r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            foreach (var (r, m, c, b) in backs)
            {
                if (r != null)
                {
                    r.sharedMaterial = m;
                    r.color = c;
                    r.SetPropertyBlock(b);
                }
                blocks.Push(b);
            }
            backs.Clear();
            foreach (var (t, p) in barsSaved) if (t != null) t.localPosition = p;
            barsSaved.Clear();
            var cam = GameRoot.I != null ? GameRoot.I.Camera : null;
            if (cam == null) return;
            cam.ResetProjectionMatrix();
            cam.orthographic = true;
            cam.transform.SetPositionAndRotation(camPos, camRot);
        }

        // --- Card motions (Anim: battle speed and hit pauses reach them) ---

        /// <summary>A quick full turn about the upright axis as `f` starts its move (all the way round: it ends facing as before).</summary>
        public void Flip(Figure f, float seconds = 0.42f)
        {
            var c = CardOf(f);
            if (c == null) return;
            c.Flip?.Stop();
            var dir = f.Facing >= 0 ? 1 : -1;
            c.Flip = Anim.Float(0, 1, seconds, t => c.Yaw = 360 * dir * t, Ease.CubicInOut).OnComplete(() => c.Yaw = 0);
        }

        /// <summary>
        /// Hit: the card springs back into the stage about its feet and leans away from the blow (`dir` +1: pushed right),
        /// then rings back to upright, a little less each swing.
        /// </summary>
        public void Bend(Figure f, int dir, float power)
        {
            var c = CardOf(f);
            if (c == null) return;
            c.Spring?.Stop();
            var tilt = 6 + 9 * power;
            var lean = (6 + 10 * power) * -dir;
            c.Spring = Anim.Float(0, 1, 0.9f, t =>
            {
                // A damped spring: out fast, then back through upright with smaller swings.
                var s = Mathf.Exp(-5.2f * t) * Mathf.Cos(t * 15f - 0.35f) / Mathf.Cos(-0.35f);
                c.Tilt = tilt * s;
                c.Lean = lean * s;
            }, Ease.Linear).OnComplete(() => c.Tilt = c.Lean = 0);
        }

        Anim.Handle push;

        /// <summary>Crit: the camera pushes in and swings a few degrees, then settles back.</summary>
        public void CritPush(int dir)
        {
            push?.Stop();
            push = Anim.Float(0, 1, 0.8f, t =>
            {
                // In quickly (the first eighth), then out on a soft spring.
                var a = t < 0.12f ? Mathf.SmoothStep(0, 1, t / 0.12f) : Mathf.Exp(-4.5f * (t - 0.12f)) * Mathf.Cos((t - 0.12f) * 6f);
                Dolly = 1 + 0.15f * a;
                Yaw = -5f * dir * a;
                Pitch = -1.6f * a;
            }, Ease.Linear).OnComplete(() => { Dolly = 1; Yaw = Pitch = 0; });
        }

        // --- Paper scraps and coins ---

        Stage3DBits bits;

        /// <summary>A hit's loose paper scraps (in the colours given, cream paper when none) and a few bouncing coins.</summary>
        public void Burst(Vector2 design, float k, Color[] colors, int scraps, int coins, int dir)
        {
            var flat = Design.World(design.x, design.y);
            bits?.Burst(AtDepth(flat, k, eye), colors, scraps, coins, dir);
        }
    }
}
