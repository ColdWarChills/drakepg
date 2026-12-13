using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Drakepg.Rules;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Playables;

namespace Drakepg.EditorTools
{
    /// <summary>
    /// The hero as a pinned paper doll in a real fight (test only, 2026-11-29). A kit (kitRoot/doll.json + one folder of
    /// piece pictures per kit: kitRoot/a/hips.png ...) is put together at its pins; each piece is a stiff picture turned
    /// about its pin so its pin->tip axis follows a bone of the Dragon Crashers mannequin (Assets/Test2D/dc, on the
    /// designer's PC only), which runs hidden and plays the sample's own clips (knight idle and attack, the witch's attack
    /// for spells). Bone lengths are the kit's; the middle of the feet follows the mannequin's (scaled by leg length); the lowest point of the
    /// feet stays on the ground line of today's hero. Nothing is stretched and no pose is typed.
    /// The doll is drawn (GL quads, no camera) into a texture that stands in for the hero's ready-stance picture, so the
    /// game's own hero renderer and its effects (hit flash, tint, afterimages) draw it; the game's sword is made clear.
    /// `gear`: which kit each slot wears ("helm:b gloves:b boots:b"); <c>Wear(slot, kit)</c> swaps one while it runs.
    /// `stance` "own" (default, needs kitRoot/pose.json: his standing pose measured from his picked picture): hips, legs and
    /// feet stand in that pose and take only the clip's change from the clip's own standing pose (an idle's at IdleShare);
    /// each foot goes where the mannequin's foot goes from its standing place (scaled), the hips sit halfway between what
    /// the two feet ask (lower if a leg can't reach) and each knee is solved from hip and foot (knee forward, never backward); the
    /// doll is scaled so his standing height is today's hero's. "clip": the clips' own stance as before.
    /// <c>Sheet(kitRoot, outPng)</c> (edit mode, no play run): stills of the clips' key frames, to check pins and sides.
    /// <c>Run(kitRoot, outDir)</c>: enters play mode, stands a few seconds while helm, gloves and boots change from kit a
    /// to the gear given one by one, then plays LookTest's seeded fight, recorded as outDir/f0000.jpg... with
    /// outDir/track.csv; afterwards the art, the save, the cheats and play mode are as they were. Wait for
    /// "drakepg doll test: all done" in the log.
    /// Uses only core Unity types and reflection: the sample and the 2D Animation package may be missing on a checkout.
    /// </summary>
    [InitializeOnLoad]
    public static class DollTest
    {
        const string Dc = "Assets/Test2D/dc/";
        const string PrefabPath = Dc + "Art/Characters/_Prefabs/PV_Character_Knight.prefab";
        static readonly string[] ClipPaths =
        {
            Dc + "Animations/Characters/AnimClips/Knight/Anim_Character_Knight_Idle.anim",
            Dc + "Animations/Characters/AnimClips/Knight/Anim_Character_Knight_Attack.anim",
            Dc + "Animations/Characters/AnimClips/Witch/Anim_Character_Witch_Attack.anim",
            Dc + "Animations/Characters/AnimClips/Witch/Anim_Character_Witch_Idle.anim",
            Dc + "Animations/Characters/AnimClips/Wolfman/Anim_Character_Wolfman_Idle.anim",
            Dc + "Animations/Characters/AnimClips/Shared_Bipeds/Anim_Character_Bipedal_GetHit.anim",
            Dc + "Animations/Characters/AnimClips/Shared_Bipeds/Anim_Character_Bipedal_Die.anim",
            Dc + "Animations/Characters/AnimClips/Shared_Bipeds/Anim_Character_Bipedal_Run.anim",
        };
        const int Idle = 0, Attack = 1, Cast = 2, WitchIdle = 3, WolfIdle = 4, Hit = 5, Die = 6, RunClip = 7;
        /// <summary>"knight", "witch", "wolfman": an idle clip by name.</summary>
        static int IdleOf(string name) => name == "witch" ? WitchIdle : name == "wolfman" ? WolfIdle : Idle;
        /// <summary>The far arm's source: every clip holds the mannequin's left arm as a shield or staff hand (held out
        /// forward), so the far arm takes a free arm's curves instead: the near (sword-side) arm of an idle clip, bent the
        /// natural way, sampled on a second hidden mannequin and carried by the main one's chest. "witch" (default: standing,
        /// the hand hangs at the front of the hip; in a blow it trails back as a counterweight), "wolfman" (standing turned
        /// to the picked pose's far arm), or "" for the clip's own left arm.</summary>
        static int ArmOf(string name) => name == "witch" ? WitchIdle : name == "wolfman" ? WolfIdle : -1;
        /// <summary>The constant turns at the shoulder each source gets (degrees, + = forward), one while he stands (idle,
        /// cast, hit) and one through a blow, eased from one to the other over the raise and back over the recovery's end
        /// (ArmW). As it comes, the wolfman's arm hangs straight behind the torso, unseen.</summary>
        static (float stand, float attack) TurnsOf(string name)
        {
            var t = name == "wolfman" ? (StandTurn, -25f) : name == "witch" ? (20f, -51f) : (0f, 0f);
            return (float.IsNaN(FarTurnStand) ? t.Item1 : FarTurnStand, float.IsNaN(FarTurnAttack) ? t.Item2 : FarTurnAttack);
        }
        /// <summary>The wolfman curve's standing turn: its idle's middle then matches the far arm of the picked standing pose
        /// (art/tests/doll/check/pose.json: upper arm hanging about 5 degrees forward of the chest's line).</summary>
        const float StandTurn = 60f;
        /// <summary>Overrides for TurnsOf (NaN = each source's own); edit mode only (a play run's domain reload resets them).</summary>
        public static float FarTurnStand = float.NaN, FarTurnAttack = float.NaN;

        /// <summary>How far the far arm has gone over to its attack turn at this clip time: eased in over the raise, held
        /// through the strike, eased out over the last part of the recovery; 0 for every other clip.</summary>
        static float ArmW(Puppet pu, int clip, float t)
        {
            if (clip != Attack) return 0;
            if (t < pu.RaiseEnd) return Mathf.SmoothStep(0, 1, t / pu.RaiseEnd);
            var len = pu.Clips[Attack].length;
            var outFrom = pu.Contact + (len - pu.Contact) * 0.45f;
            return t <= outFrom ? 1 : 1 - Mathf.SmoothStep(0, 1, (t - outFrom) / (len - outFrom));
        }

        /// <summary>Ways to keep the raised sword arm off the face: "remap" (the default since 2026-12-03, his "fix the
        /// layering": the whole sword arm turned back about the shoulder while raised, toward RaiseAim where it clears the
        /// face, and drawn in front of the head; the head goes over it only while it still crosses the face, as
        /// DollPose.CrossesFace decides), "head" (the clip's own raise, the head over the arm while it crosses the face;
        /// job 1's way, which hid the upper arm behind the head in the held wind-up), "behind" (the sword arm drawn behind
        /// head and chest while it crosses the face), "" none.</summary>
        public const string DefaultRaiseFix = "remap";
        /// <summary>"remap": from a raise of RaiseFrom (degrees from hanging, 90 forward, 180 straight up along the chest)
        /// to RaiseTop the arm eases onto the aim, RaiseAim at a clip raise of RaiseMid, moving RaiseKeep as much as the
        /// clip does around it (so the held wind-up keeps a little of its sway). 185 clears the face in the attack's hold.</summary>
        const float RaiseFrom = 95, RaiseTop = 130, RaiseAim = 187, RaiseMid = 155, RaiseKeep = 0.3f;
        /// <summary>The far arm's near-arm counterpart (its curve source).</summary>
        static readonly Dictionary<string, string> FarFrom = new Dictionary<string, string>
        {
            ["arm_far_upper"] = "arm_near_upper", ["arm_far_lower"] = "arm_near_lower", ["hand_far"] = "hand_near",
        };
        const string SaveKey = "drakepg.save";
        const string HeroName = "DollTest";
        const string QueueKey = "drakepg.dolltest.queue";
        const string RestoreKey = "drakepg.dolltest.restore";
        const string EnteredKey = "drakepg.dolltest.entered";
        const string HeroArt = "char_hero_scale_mail";
        const BindingFlags Statics = BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        /// <summary>Which bone (and its child joint) each piece's axis follows; no child: the bone's own axis.
        /// The mannequin's right side (its sword arm) drives our near side.</summary>
        static readonly Dictionary<string, (string bone, string child)> Drivers = new Dictionary<string, (string, string)>
        {
            ["hips"] = ("pelvis", "abdomen"), ["chest"] = ("abdomen", "neck"), ["head"] = ("head", null),
            ["arm_near_upper"] = ("arm_R", "forearm_R"), ["arm_near_lower"] = ("forearm_R", "hand_R"), ["hand_near"] = ("hand_R", null),
            ["sword"] = ("weapon_slot_R", null),
            ["arm_far_upper"] = ("arm_L", "forearm_L"), ["arm_far_lower"] = ("forearm_L", "hand_L"), ["hand_far"] = ("hand_L", null),
            ["leg_near_upper"] = ("thigh_R", "calf_R"), ["leg_near_lower"] = ("calf_R", "foot_01_R"), ["foot_near"] = ("foot_01_R", "foot_R_effector"),
            ["leg_far_upper"] = ("thigh_L", "calf_L"), ["leg_far_lower"] = ("calf_L", "foot_01_L"), ["foot_far"] = ("foot_01_L", "foot_L_effector"),
        };
        static readonly string[] Feet = { "foot_near", "foot_far", "leg_near_lower", "leg_far_lower" };
        static readonly HashSet<string> NearArm = new HashSet<string> { "arm_near_upper", "arm_near_lower", "hand_near", "sword" };

        /// <summary>The pieces that stand in his own standing pose (kitRoot/pose.json, measured from his picked picture)
        /// with only the clip's change from its own standing pose laid on top. Arms, chest, head and feet keep the clip's.</summary>
        static readonly HashSet<string> StancePieces = new HashSet<string> { "hips", "leg_near_upper", "leg_near_lower", "leg_far_upper", "leg_far_lower", "foot_near", "foot_far" };
        /// <summary>An idle's change to the legs is laid on at this share (the knight's idle is a deep knee bounce: at full
        /// size his front knee would swing about 30 degrees); an idle never moves the feet.</summary>
        public static float IdleShare = 0.15f;
        static bool IsLoop(int clip) => clip == Idle || clip == WitchIdle || clip == WolfIdle;
        /// <summary>Both legs: near = the mannequin's right (its sword side), far = its left.</summary>
        static readonly (string thigh, string shin, string foot, string ankle, string toe)[] Legs =
        {
            ("leg_near_upper", "leg_near_lower", "foot_near", "foot_01_R", "foot_R_effector"),
            ("leg_far_upper", "leg_far_lower", "foot_far", "foot_01_L", "foot_L_effector"),
        };
        /// <summary>The least knee bend (degrees, knee forward): a knee never bends backward.</summary>
        const float MinBend = 2;
        /// <summary>"own": his standing pose under the clips' motion (needs kitRoot/pose.json); "clip": the clips' own stance.</summary>
        public const string DefaultStance = "own";

        static bool running;
        public static bool Busy => running || SessionState.GetString(QueueKey, "") != "" || SessionState.GetString(RestoreKey, "") != "";
        /// <summary>The last line of what the doll did (for polling from the MCP).</summary>
        public static string Status { get; private set; } = "";

        [Serializable]
        class Job
        {
            public string kitRoot, outDir, gear, steps, monster, later, idle, farArm, raiseFix, stance;
            public int fps, width, seed;
            public float swapSeconds;
            public bool flat;
        }

        static DollTest()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        // ====================================================================================================
        // The kit
        // ====================================================================================================

        [Serializable] class KitJson { public float[] sheet; public float scale = 1; public PieceJson[] pieces; }
        [Serializable] class PieceJson { public string name, parent, slot; public float[] box, pin, tip, at; public int order; }

        class Piece
        {
            public string Name, Slot;
            public Piece Parent;
            public Vector2 Size, Pin, Tip, At;   // picture px, y down
            public int Order;
            public float Rest;                   // the pin->tip axis in the picture, degrees, y up
            public readonly Dictionary<string, Texture2D> Tex = new Dictionary<string, Texture2D>();
            public readonly List<Vector2> Hull = new List<Vector2>();   // opaque outline, picture px from the pin, y up
            // the solve
            public Vector2 P;                    // pin, doll px (y up)
            public float Angle;
        }

        class Kit
        {
            public string Root;
            public float Scale;
            public readonly List<Piece> Pieces = new List<Piece>();   // parents first
            public readonly List<Piece> Draw = new List<Piece>();     // by order
            public readonly List<string> Kits = new List<string>();
            public readonly Dictionary<string, string> Gear = new Dictionary<string, string>();
            /// <summary>His standing pose: each piece's turn from the sheet (degrees, y up), from kitRoot/pose.json; empty if none.</summary>
            public readonly Dictionary<string, float> Stand = new Dictionary<string, float>();
            public Piece this[string name] => Pieces.Find(p => p.Name == name);

            public string Wear(string slot) => Gear.TryGetValue(slot, out var k) && Kits.Contains(k) ? k : Kits[0];
        }

        static Kit LoadKit(string root)
        {
            var json = Path.Combine(root, "doll.json");
            if (!File.Exists(json)) throw new Exception("no kit: " + json + " is missing");
            var data = JsonUtility.FromJson<KitJson>(File.ReadAllText(json));
            var kit = new Kit { Root = root, Scale = data.scale > 0 ? data.scale : 1 };
            foreach (var dir in Directory.GetDirectories(root))
                if (File.Exists(Path.Combine(dir, "hips.png"))) kit.Kits.Add(Path.GetFileName(dir));
            kit.Kits.Sort();
            if (kit.Kits.Count == 0) throw new Exception("no kit folders (with hips.png) under " + root);
            var byName = new Dictionary<string, Piece>();
            foreach (var j in data.pieces)
            {
                var p = new Piece
                {
                    Name = j.name, Slot = j.slot ?? "none", Order = j.order,
                    Size = new Vector2(j.box[2], j.box[3]), Pin = V(j.pin), Tip = V(j.tip), At = j.at != null && j.at.Length == 2 ? V(j.at) : Vector2.zero,
                };
                p.Rest = Mathf.Atan2(-(p.Tip.y - p.Pin.y), p.Tip.x - p.Pin.x) * Mathf.Rad2Deg;
                byName[p.Name] = p;
            }
            foreach (var j in data.pieces)
                if (!string.IsNullOrEmpty(j.parent))
                {
                    if (!byName.TryGetValue(j.parent, out var par)) throw new Exception($"{j.name}: no parent piece {j.parent}");
                    byName[j.name].Parent = par;
                }
            foreach (var name in Drivers.Keys) if (!byName.ContainsKey(name)) throw new Exception("the kit has no piece " + name);
            foreach (var name in byName.Keys) if (!Drivers.ContainsKey(name)) throw new Exception("no mannequin bones drive the piece " + name);
            // parents first
            var done = new HashSet<Piece>();
            while (done.Count < byName.Count)
            {
                var before = done.Count;
                foreach (var p in byName.Values)
                    if (!done.Contains(p) && (p.Parent == null || done.Contains(p.Parent))) { kit.Pieces.Add(p); done.Add(p); }
                if (done.Count == before) throw new Exception("the pieces' parents make a loop");
            }
            kit.Draw.AddRange(kit.Pieces);
            kit.Draw.Sort((a, b) => a.Order.CompareTo(b.Order));
            foreach (var p in kit.Pieces)
            {
                var hull = new List<Vector2>();
                foreach (var k in kit.Kits)
                {
                    var path = Path.Combine(root, k, p.Name + ".png");
                    if (!File.Exists(path)) throw new Exception("missing " + path);
                    var tex = LoadPiece(path, p.Name + "_" + k);
                    if (tex.width != (int)p.Size.x || tex.height != (int)p.Size.y)
                        Debug.LogWarning($"drakepg doll test: {k}/{p.Name}.png is {tex.width}x{tex.height}, doll.json says {p.Size.x}x{p.Size.y}; drawn at the json's size");
                    p.Tex[k] = tex;
                    Outline(tex, p, hull);
                }
                p.Hull.AddRange(ConvexHull(hull));
            }
            // his standing pose: {"pose": {"hips": {"pin": [x, y], "ang": radians, y down so clockwise}, ...}}
            var pose = Path.Combine(root, "pose.json");
            if (File.Exists(pose))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(pose),
                    @"""(\w+)""\s*:\s*\{[^{}]*?""ang""\s*:\s*(-?[0-9.]+(?:[eE][-+]?[0-9]+)?)"))
                    if (byName.ContainsKey(m.Groups[1].Value))
                        kit.Stand[m.Groups[1].Value] = -float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture) * Mathf.Rad2Deg;
            return kit;
        }

        static Vector2 V(float[] a) => new Vector2(a[0], a[1]);

        static readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();

        static Texture2D LoadPiece(string path, string name)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!tex.LoadImage(File.ReadAllBytes(path), false)) throw new Exception("can't read " + path);
            var px = tex.GetPixels32();
            Bleed(px, tex.width, tex.height);
            tex.SetPixels32(px);
            tex.name = name;
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.anisoLevel = 2;
            tex.Apply(true, false);
            made.Add(tex);
            return tex;
        }

        /// <summary>Each opaque row's two ends, in picture px from the pin (y up), for the outline.</summary>
        static void Outline(Texture2D tex, Piece p, List<Vector2> into)
        {
            var px = tex.GetPixels32(0);
            int w = tex.width, h = tex.height;
            float sx = p.Size.x / w, sy = p.Size.y / h;
            for (int row = 0; row < h; row++)
            {
                int l = -1, r = -1;
                for (int x = 0; x < w; x++) if (px[row * w + x].a > 60) { if (l < 0) l = x; r = x; }
                if (l < 0) continue;
                float yDown = (h - row - 0.5f) * sy;
                foreach (var x in new[] { l, r + 1 })
                    into.Add(new Vector2(x * sx - p.Pin.x, p.Pin.y - yDown));
            }
        }

        static List<Vector2> ConvexHull(List<Vector2> pts)
        {
            pts.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            if (pts.Count < 3) return new List<Vector2>(pts);
            var h = new List<Vector2>();
            Func<Vector2, Vector2, Vector2, float> cross = (o, a, b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);
            for (int pass = 0; pass < 2; pass++)
            {
                var start = h.Count;
                for (int i = 0; i < pts.Count; i++)
                {
                    var q = pass == 0 ? pts[i] : pts[pts.Count - 1 - i];
                    while (h.Count >= start + 2 && cross(h[h.Count - 2], h[h.Count - 1], q) <= 0) h.RemoveAt(h.Count - 1);
                    h.Add(q);
                }
                h.RemoveAt(h.Count - 1);
            }
            return h;
        }

        /// <summary>Clear pixels take the colour of their opaque neighbours (LookTest's), so filtering shows no dark fringe.</summary>
        static void Bleed(Color32[] px, int w, int h)
        {
            var known = new bool[px.Length];
            for (int i = 0; i < px.Length; i++) known[i] = px[i].a > 0;
            var next = new List<int>();
            for (int pass = 0; pass < 8; pass++)
            {
                next.Clear();
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var i = y * w + x;
                    if (known[i]) continue;
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        var j = yy * w + xx;
                        if (!known[j]) continue;
                        r += px[j].r; g += px[j].g; b += px[j].b; n++;
                    }
                    if (n == 0) continue;
                    px[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                    next.Add(i);
                }
                if (next.Count == 0) break;
                foreach (var i in next) known[i] = true;
            }
        }

        // ====================================================================================================
        // The puppeteer: the mannequin, hidden, playing the sample's clips
        // ====================================================================================================

        class Puppet
        {
            public GameObject Go;
            Component ik;
            MethodInfo solveIk;
            public AnimationClip[] Clips;
            PlayableGraph graph;
            AnimationMixerPlayable mixer;
            AnimationClipPlayable[] plays;
            readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
            /// <summary>Every bone as the prefab stands (a clip that doesn't key a bone leaves it here, as the mixer does).</summary>
            readonly List<(Transform t, Vector3 p, Quaternion r, Vector3 s)> bind = new List<(Transform, Vector3, Quaternion, Vector3)>();
            // from the clips
            public float LegUnits, Ground0, FeetMid0;
            public float RaiseEnd, HoldEnd, Contact;   // attack clip times
            /// <summary>Each foot bone's angle in the prefab's own standing pose, where its drawn soles lie flat: the
            /// foot bone (ankle to toe effector) runs 5-18 degrees below level there, our foot pictures' pin to tip 31.</summary>
            public readonly Dictionary<string, float> FootFlat = new Dictionary<string, float>();

            public static string Missing()
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) return "the Dragon Crashers sample is missing (" + PrefabPath + "); the doll needs it as its puppeteer";
                foreach (var c in ClipPaths) if (AssetDatabase.LoadAssetAtPath<AnimationClip>(c) == null) return "the sample's clip is missing: " + c;
                return null;
            }

            public static Puppet Make(UnityEngine.SceneManagement.Scene? preview)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                var pu = new Puppet();
                pu.Go = preview.HasValue ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, preview.Value) : UnityEngine.Object.Instantiate(prefab);
                pu.Go.name = "doll puppeteer (hidden)";
                pu.Go.transform.position = preview.HasValue ? Vector3.zero : new Vector3(-5000, -5000, 0);
                foreach (var r in pu.Go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                foreach (var b in pu.Go.GetComponentsInChildren<Behaviour>(true)) if (b != null && b.GetType().Name == "SpriteSkin") b.enabled = false;
                pu.ik = pu.Go.GetComponent("IKManager2D");
                pu.solveIk = pu.ik?.GetType().GetMethod("UpdateManager", Any);
                if (pu.solveIk == null) { pu.Destroy(); throw new Exception("the mannequin's limb solvers (IKManager2D.UpdateManager, 2D Animation package) are missing"); }
                // the bones only: the drawings beside them share names ("head", "neck")
                var rootBone = pu.Go.transform.Find("root");
                if (rootBone == null) { pu.Destroy(); throw new Exception("the mannequin has no root bone"); }
                foreach (var t in rootBone.GetComponentsInChildren<Transform>(true))
                {
                    if (!pu.bones.ContainsKey(t.name)) pu.bones[t.name] = t;
                    pu.bind.Add((t, t.localPosition, t.localRotation, t.localScale));
                }
                foreach (var d in Drivers.Values)
                {
                    if (!pu.bones.ContainsKey(d.bone)) { pu.Destroy(); throw new Exception("the mannequin has no bone " + d.bone); }
                    if (d.child != null && !pu.bones.ContainsKey(d.child)) { pu.Destroy(); throw new Exception("the mannequin has no bone " + d.child); }
                }
                // the feet as the prefab stands them (its own foot drawings flat on the ground): our feet lie flat there
                foreach (var f in new[] { "foot_near", "foot_far" }) pu.FootFlat[f] = pu.Angle(f);
                pu.Clips = new AnimationClip[ClipPaths.Length];
                for (int i = 0; i < ClipPaths.Length; i++) pu.Clips[i] = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPaths[i]);
                var animator = pu.Go.GetComponent<Animator>();
                animator.runtimeAnimatorController = null;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (!preview.HasValue)
                {
                    pu.graph = PlayableGraph.Create("doll puppeteer");
                    pu.graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var output = AnimationPlayableOutput.Create(pu.graph, "doll", animator);
                    pu.mixer = AnimationMixerPlayable.Create(pu.graph, pu.Clips.Length);
                    pu.plays = new AnimationClipPlayable[pu.Clips.Length];
                    for (int i = 0; i < pu.Clips.Length; i++)
                    {
                        pu.plays[i] = AnimationClipPlayable.Create(pu.graph, pu.Clips[i]);
                        pu.plays[i].SetApplyFootIK(false);
                        pu.graph.Connect(pu.plays[i], 0, pu.mixer, i);
                    }
                    output.SetSourcePlayable(pu.mixer);
                }
                pu.Measure();
                return pu;
            }

            public Transform this[string name] => bones[name];

            /// <summary>One clip at a time (Sample: no graph, works in a preview scene).</summary>
            public void Sample(int clip, float t)
            {
                if (graph.IsValid()) { var w = new float[Clips.Length]; var ts = new float[Clips.Length]; w[clip] = 1; ts[clip] = t; Mix(w, ts); return; }
                // back to the prefab's pose first: SampleAnimation writes only the bones a clip keys (the get-hit keys
                // few), so the cell before would show through
                foreach (var b in bind) { b.t.localPosition = b.p; b.t.localRotation = b.r; b.t.localScale = b.s; }
                Clips[clip].SampleAnimation(Go, Mathf.Clamp(t, 0, Clips[clip].length));
                solveIk.Invoke(ik, null);
            }

            public bool CanMix => graph.IsValid();

            /// <summary>The clips mixed by weight at these times, the limb solvers run.</summary>
            public void Mix(float[] weights, float[] times)
            {
                for (int i = 0; i < Clips.Length; i++)
                {
                    plays[i].SetTime(Mathf.Clamp(times[i], 0, Clips[i].length));
                    mixer.SetInputWeight(i, weights[i]);
                }
                graph.Evaluate(0);
                solveIk.Invoke(ik, null);
            }

            public float Angle(string piece)
            {
                var (b, c) = Drivers[piece];
                var d = c != null ? bones[c].position - bones[b].position : bones[b].right;
                return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            }

            /// <summary>The middle of the feet's extent (ankles and toe tips), x from the mannequin's origin.</summary>
            public float FeetMid
            {
                get
                {
                    float a = float.MaxValue, b = float.MinValue;
                    foreach (var n in new[] { "foot_01_R", "foot_R_effector", "foot_01_L", "foot_L_effector" })
                    {
                        var x = bones[n].position.x;
                        a = Mathf.Min(a, x); b = Mathf.Max(b, x);
                    }
                    return (a + b) / 2 - Go.transform.position.x;
                }
            }
            public float LowestFoot => Mathf.Min(Mathf.Min(bones["foot_01_R"].position.y, bones["foot_R_effector"].position.y),
                Mathf.Min(bones["foot_01_L"].position.y, bones["foot_L_effector"].position.y)) - Go.transform.position.y;

            /// <summary>Lengths, the idle stance, and the attack's beats (raise, held up, contact), read off the clips.</summary>
            void Measure()
            {
                Sample(Idle, 0);
                LegUnits = (bones["calf_R"].position - bones["thigh_R"].position).magnitude + (bones["foot_01_R"].position - bones["calf_R"].position).magnitude;
                Ground0 = LowestFoot;
                FeetMid0 = FeetMid;
                var clip = Clips[Attack];
                int n = Mathf.RoundToInt(clip.length * 60);
                var hand = new Vector3[n + 1];
                for (int f = 0; f <= n; f++) { Sample(Attack, f / 60f); hand[f] = bones["hand_R"].position; }
                float top = float.MinValue; int topF = 0;
                for (int f = 0; f <= n; f++) if (hand[f].y > top) { top = hand[f].y; topF = f; }
                float low = hand[0].y;
                float high = low + (top - low) * 0.9f;
                int raise = 0; while (raise < n && hand[raise].y < high) raise++;
                int hold = topF; while (hold < n && hand[hold + 1].y >= high) hold++;
                float fastest = 0; int fastF = hold;
                for (int f = hold; f < n; f++) { var s = (hand[f + 1] - hand[f]).magnitude; if (s > fastest) { fastest = s; fastF = f; } }
                int contact = fastF; while (contact < n && (hand[contact + 1] - hand[contact]).magnitude > fastest * 0.3f) contact++;
                RaiseEnd = raise / 60f;
                HoldEnd = hold / 60f;
                Contact = (contact + 1) / 60f;
                MeasureRefs();
            }

            /// <summary>Each clip's own standing pose, which the stance's changes are taken from: an idle's average over
            /// its loop, a move's first frame (moves start and end standing).</summary>
            public class Ref
            {
                public readonly Dictionary<string, float> Ang = new Dictionary<string, float>();
                public readonly Vector2[] Toe = new Vector2[2];
                public readonly float[] Low = new float[2];
                public Vector2 Pelvis;
            }
            public Ref[] Refs;

            void MeasureRefs()
            {
                Refs = new Ref[Clips.Length];
                for (int c = 0; c < Clips.Length; c++)
                {
                    var loop = IsLoop(c);
                    var n = loop ? Mathf.Max(1, Mathf.RoundToInt(Clips[c].length * 60)) : 1;
                    var sum = new Dictionary<string, Vector2>();
                    var r = new Ref();
                    for (int f = 0; f < n; f++)
                    {
                        Sample(c, f / 60f);
                        foreach (var name in StancePieces)
                        {
                            var a = Angle(name) * Mathf.Deg2Rad;
                            sum[name] = (sum.TryGetValue(name, out var v) ? v : Vector2.zero) + new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        }
                        for (int i = 0; i < 2; i++) { r.Toe[i] += Toe(i) / n; r.Low[i] += Low(i) / n; }
                        r.Pelvis += Pelvis / n;
                    }
                    foreach (var kv in sum) r.Ang[kv.Key] = Mathf.Atan2(kv.Value.y, kv.Value.x) * Mathf.Rad2Deg;
                    Refs[c] = r;
                }
            }

            /// <summary>The pelvis bone (the hips' joint), from the mannequin's origin.</summary>
            public Vector2 Pelvis => bones["pelvis"].position - Go.transform.position;
            /// <summary>A foot's toe (its limb solver's target), from the mannequin's origin.</summary>
            public Vector2 Toe(int leg) => bones[Legs[leg].toe].position - Go.transform.position;
            /// <summary>A foot's lowest point (ankle or toe), from the mannequin's origin.</summary>
            public float Low(int leg) => Mathf.Min(bones[Legs[leg].ankle].position.y, bones[Legs[leg].toe].position.y) - Go.transform.position.y;

            public void Destroy()
            {
                if (graph.IsValid()) graph.Destroy();
                if (Go != null) UnityEngine.Object.DestroyImmediate(Go);
            }
        }

        // ====================================================================================================
        // The doll: solve and draw
        // ====================================================================================================

        class Doll
        {
            public Kit Kit;
            public Puppet Pu;
            public Puppet Arm;          // the far arm's source (a second hidden mannequin), or null: the clip's own left arm
            public int ArmClip = -1;
            public float TurnStand, TurnAttack, ArmW;   // its constant turns at the shoulder (TurnsOf) and how far to the attack's
            public string RaiseFix = "";
            public bool HeadOver;       // the sword arm crosses the face: the head is drawn again over it (DollPose.CrossesFace); the attack clip's raise goes 95, 122, 128 degrees over f34-f36, back from 161 to 43 in the one-frame strike

            /// <summary>The near upper arm's raise from hanging along the chest (0) through forward (90) to straight up (180).</summary>
            public float NearRaise()
            {
                var r = Mathf.DeltaAngle(Pu.Angle("chest") + 180, Pu.Angle("arm_near_upper"));
                return r < -90 ? r + 360 : r;
            }

            /// <summary>Whether the head goes over the sword arm, from the placed pieces (after Place), as the game decides.</summary>
            public void UpdateHeadOver()
            {
                var head = Kit["head"];
                if (head == null) { HeadOver = false; return; }
                var grow = HeadOver ? DollPose.FaceKeep : 0;
                var over = false;
                for (int j = 0; j < DollPose.ArmNames.Length && !over; j++)
                {
                    var p = Kit[DollPose.ArmNames[j]];
                    if (p != null) over = DollPose.CrossesFace(p.P, p.Angle, p.Pin, p.Tip, DollPose.ArmHalf[j], head.P, head.Angle, head.Pin, S, grow);
                }
                HeadOver = over;
            }
            public float Dens;         // texels per canvas px (the game's hero picture is 960 canvas px tall)
            public float Unit;          // texels per mannequin unit (by leg length)
            public Vector2 Target;      // where the feet stand: x = the two feet's middle, y = the ground, texels in the doll texture
            public int W, H;
            public RenderTexture Pre, Out;
            public Texture2D Live;
            public Material PieceMat, ResolveMat;
            public float MaxOver;       // how far a piece ever went past the texture's edge (texels)
            public int OverFrames;

            float S => Kit.Scale * Dens;   // texels per sheet px

            /// <summary>His own standing pose under the clips' motion (Kit.Stand), or the clips' own stance.</summary>
            public bool Stance;
            /// <summary>The clips' weights now: their standing references blend by them (one clip: OneHot).</summary>
            public float[] RefW;
            /// <summary>His toes in his standing pose, texels from the feet spot (set by InitStance).</summary>
            readonly Vector2[] standToe = new Vector2[2];
            /// <summary>His hips' pin in his standing pose, texels from the feet spot.</summary>
            Vector2 standHip;
            /// <summary>Each boot's lowest point in his standing pose, texels above the ground line (one boot may stand a
            /// little higher in the picture than the other).</summary>
            public readonly float[] StandLow = new float[2];
            /// <summary>Per leg now: how far the clip lifts that foot (texels), where its ankle must be.</summary>
            public readonly float[] Lift = new float[2];
            public readonly Vector2[] Need = new Vector2[2];
            public float Drop;          // how far the hips went down so both planted feet reach (texels)

            public void OneHot(int clip)
            {
                if (RefW == null || RefW.Length != Pu.Clips.Length) RefW = new float[Pu.Clips.Length];
                for (int i = 0; i < RefW.Length; i++) RefW[i] = i == clip ? 1 : 0;
            }

            /// <summary>The clips' times now (DriveDoll); with two clips mixed, each is sampled alone for its own change.</summary>
            public float[] Times;
            // the stance's change now (Changes): leg angles, toes' x, the feet's lift, the pelvis, and how much of it is moves
            readonly Dictionary<string, float> chAng = new Dictionary<string, float>();
            readonly float[] chToeX = new float[2], chLow = new float[2];
            Vector2 chPelvis;
            float movesW;

            /// <summary>
            /// The stance's change now: each clip with weight, alone, against its own standing pose, a move's in full and an
            /// idle's at IdleShare for the legs and not at all for the feet and hips, mixed by the clips' weights. (Mixing
            /// the poses first and taking the change after let an idle's own sway in at a move's share while a move blended
            /// into it: the front knee straightened 20 degrees for four frames after each flinch.)
            /// </summary>
            void Changes()
            {
                int n = 0; float tw = 0;
                for (int i = 0; i < RefW.Length; i++) if (RefW[i] > 0) { n++; tw += RefW[i]; }
                var alone = n > 1 && Times != null && Pu.CanMix;
                var one = alone ? new float[RefW.Length] : null;
                chAng.Clear();
                foreach (var name in StancePieces) chAng[name] = 0;
                chPelvis = Vector2.zero; movesW = 0;
                for (int k = 0; k < 2; k++) { chToeX[k] = 0; chLow[k] = 0; }
                for (int i = 0; i < RefW.Length; i++)
                {
                    if (RefW[i] <= 0) continue;
                    if (alone) { System.Array.Clear(one, 0, one.Length); one[i] = 1; Pu.Mix(one, Times); }
                    var w = RefW[i] / tw;
                    float legs = IsLoop(i) ? IdleShare : 1, feet = IsLoop(i) ? 0 : 1;
                    var r = Pu.Refs[i];
                    foreach (var name in StancePieces) chAng[name] += w * legs * Mathf.DeltaAngle(r.Ang[name], Pu.Angle(name));
                    for (int k = 0; k < 2; k++)
                    {
                        chToeX[k] += w * feet * (Pu.Toe(k).x - r.Toe[k].x);
                        chLow[k] += w * feet * (Pu.Low(k) - r.Low[k]);
                    }
                    chPelvis += w * feet * (Pu.Pelvis - r.Pelvis);
                    movesW += w * feet;
                }
                // back to the mixed pose for everything above the hips
                if (alone) Pu.Mix(RefW, Times);
            }

            /// <summary>Every piece's pin and angle for the mannequin's pose now (hips pin at the origin).</summary>
            public void SolveRel()
            {
                // the "remap" raise turns the whole sword arm (upper arm, forearm, hand, sword) as one, so the elbow keeps its bend
                float nearExtra = 0;
                if (RaiseFix == "remap")
                {
                    var r = NearRaise();
                    var s = Mathf.Clamp01((r - RaiseFrom) / (RaiseTop - RaiseFrom));
                    // eased onto the aim; never turned forward (a raise already past the aim stays as the clip has it)
                    nearExtra = Mathf.Max(0, s * s * (3 - 2 * s) * (RaiseAim + (r - RaiseMid) * RaiseKeep - r));
                }
                if (Stance) Changes();
                foreach (var p in Kit.Pieces)
                {
                    if (Stance && StancePieces.Contains(p.Name))
                    {
                        // his standing pose + the clip's change from its own standing pose
                        p.Angle = Kit.Stand[p.Name] + chAng[p.Name];
                        // a knee never bends backward: the shin at least MinBend behind the thigh
                        if (p.Name.StartsWith("leg_") && p.Name.EndsWith("_lower"))
                        {
                            var q0 = p.Parent;
                            var bend = Mathf.DeltaAngle(q0.Angle + Axis(q0), p.Angle + Axis(p));
                            if (bend > -MinBend) p.Angle += -MinBend - bend;
                        }
                    }
                    else
                    {
                        // the far arm: the free arm's curve, kept on the main mannequin's chest (its turn relative to the chest)
                        float world;
                        if (Arm != null && FarFrom.TryGetValue(p.Name, out var src))
                            world = Arm.Angle(src) + Pu.Angle("chest") - Arm.Angle("chest") + Mathf.Lerp(TurnStand, TurnAttack, ArmW);
                        else world = Pu.Angle(p.Name) + (NearArm.Contains(p.Name) ? nearExtra : 0);
                        // a foot turns from flat by as much as the mannequin's foot turns from its own flat stance
                        p.Angle = world - (Pu.FootFlat.TryGetValue(p.Name, out var flatAt) ? flatAt : p.Rest);
                    }
                    Hang(p);
                }
            }

            /// <summary>A piece's pin from its parent's (pin and angle).</summary>
            void Hang(Piece p)
            {
                if (p.Parent == null) { p.P = Vector2.zero; return; }
                var q = p.Parent;
                p.P = q.P + Rot(new Vector2(p.At.x - q.Pin.x, -(p.At.y - q.Pin.y)) * S, q.Angle);
            }

            /// <summary>The direction (degrees, y up, as drawn on the sheet) from a piece's pin to where its child hangs,
            /// or to its tip if it has none.</summary>
            Vector2 Bone(Piece p)
            {
                foreach (var l in Legs)
                {
                    var child = p.Name == l.thigh ? Kit[l.shin] : p.Name == l.shin ? Kit[l.foot] : null;
                    if (child != null) return new Vector2(child.At.x - p.Pin.x, -(child.At.y - p.Pin.y));
                }
                return new Vector2(p.Tip.x - p.Pin.x, -(p.Tip.y - p.Pin.y));
            }
            float Axis(Piece p) { var b = Bone(p); return Mathf.Atan2(b.y, b.x) * Mathf.Rad2Deg; }

            /// <summary>The rest pose (each piece as stored, as it hangs on the standing doll).</summary>
            public void SolveRest()
            {
                foreach (var p in Kit.Pieces) { p.Angle = 0; Hang(p); }
            }

            /// <summary>His standing pose (pose.json), hips pin at the origin.</summary>
            public void SolveStand()
            {
                foreach (var p in Kit.Pieces) { p.Angle = Kit.Stand.TryGetValue(p.Name, out var a) ? a : 0; Hang(p); }
            }

            /// <summary>His standing pose with the feet on the spot (lowest point on Target.y, the feet's middle on Target.x).</summary>
            public void PlaceStand()
            {
                SolveStand();
                var low = Lowest(out var mid);
                foreach (var p in Kit.Pieces) p.P += new Vector2(Target.x - mid, Target.y - low);
            }

            /// <summary>His toes where his standing pose has them (from the feet spot); call with the final scale.</summary>
            public void InitStance()
            {
                var keep = Target;
                Target = Vector2.zero;
                PlaceStand();
                standHip = Kit["hips"].P;
                for (int i = 0; i < 2; i++)
                {
                    var foot = Kit[Legs[i].foot];
                    standToe[i] = ToeAt(foot);
                    StandLow[i] = foot.P.y + LowBelowPin(foot);
                }
                Target = keep;
            }

            /// <summary>A foot's toe (its pin-to-tip end) where it is now.</summary>
            Vector2 ToeAt(Piece foot) => foot.P + Rot(new Vector2(foot.Tip.x - foot.Pin.x, -(foot.Tip.y - foot.Pin.y)) * S, foot.Angle);

            /// <summary>The lowest point of a piece's outline below its pin, at its angle now (texels, y up, negative).</summary>
            float LowBelowPin(Piece p)
            {
                var low = float.MaxValue;
                foreach (var h in p.Hull) low = Mathf.Min(low, Rot(h * S, p.Angle).y);
                return low;
            }

            /// <summary>The thigh and shin of a leg turned so its ankle (the foot's pin) lands on `at`, the knee forward;
            /// out of reach: the leg straight toward it. Two stiff pieces, plain geometry.</summary>
            void Reach(int leg, Vector2 at)
            {
                Piece th = Kit[Legs[leg].thigh], sh = Kit[Legs[leg].shin], ft = Kit[Legs[leg].foot];
                Vector2 b1 = Bone(th) * S, b2 = Bone(sh) * S;
                float l1 = b1.magnitude, l2 = b2.magnitude;
                var d = at - th.P;
                var dist = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.01f, l1 + l2 - 0.01f);
                var baseA = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                var a = Mathf.Acos(Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist), -1, 1)) * Mathf.Rad2Deg;
                // knee forward (+x for a hero facing right): the thigh turned counterclockwise from the hip-to-ankle line
                var straight = d.magnitude > l1 + l2 - 0.01f;
                var thighDir = straight ? baseA : baseA + a;
                var knee = th.P + l1 * new Vector2(Mathf.Cos(thighDir * Mathf.Deg2Rad), Mathf.Sin(thighDir * Mathf.Deg2Rad));
                var toAnkle = at - knee;
                var shinDir = straight ? thighDir : Mathf.Atan2(toAnkle.y, toAnkle.x) * Mathf.Rad2Deg;
                th.Angle = thighDir - Mathf.Atan2(b1.y, b1.x) * Mathf.Rad2Deg;
                sh.Angle = shinDir - Mathf.Atan2(b2.y, b2.x) * Mathf.Rad2Deg;
                Hang(sh);
                Hang(ft);
            }

            /// <summary>
            /// The stance's feet: each foot goes where the mannequin's foot goes from its own standing place (scaled), its
            /// lowest point on the ground plus what the clip lifts it; the hips go halfway between what each foot asks, down
            /// if a leg can't reach; then each knee is solved from hip and foot.
            /// </summary>
            void PlaceStance()
            {
                SolveRel();
                var ask = new Vector2[2];
                for (int i = 0; i < 2; i++)
                {
                    var foot = Kit[Legs[i].foot];
                    Lift[i] = Mathf.Max(0, chLow[i] * Unit);
                    var toe = Target.x + standToe[i].x + chToeX[i] * Unit;
                    var tip = ToeAt(foot) - foot.P;
                    Need[i] = new Vector2(toe - tip.x, Target.y + StandLow[i] + Lift[i] - LowBelowPin(foot));
                    ask[i] = Need[i] - foot.P;
                }
                // the hips: standing, halfway between what each foot asks of the legs' turned angles; in a move, where the
                // mannequin's own pelvis goes from its standing place (scaled), a smooth path its animator drew (from the
                // legs' angles a lunge sank 250 texels and jumped 100 in a frame where a foot landed)
                var askOff = (ask[0] + ask[1]) / 2;
                var pelvisOff = movesW > 0 ? Target + standHip + chPelvis / movesW * Unit - Kit["hips"].P : askOff;
                var off = Vector2.Lerp(askOff, pelvisOff, movesW);
                // the hips down until both legs reach their feet with the knee a little bent (a lifted foot too: the clip
                // puts it where the mannequin's own leg reaches)
                Drop = 0;
                for (int i = 0; i < 2; i++)
                {
                    Piece th = Kit[Legs[i].thigh], sh = Kit[Legs[i].shin];
                    var reach = (Bone(th).magnitude + Bone(sh).magnitude) * S * Mathf.Cos(MinBend * 0.5f * Mathf.Deg2Rad);
                    var hip = th.P + off;
                    float dx = Need[i].x - hip.x, dy = Need[i].y - hip.y;
                    if (dx * dx + dy * dy > reach * reach) Drop = Mathf.Max(Drop, -dy - Mathf.Sqrt(Mathf.Max(0, reach * reach - dx * dx)));
                }
                off.y -= Drop;
                foreach (var p in Kit.Pieces) p.P += off;
                for (int i = 0; i < 2; i++) Reach(i, Need[i]);
            }

            /// <summary>For logs: knee bends (degrees, negative = knee forward), the feet's spread (ankle to ankle, texels),
            /// each foot's lowest point against the ground plus its lift, the toes against where they should be, the height (the
            /// outline box without the sword: a raised arm counts), the hips' pin from the feet spot.</summary>
            public string Stats()
            {
                var s = new System.Text.StringBuilder();
                for (int i = 0; i < 2; i++)
                {
                    Piece th = Kit[Legs[i].thigh], sh = Kit[Legs[i].shin], ft = Kit[Legs[i].foot];
                    s.Append(i == 0 ? "near" : "far").Append($" bend {Mathf.DeltaAngle(th.Angle + Axis(th), sh.Angle + Axis(sh)):0.0}"
                        + $" foot {ft.Angle:0.0} low {ft.P.y + LowBelowPin(ft) - Target.y - Lift[i]:0.0} (stands {StandLow[i]:0.0}, lift {Lift[i]:0.0}) ank-need {(ft.P - Need[i]).magnitude:0.0}; ");
                }
                var b = Bounds(true);
                var hp = Kit["hips"].P - Target;
                s.Append($"spread {Kit[Legs[1].foot].P.x - Kit[Legs[0].foot].P.x:0} height {b.height:0} drop {Drop:0} hip {hp.x:0},{hp.y:0}");
                return s.ToString();
            }

            /// <summary>The same numbers for track.csv (StanceCsvHeader); ankles in texels from the feet spot.</summary>
            public string Csv()
            {
                var s = new System.Text.StringBuilder();
                for (int i = 0; i < 2; i++)
                {
                    Piece th = Kit[Legs[i].thigh], sh = Kit[Legs[i].shin], ft = Kit[Legs[i].foot];
                    s.Append($"{Mathf.DeltaAngle(th.Angle + Axis(th), sh.Angle + Axis(sh)):0.0},{ft.Angle:0.0},{ft.P.y + LowBelowPin(ft) - Target.y - Lift[i]:0.0},{Lift[i]:0.0},"
                        + $"{ft.P.x - Target.x:0.0},{ft.P.y - Target.y:0.0},{(ft.P - Need[i]).magnitude:0.0},");
                }
                var hp = Kit["hips"].P - Target;
                s.Append($"{Kit[Legs[1].foot].P.x - Kit[Legs[0].foot].P.x:0.0},{Bounds(true).height:0.0},{Drop:0.0},{hp.x:0.0},{hp.y:0.0}");
                return s.ToString();
            }

            /// <summary>The far arm's source clip at this time (looped).</summary>
            public void SampleArm(float t)
            {
                if (Arm != null) Arm.Sample(ArmClip, Mathf.Repeat(t, Arm.Clips[ArmClip].length));
            }

            public Vector2 Point(Piece p, Vector2 hullPt) => p.P + Rot(hullPt * S, p.Angle);

            /// <summary>The lowest point of the feet and lower legs, and the middle of the two feet (their outlines' extent).</summary>
            public float Lowest(out float midX)
            {
                float low = float.MaxValue, x0 = float.MaxValue, x1 = float.MinValue;
                foreach (var name in Feet)
                {
                    var p = Kit[name];
                    foreach (var h in p.Hull)
                    {
                        var q = Point(p, h);
                        if (q.y < low) low = q.y;
                        if (name.StartsWith("foot")) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); }
                    }
                }
                midX = (x0 + x1) / 2;
                return low;
            }

            /// <summary>
            /// The pose now, moved so the feet stand on Target: the middle of the doll's feet follows the middle of the
            /// mannequin's (scaled), so planted feet stay put as far as our leg lengths allow; hops are kept.
            /// </summary>
            public void Place()
            {
                if (Stance) { PlaceStance(); return; }
                SolveRel();
                var low = Lowest(out var mid);
                var gap = Mathf.Max(0, Pu.LowestFoot - Pu.Ground0) * Unit;
                var off = new Vector2(Target.x + (Pu.FeetMid - Pu.FeetMid0) * Unit - mid, Target.y + gap - low);
                foreach (var p in Kit.Pieces) p.P += off;
            }

            /// <summary>The doll's outline box now (texels); `body`: without the sword.</summary>
            public Rect Bounds(bool body = false)
            {
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var p in Kit.Pieces)
                    if (!body || p.Name != "sword")
                    foreach (var h in p.Hull)
                    {
                        var q = Point(p, h);
                        x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y);
                    }
                return Rect.MinMaxRect(x0, y0, x1, y1);
            }

            public void CheckEdges()
            {
                var b = Bounds();
                var over = Mathf.Max(Mathf.Max(-b.xMin, b.xMax - W), Mathf.Max(-b.yMin, b.yMax - H));
                if (over > 0.5f) { OverFrames++; MaxOver = Mathf.Max(MaxOver, over); }
            }

            /// <summary>The pieces, in draw order, into Out (straight alpha, edges bled, mips), then into Live.</summary>
            public void Render(float extraAlpha = 0, Texture under = null, Rect underRect = default, Rect underUv = default)
            {
                var prev = RenderTexture.active;
                Graphics.SetRenderTarget(Pre);
                GL.Clear(true, true, new Color(0, 0, 0, 0));
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, W, 0, H);
                if (under != null)
                {
                    PieceMat.mainTexture = under;
                    PieceMat.SetFloat("_Alpha", extraAlpha);
                    PieceMat.SetPass(0);
                    Quad(underRect.xMin, underRect.yMin, underRect.xMax, underRect.yMax, Vector2.zero, 0, underUv);
                }
                PieceMat.SetFloat("_Alpha", 1);
                float s = S;
                void Draw(Piece p, float cut = 1)
                {
                    // cut < 1: only the top part of the picture (from that fraction of its height up)
                    PieceMat.mainTexture = p.Tex[Kit.Wear(p.Slot)];
                    PieceMat.SetPass(0);
                    float y0 = -(p.Size.y - p.Pin.y) * s, y1 = p.Pin.y * s;
                    var from = 1 - cut;
                    Quad(-p.Pin.x * s, Mathf.Lerp(y0, y1, from), (p.Size.x - p.Pin.x) * s, y1, p.P, p.Angle, new Rect(0, from, 1, cut));
                }
                var raisedArm = HeadOver && RaiseFix == "behind";
                var head = Kit["head"];
                foreach (var p in Kit.Draw)
                {
                    if (raisedArm && NearArm.Contains(p.Name)) continue;
                    // behind: the raised arm and its sword go in just under the head (and so under the chest too)
                    if (raisedArm && p == head) foreach (var q in Kit.Draw) if (NearArm.Contains(q.Name)) Draw(q);
                    Draw(p);
                }
                // head: drawn again over the sword arm across his face, from its neck pin up (the neck stays tucked under the chest)
                if (HeadOver && (RaiseFix == "head" || RaiseFix == "remap") && head != null) Draw(head, head.Pin.y / head.Size.y);
                GL.PopMatrix();
                Graphics.SetRenderTarget(Out);
                GL.Clear(true, true, new Color(0, 0, 0, 0));
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, W, 0, H);
                ResolveMat.mainTexture = Pre;
                ResolveMat.SetPass(0);
                Quad(0, 0, W, H, Vector2.zero, 0, new Rect(0, 0, 1, 1));
                GL.PopMatrix();
                RenderTexture.active = prev;
                Out.GenerateMips();
                if (Live != null)
                {
                    if ((SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.RTToTexture) != 0) Graphics.CopyTexture(Out, Live);
                    else
                    {
                        RenderTexture.active = Out;
                        Live.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                        Live.Apply(true);
                        RenderTexture.active = prev;
                    }
                }
            }

            static void Quad(float x0, float y0, float x1, float y1, Vector2 at, float deg, Rect uv)
            {
                GL.Begin(GL.QUADS);
                var c = new[] { new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1), new Vector2(x1, y0) };
                var u = new[] { new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin) };
                for (int i = 0; i < 4; i++)
                {
                    var q = at + Rot(c[i], deg);
                    GL.TexCoord2(u[i].x, u[i].y);
                    GL.Vertex3(q.x, q.y, 0);
                }
                GL.End();
            }

            public void Destroy()
            {
                Pu?.Destroy();
                Arm?.Destroy();
                foreach (var r in new[] { Pre, Out }) if (r != null) { r.Release(); UnityEngine.Object.DestroyImmediate(r); }
            }
        }

        static Vector2 Rot(Vector2 v, float deg)
        {
            var r = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        const string PieceShader = @"Shader ""Hidden/Drakepg/DollPiece"" {
Properties { _MainTex (""t"", 2D) = ""white"" {} _Alpha (""a"", Float) = 1 }
SubShader { Pass { ZTest Always ZWrite Off Cull Off Blend One OneMinusSrcAlpha
CGPROGRAM
#pragma vertex v
#pragma fragment f
#include ""UnityCG.cginc""
sampler2D _MainTex; float _Alpha;
struct a2v { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
v2f v(a2v i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv; return o; }
float4 f(v2f i) : SV_Target { float4 c = tex2D(_MainTex, i.uv); c.a *= _Alpha; c.rgb *= c.a; return c; }
ENDCG } } }";

        // premultiplied in, straight alpha out; a clear pixel takes its neighbours' colour (no dark fringe when filtered)
        const string ResolveShader = @"Shader ""Hidden/Drakepg/DollResolve"" {
Properties { _MainTex (""t"", 2D) = ""white"" {} }
SubShader { Pass { ZTest Always ZWrite Off Cull Off Blend Off
CGPROGRAM
#pragma vertex v
#pragma fragment f
#include ""UnityCG.cginc""
sampler2D _MainTex; float4 _MainTex_TexelSize;
struct a2v { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
v2f v(a2v i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv; return o; }
float4 f(v2f i) : SV_Target {
  float4 c = tex2D(_MainTex, i.uv);
  if (c.a > 0.02) return float4(c.rgb / c.a, c.a);
  float4 s = c;
  [unroll] for (int y = -2; y <= 2; y++) [unroll] for (int x = -2; x <= 2; x++)
    s += tex2D(_MainTex, i.uv + float2(x, y) * 2 * _MainTex_TexelSize.xy);
  return s.a > 0.0001 ? float4(s.rgb / s.a, c.a) : float4(0, 0, 0, 0);
}
ENDCG } } }";

        static Material shaderMatPiece, shaderMatResolve;

        static void Materials(Doll d)
        {
            // made again when a cached material lost its shader (after a play run it can be Unity's error shader: all magenta)
            if (shaderMatPiece == null || shaderMatResolve == null || !shaderMatPiece.shader.isSupported || !shaderMatResolve.shader.isSupported
                || shaderMatPiece.shader.name != "Hidden/Drakepg/DollPiece" || shaderMatResolve.shader.name != "Hidden/Drakepg/DollResolve")
            {
                var s1 = ShaderUtil.CreateShaderAsset(PieceShader, true);
                var s2 = ShaderUtil.CreateShaderAsset(ResolveShader, true);
                if (s1 == null || s2 == null || !s1.isSupported || !s2.isSupported) throw new Exception("the doll's drawing shaders did not compile");
                shaderMatPiece = new Material(s1) { hideFlags = HideFlags.DontSave };
                shaderMatResolve = new Material(s2) { hideFlags = HideFlags.DontSave };
            }
            d.PieceMat = shaderMatPiece;
            d.ResolveMat = shaderMatResolve;
        }

        static RenderTexture Rt(int w, int h, bool mips)
        {
            var desc = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, 0) { useMipMap = mips, autoGenerateMips = false, sRGB = false };
            var rt = new RenderTexture(desc) { filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            rt.Create();
            return rt;
        }

        /// <summary>
        /// The doll's texture size from the clips' whole sweep (every frame of idle, attack and cast), plus a margin; Target
        /// = where the feet stand in it. `feetX`/`groundY`: the game picture's feet middle and ground row (texels) and
        /// `pivot`: its pivot, so the returned pivot stands the doll where today's hero stands.
        /// </summary>
        static Doll Build(Kit kit, Puppet pu, Puppet arm, int armClip, (float stand, float attack) turns, string raiseFix, float dens, string stance, float todayHeight, out string note)
        {
            var d = new Doll { Kit = kit, Pu = pu, Arm = armClip >= 0 ? arm : null, ArmClip = armClip, TurnStand = turns.stand, TurnAttack = turns.attack, RaiseFix = raiseFix ?? "", Dens = dens };
            if (d.Arm == null) arm?.Destroy();
            var stanceNote = "the clips' own stance";
            if ((stance ?? DefaultStance) == "own")
            {
                foreach (var n in StancePieces)
                    if (!kit.Stand.ContainsKey(n)) throw new Exception($"stance \"own\": {Path.Combine(kit.Root, "pose.json")} is missing or has no {n}");
                d.Stance = true;
                // his standing height = today's hero's: the scale from the standing pose's height without the sword
                if (todayHeight > 0)
                {
                    d.SolveStand();
                    var was = kit.Scale;
                    kit.Scale *= todayHeight / d.Bounds(true).height;
                    stanceNote = $"his own standing pose under the clips' motion, scale {was:0.###} -> {kit.Scale:0.###} for a standing height of {todayHeight:0} texels (today's hero)";
                }
                else stanceNote = "his own standing pose under the clips' motion (no height to match: scale kept)";
            }
            var ourLeg = 0f;
            foreach (var n in new[] { "leg_near_upper", "leg_near_lower" })
            {
                var p = kit[n];
                ourLeg += (p.Tip - p.Pin).magnitude * kit.Scale * dens;
            }
            d.Unit = ourLeg / pu.LegUnits;
            if (d.Stance) d.InitStance();
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int c = 0; c < pu.Clips.Length; c++)
            {
                var n = Mathf.RoundToInt(pu.Clips[c].length * 60);
                d.OneHot(c);
                for (int f = 0; f <= n; f += 2)
                {
                    pu.Sample(c, f / 60f);
                    d.SampleArm(f / 60f);
                    d.Target = Vector2.zero;
                    // the far arm at both its turns (any clip can blend with a blow's)
                    for (int w = 0; w < 2; w++)
                    {
                        d.ArmW = w;
                        d.Place();
                        var b = d.Bounds();
                        x0 = Mathf.Min(x0, b.xMin); x1 = Mathf.Max(x1, b.xMax); y0 = Mathf.Min(y0, b.yMin); y1 = Mathf.Max(y1, b.yMax);
                    }
                }
            }
            d.ArmW = 0;
            var m = 24 * dens;
            d.W = Mathf.CeilToInt(x1 - x0 + 2 * m);
            d.H = Mathf.CeilToInt(y1 - y0 + 2 * m);
            d.Target = new Vector2(-x0 + m, -y0 + m);
            note = $"doll texture {d.W}x{d.H} (sweep x {x0:0}..{x1:0}, y {y0:0}..{y1:0} texels around the feet), {dens:0.###} texels per canvas px, "
                + $"{d.Unit:0.#} texels per mannequin unit; attack beats: raised by {pu.RaiseEnd:0.000} s, held to {pu.HoldEnd:0.000} s, contact {pu.Contact:0.000} s of {pu.Clips[Attack].length:0.000} s; stance: {stanceNote}";
            if (d.W > 4096 || d.H > 4096) throw new Exception("the doll texture would be over 4096 px: " + note);
            Materials(d);
            d.Pre = Rt(d.W, d.H, false);
            d.Out = Rt(d.W, d.H, true);
            return d;
        }

        // ====================================================================================================
        // Edit mode: a sheet of stills
        // ====================================================================================================

        /// <summary>
        /// Stills of the doll (no play run): its rest pose over today's ready-stance picture, idle, the attack's key frames
        /// and the cast's, side by side on one png, each with its ground line. `gear` as in Run (default: kit a). A cell is
        /// `rest` or `clip:seconds` with clip one of idle (the knight's), witch, wolfman (their idles), attack, cast, hit;
        /// the far arm's source is sampled at the same seconds. `perRow`: cells per row (0: one row). `clear`: a see-through
        /// background with no cell border or ground line (to stand the doll in a picture; use `stand:alone` or a clip cell).
        /// </summary>
        public static string Sheet(string kitRoot, string outPng, string gear = "", string frames = "rest idle:0 idle:0.6 attack:0 attack:0.13 attack:0.3 attack:0.47 attack:0.52 attack:0.57 attack:0.62 attack:0.8 cast:0.45",
            string farArm = "witch", int perRow = 0, string raiseFix = DefaultRaiseFix, string stance = DefaultStance, bool clear = false)
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var missing = Puppet.Missing();
            if (missing != null) return missing;
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            Doll d = null;
            Kit kit = null;
            Texture2D sheet = null, grab = null;
            try
            {
                kit = LoadKit(kitRoot);
                SetGear(kit, gear);
                var pu = Puppet.Make(scene);
                var armClip = ArmOf(farArm);
                var arm = armClip >= 0 ? Puppet.Make(scene) : null;
                var ready = Resources.Load<Sprite>("Art/" + HeroArt + "_sword_ready");
                var dens = ready != null ? ready.rect.height / 960f : 1;
                var todayH = 0;
                if (ready != null) { FeetOf(ready, out var bottom, out var top); todayH = top - bottom + 1; }
                string note;
                try { d = Build(kit, pu, arm, armClip, TurnsOf(farArm), raiseFix, dens, stance, todayH, out note); }
                catch { pu.Destroy(); arm?.Destroy(); throw; }
                var cells = frames.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var cols = perRow > 0 ? Mathf.Min(perRow, cells.Length) : cells.Length;
                var rows = (cells.Length + cols - 1) / cols;
                sheet = new Texture2D(d.W * cols, d.H * rows, TextureFormat.RGBA32, false);
                var white = new Color32[sheet.width * sheet.height];
                for (int i = 0; i < white.Length; i++) white[i] = clear ? new Color32(0, 0, 0, 0) : new Color32(255, 255, 255, 255);
                sheet.SetPixels32(white);
                grab = new Texture2D(d.W, d.H, TextureFormat.RGBA32, false);
                var feetLog = new System.Text.StringBuilder();
                var armLog = new System.Text.StringBuilder();
                var stanceLog = new System.Text.StringBuilder();
                Rect readyRect = default, readyUv = default;
                Texture readyTex = null;
                if (ready != null)
                {
                    // today's picture placed by its own feet (measured) on the doll's feet spot
                    var feet = FeetOf(ready, out _);
                    readyTex = ready.texture;
                    var o = ready.rect;
                    readyRect = new Rect(d.Target.x - feet.x, d.Target.y - feet.y, o.width, o.height);
                    readyUv = new Rect(o.x / readyTex.width, o.y / readyTex.height, o.width / readyTex.width, o.height / readyTex.height);
                }
                for (int i = 0; i < cells.Length; i++)
                {
                    var spec = cells[i].Split(':');
                    // every cell starts with the head under the arm (a rest or stand cell after a frame with the arm across the face drew it over)
                    d.HeadOver = false;
                    if (spec[0] == "rest" || spec[0] == "stand")
                    {
                        // rest: the pieces as stored; stand: his standing pose (pose.json); both over today's picture
                        if (spec[0] == "stand") d.PlaceStand();
                        else
                        {
                            d.SolveRest();
                            var low = d.Lowest(out var mid);
                            foreach (var p in kit.Pieces) p.P += new Vector2(d.Target.x - mid, d.Target.y - low);
                        }
                        d.Render(spec.Length > 1 && spec[1] == "alone" ? 0 : 0.45f, readyTex, readyRect, readyUv);
                        stanceLog.Append($" {cells[i]}: height {d.Bounds(true).height:0}, spread {kit["foot_far"].P.x - kit["foot_near"].P.x:0};");
                    }
                    else
                    {
                        var clip = spec[0] == "attack" ? Attack : spec[0] == "cast" ? Cast : spec[0] == "hit" ? Hit : IdleOf(spec[0]);
                        var t = spec.Length > 1 ? float.Parse(spec[1], System.Globalization.CultureInfo.InvariantCulture) : 0;
                        pu.Sample(clip, t);
                        d.SampleArm(t);
                        d.ArmW = ArmW(pu, clip, t);
                        d.OneHot(clip);
                        d.Place();
                        d.UpdateHeadOver();
                        d.Render();
                        stanceLog.Append($"\n {cells[i]}: " + (d.Stance ? d.Stats() : $"height {d.Bounds(true).height:0}"));
                        // planted feet: the doll's ankles against the mannequin's (scaled), from the feet spot
                        float kn = (pu["foot_01_R"].position.x - pu.Go.transform.position.x - pu.FeetMid0) * d.Unit;
                        float kf = (pu["foot_01_L"].position.x - pu.Go.transform.position.x - pu.FeetMid0) * d.Unit;
                        feetLog.Append($" {cells[i]} near {kit["foot_near"].P.x - d.Target.x:0} (m {kn:0}) far {kit["foot_far"].P.x - d.Target.x:0} (m {kf:0});");
                        // the far arm in the chest's frame: x forward (across the chest), y up along it, texels from the shoulder
                        Piece ch = kit["chest"], up = kit["arm_far_upper"], lo = kit["arm_far_lower"], hd = kit["hand_far"];
                        var axis = ch.Angle + ch.Rest;
                        Vector2 E = Rot(lo.P - up.P, -axis + 90), Hd = Rot(hd.P - up.P, -axis + 90);
                        armLog.Append($" {cells[i]} up {up.Angle + up.Rest - axis:0} bend {Mathf.DeltaAngle(up.Angle + up.Rest, lo.Angle + lo.Rest):0} elbow ({E.x:0},{E.y:0}) wrist ({Hd.x:0},{Hd.y:0}) feet turned {kit["foot_near"].Angle:0}/{kit["foot_far"].Angle:0} shins {kit["leg_near_lower"].Angle:0}/{kit["leg_far_lower"].Angle:0};");
                    }
                    RenderTexture.active = d.Out;
                    grab.ReadPixels(new Rect(0, 0, d.W, d.H), 0, 0);
                    grab.Apply();
                    RenderTexture.active = null;
                    var px = grab.GetPixels32();
                    var dst = sheet.GetPixels32();
                    int cx = (i % cols) * d.W, cy = (rows - 1 - i / cols) * d.H;
                    for (int y = 0; y < d.H; y++)
                    for (int x = 0; x < d.W; x++)
                    {
                        var s = px[y * d.W + x];
                        var j = (cy + y) * sheet.width + cx + x;
                        if (clear) { dst[j] = s; continue; }
                        var a = s.a / 255f;
                        var bg = (x == 0 || y == 0 || x == d.W - 1 || y == d.H - 1) ? new Color32(200, 60, 60, 255)
                            : Mathf.Abs(y - d.Target.y) < 1.5f ? new Color32(120, 180, 120, 255) : dst[j];
                        dst[j] = new Color32((byte)(s.r * a + bg.r * (1 - a)), (byte)(s.g * a + bg.g * (1 - a)), (byte)(s.b * a + bg.b * (1 - a)), 255);
                    }
                    sheet.SetPixels32(dst);
                }
                sheet.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPng)));
                File.WriteAllBytes(outPng, sheet.EncodeToPNG());
                return $"sheet {outPng}: {cells.Length} cells of {d.W}x{d.H} ({string.Join(" ", cells)}); today's picture under the rest cell: "
                    + (readyTex != null ? $"yes, {todayH} texels tall" : "no (not found)") + "; " + note + "\nankles x (texels):" + feetLog + "\nfar arm (chest frame, texels; up = upper arm vs the chest's axis):" + armLog
                    + "\nstance:" + stanceLog;
            }
            catch (Exception e) { Debug.LogException(e); return "sheet failed: " + e.GetType().Name + ": " + e.Message + " at " + e.StackTrace?.Split('\n')[0]; }
            finally
            {
                if (sheet != null) UnityEngine.Object.DestroyImmediate(sheet);
                if (grab != null) UnityEngine.Object.DestroyImmediate(grab);
                d?.Destroy();
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                ForgetKit();
            }
        }

        // ====================================================================================================
        // The bake: the game's own move file (job 2 of docs/WEEK_PLAN_2026-11-30.md)
        // ====================================================================================================

        /// <summary>The moves the game plays, from which clip, and whether they loop.</summary>
        static readonly (string name, int clip, bool loop)[] BakeMoves =
        {
            ("idle", Idle, true), ("attack", Attack, false), ("cast", Cast, false), ("hit", Hit, false), ("die", Die, false), ("run", RunClip, true),
        };

        public const string MotionFile = "Assets/Resources/DollMotion/doll.json";

        /// <summary>
        /// Edit mode, no play run: every move above sampled on the hidden mannequin at `fps` through the test tool's
        /// whole solve (his stance, the feet, the far arm, the raise), and written as the game's move file
        /// (DollMotionFile, `MotionFile` by default, git-ignored): per frame every piece's final angle, the hips' pin
        /// and the far arm's blow share; the far arm's own loop; the beats (attack: raise, hold, contact; cast: wind-up
        /// and release, from the hand's speed); and check frames. Then the game's drawing (World/DollPaint.cs) and the
        /// test tool's draw the check frames from the same piece files and are compared pixel by pixel.
        /// `kitRoot` default: art/tests/doll/v2 of this checkout.
        /// </summary>
        public static string Bake(string kitRoot = null, string outFile = null, int fps = 30, string farArm = "witch", string raiseFix = DefaultRaiseFix, string stance = DefaultStance)
        {
            var baked = BakeFile(kitRoot, outFile, fps, farArm, raiseFix, stance);
            // the game's own moves file: its run in the clips' own stance (DollRun.Swap), so a re-bake never leaves him
            // running in a split (DollRun.Swap bakes again with stance "clip" into a scratch file, which doesn't come here)
            if (baked.StartsWith("baked") && (string.IsNullOrEmpty(outFile) || outFile == MotionFile) && stance != "clip")
                baked += "\nrun: " + DollRun.Swap(kitRoot);
            return baked;
        }

        static string BakeFile(string kitRoot, string outFile, int fps, string farArm, string raiseFix, string stance)
        {
            if (EditorApplication.isPlaying) return "edit mode only";
            var missing = Puppet.Missing();
            if (missing != null) return missing;
            var root = Directory.GetParent(Application.dataPath).Parent.FullName;
            kitRoot = string.IsNullOrEmpty(kitRoot) ? Path.Combine(root, "art", "tests", "doll", "v2") : kitRoot;
            outFile = string.IsNullOrEmpty(outFile) ? MotionFile : outFile;
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            Doll d = null;
            DollPaint paint = null;
            try
            {
                var kit = LoadKit(kitRoot);
                SetGear(kit, "");
                var pu = Puppet.Make(scene);
                var armClip = ArmOf(farArm);
                if (armClip < 0) throw new Exception("the bake needs a far arm source (witch or wolfman)");
                var arm = Puppet.Make(scene);
                var ready = Resources.Load<Sprite>("Art/" + HeroArt + "_sword_ready");
                if (ready == null) throw new Exception("no game art " + HeroArt + "_sword_ready (run scripts/unity_art.py)");
                var dens = ready.rect.height / 960f;
                var feet = FeetOf(ready, out var bottom, out var top);
                string note;
                try { d = Build(kit, pu, arm, armClip, TurnsOf(farArm), raiseFix, dens, stance, top - bottom + 1, out note); }
                catch { pu.Destroy(); arm.Destroy(); throw; }
                var names = new List<string>();
                foreach (var p in kit.Pieces) names.Add(p.Name);
                var file = new DollMotionFile
                {
                    version = 1, fps = fps, scale = kit.Scale * dens, w = d.W, h = d.H, targetX = d.Target.x, targetY = d.Target.y,
                    pivotX = ready.pivot.x - feet.x + d.Target.x, pivotY = ready.pivot.y - feet.y + d.Target.y, ppu = ready.pixelsPerUnit,
                    turnStand = d.TurnStand, turnAttack = d.TurnAttack, pieces = names.ToArray(),
                    source = $"{kitRoot}; Dragon Crashers clips (Unity Companion License); {note}",
                };
                var moves = new List<DollMove>();
                var checks = new List<DollCheck>();
                var log = new System.Text.StringBuilder();
                foreach (var (name, clip, loop) in BakeMoves)
                {
                    var len = pu.Clips[clip].length;
                    var n = Mathf.Max(1, Mathf.RoundToInt(len * fps));
                    var count = loop ? n : n + 1;
                    var frames = new List<float>();
                    d.HeadOver = false;
                    var raisedFrames = 0;
                    for (int f = 0; f < count; f++)
                    {
                        var t = Mathf.Min(len, f / (float)fps);
                        Pose(d, pu, clip, t);
                        if (d.HeadOver) raisedFrames++;
                        var hip = kit["hips"].P - d.Target;
                        frames.Add(hip.x); frames.Add(hip.y); frames.Add(d.ArmW);
                        foreach (var p in kit.Pieces) frames.Add(p.Angle);
                    }
                    var mv = new DollMove { name = name, loop = loop, length = loop ? n / (float)fps : len, frames = frames.ToArray() };
                    if (clip == Attack) { mv.raiseEnd = pu.RaiseEnd; mv.holdEnd = pu.HoldEnd; mv.impact = pu.Contact; }
                    else if (clip == Cast) { var (wind, release) = SpeedBeats(pu, Cast); mv.raiseEnd = mv.holdEnd = wind; mv.impact = release; }
                    moves.Add(mv);
                    log.Append($"\n {name}: {count} frames over {mv.length:0.000} s (clip {len:0.000} s), beats {mv.raiseEnd:0.000}/{mv.holdEnd:0.000}/{mv.impact:0.000}, the head over the sword arm in {raisedFrames}");
                    // check frames: a fresh pose (head under the arm) at five times, as the game's test solves them
                    for (int k = 0; k < 5; k++)
                    {
                        // on whole frames, so the game samples the baked frame itself (between frames it mixes two)
                        var t = Mathf.Min(loop ? count - 1 : Mathf.Floor(len * fps + 1e-4f), Mathf.Round((loop ? mv.length * k / 5f : len * k / 4f) * fps)) / fps;
                        d.HeadOver = false;
                        Pose(d, pu, clip, t);
                        var c = new DollCheck { move = name, t = t, armT = t, p = new float[names.Count * 2], a = new float[names.Count], raised = d.HeadOver };
                        for (int i = 0; i < kit.Pieces.Count; i++)
                        {
                            var q = kit.Pieces[i].P - d.Target;
                            c.p[2 * i] = q.x; c.p[2 * i + 1] = q.y; c.a[i] = kit.Pieces[i].Angle;
                        }
                        checks.Add(c);
                    }
                }
                // the far arm's loop: its three pieces' turns from the chest on the free arm's mannequin
                {
                    var len = arm.Clips[armClip].length;
                    var n = Mathf.Max(1, Mathf.RoundToInt(len * fps));
                    var fr = new float[n * DollRig.FarNames.Length];
                    for (int f = 0; f < n; f++)
                    {
                        arm.Sample(armClip, f / (float)fps);
                        for (int k = 0; k < DollRig.FarNames.Length; k++) fr[f * 3 + k] = arm.Angle(FarFrom[DollRig.FarNames[k]]) - arm.Angle("chest");
                    }
                    file.arm = new DollTrack { length = n / (float)fps, frames = fr };
                }
                file.moves = moves.ToArray();
                file.checks = checks.ToArray();
                var full = Path.GetFullPath(outFile);
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllText(full, JsonUtility.ToJson(file));
                if (outFile.StartsWith("Assets/")) AssetDatabase.ImportAsset(outFile, ImportAssetOptions.ForceUpdate);
                // the game's solve and drawing against the test tool's, at every check frame, from the same piece files
                // the game data (with the doll's pieces), loaded here when the editor hasn't yet
                if (!Db.Loaded || Db.Data.Doll == null) Db.Load(File.ReadAllText("Assets/Resources/Data/game.json"));
                var rig = DollRig.Make(Db.Data.Doll, file, out var why);
                if (rig == null) return $"baked {outFile}, but the game can't read it: {why}" + log;
                // the game's worn extras (the skirt) aren't in the tool's kit: none drawn
                paint = new DollPaint(rig, (k, piece) => (kit[piece]?.Tex[k], new Rect(0, 0, 1, 1)), kit.Kits[0]);
                var pose = new DollPose(rig);
                float worstPin = 0, worstPx = 0; double sumPx = 0; long px = 0; var raisedOff = 0;
                var grab = new Texture2D(d.W, d.H, TextureFormat.RGBA32, false);
                try
                {
                    foreach (var c in checks)
                    {
                        var mv = rig.Move(c.move);
                        pose.HeadOver = false;
                        pose.Solve(mv, c.t, null, 0, 0, c.armT);
                        for (int i = 0; i < rig.Baked; i++) worstPin = Mathf.Max(worstPin, (pose.P[i] - new Vector2(c.p[2 * i], c.p[2 * i + 1])).magnitude);
                        if (pose.HeadOver != c.raised) raisedOff++;
                        paint.Draw(pose);
                        var game = paint.Read();
                        var bm = BakeMoves[Array.FindIndex(BakeMoves, b => b.name == c.move)];
                        d.HeadOver = false;
                        Pose(d, pu, bm.clip, c.t);
                        d.Render();
                        RenderTexture.active = d.Out;
                        grab.ReadPixels(new Rect(0, 0, d.W, d.H), 0, 0);
                        grab.Apply();
                        RenderTexture.active = null;
                        var tool = grab.GetPixels32();
                        for (int j = 0; j < tool.Length; j++)
                        {
                            float e = Mathf.Max(Mathf.Max(Mathf.Abs(tool[j].r - game[j].r), Mathf.Abs(tool[j].g - game[j].g)), Mathf.Max(Mathf.Abs(tool[j].b - game[j].b), Mathf.Abs(tool[j].a - game[j].a)));
                            if (tool[j].a == 0 && game[j].a == 0) continue;
                            worstPx = Mathf.Max(worstPx, e); sumPx += e; px++;
                        }
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(grab); }
                return $"baked {outFile}: {file.moves.Length} moves, {names.Count} pieces, {d.W}x{d.H} texels, feet spot {d.Target.x:0},{d.Target.y:0}, pivot {file.pivotX:0},{file.pivotY:0}, "
                    + $"far arm loop {file.arm.length:0.000} s; {note}{log}\ncheck ({checks.Count} frames): game pins vs tool pins worst {worstPin:0.000} texels, head-over flag differs in {raisedOff}; "
                    + $"pictures: worst channel difference {worstPx:0} of 255, mean {(px > 0 ? sumPx / px : 0):0.000} over {px} drawn pixels";
            }
            catch (Exception e) { Debug.LogException(e); return "bake failed: " + e.GetType().Name + ": " + e.Message + " at " + e.StackTrace?.Split('\n')[0]; }
            finally
            {
                paint?.Dispose();
                d?.Destroy();
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
                ForgetKit();
            }
        }

        /// <summary>One clip at one time through the whole solve (as a sheet cell).</summary>
        static void Pose(Doll d, Puppet pu, int clip, float t)
        {
            pu.Sample(clip, t);
            d.SampleArm(t);
            d.ArmW = ArmW(pu, clip, t);
            d.OneHot(clip);
            d.Place();
            d.UpdateHeadOver();
        }

        /// <summary>A move's wind-up end and its release from the faster hand's speed: the fastest stretch, where it
        /// starts and where it has slowed to 30% again.</summary>
        static (float wind, float release) SpeedBeats(Puppet pu, int clip)
        {
            var len = pu.Clips[clip].length;
            int n = Mathf.RoundToInt(len * 60);
            float bestPeak = 0; int bestF = 0; string bestHand = "hand_R";
            var speeds = new Dictionary<string, float[]>();
            foreach (var hand in new[] { "hand_R", "hand_L" })
            {
                var at = new Vector3[n + 1];
                for (int f = 0; f <= n; f++) { pu.Sample(clip, f / 60f); at[f] = pu[hand].position; }
                var sp = new float[n];
                for (int f = 0; f < n; f++) sp[f] = (at[f + 1] - at[f]).magnitude;
                speeds[hand] = sp;
                for (int f = 0; f < n; f++) if (sp[f] > bestPeak) { bestPeak = sp[f]; bestF = f; bestHand = hand; }
            }
            var s = speeds[bestHand];
            int a = bestF; while (a > 0 && s[a - 1] > bestPeak * 0.3f) a--;
            int b = bestF; while (b < n - 1 && s[b + 1] > bestPeak * 0.3f) b++;
            return (a / 60f, (b + 1) / 60f);
        }

        static void SetGear(Kit kit, string gear)
        {
            kit.Gear.Clear();
            foreach (var part in (gear ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split(':');
                if (kv.Length == 2) kit.Gear[kv[0]] = kv[1];
            }
        }

        static void ForgetKit()
        {
            foreach (var o in made) if (o != null) UnityEngine.Object.DestroyImmediate(o);
            made.Clear();
        }

        static Vector2 FeetOf(Sprite s, out int bottomRow) => FeetOf(s, out bottomRow, out _);

        /// <summary>A sprite's feet: the middle of its lowest opaque rows and that ground row (texels from the rect's
        /// bottom-left); `topRow`: its highest opaque row.</summary>
        static Vector2 FeetOf(Sprite s, out int bottomRow, out int topRow)
        {
            var tex = s.texture;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var r = s.rect;
            var read = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(r.x, r.y, r.width, r.height), 0, 0);
            read.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels32();
            int w = read.width, h = read.height;
            UnityEngine.Object.DestroyImmediate(read);
            bottomRow = 0;
            for (int y = 0; y < h; y++)
            {
                bool any = false;
                for (int x = 0; x < w && !any; x++) any = px[y * w + x].a > 128;
                if (any) { bottomRow = y; break; }
            }
            topRow = bottomRow;
            for (int y = h - 1; y > bottomRow; y--)
            {
                bool any = false;
                for (int x = 0; x < w && !any; x++) any = px[y * w + x].a > 128;
                if (any) { topRow = y; break; }
            }
            // the middle of the opaque extent in a band just above the ground (heel of one boot to toe of the other)
            int x0 = w, x1 = -1;
            var band = Mathf.Max(4, h / 16);   // both soles (one boot stands a little lower)
            for (int y = bottomRow; y < Mathf.Min(h, bottomRow + band); y++)
                for (int x = 0; x < w; x++) if (px[y * w + x].a > 128) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); }
            return new Vector2(x1 >= x0 ? (x0 + x1 + 1) / 2f : w / 2f, bottomRow);
        }

        // ====================================================================================================
        // Play mode: the run
        // ====================================================================================================

        /// <summary>
        /// Plays the doll in a recorded fight. Edit mode only; refuses while playing, compiling, recording or while a
        /// LookTest runs. `gear`: what the doll ends up wearing (the standing part swaps helm, gloves, boots one by one
        /// from the first kit to it, `swapSeconds` apart). `flat` (default): the game's squash and stretch and its bend
        /// (lean, crouch, breath) are held off the hero, as the doll moves itself. `later`: more swaps in a later idle
        /// stretch, "slot:kit@step" (after that step of `steps` has played out, 1-based; no @: after the first), e.g.
        /// "body:b@3"; empty (default): none. `idle`: knight (default), witch or wolfman. `farArm`: the far arm's curve
        /// source (see ArmOf; default witch). `raiseFix`: see DefaultRaiseFix. `stance`: see the class notes (default "own").
        /// The hero's hit reaction plays the sample's GetHit when he flashes from a hit.
        /// </summary>
        public static string Run(string kitRoot, string outDir, string gear = "helm:b gloves:b boots:b", string steps = LookTest.DefaultSteps,
            int fps = 30, int width = 1920, string monster = "hedge_troll", int seed = 1, float swapSeconds = 1f, bool flat = true,
            string later = "", string idle = "knight", string farArm = "witch", string raiseFix = DefaultRaiseFix, string stance = DefaultStance)
        {
            if (EditorApplication.isPlaying) return "refused: the editor is already playing";
            if (EditorApplication.isCompiling) return "refused: the editor is compiling";
            if (LookTest.Busy) return "refused: a look test is running";
            if (Time.captureFramerate != 0) return "refused: something is recording";
            if (Busy) return "refused: a doll test is still running or its save is not back";
            var missing = Puppet.Missing();
            if (missing != null) return "refused: " + missing;
            if (!File.Exists(Path.Combine(kitRoot, "doll.json"))) return "refused: no kit at " + kitRoot;
            var job = new Job
            {
                kitRoot = Path.GetFullPath(kitRoot), outDir = Path.GetFullPath(outDir), gear = gear ?? "", steps = steps, fps = fps, width = width,
                monster = monster, seed = seed, swapSeconds = swapSeconds, flat = flat, later = later ?? "", idle = idle ?? "knight", farArm = farArm ?? "", raiseFix = raiseFix ?? "", stance = stance ?? DefaultStance,
            };
            SessionState.SetString(QueueKey, JsonUtility.ToJson(job));
            SessionState.SetBool(EnteredKey, true);
            Status = "entering play mode";
            EditorApplication.EnterPlaymode();
            return "entering play mode for the doll test";
        }

        /// <summary>While a run plays: the kit worn on a slot from now on ("helm", "body", "gloves", "boots", "weapon").</summary>
        public static string Wear(string slot, string kitName)
        {
            if (doll == null) return "no doll running";
            if (!doll.Kit.Kits.Contains(kitName)) return "no kit " + kitName + " (have " + string.Join(" ", doll.Kit.Kits) + ")";
            doll.Kit.Gear[slot] = kitName;
            return $"{slot} now {kitName}";
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetString(QueueKey, "") != "" && !running) WhenReady();
            if (state == PlayModeStateChange.ExitingPlayMode && (running || SessionState.GetString(QueueKey, "") != ""))
            {
                // stopped mid-run: the recorder's coroutine dies with the scene, so its frame rate is put back here
                recording = false;
                Time.captureFramerate = 0;
                StopDoll();
                ResetArt();
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                if (SessionState.GetString(QueueKey, "") != "")
                {
                    Debug.LogWarning("drakepg doll test: play mode stopped before the run finished");
                    SessionState.EraseString(QueueKey);
                }
                running = false;
                // only after a doll run: the designer's own play sessions are left alone
                if (SessionState.GetBool(EnteredKey, false) || SessionState.GetString(RestoreKey, "") != "") Cheats.God = false;
                RestoreSave("edit mode");
                if (SessionState.GetBool(EnteredKey, false))
                {
                    SessionState.EraseBool(EnteredKey);
                    Status = "all done";
                    Debug.Log("drakepg doll test: all done");
                }
            }
        }

        static void WhenReady()
        {
            var since = EditorApplication.timeSinceStartup;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!EditorApplication.isPlaying) { EditorApplication.update -= tick; return; }
                if (GameRoot.I == null || !Db.Loaded || GameRoot.I.Screen == null)
                {
                    if (EditorApplication.timeSinceStartup - since > 60)
                    {
                        EditorApplication.update -= tick;
                        Debug.LogError("drakepg doll test: the game did not boot in 60 s");
                        SessionState.EraseString(QueueKey);
                        EditorApplication.ExitPlaymode();
                    }
                    return;
                }
                EditorApplication.update -= tick;
                running = true;
                GameRoot.I.StartCoroutine(Loop());
            };
            EditorApplication.update += tick;
        }

        static string failure;

        static IEnumerator Loop()
        {
            var job = JsonUtility.FromJson<Job>(SessionState.GetString(QueueKey, "{}"));
            failure = null;
            string backupNote = null;
            try { backupNote = BackupSave(Parent(job.outDir)); }
            catch (Exception e) { failure = "save backup: " + e.Message; }
            if (failure != null || backupNote == null)
            {
                Debug.LogError("drakepg doll test: NOT STARTED, " + (failure ?? "no backup") + "; the save is untouched");
                SessionState.EraseString(QueueKey);
                running = false;
                EditorApplication.ExitPlaymode();
                yield break;
            }
            Debug.Log($"drakepg doll test: {backupNote}; game view {Screen.width}x{Screen.height}{(Screen.width * 9 != Screen.height * 16 ? " (NOT 16:9, frames are stretched)" : "")}");
            var keepSpeed = Saves.BattleSpeed;
            var body = Guard(Job_(job));
            while (true)
            {
                bool more;
                try { more = body.MoveNext(); }
                catch (Exception e) { failure = e.GetType().Name + ": " + e.Message; Debug.LogException(e); more = false; }
                if (!more) break;
                yield return body.Current;
            }
            recording = false;
            var waitFrom = Time.realtimeSinceStartup;
            while (Time.captureFramerate != 0 && Time.realtimeSinceStartup - waitFrom < 10) yield return null;
            Time.captureFramerate = 0;
            Saves.BattleSpeed = keepSpeed;
            Cheats.God = false;
            if (GameRoot.I.Screen is BattleScreen || GameRoot.I.Screen is ResultScreen)
            {
                Drive.Room("brindlemoor");
                yield return new WaitForSeconds(0.8f);
            }
            var report = doll != null ? $"pieces past the texture's edge on {doll.OverFrames} frames (most {doll.MaxOver:0} texels)" : "";
            StopDoll();
            ResetArt();
            var frames = Directory.Exists(job.outDir) ? Directory.GetFiles(job.outDir, "f*.jpg").Length : 0;
            if (failure != null) Debug.LogError($"drakepg doll test: FAILED: {failure}");
            Debug.Log($"drakepg doll test: done, frames {frames}; {report}");
            GameRoot.I.Go(new TitleScreen(), 0);
            yield return new WaitForSeconds(0.5f);
            RestoreSave("play mode");
            GameRoot.I.Go(new TitleScreen(), 0);
            yield return new WaitForSeconds(0.3f);
            ForgetMade();
            Cheats.God = false;
            SessionState.EraseString(QueueKey);
            running = false;
            EditorApplication.ExitPlaymode();
        }

        static IEnumerator Guard(IEnumerator inner)
        {
            while (true)
            {
                object current;
                try
                {
                    if (!inner.MoveNext()) yield break;
                    current = inner.Current;
                }
                catch (Exception e)
                {
                    failure = e.GetType().Name + ": " + e.Message;
                    Debug.LogException(e);
                    yield break;
                }
                yield return current;
            }
        }

        static string Parent(string dir)
        {
            var p = Path.GetDirectoryName(dir.TrimEnd('/', '\\'));
            return string.IsNullOrEmpty(p) ? dir : p;
        }

        // --- the doll in the game ---

        static Doll doll;
        static Sprite dollSprite;
        static readonly List<UnityEngine.Object> madeRuntime = new List<UnityEngine.Object>();
        static string readyKey;
        // what the fight asks of the doll, and its state
        static string intent;
        static readonly System.Text.StringBuilder track = new System.Text.StringBuilder();
        static string phase = "idle";

        static IEnumerator Job_(Job job)
        {
            Directory.CreateDirectory(job.outDir);
            foreach (var f in Directory.GetFiles(job.outDir, "f*.jpg")) File.Delete(f);
            ResetArt();
            readyKey = HeroArt + "_" + Db.ReadyPose(Db.Item("iron_sword"));
            var note = MakeDoll(job);
            var hidden = Hide(HeroArt + "_", readyKey);
            Drive.NewGame("warrior", 1, HeroName);
            yield return new WaitForSeconds(0.8f);
            var w1 = Drive.Wield("scale_mail");
            var w2 = Drive.Wield("iron_sword");
            var p = Session.Player;
            if (p.Weapon?.Id != "iron_sword" || p.BodyArmor?.Id != "scale_mail") { failure = $"gear: {w1}, {w2}"; yield break; }
            Debug.Log($"drakepg doll test: start; {note}; hidden {hidden} other poses; kits {string.Join(" ", doll.Kit.Kits)}, gear to \"{job.gear}\"; "
                + $"{job.monster}, steps \"{job.steps}\", {job.fps} fps, {job.width} wide, seed {job.seed}, flat {job.flat}");
            var began = Time.realtimeSinceStartup;
            var fight = Fight(job);
            while (true)
            {
                bool more;
                try { more = fight.MoveNext(); }
                catch (Exception e) { failure = "fight: " + e.GetType().Name + ": " + e.Message; Debug.LogException(e); yield break; }
                if (!more) break;
                if (Time.realtimeSinceStartup - began > 600) { failure = "fight: over 10 minutes"; yield break; }
                yield return fight.Current;
            }
            File.WriteAllText(Path.Combine(job.outDir, "track.csv"), "frame,phase,clip,t,hero_x,time_scale,anim_speed,far_elbow_x,far_elbow_y,far_hand_x,far_hand_y,far_bend,gear_hbgsw,arm_w,raised,"
                + StanceCsvHeader + "\n" + track);
        }

        /// <summary>The kit, the hidden mannequin, the doll's texture and its sprite on the ready-stance key; the game's sword made clear.</summary>
        static string MakeDoll(Job job)
        {
            StopDoll();
            var kit = LoadKit(job.kitRoot);
            var original = Art.Get(readyKey);
            if (original == null) throw new Exception("no game art " + readyKey);
            var pu = Puppet.Make(null);
            var armClip = ArmOf(job.farArm);
            var arm = armClip >= 0 ? Puppet.Make(null) : null;
            var dens = original.rect.height / 960f;
            var feet = FeetOf(original, out var bottom, out var top);
            string note;
            try { doll = Build(kit, pu, arm, armClip, TurnsOf(job.farArm), job.raiseFix, dens, string.IsNullOrEmpty(job.stance) ? DefaultStance : job.stance, top - bottom + 1, out note); }
            catch { pu.Destroy(); arm?.Destroy(); throw; }
            idleClip = IdleOf(job.idle);
            doll.Live = new Texture2D(doll.W, doll.H, TextureFormat.RGBA32, true, true)
            {
                name = readyKey + " (doll)", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = original.texture.anisoLevel,
            };
            madeRuntime.Add(doll.Live);
            if (doll.Live.mipmapCount != doll.Out.mipmapCount) Debug.LogWarning($"drakepg doll test: mip counts differ ({doll.Live.mipmapCount} vs {doll.Out.mipmapCount})");
            // the doll's feet spot = today's picture's feet spot, so the sprite's pivot (the figure's feet) lands the same
            var o = original.rect;
            var pivot = new Vector2(original.pivot.x - feet.x + doll.Target.x, original.pivot.y - feet.y + doll.Target.y);
            dollSprite = Sprite.Create(doll.Live, new Rect(0, 0, doll.W, doll.H), new Vector2(pivot.x / doll.W, pivot.y / doll.H), original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            dollSprite.name = original.name;
            madeRuntime.Add(dollSprite);
            SetGear(kit, "");
            pending = new List<(string, string)>();
            foreach (var part in job.gear.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split(':');
                if (kv.Length == 2) pending.Add((kv[0], kv[1]));
            }
            later = new List<(string, string, int)>();
            foreach (var part in (job.later ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var at = part.Split('@');
                var kv = at[0].Split(':');
                var after = at.Length > 1 && int.TryParse(at[1], out var n) ? n : 1;
                if (kv.Length == 2) later.Add((kv[0], kv[1], after));
            }
            pu.Sample(idleClip, 0);
            doll.SampleArm(0);
            doll.OneHot(idleClip);
            doll.Place();
            doll.Render();
            Cache[readyKey] = dollSprite;
            // the game's sword: the same size, clear
            var sword = Db.Item("iron_sword");
            var ws = Art.Get(sword.Art);
            if (ws != null)
            {
                var clear = new Texture2D(Mathf.Max(1, (int)ws.rect.width), Mathf.Max(1, (int)ws.rect.height), TextureFormat.RGBA32, false) { name = sword.Art + " (clear)" };
                var px = new Color32[clear.width * clear.height];
                clear.SetPixels32(px);
                clear.Apply();
                var cs = Sprite.Create(clear, new Rect(0, 0, clear.width, clear.height), new Vector2(ws.pivot.x / ws.rect.width, ws.pivot.y / ws.rect.height), ws.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                cs.name = ws.name;
                madeRuntime.Add(clear);
                madeRuntime.Add(cs);
                Cache[sword.Art] = cs;
            }
            flat = job.flat;
            GameRoot.I.StartCoroutine(DriveDoll());
            var armNote = armClip >= 0 ? $"{job.farArm}'s idle (its near arm), turned {doll.TurnStand:0} deg standing, {doll.TurnAttack:0} in a blow" : "the clips' own left arm";
            var raiseNote = doll.RaiseFix == "" ? "as the clip" : doll.RaiseFix;
            note += $"; idle {job.idle}, far arm from {armNote}; raised arm: {raiseNote}"
                + (later.Count > 0 ? $", later swaps \"{job.later}\"" : "");
            return note + $"; today's feet at {feet.x:0},{feet.y:0} of {o.width}x{o.height}, pivot {original.pivot.x:0},{original.pivot.y:0}";
        }

        static List<(string slot, string kit)> pending;
        static List<(string slot, string kit, int after)> later;
        static bool flat, driving;
        static int clip = Idle, idleClip = Idle;
        static float clipT, idleT, blend = 1, blendTime = 0.1f, phaseT, strikeFrom, minX, homeX;
        static object lastFlash;
        static int lastToken;
        static int prevClip = Idle;
        static float prevT;
        static bool inStop;
        static int contactFrame = -1, stopFrame = -1;
        static readonly List<string> beats = new List<string>();

        static void StopDoll()
        {
            driving = false;
            if (doll != null) { doll.Destroy(); doll = null; }
        }

        /// <summary>Every frame (after the game's Update, before drawing): the clip moved on the battle clock, the doll drawn, the hero's picture kept flat, afterimages frozen.</summary>
        static IEnumerator DriveDoll()
        {
            driving = true;
            var known = new HashSet<Transform>();
            Transform world = null;
            phase = "idle";
            clip = prevClip = idleClip; clipT = 0; idleT = 0; blend = 1; blendTime = 0.1f;
            lastFlash = null; lastToken = 0;
            while (driving && doll != null)
            {
                yield return null;
                if (doll == null) break;
                // the hit stop (time scale ~0.02); the kill's slow motion (0.3) is not one: the clip runs on, slowed
                bool stop = Anim.TimeScale < 0.1f;
                float dt = Time.deltaTime * (stop && !inStop ? 1 : Anim.TimeScale) * Anim.Speed;
                var heroF = GameRoot.I.Screen is BattleScreen ? Drive.Field("hero") : null;
                var fig = heroF?.GetType().GetField("Fig", Any)?.GetValue(heroF) as Figure;
                float heroX = heroF != null ? (float)heroF.GetType().GetField("X", Any).GetValue(heroF) : 0;
                // the hero hit: the game flashes his picture (Fx.WhiteFlash; a new flash = a new token)
                var flashed = false;
                if (fig != null)
                {
                    var st = FlashOf(fig, out var token);
                    flashed = st != null && (st != lastFlash || token != lastToken);
                    lastFlash = st;
                    lastToken = token;
                }
                Step(dt, stop, heroX, flashed);
                inStop = stop;
                var pu = doll.Pu;
                var w = new float[pu.Clips.Length];
                var ts = new float[pu.Clips.Length];
                var idleNow = idleT % pu.Clips[idleClip].length;
                if (blend >= 1 || prevClip == clip)
                {
                    w[clip] = 1;
                    ts[clip] = clip == idleClip ? idleNow : clipT;
                }
                else
                {
                    // into the move (or back to idle) over a short blend
                    w[clip] += blend;
                    ts[clip] = clip == idleClip ? idleNow : clipT;
                    w[prevClip] += 1 - blend;
                    ts[prevClip] = prevClip == idleClip ? idleNow : prevT;
                }
                pu.Mix(w, ts);
                doll.SampleArm(idleT);
                // the far arm's turn follows the clips by the same weights
                doll.ArmW = 0;
                for (int i = 0; i < w.Length; i++) if (w[i] > 0) doll.ArmW += w[i] * ArmW(pu, i, ts[i]);
                doll.RefW = w;
                doll.Times = ts;
                doll.Place();
                doll.UpdateHeadOver();
                doll.CheckEdges();
                doll.Render();
                if (fig != null)
                {
                    if (world == null)
                    {
                        world = fig.transform.parent;
                        foreach (Transform c in world) known.Add(c);
                    }
                    KeepHero(fig, heroF);
                    foreach (Transform c in world)
                    {
                        if (known.Contains(c)) continue;
                        known.Add(c);
                        var g = c.GetComponent<Figure>();
                        if (g != null && g != fig) FreezeGhost(g, heroF);
                    }
                }
                if (recording)
                {
                    // the far arm: elbow and hand from the shoulder (texels, y up), and its bend (forearm minus upper arm,
                    // degrees; above 0 = the elbow points back, the natural way for a hero facing right)
                    var k = doll.Kit;
                    Piece up = k["arm_far_upper"], lo = k["arm_far_lower"], hand = k["hand_far"];
                    var elbow = lo.P - up.P;
                    var wrist = hand.P - up.P;
                    var bend = Mathf.DeltaAngle(up.Angle + up.Rest, lo.Angle + lo.Rest);
                    track.Append($"{recFrame},{phase},{clip},{clipT:0.000},{heroX:0.0},{Anim.TimeScale:0.00},{Anim.Speed:0.00},"
                        + $"{elbow.x:0},{elbow.y:0},{wrist.x:0},{wrist.y:0},{bend:0},"
                        + $"{k.Wear("helm")}{k.Wear("body")}{k.Wear("gloves")}{k.Wear("boots")}{k.Wear("weapon")},{doll.ArmW:0.00},{(doll.HeadOver ? 1 : 0)},"
                        + StanceCsv() + "\n");
                }
            }
        }

        /// <summary>The clip time: idle; a blow's four beats fitted to the game's (raise over the wind-up, held until the
        /// dash, struck across the lunge, frozen in the hit stop, recovered over the follow-through); a cast at its pace.</summary>
        static void Step(float dt, bool stop, float heroX, bool flashed)
        {
            var pu = doll.Pu;
            idleT += dt;
            if (blend < 1)
            {
                blend = Mathf.Min(1, blend + dt / blendTime);
                // the clip being left plays on under the blend (a hit reaction cut short by a move)
                if (prevClip != idleClip) prevT = Mathf.Min(pu.Clips[prevClip].length, prevT + dt);
            }
            if (intent != null)
            {
                prevClip = clip; prevT = clip == idleClip ? idleT % pu.Clips[idleClip].length : clipT;
                clip = intent == "attack" ? Attack : Cast;
                clipT = 0; phaseT = 0; blend = 0; blendTime = 0.1f;
                phase = intent == "attack" ? "raise" : "cast";
                homeX = minX = heroX;
                intent = null;
                stopFrame = contactFrame = -1;
                return;
            }
            // struck while standing: the sample's get-hit, in fast, out to idle over a longer blend
            if (flashed && phase == "idle")
            {
                prevClip = clip; prevT = clipT;
                clip = Hit; clipT = 0; phaseT = 0; blend = 0; blendTime = 0.05f;
                phase = "hit";
                Beat("hero flashed (hit): get-hit");
                return;
            }
            phaseT += dt;
            // the sword's beats in BattleScreen.Blows: a 0.11 s lunge, then 0.09 s follow-through and a 0.3 s recovery
            const float lunge = 0.11f, recover = 0.39f;
            switch (phase)
            {
                case "raise":
                case "hold":
                    minX = Mathf.Min(minX, heroX);
                    if (phase == "raise")
                    {
                        clipT = Mathf.Min(pu.RaiseEnd, clipT + dt * pu.RaiseEnd / 0.14f);
                        if (clipT >= pu.RaiseEnd) phase = "hold";
                    }
                    else clipT = Mathf.Min(pu.HoldEnd, clipT + dt);
                    // the dash: the hero moves forward again after his pull back
                    if (heroX > minX + 3 && minX < homeX - 1) { phase = "strike"; strikeFrom = clipT; phaseT = 0; Beat("dash"); }
                    else if (stop) Strike();
                    else if (phaseT > 2) { phase = "recover"; phaseT = 0; Beat("no dash seen: recover"); }
                    break;
                case "strike":
                    clipT = Mathf.Lerp(strikeFrom, pu.Contact, Mathf.Clamp01(phaseT / (lunge - 0.03f)));
                    if (clipT >= pu.Contact - 0.0001f && contactFrame < 0) { contactFrame = recFrame; Beat("clip contact"); }
                    if (stop) Strike();
                    // a miss has no hit stop: carry on after the follow-through's start
                    else if (phaseT > lunge + 0.12f) { phase = "recover"; phaseT = 0; Beat("no hit stop (a miss?): recover"); }
                    break;
                case "stop":
                    if (!stop) { phase = "recover"; phaseT = 0; }
                    break;
                case "recover":
                    clipT = Mathf.Min(pu.Clips[Attack].length, pu.Contact + phaseT * (pu.Clips[Attack].length - pu.Contact) / recover);
                    if (clipT >= pu.Clips[Attack].length) ToIdle();
                    break;
                case "cast":
                    clipT += dt;
                    if (clipT >= pu.Clips[Cast].length) ToIdle();
                    break;
                case "hit":
                    clipT += dt;
                    if (clipT >= pu.Clips[Hit].length - HitOut) ToIdle(HitOut);
                    break;
            }
        }

        const float HitOut = 0.12f;

        const string StanceCsvHeader = "near_bend,near_foot,near_low,near_lift,near_ank_x,near_ank_y,near_miss,far_bend,far_foot,far_low,far_lift,far_ank_x,far_ank_y,far_miss,spread,height,drop,hip_x,hip_y";
        static string StanceCsv() => doll != null && doll.Stance ? doll.Csv() : new string(',', StanceCsvHeader.Split(',').Length - 1);

        /// <summary>Fx's flash state for this figure (and its token: a new flash counts it up), by reflection.</summary>
        static object FlashOf(Figure fig, out int token)
        {
            token = 0;
            var dict = typeof(Fx).GetField("flashes", Statics)?.GetValue(null) as IDictionary;
            if (dict == null || !dict.Contains(fig)) return null;
            var st = dict[fig];
            if (st?.GetType().GetField("Token", Any)?.GetValue(st) is int t) token = t;
            return st;
        }

        static void Strike()
        {
            stopFrame = recFrame;
            if (contactFrame < 0) { contactFrame = recFrame; Beat($"clip snapped to contact from {clipT:0.000}"); }
            clipT = doll.Pu.Contact;
            phase = "stop";
            Beat($"hit stop (game contact); clip contact {stopFrame - contactFrame} frame(s) before it");
        }

        static void ToIdle(float blendFor = 0.1f)
        {
            prevClip = clip; prevT = clipT;
            clip = idleClip; blend = 0; blendTime = blendFor; phase = "idle";
        }

        static void Beat(string what)
        {
            var line = $"frame {recFrame}: {what}";
            beats.Add(line);
            Debug.Log("drakepg doll test: " + line);
        }

        /// <summary>The hero's picture: no squash, stretch, lean, crouch or breath (flat), the fist copies (cut from the
        /// picture) off. The weapon is already clear.</summary>
        static void KeepHero(Figure fig, object heroF)
        {
            foreach (var r in fig.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name == "fist" || r.name == "fingers") r.enabled = false;
            if (!flat) return;
            var b = (float)heroF.GetType().GetField("Base", Any).GetValue(heroF);
            var sx = Mathf.Sign(fig.transform.localScale.x);
            fig.transform.localScale = new Vector3(b * sx, b, 1);
            if (fig.Bend != null)
            {
                fig.Bend.Idle = false;
                fig.Bend.Lean = 0;
                fig.Bend.Crouch = 0;
                fig.Bend.Tremble = 0;
                fig.Bend.Hurt = 0;
            }
        }

        static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        /// <summary>An afterimage of the hero shares the live texture: it gets a copy of the doll as it stands now.</summary>
        static void FreezeGhost(Figure g, object heroF)
        {
            var mine = false;
            foreach (var r in g.GetComponentsInChildren<SpriteRenderer>(true)) if (r.sprite != null && r.sprite.texture == doll.Live) mine = true;
            if (!mine) return;
            var tex = new Texture2D(doll.W, doll.H, TextureFormat.RGBA32, true, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "doll afterimage" };
            Graphics.CopyTexture(doll.Live, tex);
            var s = Sprite.Create(tex, dollSprite.rect, new Vector2(dollSprite.pivot.x / dollSprite.rect.width, dollSprite.pivot.y / dollSprite.rect.height), dollSprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.name = dollSprite.name;
            madeRuntime.Add(tex);
            madeRuntime.Add(s);
            var grid = Bend.Grid(s);
            madeRuntime.Add(grid);
            var block = new MaterialPropertyBlock();
            foreach (var r in g.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.sprite == null || r.sprite.texture != doll.Live) continue;
                if (r.name == "fist" || r.name == "fingers") { r.enabled = false; continue; }
                r.sprite = grid;
                r.GetPropertyBlock(block);
                block.SetTexture(MainTexId, tex);
                r.SetPropertyBlock(block);
            }
            if (flat)
            {
                var b = (float)heroF.GetType().GetField("Base", Any).GetValue(heroF);
                g.transform.localScale = new Vector3(b * Mathf.Sign(g.transform.localScale.x), b, 1);
            }
        }

        // --- the fight (LookTest's, with the doll told each move and the standing gear swaps first) ---

        static bool recording;
        static int recFrame;

        static IEnumerator Fight(Job job)
        {
            Cheats.God = true;
            Saves.BattleSpeed = 1;
            track.Clear();
            beats.Clear();
            yield return new WaitUntil(() => !(GameRoot.I.Screen is BattleScreen) && Time.captureFramerate == 0);
            if (job.seed != 0)
            {
                Paper.NextSeed = job.seed;
                UnityEngine.Random.InitState(job.seed);
            }
            GameRoot.I.Go(new BattleScreen(new BattleSetup
            {
                MonsterId = job.monster, ZoneId = ZoneOf(job.monster), RoomId = "thornwood_path", X = 640, Y = 600,
                EntryHp = Session.Player.Hp, EntryMp = Session.Player.Mp,
            }), 0);
            yield return new WaitForSeconds(0.5f);
            var battle = Drive.Field("battle") as Battle;
            var shown = Drive.Field("hpShown") as Dictionary<string, double>;
            if (battle == null) { failure = "no battle"; yield break; }
            if (job.seed != 0)
            {
                typeof(Battle).GetField("rng", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(battle, new SystemRng(job.seed));
                battle.Intent = (MonsterAttack)typeof(Battle).GetMethod("PickIntent", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(battle, new object[] { false });
                Drive.Call("RefreshIntent");
                if (Drive.Field("paper") is Paper seeded) typeof(Paper).GetField("rng", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(seeded, new System.Random(job.seed));
            }
            var p = battle.Player;
            foreach (var id in new[] { "tidal_wave", "frost_lance", "spark_chain", "fire_bolt" })
            {
                if (!p.Data.Learned.Contains(id)) p.Data.Learned.Add(id);
                if (!p.Data.Loadout.Contains(id)) p.Data.Loadout.Add(id);
            }
            battle.Enemy.MaxHp *= 20;
            battle.Enemy.Hp = battle.Enemy.MaxHp;
            if (shown != null) shown["enemy"] = battle.Enemy.Hp;
            yield return new WaitForSeconds(2.5f);
            recording = true;
            GameRoot.I.StartCoroutine(RecordWhile(job.outDir, job.fps, job.width));
            // standing: helm, gloves and boots change one by one
            foreach (var slot in new[] { "helm", "body", "gloves", "boots", "weapon" })
            {
                var to = pending.Find(x => x.slot == slot);
                if (to.slot == null) continue;
                yield return new WaitForSeconds(job.swapSeconds);
                var said = Wear(to.slot, to.kit);
                Beat("gear: " + said);
            }
            yield return new WaitForSeconds(job.swapSeconds);
            var cooldowns = typeof(Battle).GetField("cooldowns", BindingFlags.NonPublic | BindingFlags.Instance);
            var cooldownOrder = typeof(Battle).GetField("cooldownOrder", BindingFlags.NonPublic | BindingFlags.Instance);
            var killed = false;
            var stepNo = 0;
            foreach (var step in job.steps.Split(' '))
            {
                if (string.IsNullOrEmpty(step) || !(GameRoot.I.Screen is BattleScreen)) continue;
                stepNo++;
                p.Data.Mp = 999;
                (cooldowns?.GetValue(battle) as Dictionary<string, int>)?.Clear();
                (cooldownOrder?.GetValue(battle) as List<string>)?.Clear();
                var kill = step == "kill" || step.StartsWith("kill:");
                var move = kill ? (step.Length > 5 ? step.Substring(5) : "attack") : step;
                if (kill) SetHp(battle, shown, 1);
                List<BattleEvent> events = null;
                Func<List<BattleEvent>> act = () => events = move == "attack" ? battle.Attack() : battle.UseSkill(move);
                var use = move == "attack" ? "attack" : "skill:" + move;
                intent = move == "attack" ? "attack" : "cast";
                Drive.Call("Act", act, use);
                Beat($"step {step}");
                if (kill)
                {
                    for (int again = 0; again < 3; again++)
                    {
                        yield return new WaitForSeconds(0.3f);
                        yield return new WaitUntil(() => !(GameRoot.I.Screen is BattleScreen) || MenuReady() || battle.IsOver);
                        if (battle.Enemy.Hp <= 0 || battle.IsOver || !(GameRoot.I.Screen is BattleScreen)) break;
                        Beat("the killing blow missed, again");
                        yield return new WaitForSeconds(0.5f);
                        SetHp(battle, shown, 1);
                        p.Data.Mp = 999;
                        (cooldowns?.GetValue(battle) as Dictionary<string, int>)?.Clear();
                        (cooldownOrder?.GetValue(battle) as List<string>)?.Clear();
                        intent = move == "attack" ? "attack" : "cast";
                        Drive.Call("Act", act, use);
                    }
                    killed = battle.Enemy.Hp <= 0;
                    yield return new WaitForSeconds(5f);
                    break;
                }
                yield return new WaitForSeconds(0.3f);
                yield return new WaitUntil(() => !(GameRoot.I.Screen is BattleScreen) || MenuReady());
                yield return new WaitForSeconds(0.7f);
                for (int again = 0; again < 3 && GameRoot.I.Screen is BattleScreen
                    && (events == null || !events.Exists(e => e.Kind == "hit" && e.Source == "player")); again++)
                {
                    Beat($"{step} missed, again");
                    p.Data.Mp = 999;
                    (cooldowns?.GetValue(battle) as Dictionary<string, int>)?.Clear();
                    (cooldownOrder?.GetValue(battle) as List<string>)?.Clear();
                    intent = move == "attack" ? "attack" : "cast";
                    Drive.Call("Act", act, use);
                    yield return new WaitForSeconds(0.3f);
                    yield return new WaitUntil(() => !(GameRoot.I.Screen is BattleScreen) || MenuReady());
                    yield return new WaitForSeconds(0.7f);
                }
                // the later swaps: in the idle stretch after their step
                foreach (var (slot, kitName, after) in later)
                {
                    if (after != stepNo || !(GameRoot.I.Screen is BattleScreen)) continue;
                    var from = Time.realtimeSinceStartup;
                    yield return new WaitUntil(() => phase == "idle" || Time.realtimeSinceStartup - from > 3);
                    Beat("later gear: " + Wear(slot, kitName));
                    yield return new WaitForSeconds(job.swapSeconds);
                }
            }
            recording = false;
            yield return new WaitUntil(() => Time.captureFramerate == 0);
            Debug.Log($"drakepg doll test: recorded {recFrame} frames, the monster {(killed ? "killed" : "NOT killed")}; beats: {string.Join(" | ", beats)}");
            if (!killed && job.steps.Contains("kill")) failure = "the monster was not killed";
            GameRoot.I.View(Design.Width / 2, Design.Height / 2, 1, 0);
            yield return new WaitForSeconds(1f);
            if (GameRoot.I.Screen is BattleScreen) yield return new WaitForSeconds(3f);
            Drive.Room("brindlemoor");
            yield return new WaitForSeconds(0.8f);
        }

        static string ZoneOf(string monsterId)
        {
            foreach (var z in Db.Data.Zones)
                foreach (var e in z.Encounters)
                    if (e.MonsterId == monsterId) return z.Id;
            return "thornwood";
        }

        static void SetHp(Battle battle, Dictionary<string, double> shown, double hp)
        {
            if (battle.Enemy.Hp <= hp) return;
            battle.Enemy.Hp = hp;
            if (shown != null) shown["enemy"] = hp;
        }

        static bool MenuReady() => !(Drive.Field("busy") is bool b) || !b;

        static IEnumerator RecordWhile(string dir, int fps, int width)
        {
            Directory.CreateDirectory(dir);
            Time.captureFramerate = fps;
            recFrame = 0;
            var rt = new RenderTexture(width, width * 9 / 16, 0);
            var small = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var i = 0;
            try
            {
                while (recording && i < 9000)
                {
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    Graphics.Blit(tex, rt);
                    RenderTexture.active = rt;
                    small.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    small.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, $"f{i:0000}.jpg"), small.EncodeToJPG(92));
                    UnityEngine.Object.Destroy(tex);
                    i++;
                    recFrame = i;
                }
            }
            finally
            {
                // a frame that fails to save must not leave the game clock fixed (the fight waits for it at the end)
                recording = false;
                Time.captureFramerate = 0;
                UnityEngine.Object.Destroy(rt);
                UnityEngine.Object.Destroy(small);
            }
        }

        // --- the art ---

        static Dictionary<string, Sprite> Cache => (Dictionary<string, Sprite>)typeof(Art).GetField("cache", Statics).GetValue(null);

        static HashSet<string> Keys
        {
            get
            {
                Art.Has("");
                return (HashSet<string>)typeof(Art).GetField("keys", Statics).GetValue(null);
            }
        }

        static void ResetArt()
        {
            Cache.Clear();
            typeof(Art).GetField("keys", Statics).SetValue(null, null);
        }

        /// <summary>The hero's other drawn poses taken out of the art list for the run (the doll is the only picture).</summary>
        static int Hide(string prefix, string keep)
        {
            var keys = Keys;
            var hide = new List<string>();
            foreach (var k in keys) if (k.StartsWith(prefix) && k != keep) hide.Add(k);
            foreach (var k in hide) keys.Remove(k);
            return hide.Count;
        }

        /// <summary>The doll's textures gone, and the game's caches built from them (fists, bend grids) dropped.</summary>
        static void ForgetMade()
        {
            var mine = new HashSet<Texture>();
            foreach (var o in madeRuntime) if (o is Texture t && t != null) mine.Add(t);
            if (typeof(Figure).GetField("fists", Statics)?.GetValue(null) is IDictionary fists)
            {
                var drop = new List<object>();
                foreach (DictionaryEntry e in fists)
                    if (e.Value is Sprite s && (s == null || mine.Contains(s.texture))) drop.Add(e.Key);
                foreach (var k in drop) fists.Remove(k);
            }
            if (typeof(Bend).GetField("grids", Statics)?.GetValue(null) is Dictionary<Sprite, Sprite> grids)
            {
                var drop = new List<Sprite>();
                foreach (var kv in grids)
                    if (kv.Key == null || mine.Contains(kv.Key.texture) || (kv.Value != null && mine.Contains(kv.Value.texture))) drop.Add(kv.Key);
                foreach (var k in drop) grids.Remove(k);
            }
            foreach (var o in madeRuntime) if (o != null) UnityEngine.Object.Destroy(o);
            madeRuntime.Clear();
            foreach (var o in made) if (o != null) UnityEngine.Object.Destroy(o);
            made.Clear();
            dollSprite = null;
        }

        // --- the save (LookTest's) ---

        static string BackupSave(string backupDir)
        {
            Directory.CreateDirectory(backupDir);
            var path = Path.Combine(backupDir, "doll_test_save_backup.txt");
            var pending_ = SessionState.GetString(RestoreKey, "");
            if (pending_ != "") throw new Exception("a backup from an earlier run is still waiting to be put back: " + pending_);
            var now = Saves.Export();
            if (now != null && (now.Contains($"\"name\":\"{HeroName}\"") || now.Contains("\"name\":\"LookTest\"")))
                throw new Exception("the save now is a test hero left by a broken run, not the designer's; put the real one back first");
            if (now == null)
            {
                SessionState.SetString(RestoreKey, "none");
                return "no save to back up (it is deleted again after)";
            }
            File.WriteAllText(path, now);
            if (File.ReadAllText(path) != now) throw new Exception("the backup file does not read back the same");
            SessionState.SetString(RestoreKey, path);
            return $"save backed up to {path} ({now.Length} chars)";
        }

        static void RestoreSave(string when)
        {
            var pending_ = SessionState.GetString(RestoreKey, "");
            if (pending_ == "") return;
            if (pending_ == "none")
            {
                PlayerPrefs.DeleteKey(SaveKey);
                PlayerPrefs.Save();
                Debug.Log($"drakepg doll test: save deleted again ({when}), as there was none");
            }
            else
            {
                var text = File.ReadAllText(pending_);
                if (PlayerPrefs.GetString(SaveKey, null) != text)
                {
                    PlayerPrefs.SetString(SaveKey, text);
                    PlayerPrefs.Save();
                }
                var same = PlayerPrefs.GetString(SaveKey, null) == text;
                Debug.Log($"drakepg doll test: save restored ({when}) from {pending_}: {(same ? "the same as before" : "DIFFERENT")}");
            }
            if (!EditorApplication.isPlaying || !SessionState.GetBool(EnteredKey, false)) SessionState.EraseString(RestoreKey);
        }
    }
}
