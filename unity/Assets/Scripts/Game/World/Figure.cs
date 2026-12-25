using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.Rendering;

namespace Drakepg
{
    /// <summary>
    /// A character on screen, origin at the feet (drawFigure in src/ui/figures.ts): its art scaled to 240 design px
    /// tall (at most 300 wide), the weapon drawn in its fists when both have art, a soft shadow. Sorted by feet y.
    /// Missing art falls back to a simple shape in the look's colors.
    /// </summary>
    public class Figure : MonoBehaviour
    {
        public const float ArtHeight = 240, ArtMaxWidth = 300;

        public SpriteRenderer Body;
        /// <summary>The soft spot under its feet.</summary>
        public SpriteRenderer Shadow { get; private set; }
        public readonly List<Transform> Weapons = new List<Transform>();
        public readonly List<SpriteRenderer> Renderers = new List<SpriteRenderer>();
        /// <summary>Drawn size in design px (before the look's scale).</summary>
        public float DrawnHeight, DrawnWidth;
        public Look Look;
        public int Facing = 1;
        /// <summary>The soft bones bending the picture (null until EnableBend).</summary>
        public Bend Bend { get; private set; }
        public PaperMonster Monster { get; private set; }

        void OnDestroy() => Monster?.Dispose();
        SortingGroup group;
        Transform art;
        /// <summary>Each weapon's hand pivot and the child holding its sprites (tilted by Bend).</summary>
        readonly List<(Transform pivot, Transform held)> held = new List<(Transform, Transform)>();
        /// <summary>Per weapon: its copy drawn in front of the body (the grip end, or more: Hand.Front) and what cuts it.</summary>
        readonly List<(SpriteRenderer front, Sprite sprite, float grip, float height)> fronts = new List<(SpriteRenderer, Sprite, float, float)>();
        /// <summary>The body is real art (not the placeholder shape).</summary>
        bool hasArt;

        public static Figure Create(Transform parent, float x, float y, Look look, int facing = 1, ItemDef weapon = null, string sigil = null)
        {
            var go = new GameObject("Figure");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<Figure>();
            f.group = go.AddComponent<SortingGroup>();
            f.Look = look;
            f.Build(look, facing, weapon, sigil);
            f.SetFeet(x, y);
            return f;
        }

        /// <summary>
        /// The paper hero's figure (World/DollHero.cs): one picture, drawn every frame, at today's hero's scale (from the
        /// look's bare art), no weapon of the game's (it holds its own), no soft bones (paper doesn't bend).
        /// </summary>
        public static Figure CreateDoll(Transform parent, float x, float y, Look look, Sprite picture, int facing = 1)
        {
            var go = new GameObject("Figure");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<Figure>();
            f.group = go.AddComponent<SortingGroup>();
            f.Look = look;
            f.Facing = facing;
            f.IsDoll = true;
            f.art = new GameObject("art").transform;
            f.art.SetParent(go.transform, false);
            var bare = look.Bare?.Find(b => Rules.Db.Loaded && Art.Has(b.Art));
            var size = Art.Size(bare != null ? Art.Get(bare.Art) : picture);
            var s = Mathf.Min(ArtHeight / size.y, ArtMaxWidth / size.x);
            f.DrawnHeight = size.y * s;
            f.DrawnWidth = size.x * s;
            f.AddShadow(f.DrawnWidth * 0.7f);
            f.Body = f.AddSprite(picture, f.art, 10, s);
            f.hasArt = true;
            go.transform.localScale = new Vector3((float)look.Scale * facing, (float)look.Scale, 1);
            f.SetFeet(x, y);
            return f;
        }

        /// <summary>The paper hero (CreateDoll): one picture drawn by its DollHero, no weapon sprites, no Bend.</summary>
        public bool IsDoll { get; private set; }

        void Build(Look look, int facing, ItemDef weapon, string sigil)
        {
            Facing = facing;
            art = new GameObject("art").transform;
            art.SetParent(transform, false);
            var bare = look.Bare?.Find(b => Rules.Db.Loaded && Art.Has(b.Art));
            var weaponArt = weapon?.Art != null && Art.Has(weapon.Art) ? weapon.Art : null;
            if (bare != null && weaponArt != null)
            {
                var sprite = Art.Get(bare.Art);
                var size = Art.Size(sprite);
                var s = Mathf.Min(ArtHeight / size.y, ArtMaxWidth / size.x);
                DrawnHeight = size.y * s;
                DrawnWidth = size.x * s;
                AddShadow(DrawnWidth * 0.7f);
                Body = AddSprite(sprite, art, 10, s);
                hasArt = true;
                standing = new Picture { Body = Body };
                shown = standing;
                var wSprite = Art.Get(weaponArt);
                var wSize = Art.Size(wSprite);
                var grip = (float)(weapon.Grip ?? 0.85);
                foreach (var hand in bare.Hands.Fists())
                {
                    var pivot = new GameObject("hand").transform;
                    pivot.SetParent(art, false);
                    pivot.localPosition = HandAt(hand, size, s);
                    pivot.localRotation = Quaternion.Euler(0, 0, -(float)hand.Angle);
                    standing.Hands.Add((pivot.localPosition, pivot.localRotation, FrontOf(hand, s)));
                    var ws = (float)(weapon.Size ?? 0.6) * DrawnHeight / wSize.y;
                    var offset = new Vector3(0, -(0.5f - grip) * wSize.y * ws, 0) / Design.PixelsPerUnit;
                    // The sprites hang on a child of the pivot: screens swing the pivot, Bend tilts the child.
                    var inHand = new GameObject("held").transform;
                    inHand.SetParent(pivot, false);
                    held.Add((pivot, inHand));
                    // Weapons lean away from the viewer: whole behind the body (the blade goes behind the head)...
                    var back = AddSprite(wSprite, inHand, 5, ws);
                    back.transform.localPosition = offset;
                    // ...and the grip end again in front, from the guard down, its handle under the fist (drawn on top).
                    var front = AddSprite(wSprite, inHand, 15, ws);
                    front.name = wSprite.name + " grip";
                    front.transform.localPosition = offset;
                    fronts.Add((front, wSprite, grip, wSize.y * ws));
                    CutAboveGuard(front, wSprite, grip, wSize.y * ws, GuardRoom);
                    Weapons.Add(pivot);
                    AddGrip(standing, sprite, size, s, hand);
                }
                // Key poses for big skills: drawn at the same scale on the same feet, hidden until SetPose.
                if (bare.Poses != null)
                    foreach (var kv in bare.Poses)
                    {
                        var key = bare.Art + "_" + kv.Key;
                        if (!Art.Has(key) || kv.Value == null) continue;
                        var pose = Art.Get(key);
                        var poseSize = Art.Size(pose);
                        var pic = new Picture { Body = AddSprite(pose, art, 10, s) };
                        foreach (var hand in kv.Value.Fists())
                        {
                            // A cover hand is the second fist on a two-handed grip: drawn over the shaft, holding nothing.
                            if (!hand.Cover) pic.Hands.Add((HandAt(hand, poseSize, s), Quaternion.Euler(0, 0, -(float)hand.Angle), FrontOf(hand, s)));
                            AddGrip(pic, pose, poseSize, s, hand);
                        }
                        Show(pic, false);
                        poses[kv.Key] = pic;
                    }
                // At rest the hero stands in the ready stance drawn for this kind of weapon, when the look has it.
                rest = standing;
                var ready = Db.ReadyPose(weapon);
                if (HasPose(ready)) Apply(poses[ready]);
                rest = shown;
            }
            else
            {
                var key = Art.Pick(look.Art);
                if (key != null)
                {
                    var sprite = Art.Get(key);
                    var size = Art.Size(sprite);
                    var s = Mathf.Min(ArtHeight / size.y, ArtMaxWidth / size.x);
                    DrawnHeight = size.y * s;
                    DrawnWidth = size.x * s;
                    AddShadow(DrawnWidth * 0.7f);
                    Monster = PaperMonster.Make(key, sprite);
                    Body = AddSprite(Monster?.Picture ?? sprite, art, 10, s);
                    hasArt = true;
                }
                else BuildShape(look);
            }
            transform.localScale = new Vector3((float)look.Scale * facing, (float)look.Scale, 1);
        }

        /// <summary>
        /// One drawn picture of the body (the bare art, or a key pose), the fists or fingers drawn over its grips, and
        /// where each weapon hand is on it (art space).
        /// </summary>
        class Picture
        {
            public SpriteRenderer Body;
            public readonly List<SpriteRenderer> Parts = new List<SpriteRenderer>();
            /// <summary>Per weapon hand: where it is, how the weapon is turned, and how far above it the weapon is in front of the body (design px).</summary>
            public readonly List<(Vector3 at, Quaternion turn, float front)> Hands = new List<(Vector3, Quaternion, float)>();
        }

        /// <summary>
        /// The bare art (null for a figure without a held weapon), the picture the hero rests in (the ready stance of the
        /// weapon's kind, else the bare art), the one shown, and the key poses by name.
        /// </summary>
        Picture standing, rest, shown;
        readonly Dictionary<string, Picture> poses = new Dictionary<string, Picture>();
        /// <summary>The key pose shown (null: at rest).</summary>
        public string PoseName { get; private set; }

        /// <summary>How far above a hand its weapon is drawn in front of the body, in design px.</summary>
        static float FrontOf(Hand hand, float s) => hand.Front is double f ? (float)f * s : GuardRoom;

        /// <summary>
        /// The picture and weapon hands a hero rests in while holding `weapon`, for screens that draw the hero themselves
        /// (the bag, the cheat menu): the ready stance of its kind when `bare` has it drawn, else the bare art.
        /// </summary>
        public static (string art, List<Hand> hands) Rest(BareLook bare, ItemDef weapon)
        {
            var pose = Db.ReadyPose(weapon);
            if (pose != null && bare.Poses != null && bare.Poses.TryGetValue(pose, out var hands) && hands != null && Art.Has(bare.Art + "_" + pose))
                return (bare.Art + "_" + pose, hands.Fists());
            return (bare.Art, bare.Hands?.Fists() ?? new List<Hand>());
        }

        /// <summary>Has a drawn key pose by this name (BareLook.Poses with art).</summary>
        public bool HasPose(string name) => name != null && poses.ContainsKey(name);

        /// <summary>
        /// Swap the body to a drawn key pose (null or unknown: back to rest). The weapons move to the pose's hands
        /// (a weapon whose hand the pose lacks is hidden) and keep bending with the body. False if nothing changed.
        /// </summary>
        public bool SetPose(string name)
        {
            if (standing == null) return false;
            var pic = HasPose(name) ? poses[name] : rest;
            if (pic == shown) return false;
            Apply(pic);
            PoseName = pic == rest ? null : name;
            return true;
        }

        void Apply(Picture pic)
        {
            Show(shown, false);
            Show(pic, true);
            shown = pic;
            Body = pic.Body;
            for (int i = 0; i < held.Count; i++)
            {
                var (pivot, inHand) = held[i];
                var has = i < pic.Hands.Count;
                inHand.gameObject.SetActive(has);
                if (!has) continue;
                pivot.localPosition = pic.Hands[i].at;
                pivot.localRotation = pic.Hands[i].turn;
                var (front, sprite, grip, height) = fronts[i];
                CutAboveGuard(front, sprite, grip, height, pic.Hands[i].front);
                Bend?.SetRest(pivot, pic.Hands[i].at);
            }
        }

        static void Show(Picture pic, bool on)
        {
            if (pic == null) return;
            pic.Body.enabled = on;
            foreach (var r in pic.Parts) r.enabled = on;
        }

        /// <summary>A hand's weapon point on a body picture of `size` (1x px) drawn at scale `s`, in art space.</summary>
        static Vector3 HandAt(Hand hand, Vector2 size, float s) =>
            new Vector3(((float)hand.X - size.x / 2) * s, (size.y - (float)hand.Y) * s, 0) / Design.PixelsPerUnit;

        /// <summary>What covers a hand's grip on `body`: its fingers sprite on top, or a circle of the fist.</summary>
        void AddGrip(Picture pic, Sprite body, Vector2 size, float s, Hand hand)
        {
            // The fingers that wrap the handle on top (the body is the palm behind it).
            var fingers = hand.Fingers != null && Art.Has(hand.Fingers.Art) ? Art.Get(hand.Fingers.Art) : null;
            if (fingers != null)
            {
                var fs = Art.Size(fingers);
                var fg = AddSprite(fingers, art, 20, s);
                fg.name = "fingers";
                // Center-pivot sprite, placed by its top-left on the bare art.
                fg.transform.localPosition = new Vector3(((float)hand.Fingers.X + fs.x / 2 - size.x / 2) * s,
                    (size.y - (float)hand.Fingers.Y - fs.y / 2) * s, 0) / Design.PixelsPerUnit;
                pic.Parts.Add(fg);
                return;
            }
            var fist = Fist(body, size, hand, out var at);
            if (fist == null) return;
            var f = AddSprite(fist, art, 20, s);
            f.name = "fist";
            RoundFist(f, fist, body, size, hand);
            f.transform.localPosition = new Vector3((at.x - size.x / 2) * s, at.y * s, 0) / Design.PixelsPerUnit;
            pic.Parts.Add(f);
        }

        /// <summary>A hand without a fingers sprite: a circle this many 1x art px around it covers the grip (fists are about 36 px across).</summary>
        public const float FistRadius = 17;

        static readonly Dictionary<(int, int, int), Sprite> fists = new Dictionary<(int, int, int), Sprite>();
        /// <summary>How far above the hand a weapon's front copy reaches, in design px: past the guard resting on the fist.</summary>
        public const float GuardRoom = 19;

        static Material heldMaterial;
        static readonly int CircleId = Shader.PropertyToID("_Circle");
        static readonly int LineAId = Shader.PropertyToID("_LineA");
        static readonly int LineBId = Shader.PropertyToID("_LineB");

        /// <summary>
        /// For a hand without a fingers sprite: the fist of `body` around `hand` as its own sprite (the square around a
        /// circle, the same texture, no copy), drawn over the weapon through a soft circle so the grip disappears into it.
        /// `at`: the sprite's bottom-left in 1x px from the art's bottom-left.
        /// </summary>
        public static Sprite Fist(Sprite body, Vector2 size, Hand hand, out Vector2 at)
        {
            float cx = (float)hand.X, cy = (float)hand.Y, r = FistRadius;
            float x0 = Mathf.Max(0, cx - r), x1 = Mathf.Min(size.x, cx + r);
            float y0 = Mathf.Max(0, cy - r), y1 = Mathf.Min(size.y, cy + r);
            at = new Vector2(x0, size.y - y1);
            if (body == null || x1 <= x0 || y1 <= y0) return null;
            var key = (body.GetInstanceID(), Mathf.RoundToInt(cx * 10), Mathf.RoundToInt(cy * 10));
            if (fists.TryGetValue(key, out var cached) && cached != null) return cached;
            // Texture px per 1x px (2 for @2x art).
            var k = body.rect.width / size.x;
            var rect = new Rect(body.rect.x + x0 * k, body.rect.y + (size.y - y1) * k, (x1 - x0) * k, (y1 - y0) * k);
            var fist = Sprite.Create(body.texture, rect, Vector2.zero, body.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            fist.name = body.name + "_fist";
            fists[key] = fist;
            return fist;
        }

        /// <summary>`r` drawn with Fx/HeldSprite.shader: a circle and two lines in its property block. False if the shader is missing.</summary>
        static bool Held(SpriteRenderer r, Vector4 circle, Vector4 lineA, Vector4 lineB)
        {
            if (heldMaterial == null)
            {
                var shader = Resources.Load<Shader>("Fx/HeldSprite");
                if (shader == null) return false;
                heldMaterial = new Material(shader) { name = "Held" };
            }
            r.sharedMaterial = heldMaterial;
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetVector(CircleId, circle);
            block.SetVector(LineAId, lineA);
            block.SetVector(LineBId, lineB);
            r.SetPropertyBlock(block);
            return true;
        }

        /// <summary>The shader's line through texels `a` and `b`, keeping the side `keep` is on, with a soft edge of `soft` texels.</summary>
        static Vector4 Line(Vector2 a, Vector2 b, Vector2 keep, Texture tex, float soft)
        {
            var n = new Vector2(-(b.y - a.y), b.x - a.x).normalized;
            if (Vector2.Dot(keep - a, n) < 0) n = -n;
            return new Vector4(n.x * tex.width, n.y * tex.height, Vector2.Dot(a, n), soft);
        }

        /// <summary>A renderer that draws `fist` (from `body`) through its soft circle around the hand.</summary>
        static void RoundFist(SpriteRenderer r, Sprite fist, Sprite body, Vector2 size, Hand hand)
        {
            var tex = fist.texture;
            var k = body.rect.width / size.x;
            var c = new Vector2(body.rect.x + (float)hand.X * k, body.rect.y + (size.y - (float)hand.Y) * k);
            var radius = FistRadius * k;
            Held(r, new Vector4(c.x / tex.width, c.y / tex.height, radius / tex.width, radius / tex.height), Vector4.zero, Vector4.zero);
        }

        /// <summary>
        /// A weapon's front copy keeps only its grip end: from `room` design px above the hand (at `grip`, a fraction
        /// from the top; `GuardRoom` by default) down, with a 2 px soft edge. `drawnHeight`: the weapon's height in
        /// design px. Without the shader the copy goes, and the weapon stays behind the body as before.
        /// </summary>
        static void CutAboveGuard(SpriteRenderer r, Sprite weapon, float grip, float drawnHeight, float room)
        {
            var tex = weapon.texture;
            var rect = weapon.rect;
            var texelsPerPx = rect.height / drawnHeight;
            var y = rect.y + rect.height * (1 - grip) + room * texelsPerPx;
            var cut = Line(new Vector2(0, y), new Vector2(1, y), new Vector2(0, rect.y), tex, 2 * texelsPerPx);
            if (!Held(r, Vector4.zero, cut, Vector4.zero)) r.enabled = false;
        }

        void AddShadow(float width)
        {
            var sh = AddSprite(Art.Soft, art, 0, 1);
            sh.color = new Color(0, 0, 0, 0.45f);
            sh.transform.localScale = new Vector3(width / 64f, 26 / 64f, 1);
            sh.name = "shadow";
            Shadow = sh;
        }

        SpriteRenderer AddSprite(Sprite sprite, Transform parent, int order, float scale)
        {
            var go = new GameObject(sprite != null ? sprite.name : "sprite");
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(scale, scale, 1);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            Renderers.Add(r);
            return r;
        }

        /// <summary>Placeholder: a body and head in the look's colors.</summary>
        void BuildShape(Look look)
        {
            var color = Design.Hex(look.Color);
            var accent = Design.Hex(look.Accent);
            AddShadow(110);
            float w = look.Shape == "humanoid" ? 60 : 130, h = look.Shape == "humanoid" ? 150 : 90;
            var body = AddSprite(Art.Circle, art, 10, 1);
            body.color = color;
            body.transform.localScale = new Vector3(w / 64, h / 64, 1);
            body.transform.localPosition = new Vector3(0, h / 2, 0) / Design.PixelsPerUnit;
            var head = AddSprite(Art.Circle, art, 11, 1);
            head.color = look.Shape == "humanoid" ? Design.Hex(0xf0c8a0) : accent;
            head.transform.localScale = Vector3.one * (look.Shape == "humanoid" ? 56 / 64f : 50 / 64f);
            head.transform.localPosition = new Vector3(look.Shape == "humanoid" ? 0 : 60, look.Shape == "humanoid" ? h + 20 : h * 0.8f, 0) / Design.PixelsPerUnit;
            var eye = AddSprite(Art.Circle, art, 12, 1);
            eye.color = new Color(0.07f, 0.07f, 0.07f);
            eye.transform.localScale = Vector3.one * (9 / 64f);
            eye.transform.localPosition = head.transform.localPosition + new Vector3(12, 4, 0) / Design.PixelsPerUnit;
            Body = body;
            DrawnHeight = h + 50;
            DrawnWidth = w;
        }

        public Vector2 Feet => Design.FromWorld(transform.position);

        public void SetFeet(float x, float y)
        {
            transform.position = Design.World(x, y);
            group.sortingOrder = Design.Depth(y);
        }

        /// <summary>Sorting order (normally `Design.Depth(feet y)`).</summary>
        public int Order
        {
            get => group.sortingOrder;
            set => group.sortingOrder = value;
        }

        public void SetFacing(int facing)
        {
            Facing = facing;
            var s = transform.localScale;
            transform.localScale = new Vector3(Mathf.Abs(s.x) * facing, s.y, 1);
        }

        /// <summary>Size multiplier on top of the look's scale (1 = normal).</summary>
        public void SetScale(float extra)
        {
            transform.localScale = new Vector3((float)Look.Scale * extra * Facing, (float)Look.Scale * extra, 1);
        }

        /// <summary>Head height in design px above the feet (for names, marks), with the current scale.</summary>
        public float TopY => DrawnHeight * Mathf.Abs(transform.localScale.y);

        public void SetAlpha(float a)
        {
            foreach (var r in Renderers)
            {
                if (r == null || r.name == "shadow") continue;
                var c = r.color;
                c.a = a;
                r.color = c;
            }
        }

        /// <summary>Tint every part (white = normal), under the room's light.</summary>
        public void SetTint(Color c)
        {
            foreach (var r in Renderers)
            {
                if (r == null || r.name == "shadow") continue;
                r.color = new Color(c.r * Light.r, c.g * Light.g, c.b * Light.b, r.color.a);
            }
        }

        /// <summary>The light of the room the figure stands in (white = none), multiplied onto every part.</summary>
        public Color Light { get; private set; } = Color.white;

        /// <summary>Light the figure with its room's light (`RoomDef.Light`); parts added later come in unlit.</summary>
        public void SetLight(Color c)
        {
            c = new Color(Mathf.Max(c.r, 0.05f), Mathf.Max(c.g, 0.05f), Mathf.Max(c.b, 0.05f), 1);
            foreach (var r in Renderers)
            {
                if (r == null || r.name == "shadow") continue;
                var k = r.color;
                r.color = new Color(k.r / Light.r * c.r, k.g / Light.g * c.g, k.b / Light.b * c.b, k.a);
            }
            Light = c;
        }

        /// <summary>A room's light as a colour (white when the room has none).</summary>
        public static Color LightOf(Rules.RoomDef room) => room?.Light is long hex ? Design.Hex(hex) : Color.white;

        /// <summary>
        /// Let the picture bend on soft bones (breathing, weight shift, poses; see Bend). Null for placeholder shapes, or
        /// while the testing switch `Bend.On` is off.
        /// </summary>
        public Bend EnableBend()
        {
            if (Bend != null || !Bend.On || !hasArt || IsDoll) return Bend;
            Bend = gameObject.AddComponent<Bend>();
            var parts = new List<SpriteRenderer>();
            foreach (var r in Renderers)
                if (r != null && r.transform.parent == art && r.name != "shadow") parts.Add(r);
            var bodies = new HashSet<SpriteRenderer> { Body };
            if (standing != null) bodies.Add(standing.Body);
            foreach (var p in poses.Values) bodies.Add(p.Body);
            Bend.Init(art, DrawnHeight, DrawnWidth, bodies, parts, held);
            return Bend;
        }

        /// <summary>The art (body and weapons) without the shadow, for bobbing and lunges.</summary>
        public Transform ArtRoot => art;
    }
}
