using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The paper hero in a fight: its moves played on the battle's clock (Anim: the x2 speed, the hit stop and the slow
    /// motion), drawn every frame into the picture its figure shows. The battle tells it its beats: a blow's wind-up,
    /// strike, impact and recovery, a cast's gathering and release, a hit, going down. On when the "Paper hero" option is
    /// on, the moves file is baked (Resources/DollMotion/doll.json) and the kit's drawings are in the game; until the gear
    /// is drawn on it (job 4 of docs/WEEK_PLAN_2026-11-30.md) it wears kit a and its own sword, so only a warrior.
    /// </summary>
    public sealed class DollHero : MonoBehaviour
    {
        /// <summary>The kit it wears until gear shows on it.</summary>
        public const string Kit = "a";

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
            if (player.Data.ClassId != "warrior") return "the paper hero holds only its own sword so far (warriors)";
            if (Rig(out var why) == null) return why;
            foreach (var name in rig.Names)
                if (!Art.Has(PieceKey(Kit, name))) return "the kit's drawing " + PieceKey(Kit, name) + " is missing (run scripts/unity_art.py)";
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

        /// <summary>A paper hero for this figure's picture, or null if it can't be made (said in the log).</summary>
        public static DollHero Make(Transform host)
        {
            var r = Rig(out var why);
            if (r == null) return null;
            DollPaint paint;
            try { paint = new DollPaint(r, Look, Kit); }
            catch (System.Exception e) { Debug.Log("drakepg paper hero: today's hero instead, " + e.Message); return null; }
            var d = host.gameObject.AddComponent<DollHero>();
            d.paint = paint;
            d.pose = new DollPose(r);
            d.idle = r.Move("idle");
            d.cur = d.prev = d.idle;
            d.Step(0);
            return d;
        }

        DollPaint paint;
        DollPose pose;
        DollMove idle, cur, prev;
        float curT, prevT, idleT, blend = 1, blendTime = 0.1f;
        enum Phase { Idle, Wind, Hold, Strike, Stop, Recover, Play, Down }
        Phase phase = Phase.Idle;
        float rate, from, phaseT, phaseFor;

        /// <summary>The picture the figure shows (drawn every frame).</summary>
        public Sprite Sprite => paint?.Sprite;
        /// <summary>A copy of the picture now, for an afterimage.</summary>
        public Sprite Snapshot() => paint?.Snapshot();
        public string Doing => phase + " " + cur?.name;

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
            Step(Time.deltaTime * Anim.TimeScale * Anim.Speed);
        }

        /// <summary>The moves on by `dt` of battle time, the pose solved and drawn.</summary>
        void Step(float dt)
        {
            // lying fallen, the far arm's loop stops too
            if (phase != Phase.Down) idleT += dt;
            if (blend < 1)
            {
                blend = Mathf.Min(1, blend + dt / blendTime);
                // the move being left plays on under the blend
                if (prev != idle && prev != null) prevT = Mathf.Min(prev.length, prevT + dt);
            }
            phaseT += dt;
            switch (phase)
            {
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
            }
            var t = cur == idle ? idleT : curT;
            if (blend < 1) pose.Solve(prev, prev == idle ? idleT : prevT, cur, t, blend, idleT);
            else pose.Solve(cur, t, null, 0, 0, idleT);
            paint.Draw(pose);
        }

        /// <summary>The get-hit's last part is cross-faded into standing over this long (s).</summary>
        const float HitOut = 0.12f;

        void OnDestroy()
        {
            paint?.Dispose();
            paint = null;
        }
    }
}
