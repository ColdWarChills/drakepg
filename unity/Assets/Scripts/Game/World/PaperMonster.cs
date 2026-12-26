using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // A monster's painted parts turn about pins in the original drawing. Composite on the GPU
    // so the hit, hole, slice and fold effects still see one sprite, frozen in its last pose.
    public sealed partial class PaperMonster : IDisposable
    {
        readonly string key;
        readonly Texture2D texture;
        readonly Rect uv;
        readonly float aspect, pixels;
        readonly int w, h;
        readonly Texture2D live;
        static Material material;
        static readonly int GrowId = Shader.PropertyToID("_Grow"), BorderId = Shader.PropertyToID("_Border"), SpreadId = Shader.PropertyToID("_Spread");
        public readonly Sprite Picture;
        public readonly Vector2 PrintSize;
        // Extra distance in body heights from the chest to the striking hand at full extension.
        public float ArmReach { get; private set; }
        readonly List<Part> parts = new List<Part>();
        readonly List<Foot> feet = new List<Foot>();
        float step, walking, time, load, hit, recoil, reach, untilPaint;
        bool magic;
        float stride = 55, contact = .42f;
        bool floating;
        // More room over its head, and how much finer than the others it is painted.
        float over, fine = 1;

        public static PaperMonster Make(string art, Sprite original)
        {
            if (!Application.isPlaying || !art.StartsWith("mon_", StringComparison.Ordinal) || original == null ||
                (SystemInfo.copyTextureSupport & CopyTextureSupport.RTToTexture) == 0) return null;
            if (material == null)
            {
                var shader = Resources.Load<Shader>("Fx/MonsterPaper");
                if (shader == null || !shader.isSupported) return null;
                material = new Material(shader) { hideFlags = HideFlags.DontSave };
            }
            try { return new PaperMonster(art.Substring(4), original); }
            catch (InvalidOperationException ex)
            {
                Debug.LogError($"Cannot rig {art}: {ex.Message}");
                return null;
            }
        }

        // Build just the cut lines without a graphics device in EditMode.
        internal PaperMonster(string id, float ratio, Rect source)
        {
            key = id;
            aspect = ratio;
            uv = source;
            Rig();
        }

        internal bool HasJoints => parts.Count > 1 || feet.Count > 0;
        internal int FootCount => feet.Count;

        static Rect Source(Sprite sprite)
        {
            var r = sprite.rect;
            var t = sprite.texture;
            return new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height);
        }

        PaperMonster(string id, Sprite original) : this(id, original.rect.width / original.rect.height, Source(original))
        {
            texture = loose != null ? loose.texture : original.texture;
            PrintSize = original.rect.size / original.pixelsPerUnit;
            // The free margin holds the outstretched hand, raised club, and the back foot in flight.
            pixels = (card ? 4.8f : 3.65f) * fine / Mathf.Max(1, aspect);
            w = Mathf.CeilToInt((100 * aspect + reach + 32) * pixels);
            h = Mathf.CeilToInt((144 + over) * pixels);
            // The cut card is drawn finer than it is shown, with smaller copies of itself, so its edge never crawls.
            if (!Took(out live, out Picture))
            {
                live = new Texture2D(w, h, TextureFormat.RGBA32, card, true)
                {
                    name = ArtName, filterMode = card ? FilterMode.Trilinear : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                live.Apply(false, true);
                Picture = Sprite.Create(live, new Rect(0, 0, w, h), new Vector2((50*aspect + 16)*pixels/w, 8*pixels/h),
                    100*pixels/PrintSize.y, 0, SpriteMeshType.FullRect);
                Picture.name = ArtName;
            }
            Paint();
        }

        string ArtName => "paper " + key;

        /// <summary>The climb's cut card (2026-12-22): monsters made while this is over 0 lie on one even pale border this
        /// many design px wide, without grain. 0: the older paper.</summary>
        public static float CardBorder;
        static readonly Color BorderColour = Design.Hex(0xf6ead3);
        readonly bool card = CardBorder > 0;
        // Made on the heroes' road: its border is ink, and its head and arms throw a hard shadow on what lies under them.
        static bool ink;
        readonly bool inked = ink;

        /// <summary>The heroes' road draws them with a dark line round them (2026-12-25), the older climb with its pale border: a screen of the
        /// road says so on entering and takes it back on leaving.</summary>
        public static void Inked(bool on)
        {
            ink = on;
            CardBorder = on ? RoadBody.Border : 0;
        }
        // How tall it is drawn, in design px, so the border is as wide on a small monster as on a big one.
        float drawn = 170;

        // The road only: from one fight to the next some pictures of each kind are kept, and the next of that kind paints itself over one (each paint fills all of it).
        // Within a fight whole bodies are used again (RoadFoeEnds.cs).
        const int MostKept = 8;
        static readonly Dictionary<string, Stack<(Texture2D live, Sprite picture)>> kept = new Dictionary<string, Stack<(Texture2D, Sprite)>>();
        static bool quits, told;
        bool gone;

        bool Took(out Texture2D tex, out Sprite picture)
        {
            tex = null;
            picture = null;
            if (!inked || !card || !kept.TryGetValue(key, out var pile)) return false;
            while (pile.Count > 0)
            {
                (tex, picture) = pile.Pop();
                if (tex != null && picture != null && tex.width == w && tex.height == h) return true;
                if (picture != null) Object.Destroy(picture);
                if (tex != null) Object.Destroy(tex);
            }
            return false;
        }

        bool Keep()
        {
            if (!inked || !card || quits) return false;
            if (!kept.TryGetValue(key, out var pile)) kept[key] = pile = new Stack<(Texture2D, Sprite)>();
            if (pile.Count >= MostKept) return false;
            pile.Push((live, Picture));
            // They are not saved with a scene, so nobody but us throws them away when Play ends.
            if (!told) { told = true; Application.quitting += ThrowOut; }
            return true;
        }

        static void ThrowOut()
        {
            quits = true;
            foreach (var pile in kept.Values)
                foreach (var (tex, picture) in pile)
                {
                    if (picture != null) Object.DestroyImmediate(picture);
                    if (tex != null) Object.DestroyImmediate(tex);
                }
            kept.Clear();
        }

        /// <summary>The next of its kind has this body from now on: it stands as if it had just been made, and is painted with its first step.</summary>
        public void Anew()
        {
            step = walking = time = load = hit = recoil = untilPaint = 0;
            contact = .42f;
            magic = false;
            Tongue = Nod = 1;
            Paddle = Rear = Bow = 0;
            Face = 0;
            Unhang();
        }

        public void Dispose()
        {
            if (Picture == null || gone) return;
            gone = true;
            Bend.ForgetGrid(Picture);
            if (Keep()) return;
            Object.Destroy(Picture);
            Object.Destroy(live);
        }

        // Distance is measured on the road, before camera scroll, shake, knockback or a strike.
        public void Pose(float dt, float distance, float height, float gather, float launch, float hurt, bool casting)
        {
            if (dt <= 0) return;
            time += dt;
            walking = Mathf.MoveTowards(walking, distance > .025f ? 1 : 0, dt * 13);
            // Fast runners spend less of the cycle on the ground. Keep the planted foot moving
            // backwards at road speed without running the animation faster than the eye can read.
            float advance = distance * 100 / (Mathf.Max(1, height) * stride);
            float cycle = Mathf.Min(dt * 4.5f, advance);
            if (advance > 0) contact = .42f * Mathf.Max(.28f, cycle / advance);
            step = Mathf.Repeat(step + cycle, 1);
            load = gather;
            hit = launch;
            magic = casting;
            recoil = hurt;
            drawn = Mathf.Max(40, height);
            untilPaint -= dt;
            if (swing != null) swing.Since += dt;
            bool busy = walking > .01f || load > 0 || hit > 0 || hurt > 0;
            if (untilPaint > 0 && !busy) return;
            // On the road one that only stands is painted every frame too: its breath and its tail went on in ten steps a second beside everything else.
            untilPaint = busy || inked ? 0 : floating ? .05f : .10f;
            Paint();
        }

        // All distances inside a pose are in hundredths of the drawing's height. Pin coordinates
        // in the rig are percentages of each axis, so a long boar has circular joints too.
        Vector2 At(float x, float y) => new Vector2(x * aspect, y);
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Vector2 Dir(float degrees) => V(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
        readonly struct Pin
        {
            readonly Vector2 delta, axis;
            public Pin(Vector2 pin, Vector2 target, float angle)
            {
                axis = Dir(angle);
                delta = target - Rotate(pin, axis);
            }
            static Vector2 Rotate(Vector2 p, Vector2 a) => V(p.x*a.x-p.y*a.y, p.x*a.y+p.y*a.x);
            public Vector2 Move(Vector2 p) => Rotate(p, axis) + delta;
        }

        void Vertex(Vector2 p)
        {
            GL.Vertex3((p.x+16)*pixels, (108-p.y)*pixels, 0);
        }

        void Paint()
        {
            var old = RenderTexture.active;
            var pre = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var done = card
                ? RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 0) { sRGB = false, useMipMap = true, autoGenerateMips = false })
                : RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            try
            {
                pre.wrapMode = TextureWrapMode.Clamp;
                Graphics.SetRenderTarget(pre);
                GL.Clear(false, true, Color.clear);
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, w, 0, h);
                material.mainTexture = texture;
                material.SetPass(0);
                GL.Begin(GL.TRIANGLES);
                try { Draw(); }
                finally { GL.End(); GL.PopMatrix(); }
                if (card)
                {
                    var spread = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
                    spread.wrapMode = TextureWrapMode.Clamp;
                    material.SetFloat(GrowId, (CardBorder > 0 ? CardBorder : 4) * 100 * pixels / drawn);
                    material.SetColor(BorderId, inked ? RoadBody.Ink : BorderColour);
                    Graphics.Blit(pre, spread, material, 2);
                    material.SetTexture(SpreadId, spread);
                    Graphics.Blit(pre, done, material, 3);
                    RenderTexture.ReleaseTemporary(spread);
                    done.GenerateMips();
                }
                else Graphics.Blit(pre, done, material, 1);
                Graphics.CopyTexture(done, live);
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(pre);
                RenderTexture.ReleaseTemporary(done);
            }
        }

        /// <summary>How much of its drawn tongue shows (the road's Toad has a long one out: 0).</summary>
        public float Tongue = 1;
        /// <summary>Which way its head looks: 1 as it was painted, -1 the other way round, in between it turns like a card.</summary>
        public float Nod = 1;
        /// <summary>On its back its legs paddle in the air (0 not at all, 1 for dear life).</summary>
        public float Paddle;
        /// <summary>Up on its hind legs, degrees; its head down (over 0) or up by so many more; which of its faces it makes, where it has several.</summary>
        public float Rear, Bow;
        public int Face;
        enum Joint { Body, Head, Jaw, Wing, Weapon, Elbow, Arm, Claw, Tail, Flame, Lid, Tongue, Plume, Eye, Ear, Trunk }
        sealed class Part
        {
            public Joint Joint;
            public Vector2 Pivot;
            public Vector2[] Points, UV;
            public int[] Triangles;
            public float Pull, Strike, Sway;
            // It sits on the head and goes with it, also turned round; it belongs to this face alone (under 0: to all).
            public bool OnHead;
            public int Face = -1;
            public Hose Hose;
        }
        // The head the others sit on, and the hips it rears up on.
        Part neck;
        Vector2 hips;

        // Cut polygons once at spawn. Concave outlines keep the empty space inside an elbow or
        // between a mandible and its shell. UVs stay on the original sheet throughout the swing.
        void Cut(Joint joint, float x, float y, float pull, float strike, float sway, params int[] outline)
        {
            int n = outline.Length / 2;
            var p = new Part { Joint = joint, Pivot = At(x,y), Pull = pull, Strike = strike, Sway = sway,
                Points = new Vector2[n], UV = new Vector2[n] };
            for (int i = 0; i < n; i++)
            {
                float ax = outline[2*i], ay = outline[2*i+1];
                p.Points[i] = At(ax, ay);
                p.UV[i] = V(uv.x + ax * .01f * uv.width, uv.yMax - ay * .01f * uv.height);
            }
            p.Triangles = Triangulate(p.Points);
            parts.Add(p);
        }

        void Torso(params int[] points) => Cut(Joint.Body, 50, 60, 0, 0, 0, points);

        static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);

        static int[] Triangulate(Vector2[] p)
        {
            var ring = new List<int>();
            var result = new List<int>();
            float area = 0;
            for (int i = 0; i < p.Length; i++)
            {
                ring.Add(i);
                area += Cross(Vector2.zero, p[i], p[(i+1)%p.Length]);
            }
            if (area < 0) ring.Reverse();
            for (int pass = 0; pass < p.Length && ring.Count > 2; pass++)
            {
                int count = ring.Count;
                for (int i = 0; i < count; i++)
                {
                    int a = ring[(i+count-1)%count], b = ring[i], c = ring[(i+1)%count];
                    if (Cross(p[a],p[b],p[c]) < -.001f) continue;
                    bool clear = true;
                    foreach (var t in ring)
                    {
                        if (t == a || t == b || t == c) continue;
                        if (Cross(p[a],p[b],p[t]) >= 0 && Cross(p[b],p[c],p[t]) >= 0 && Cross(p[c],p[a],p[t]) >= 0)
                        { clear = false; break; }
                    }
                    if (!clear) continue;
                    result.Add(a); result.Add(b); result.Add(c);
                    ring.RemoveAt(i);
                    break;
                }
                if (ring.Count == count) throw new InvalidOperationException("Crossed monster cut");
            }
            return result.ToArray();
        }

        void Piece(Part p, Pin parent, float turn, float squeeze = 1) => Piece(p, parent.Move(p.Pivot), turn, squeeze);

        void Piece(Part p, Vector2 pivot, float turn, float squeeze)
        {
            var pin = new Pin(p.Pivot, pivot, turn);
            if (inked && p.Joint != Joint.Body && p.Joint != Joint.Eye && p.Joint != Joint.Lid)
            {
                // The big ones are painted looking right and seen looking left: here the shadow falls to the right.
                float off = (2.6f + .012f*drawn)*100/drawn;
                GL.End();
                material.SetPass(4);
                GL.Begin(GL.TRIANGLES);
                Lay(p, pin, squeeze, V(off*.8f,off));
                GL.End();
                material.SetPass(0);
                GL.Begin(GL.TRIANGLES);
            }
            GL.Color(Color.white);
            Lay(p, pin, squeeze, Vector2.zero);
        }

        void Lay(Part p, Pin pin, float squeeze, Vector2 off)
        {
            foreach (int i in p.Triangles)
            {
                var a = p.Points[i];
                a.x = p.Pivot.x + (a.x-p.Pivot.x)*squeeze;
                GL.TexCoord2(p.UV[i].x, p.UV[i].y);
                Vertex(pin.Move(a) + off);
            }
        }

        enum Shoe { Hoof, Paw, Boot, Point, Root, Rock, Bird }
        struct Foot
        {
            public Vector2 Hip, Ankle;
            public float Width, Offset, Bend;
            public Color Shade;
            public Shoe Shoe;
            public bool Far;
        }

        void Leg(float hipX, float hipY, float footX, float width, int color, float offset, Shoe shoe,
            bool far = false, float bend = 1)
        {
            feet.Add(new Foot
            {
                Hip = At(hipX, hipY), Ankle = At(footX, far ? 94 : 98), Width = width, Offset = offset,
                Shade = Design.Hex(color), Bend = bend, Shoe = shoe, Far = far
            });
        }

        static Color Tone(Color c, float f) => new Color(c.r*f,c.g*f,c.b*f,1);
        void Facet(Color c, Vector2 a, Vector2 b, Vector2 d)
        {
            GL.Color(c);
            GL.TexCoord2(-1,0);
            Vertex(a); Vertex(b); Vertex(d);
        }
        void Quad(Color c, Vector2 a, Vector2 b, Vector2 d, Vector2 e)
        {
            Facet(c,a,b,d); Facet(c,d,e,a);
        }

        // Two shaded faces and a narrow strip where light catches the fold.
        void Link(Vector2 a, Vector2 b, float upper, float lower, Color color)
        {
            var axis = (b-a).normalized;
            var normal = V(axis.y,-axis.x);
            a -= axis * (upper*.58f);
            b += axis * (lower*.55f);
            var ridgeA = a + normal * (upper*.37f);
            var ridgeB = b - normal * (lower*.13f);
            Quad(Tone(color,.67f),a-normal*upper,b-normal*lower,ridgeB,ridgeA);
            Quad(color,ridgeA,ridgeB,b+normal*lower,a+normal*upper);
            Facet(Tone(color,1.33f), a+normal*(upper*.63f),a+normal*upper,b+normal*lower);
            Facet(Tone(color,.84f),a-normal*upper,a+normal*upper,a-axis*upper*.48f);
        }

        internal static Vector2 FootTravel(float u, float contact, float stride, float legHeight)
        {
            float travel = Mathf.InverseLerp(contact,1,u);
            float lift = Mathf.Sin(travel*Mathf.PI);
            float x = u < contact ? .5f-u/contact : Mathf.SmoothStep(0,1,travel)-.5f;
            return V(x * .42f * stride, -lift*Mathf.Min(13,legHeight*.45f));
        }

        void Walk(Foot foot, Pin torso)
        {
            float u = Mathf.Repeat(step+foot.Offset,1);
            float radius = foot.Width;
            var hip = torso.Move(foot.Hip);
            var ankle = foot.Ankle + FootTravel(u, contact, stride, foot.Ankle.y-foot.Hip.y)*walking;
            if (ArmReach > 0)
            {
                // Step into the blow on the forward foot, brace against the back leg.
                float push = hit * (magic ? .5f : 1);
                ankle += foot.Far ? V(8*push,-14*push*(1-push)) : V(-2*load,-2*push);
            }
            // Keep the planted foot on the road, bend at the knee, lift the heel on the passing step.
            var axis = ankle-hip;
            float length = axis.magnitude;
            float rest = (foot.Ankle-foot.Hip).magnitude;
            float kink = Mathf.Sqrt(Mathf.Max(0,rest*rest*1.04f-length*length))*.45f;
            var knee = hip + axis*.51f + V(axis.y,-axis.x) * (kink*foot.Bend/Mathf.Max(1,length));
            var ink = Tone(foot.Shade, foot.Far ? .62f : 1);
            if (foot.Shoe == Shoe.Point)
            {
                // Insects lift the outside joint over the ankle. A hooked tip stays on the ground.
                var bend = Vector2.Lerp(hip,ankle,.56f) + V(-radius*1.6f,-radius*1.6f);
                var heelTip = Vector2.Lerp(bend,ankle,.7f) - V(radius*.77f,0);
                Link(hip,bend,radius*1.2f,radius,ink);
                Link(bend,heelTip,radius*.92f,radius*.44f,ink);
                Link(heelTip,ankle,radius*.5f,.22f,Tone(ink,.65f));
                return;
            }
            Link(hip,knee,radius,radius*.79f,ink);
            bool booted = foot.Shoe == Shoe.Boot;
            var boot = booted ? Design.Hex(foot.Far ? 0x39211d : 0x5b3822) : ink;
            float ends = foot.Shoe == Shoe.Bird ? .38f : .65f;
            Link(knee,ankle-V(0,radius*.43f),radius*.78f,radius*ends,boot);
            if (booted)
            {
                var cuff = Vector2.Lerp(knee,ankle,.24f);
                Link(knee,cuff,radius*.99f,radius*.91f,Tone(boot,1.24f));
                Link(cuff,cuff+V(0,1),radius*.94f,radius*.85f,Tone(boot,.62f));
                Facet(Design.Hex(0xd49d54),cuff+V(1,-2),cuff+V(4,-2),cuff+V(2,1));
            }
            var toe = V(Mathf.Max(4,radius*(booted ? 1.8f : 1.28f)),0);
            var sole = ankle+V(0,1);
            var heel = sole-V(radius*.78f,0);
            var tip = sole + toe;
            var top = ankle+V(0,-radius*1.14f);
            var seam = tip-V(radius*.32f,radius*.62f);
            Quad(boot,heel,top,seam,tip);
            Facet(Tone(boot,1.31f),top,seam,sole+toe*.64f);
            Quad(Tone(boot,.55f),heel,sole-V(0,radius*.32f),tip-V(0,radius*.22f),tip);
            if (foot.Shoe == Shoe.Paw || foot.Shoe == Shoe.Root || foot.Shoe == Shoe.Bird)
                for (int j=0;j<3;j++)
                {
                    var nail = sole+V(radius*(.03f+.38f*j),0);
                    var shade = foot.Shoe == Shoe.Root ? ink : Design.Hex(0x9c8053);
                    Facet(shade,nail-V(0,radius*.48f),nail-V(radius*.23f,0),nail+V(radius*.42f,.7f));
                }
        }

        void Draw()
        {
            float phase = step * Mathf.PI * 2;
            float breath = Mathf.Sin(time*3.1f);
            float beat = Mathf.Sin(phase)*walking;
            float wave = Mathf.Lerp(breath*.17f,Mathf.Sin(phase),walking);
            float bounce = Mathf.Abs(beat);
            float brace = load * (1-hit);
            float drive = hit * (magic ? .5f : 1);
            float sit = feet.Count > 0 ? 1.9f*brace - 2.4f*bounce : 0;
            float sway = .62f*breath + wave*1.25f;
            float pitch = sway - brace*4 + drive*6 - recoil*5;
            var root = At(50,66);
            var stands = root+V(drive*(3 + ArmReach*18) - brace*2,sit + breath*.45f);
            var body = new Pin(root, stands, pitch);
            // Up on its hind legs: those stay on the ground, everything else turns about its hips.
            var flat = body;
            float upright = pitch;
            if (Rear != 0)
            {
                pitch -= Rear;
                body = new Pin(root, new Pin(hips, hips, -Rear).Move(stands), pitch);
            }
            float bow = neck == null ? 0 : pitch + neck.Pull*brace + neck.Strike*drive + neck.Sway*wave - 1.4f*beat - recoil*6 + Bow;
            foreach (var foot in feet) if (foot.Far) Walk(foot,body);
            foreach (var foot in feet) if (!foot.Far) Walk(foot,body);
            if (key == "ash_imp")
            {
                var rootTail = body.Move(At(47,60));
                var curve = body.Move(At(45,74));
                Link(rootTail,curve,1.65f,1.25f,Design.Hex(0x30222b));
                Link(curve,body.Move(At(58,80)),1.28f,.8f,Design.Hex(0x30222b));
            }
            Pin arm = body;
            foreach (var p in parts)
            {
                if (p.Face >= 0 && p.Face != Face) continue;
                if (p.OnHead)
                {
                    // Where it sits on the head as that is turned now.
                    var on = p.Pivot - neck.Pivot;
                    on = new Pin(Vector2.zero, body.Move(neck.Pivot), bow).Move(V(on.x*Nod, on.y));
                    if (p.Joint == Joint.Trunk) Trunk(p, on, bow);
                    else Piece(p, on, p.Joint == Joint.Ear ? bow + (p.Pull*brace + p.Strike*drive + p.Sway*wave)*(Nod < 0 ? -1 : 1) : bow, Nod);
                    continue;
                }
                float angle = pitch + p.Pull*brace + p.Strike*drive + p.Sway*wave;
                var parent = body;
                float scale = 1;
                switch (p.Joint)
                {
                    case Joint.Claw:
                        if (Rear != 0)
                        {
                            if (p.Pivot.x < 50*aspect) (parent, angle) = (flat, angle - pitch + upright);
                            // In the air its forelegs dangle.
                            else angle -= Mathf.Min(1, Rear/18)*(18 + 9*Mathf.Sin(time*13 + p.Pivot.x*.3f));
                        }
                        if (Paddle <= 0) break;
                        // Stretched out of the body as far as they go.
                        angle += Paddle*(27*Mathf.Sin(time*17 + p.Pivot.x*.19f) + 5*Mathf.Sin(time*41 + p.Pivot.x));
                        parent = new Pin(p.Pivot,body.Move(p.Pivot + V(0,5.5f*Paddle)),pitch);
                        break;
                    case Joint.Head:
                        scale = Nod;
                        angle -= 1.4f*beat + recoil*6 - Bow;
                        break;
                    case Joint.Wing:
                        float flap = Mathf.Sin(time*21 + p.Pivot.x*.04f);
                        scale = .76f + .23f*flap;
                        angle += 13*flap;
                        break;
                    case Joint.Tail:
                    case Joint.Plume:
                    case Joint.Flame:
                        angle += p.Sway*Mathf.Sin(time*5.2f)*.65f;
                        break;
                    case Joint.Arm:
                        arm = new Pin(p.Pivot,body.Move(p.Pivot),angle);
                        break;
                    case Joint.Elbow:
                        parent = arm;
                        arm = new Pin(p.Pivot,parent.Move(p.Pivot),angle);
                        break;
                    case Joint.Weapon:
                        parent = arm;
                        break;
                    case Joint.Eye:
                        scale = .94f+.13f*brace;
                        break;
                    case Joint.Tongue:
                        scale = Tongue*(1+drive*(key == "mire_toad" ? .94f : .55f));
                        break;
                }
                Piece(p,parent,angle,scale);
            }
        }
    }
}
