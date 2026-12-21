using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The paper hero in a fight: its moves played on the battle's clock (Anim: the x2 speed, the hit stop and the slow
    /// motion), drawn every frame into the picture its figure shows. In rooms it stands and walks on the room's plain
    /// clock (Walk, Stand: the run played by the ground he covers), and the menus over a screen show its picture
    /// (PanelPicture). The battle tells it its beats: a blow's wind-up,
    /// strike, impact and recovery, a cast's gathering and release, a hit, going down. On when the "Paper hero" option is
    /// on, the moves file is baked (Resources/DollMotion/doll.json) and the kit's drawings are in the game, for every
    /// class. It wears the hero's gear (DollDress, job 4 of docs/WEEK_PLAN_2026-11-30.md): each piece its slot's kit, the
    /// weapon in hand in his near (right) fist.
    /// </summary>
    public sealed class DollHero : MonoBehaviour
    {
        /// <summary>The kit an empty slot wears (and every piece before it is dressed).</summary>
        public const string Kit = DollGear.BaseKit;

        static DollRig rig;
        static string loadWhy;
        static bool loaded;
        static bool told;

        /// <summary>The moves and pieces, loaded once (null: see `why`).</summary>
        public static DollRig Rig(out string why)
        {
            if (!loaded && !Db.Loaded)
            {
                why = "no game data";
                return null;
            }
            if (!loaded)
            {
                loaded = true;
                var file = Resources.Load<TextAsset>("DollMotion/doll");
                LoadTrace.Note("DollMotion/doll", file != null);
                if (file == null) loadWhy = "no moves file (Resources/DollMotion/doll.json; bake it with DollTest.Bake on the designer's PC)";
                else
                {
                    try { rig = DollRig.Make(Db.Data.Doll, JsonUtility.FromJson<DollMotionFile>(file.text), out loadWhy); }
                    catch (System.Exception e) { loadWhy = "the moves file can't be read: " + e.Message; }
                }
            }
            why = loadWhy;
            return rig;
        }

        /// <summary>Whether this hero fights as the paper hero; if the switch is on but it can't, one line in the log.</summary>
        public static bool For(Player player)
        {
            if (!Saves.PaperHero || player == null) return false;
            var why = Why(player);
            if (why == null) return true;
            if (!told) Debug.Log("drakepg paper hero: today's hero instead, " + why);
            told = true;
            return false;
        }

        /// <summary>Why this hero can't fight as the paper hero (null: it can).</summary>
        public static string Why(Player player)
        {
            if (Rig(out var why) == null) return why;
            // every piece but the worn extras (kit a has no skirt: none is drawn there)
            for (int i = 0; i < rig.N; i++)
                if (!rig.Extra[i] && !Art.Has(PieceKey(Kit, rig.Names[i])))
                    return "the kit's drawing " + PieceKey(Kit, rig.Names[i]) + " is missing (run scripts/unity_art.py)";
            return null;
        }

        public static string PieceKey(string kit, string piece) => "doll_" + kit + "_" + piece;

        /// <summary>A piece's drawing in the game's art: its texture and where it sits in it (UVs).</summary>
        public static (Texture tex, Rect uv) Look(string kit, string piece)
        {
            var s = Art.Get(PieceKey(kit, piece));
            if (s == null) return (null, default);
            var t = s.texture;
            var r = s.textureRect;
            return (t, new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height));
        }

        /// <summary>
        /// A paper hero for this figure's picture, or null if it can't be made (said in the log). `roomTime`: its moves
        /// run on the room's plain clock (Time.deltaTime, at most 0.1 s a frame like the room's), not the battle's.
        /// `shared`: the panels opened over this screen show its picture (Shown) instead of drawing their own.
        /// </summary>
        public static DollHero Make(Transform host, bool roomTime = false, bool shared = true)
        {
            var r = Rig(out var why);
            if (r == null) return null;
            DollPaint paint;
            try { paint = new DollPaint(r, Look, Kit, Pad(r)); }
            catch (System.Exception e) { Debug.Log("drakepg paper hero: today's hero instead, " + e.Message); return null; }
            var d = host.gameObject.AddComponent<DollHero>();
            d.paint = paint;
            d.dress = new DollDress(r, Db.Data.Doll, paint, Look, Kit);
            d.pose = new DollPose(r);
            // today's hero's Sigil glow rings (3 and 6 design px, Fx.SigilGlow) in texels of this picture
            d.glowRings = new Vector2(3, 6) * DollGear.HeroTexels(r, Session.Player?.Look ?? (Db.Data.Classes.Count > 0 ? Db.Data.Classes[0].Look : null)) / Figure.ArtHeight;
            d.idle = r.Move("idle");
            d.run = r.Move("run");
            if (d.run != null) d.stride = Stride(r);
            d.cur = d.prev = d.idle;
            d.roomTime = roomTime;
            if (shared) Shown = d;
            d.Step(0);
            return d;
        }

        static DollStride stride0;
        static DollRig strideOf;
        static Vector4 pad0;
        static DollRig padOf;

        /// <summary>The room every weapon of the game needs around the baked picture (DollGear.Reach), once per rig.</summary>
        static Vector4 Pad(DollRig r)
        {
            if (padOf == r) return pad0;
            padOf = r;
            var weapons = new System.Collections.Generic.List<ItemDef>();
            foreach (var item in Db.Data.Items) if (item.IsWeapon) weapons.Add(item);
            var look = Session.Player?.Look ?? (Db.Data.Classes.Count > 0 ? Db.Data.Classes[0].Look : null);
            pad0 = DollGear.Reach(r, Db.Data.Doll, weapons, DollGear.HeroTexels(r, look));
            return pad0;
        }

        /// <summary>The run's stride, measured once per rig.</summary>
        static DollStride Stride(DollRig r)
        {
            if (strideOf != r) { strideOf = r; stride0 = DollStride.Make(r); }
            return stride0;
        }

        /// <summary>The newest paper hero standing on a screen (a room's or a battle's), whose picture the panels show.</summary>
        public static DollHero Shown { get; private set; }

        /// <summary>The run's pace (texels of ground a second) for walking `pxPerSecond` design px a second while his
        /// picture is drawn `pxPerTexel` design px per texel.</summary>
        public static float Pace(float pxPerSecond, float pxPerTexel) => pxPerTexel > 0 ? pxPerSecond / pxPerTexel : 0;

        /// <summary>The move a room plays: the run while he walks (when it is baked), else standing.</summary>
        public static string RoomMove(bool walking, bool hasRun) => walking && hasRun ? "run" : "idle";

        /// <summary>Who walks the rooms: the paper hero, its one still picture (doll_hero, the stand-in of 2026-12-02,
        /// when its art is there) or today's hero.</summary>
        public enum RoomLook { Doll, Still, Today }

        public static RoomLook RoomHero(bool doll, bool stillArt) => doll ? RoomLook.Doll : stillArt ? RoomLook.Still : RoomLook.Today;

        /// <summary>
        /// The picture for a panel's hero: the paper hero already on the screen (Shown), else one drawn standing for this
        /// panel, freed when `owner` leaves the screen (or the screen closes). Null when it can't be made.
        /// </summary>
        public static Texture PanelPicture(UnityEngine.UIElements.VisualElement owner, out Sprite sprite)
        {
            sprite = null;
            if (Shown != null && Shown.paint != null)
            {
                // a piece just put on or taken off in the menu shows in this frame
                Shown.Refresh();
                sprite = Shown.paint.Sprite;
                return Shown.paint.Live;
            }
            var go = new GameObject("paper hero (panel)");
            var world = GameRoot.I != null ? GameRoot.I.Screen?.World : null;
            if (world != null) go.transform.SetParent(world, false);
            var d = Make(go.transform, true, false);
            if (d == null)
            {
                Destroy(go);
                return null;
            }
            owner.RegisterCallback<UnityEngine.UIElements.DetachFromPanelEvent>(_ => { if (go != null) Destroy(go); });
            sprite = d.paint.Sprite;
            return d.paint.Live;
        }

        DollPaint paint;
        DollDress dress;
        /// <summary>The Sigil glow's two rings (texels) and its pulse's clock.</summary>
        Vector2 glowRings;
        float glowT;
        DollPose pose;
        DollMove idle, run, cur, prev;
        DollStride stride;
        bool roomTime;
        float curT, prevT, idleT, blend = 1, blendTime = 0.1f;
        enum Phase { Idle, Wind, Hold, Strike, Stop, Recover, Play, Down, Run, Span }
        Phase phase = Phase.Idle;
        float rate, from, phaseT, phaseFor;
        /// <summary>Walking: the ground covered (texels, the run's own measure) and the pace (texels a second).</summary>
        float walked, walkSpeed;

        /// <summary>
        /// Puts on every change of the hero's gear by itself, each frame (rooms and menus). A battle turns it off and
        /// dresses it when it makes the hero's figure (Refresh): a weapon swap shows as the figure is made again mid-spin.
        /// </summary>
        public bool FollowGear = true;

        /// <summary>The weapon in hand left undrawn (the hand stays): the Darts' fan thrown from, drawn again after.</summary>
        public bool WeaponOff { get => paint != null && paint.WeaponOff; set { if (paint != null) paint.WeaponOff = value; } }

        /// <summary>What it wears (for checks).</summary>
        public DollDress Dressed => dress;

        /// <summary>Put on the hero's gear now; if anything changed, the picture is drawn again at once.</summary>
        public void Refresh()
        {
            if (paint != null && dress != null && dress.Dress(Session.Player)) paint.Draw(pose);
        }

        /// <summary>The picture the figure shows (drawn every frame).</summary>
        public Sprite Sprite => paint?.Sprite;
        /// <summary>Which piece is on top at each texel of Sprite's picture (DollPaint.Parts); null before it is drawn.</summary>
        public Texture Parts => paint?.Parts;

        /// <summary>
        /// Where his weapon is now in design px, its picture shown by `shownBy` (the figure's body): the grip and the far
        /// end (a blade's tip, a staff's head). False with the hand empty.
        /// </summary>
        public bool WeaponEnds(Transform shownBy, out Vector2 grip, out Vector2 tip)
        {
            grip = tip = default;
            if (paint == null || shownBy == null || !paint.WeaponEnds(pose, out var g, out var t)) return false;
            grip = OnScreen(shownBy, g);
            tip = OnScreen(shownBy, t);
            return true;
        }

        /// <summary>Where his weapon hand is now in design px (`shownBy` as for WeaponEnds); false without the piece.</summary>
        public bool HandAt(Transform shownBy, out Vector2 at)
        {
            at = default;
            if (paint == null || shownBy == null || !paint.PieceAt(pose, "hand_near", out var h)) return false;
            at = OnScreen(shownBy, h);
            return true;
        }

        /// <summary>Where a point of piece `name`'s drawing (px, y down) is in his picture now (texels, y up); false without
        /// the piece.</summary>
        public bool PieceTexel(string name, Vector2 drawing, out Vector2 at)
        {
            at = default;
            return paint != null && paint.PiecePoint(pose, name, drawing, out at);
        }

        /// <summary>The same point in design px (`shownBy` as for WeaponEnds).</summary>
        public bool PiecePoint(Transform shownBy, string name, Vector2 drawing, out Vector2 at)
        {
            at = default;
            if (shownBy == null || !PieceTexel(name, drawing, out var t)) return false;
            at = OnScreen(shownBy, t);
            return true;
        }

        /// <summary>A texel of the picture (y up) where `shownBy` draws it, in design px.</summary>
        Vector2 OnScreen(Transform shownBy, Vector2 texel)
        {
            var s = paint.Sprite;
            var local = (texel - s.pivot) / s.pixelsPerUnit;
            return Design.FromWorld(shownBy.TransformPoint(local));
        }
        /// <summary>A copy of the picture now, for an afterimage.</summary>
        public Sprite Snapshot() => paint?.Snapshot();
        public string Doing => phase + " " + cur?.name;
        /// <summary>The pose drawn last (for checks).</summary>
        public DollPose Pose => pose;
        float bowAge = 1;
        public void DrawBow() => bowAge = 0;
        /// <summary>The run's stride (null: no run, or it never touches the ground).</summary>
        public DollStride RunStride => stride;
        public bool Walking => phase == Phase.Run;
        /// <summary>Standing with no move or walk under way (a walk may start without cutting a move short).</summary>
        public bool Resting => phase == Phase.Idle;

        /// <summary>Cross-fades between standing and walking (s).</summary>
        public const float StartFade = 0.12f, StopFade = 0.15f;

        /// <summary>
        /// The walk's leaps on a smooth arc (DollStride.Drop) while on: set by the room's walk, off in its dash (the drawn
        /// bounce, as before) and everywhere else. Switching eases over LeapFade so the body never jumps.
        /// </summary>
        public bool SmoothLeaps;
        public const float LeapFade = 0.12f;
        float leapW;

        /// <summary>
        /// Walking at `speed`: the ground passing under his feet, in texels of his picture a second. The run is played by
        /// the ground covered, so a planted foot keeps its place; from standing it starts at the run's frame nearest to
        /// standing. Without a run he keeps standing.
        /// </summary>
        public void Walk(float speed)
        {
            if (pose == null || RoomMove(true, run != null) != "run") return;
            walkSpeed = Mathf.Max(0, speed);
            if (phase == Phase.Run) return;
            if (cur == idle && prev == run && blend < 1)
            {
                // stopping still under way: back into the run where it was left, the fade turned round
                cur = run; prev = idle; curT = prevT;
                blend = 1 - blend; blendTime = StartFade;
            }
            else
            {
                Begin(run, StartFade);
                curT = stride != null ? stride.StartT : 0;
                walked = stride != null ? stride.DistAt(curT) : 0;
            }
            phase = Phase.Run;
        }

        /// <summary>The room stopped moving him (a fade out of it): the run holds its pose instead of running on the spot.</summary>
        public void Hold() => walkSpeed = 0;

        /// <summary>He stops walking: back to standing (the run holds where it was under the fade).</summary>
        public void Stand()
        {
            if (phase != Phase.Run) return;
            if (prev == idle && blend < 1)
            {
                // starting still under way: the fade turned round
                prev = run; prevT = curT; cur = idle;
                blend = 1 - blend; blendTime = StopFade;
                phase = Phase.Idle;
                return;
            }
            ToIdle(StopFade);
        }

        void Begin(DollMove m, float fade)
        {
            if (m == null) return;
            prev = cur; prevT = cur == idle ? idleT : curT;
            cur = m; curT = 0;
            blend = 0; blendTime = fade;
            phaseT = 0;
        }

        /// <summary>
        /// A blow or a cast begins: the move's wind-up (attack: raised; cast: gathered) is reached in `seconds` and held
        /// there until Strike or Impact.
        /// </summary>
        public void Wind(string move, float seconds)
        {
            var m = pose == null ? null : RigMove(move);
            if (m == null) return;
            // already winding up or holding this move (a skill's charge, then its blow): keep it raised
            if (cur == m && (phase == Phase.Wind || phase == Phase.Hold)) return;
            Begin(m, 0.08f);
            rate = m.raiseEnd / Mathf.Max(0.01f, seconds);
            phase = Phase.Wind;
        }

        /// <summary>The blade comes down: from where the move is to its impact in `seconds` (the lunge).</summary>
        public void Strike(float seconds)
        {
            // only from the wind-up or its hold (a late call after the impact, a hit or the fall does nothing)
            if (pose == null || cur == idle || (phase != Phase.Wind && phase != Phase.Hold)) return;
            from = curT;
            phaseFor = Mathf.Max(0.01f, seconds);
            phaseT = 0;
            phase = Phase.Strike;
        }

        /// <summary>The blow lands (or the spell leaves) now: the move at its impact frame, held until Recover.</summary>
        public void Impact()
        {
            if (pose == null || cur == idle) return;
            curT = cur.impact;
            phase = Phase.Stop;
            phaseT = 0;
        }

        /// <summary>From the impact to the move's end in `seconds`, then standing.</summary>
        public void Recover(float seconds)
        {
            if (pose == null || cur == idle) return;
            from = curT;
            phaseFor = Mathf.Max(0.01f, seconds);
            phaseT = 0;
            phase = Phase.Recover;
        }

        /// <summary>From the impact to the move's end at its own pace, then standing.</summary>
        public void Recover()
        {
            if (pose == null || cur == idle) return;
            Recover(cur.length - curT);
        }

        // ---------------------------------------------------------------- parts of a move (the block fight's blows)

        float spanFrom, spanTo;
        int spanEase;
        bool spanByPose, spanKeep;

        /// <summary>
        /// Into `move` at clip time `at`, cross-faded from the pose drawn now over `fade` s, and held there (a blow's start,
        /// or a second cut taken up from the raised sword). False when the move isn't baked.
        /// </summary>
        public bool Go(string move, float at, float fade)
        {
            var m = pose == null ? null : RigMove(move);
            if (m == null) return false;
            Begin(m, Mathf.Max(.01f, fade));
            curT = Mathf.Clamp(at, 0, m.length);
            spanFrom = spanTo = curT;
            phaseFor = .01f;
            spanEase = 0;
            spanByPose = spanKeep = false;
            phase = Phase.Span;
            return true;
        }

        /// <summary>
        /// The move on from where it is to clip time `to` in `seconds`, then held there (its end: standing again). `ease`:
        /// 0 even, 1 slowing into `to`, 2 speeding up, 3 both. `byPose`: paced by how much the picture changes rather than
        /// by the clip's clock, so a swing baked in one frame gets its share of the time. `keep`: held with no end (else
        /// it lets go after 3 s, as a hold does).
        /// </summary>
        public void Span(float to, float seconds, int ease = 1, bool byPose = false, bool keep = false)
        {
            if (pose == null || cur == null || cur == idle || phase == Phase.Down) return;
            spanFrom = curT;
            spanTo = Mathf.Clamp(to, 0, cur.length);
            phaseFor = Mathf.Max(.01f, seconds);
            phaseT = 0;
            spanEase = ease;
            spanByPose = byPose;
            spanKeep = keep;
            phase = Phase.Span;
        }

        /// <summary>Playing a part of `move` (Go/Span), as opposed to standing, a whole move or another one.</summary>
        public bool InPart(string move) => phase == Phase.Span && cur != null && cur.name == move;

        /// <summary>A move's impact frame (s; 0 if it isn't baked).</summary>
        public float ImpactOf(string move) => RigMove(move)?.impact ?? 0;

        /// <summary>Clip time now of the move playing (0 standing).</summary>
        public float ClipTime => cur == idle ? 0 : curT;

        static readonly System.Collections.Generic.Dictionary<DollMove, float[]> along = new System.Collections.Generic.Dictionary<DollMove, float[]>();

        /// <summary>How far the picture has changed from the move's start at each baked frame (degrees over every piece,
        /// plus the hips' travel in texels): the scale Span's `byPose` paces along.</summary>
        float[] Along(DollMove m)
        {
            if (along.TryGetValue(m, out var a)) return a;
            int stride = DollRig.FrameHead + rig.Motion.pieces.Length;
            int n = m.frames.Length / stride;
            a = new float[Mathf.Max(1, n)];
            for (int i = 1; i < n; i++)
            {
                int o0 = (i - 1) * stride, o1 = i * stride;
                float d = .5f * new Vector2(m.frames[o1] - m.frames[o0], m.frames[o1 + 1] - m.frames[o0 + 1]).magnitude;
                for (int k = DollRig.FrameHead; k < stride; k++) d += Mathf.Abs(Mathf.DeltaAngle(m.frames[o0 + k], m.frames[o1 + k]));
                a[i] = a[i - 1] + d + .01f;
            }
            along[m] = a;
            return a;
        }

        float AlongAt(float[] a, float t)
        {
            float f = Mathf.Clamp(t * rig.Motion.fps, 0, a.Length - 1);
            int i = Mathf.Min(a.Length - 2, (int)f);
            return i < 0 ? 0 : Mathf.Lerp(a[i], a[i + 1], f - i);
        }

        float TimeAlong(float[] a, float v)
        {
            if (a.Length < 2) return 0;
            int i = 0;
            while (i < a.Length - 2 && a[i + 1] < v) i++;
            float u = Mathf.Clamp01((v - a[i]) / Mathf.Max(1e-4f, a[i + 1] - a[i]));
            return (i + u) / rig.Motion.fps;
        }

        /// <summary>A move's length at its own pace (s; 0 if it isn't baked).</summary>
        public float Length(string move) => RigMove(move)?.length ?? 0;

        /// <summary>A move at its own pace (hit: from the start again on every hit; die: held at its end).</summary>
        public void Play(string move)
        {
            var m = pose == null ? null : RigMove(move);
            if (m == null) return;
            Begin(m, move == "hit" ? 0.05f : 0.1f);
            phase = move == "die" ? Phase.Down : Phase.Play;
        }

        /// <summary>Back to standing.</summary>
        public void Rest() => ToIdle(0.1f);

        DollMove RigMove(string name) => rig?.Move(name);

        void ToIdle(float fade)
        {
            if (cur == idle && phase == Phase.Idle) return;
            prev = cur; prevT = curT;
            cur = idle;
            blend = 0; blendTime = fade;
            phase = Phase.Idle;
        }

        void LateUpdate()
        {
            if (paint == null) return;
            Step(roomTime ? Mathf.Min(Time.deltaTime, 0.1f) : Time.deltaTime * Anim.TimeScale * Anim.Speed);
        }

        /// <summary>The moves on by `dt` of battle time (or room time), the pose solved and drawn.</summary>
        void Step(float dt)
        {
            // lying fallen, the far arm's loop stops too
            if (phase != Phase.Down) idleT += dt;
            if (blend < 1)
            {
                blend = Mathf.Min(1, blend + dt / blendTime);
                // the move being left plays on under the blend (the run holds: he has stopped)
                if (prev != idle && prev != null && !prev.loop) prevT = Mathf.Min(prev.length, prevT + dt);
            }
            phaseT += dt;
            switch (phase)
            {
                case Phase.Run:
                    walked += walkSpeed * dt;
                    curT = stride != null ? stride.TimeAt(walked) : Mathf.Repeat(curT + dt, cur.length);
                    break;
                case Phase.Wind:
                    curT = Mathf.Min(cur.raiseEnd, curT + dt * rate);
                    if (curT >= cur.raiseEnd) { phase = Phase.Hold; phaseT = 0; }
                    break;
                case Phase.Hold:
                    curT = Mathf.Min(cur.holdEnd > cur.raiseEnd ? cur.holdEnd : cur.raiseEnd, curT + dt);
                    if (phaseT > 3) Recover(0.3f);
                    break;
                case Phase.Strike:
                    curT = Mathf.Lerp(from, cur.impact, Mathf.Clamp01(phaseT / phaseFor));
                    if (phaseT > 3) Recover(0.3f);
                    break;
                case Phase.Stop:
                    if (phaseT > 3) Recover(0.3f);
                    break;
                case Phase.Recover:
                    curT = Mathf.Lerp(from, cur.length, Mathf.Clamp01(phaseT / phaseFor));
                    if (phaseT >= phaseFor) ToIdle(0.1f);
                    break;
                case Phase.Play:
                    curT += dt;
                    if (curT >= cur.length - (cur.name == "hit" ? HitOut : 0)) ToIdle(cur.name == "hit" ? HitOut : 0.1f);
                    break;
                case Phase.Down:
                    curT = Mathf.Min(cur.length, curT + dt);
                    break;
                case Phase.Span:
                {
                    float u = Mathf.Clamp01(phaseT / phaseFor);
                    u = spanEase == 1 ? 1 - (1 - u) * (1 - u) : spanEase == 2 ? u * u : spanEase == 3 ? u * u * (3 - 2 * u) : u;
                    if (spanByPose && spanTo != spanFrom)
                    {
                        var a = Along(cur);
                        curT = Mathf.Clamp(TimeAlong(a, Mathf.Lerp(AlongAt(a, spanFrom), AlongAt(a, spanTo), u)),
                            Mathf.Min(spanFrom, spanTo), Mathf.Max(spanFrom, spanTo));
                    }
                    else curT = Mathf.Lerp(spanFrom, spanTo, u);
                    if (phaseT >= phaseFor)
                    {
                        if (!cur.loop && spanTo >= cur.length - 1e-3f) ToIdle(.12f);
                        else if (!spanKeep && phaseT > phaseFor + 3) Recover(.3f);
                    }
                    break;
                }
            }
            var t = cur == idle ? idleT : curT;
            if (FollowGear || dress.Changes == 0) dress.Dress(Session.Player);
            Glow(dt);
            if (blend < 1) pose.Solve(prev, prev == idle ? idleT : prevT, cur, t, blend, idleT);
            else pose.Solve(cur, t, null, 0, 0, idleT);
            if (dress.Weapon?.Kind == "bow" && phase != Phase.Down && cur?.name != "hit")
            {
                bowAge += dt;
                float aim = Mathf.SmoothStep(0,1,bowAge/.12f) * Mathf.SmoothStep(1,0,(bowAge-.21f)/.23f);
                float draw = Mathf.SmoothStep(0,1,bowAge/.12f) * Mathf.SmoothStep(1,0,(bowAge-.13f)/.075f);
                pose.Bow(aim,draw);
            }
            // a room walk's leaps on their smooth arc (DollStride.Drop), faded in and out with the walk
            var walking = phase == Phase.Run || (phase == Phase.Idle && prev == run && blend < 1);
            leapW = walking ? Mathf.MoveTowards(leapW, SmoothLeaps ? 1 : 0, dt / LeapFade) : SmoothLeaps ? 1 : 0;
            if (walking && stride != null && leapW > 0)
            {
                if (cur == run) pose.Lift(leapW * (blend < 1 ? blend : 1) * stride.DropAt(curT));
                else pose.Lift(leapW * (1 - blend) * stride.DropAt(prevT));
            }
            paint.Draw(pose);
        }

        /// <summary>The weapon's Sigil glow, pulsing as today's hero's (Fx.SigilGlow: strength 2 to the tier's peak and
        /// back, PulseMs each way), drawn into the picture round the weapon.</summary>
        void Glow(float dt)
        {
            if (dress.Sigil == null || !Fx.SigilFx.TryGetValue(dress.Sigil, out var look) || paint.Rig.Weapon < 0)
            {
                paint.Glow(-1, default, 0, default);
                return;
            }
            glowT += dt;
            var u = Mathf.PingPong(glowT * 1000 / Mathf.Max(1, look.PulseMs), 1);
            var eased = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI);
            paint.Glow(paint.Rig.Weapon, Design.Hex(look.Glow), Mathf.Lerp(2, look.GlowPeak, eased), glowRings);
        }

        /// <summary>The get-hit's last part is cross-faded into standing over this long (s).</summary>
        const float HitOut = 0.12f;

        void OnDestroy()
        {
            if (Shown == this) Shown = null;
            paint?.Dispose();
            paint = null;
        }
    }
}
