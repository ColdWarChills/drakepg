using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>Short interruptible animation beats. The simulation owns all damage and timing.</summary>
    internal sealed class BlockEffects
    {
        const float Ground = 500, Target = 950;
        // A walk-in starts this far right of the monster's place.
        const float WalkFrom = 380;
        readonly float home, chest;
        float aim, foeScale;
        readonly Transform world;
        readonly BlockFight f;
        readonly Figure hero;
        Figure foe;
        readonly DollHero doll;
        Paper paper;
        readonly Color light;
        int beaten;
        readonly RoomLayers layers;
        readonly Fx.StatusLooks looks;
        readonly SpriteRenderer warning;
        readonly bool ranged;
        bool charged;
        int gesture, lane;
        float recoil, lunge, step;
        double lastCue;
        readonly List<(string, bool, long)> marks = new List<(string, bool, long)>();

        public BlockEffects(Transform world, BlockFight fight)
        {
            this.world = world;
            f = fight;
            var p = f.Hero;
            ranged = p.WeaponDamageType == "magic";
            home = ranged ? 330 : 690;
            var room = Db.Room(f.Room ?? f.Encounter.Room);
            if (room.Scene != null) layers = RoomLayers.Build(world, room.Scene, 640, 90);
            else Backdrop.Draw(world, room.Background, room.Backdrop, 90);
            if (room.Ambient != null) Fx.Ambient(world, room.Ambient);
            if (DollHero.For(p))
            {
                var holder = new GameObject("Block hero");
                holder.transform.SetParent(world, false);
                doll = DollHero.Make(holder.transform, shared: false);
                if (doll != null)
                {
                    doll.FollowGear = false;
                    doll.Dressed.Dress(p);
                }
            }
            hero = doll != null ? Figure.CreateDoll(world, home, Ground, p.Look, doll.Sprite)
                : Figure.Create(world, home, Ground, p.Look, 1, p.Weapon);
            if (doll == null) hero.EnableBend();
            light = Color.Lerp(Figure.LightOf(room), Color.white, .4f);
            hero.SetLight(light);
            beaten = f.Beaten;
            MakeFoe(f.Enemy.Def);
            if (f.Enemy.Def.Boss)
                Props.Glow(world, Target, Ground - 145, Design.Hex(0xd0f89d, .24f), 10, 9, Design.Depth(Ground) - 2);
            chest = Ground - hero.TopY * .53f;
            looks = new Fx.StatusLooks(world);
            warning = Props.Glow(world, Target, aim, Color.clear, 7, 7, Design.Depth(Ground) - 1);
            Fx.Dust(world, home, Ground, 4);
            Fx.Dust(world, Target, Ground, 5);
        }

        // The monster in front: its figure at its place (scaled to fit), lit by the room, paper when the shaders run.
        void MakeFoe(MonsterDef def)
        {
            foe = Figure.Create(world, Target, Ground, def.Look, -1);
            foe.SetScale(Mathf.Min(1, 268 / Mathf.Max(1, foe.TopY)));
            foeScale = foe.transform.localScale.y;
            foe.SetLight(light);
            foe.EnableBend();
            aim = Ground - foe.TopY * .54f;
            paper = Paper.On ? Paper.Attach(foe, foe.TopY * 2.6f) : null;
            charged = false;
        }

        // A chain: the one that fell folds (or poofs) where it stood, and the next one's figure walks in from the right.
        // A plain swap; its looks are the visuals job's.
        void NextFoe()
        {
            beaten = f.Beaten;
            var old = foe;
            looks.Clear("enemy");
            warning.color = Color.clear;
            if (paper != null) _ = paper.Fold(Ground, (x, w) => Fx.Dust(world, x, Ground, 12));
            else Fx.DeathPoof(world, Target, aim, 0x92bb65);
            Anim.After(paper != null ? 1.6f : .05f, () => { if (old != null) Object.Destroy(old.gameObject); });
            MakeFoe(f.Enemy.Def);
        }

        public void Sync(string side)
        {
            var fig = side == "player" ? hero : foe;
            marks.Clear();
            foreach (var s in f.Battle.Statuses(side))
                marks.Add((s.Def.Id, s.Def.Harmful, s.Def.Tint ?? (s.Def.Id == "burn" ? 0xff7629 : 0x9ade83)));
            looks.Sync(side, marks, side == "player" ? home : Target, Ground, fig.DrawnWidth * fig.transform.localScale.y,
                fig.TopY, fig.Facing, fig);
        }

        public void Step(float dt)
        {
            dt *= Anim.Speed * Anim.TimeScale;
            if (f.Beaten != beaten && !f.Won) NextFoe();
            layers?.Tick(640, dt);
            looks.Step();
            looks.Follow("player", home, Ground, hero);
            looks.Follow("enemy", Target, Ground, foe);
            float t = (float)f.Time;
            if (charged != f.Heavy)
            {
                charged = f.Heavy;
                foe.Bend?.Pose(charged ? -11 : 0, charged ? .24f : 0);
                if (charged) { Sfx.Play("warning"); Fx.CastCircle(world, Target, Ground, 0xff6046, 630); }
            }
            warning.color = Design.Hex(0xff3e1a, charged ? .5f + .2f * Mathf.Sin(t * 11) : 0);
            if (charged && t > lastCue + .27)
            {
                lastCue = t;
                Fx.Dust(world, Target + Random.Range(-92, 92), Ground, 2);
            }
            recoil = Mathf.MoveTowards(recoil, 0, dt * 6);
            lunge = Mathf.MoveTowards(lunge, 0, dt * 4);
            step = Mathf.MoveTowards(step, 0, dt * 4);
            float walk = f.Walking ? WalkFrom * (float)(f.WalkIn / f.Rules.WalkIn) : 0;
            foe.SetFeet(Target + walk - 45 * Mathf.Sin(lunge * Mathf.PI) + 10 * recoil * Mathf.Sin(recoil * 15), Ground);
            foe.transform.localScale = new Vector3(-foeScale, foeScale * (1 + .014f * Mathf.Sin(t * 3)), 1);
            hero.SetFeet(home + (ranged ? 7 : 43) * Mathf.Sin(step * Mathf.PI), Ground);
        }

        void Gesture(bool big)
        {
            int id = ++gesture;
            float beat = big ? .115f : .07f;
            step = 1;
            doll?.Wind(ranged ? "cast" : "attack", beat);
            hero.Bend?.Pose(12, .13f, beat * 2);
            Anim.After(beat, () => { if (id == gesture) doll?.Strike(beat); });
            Anim.After(beat * 2, () => { if (id == gesture) doll?.Recover(beat * 2); });
        }

        // Two curved fans of cut stars and leaves, swept outward from the contact point.
        void Fan(float x, float y, long dye, int number)
        {
            for (int i = 0; i < number; i++)
            {
                float a = i * 2 * Mathf.PI / number;
                float r = i % 2 == 0 ? 125 : 83;
                var bit = Fx.Image(world, i % 2 == 0 ? Fx.Tex.Star : Fx.Tex.Leaf, x, y, dye, 1, .9f);
                Anim.Float(0, 1, .52f, u =>
                {
                    if (bit == null) return;
                    float angle = a + u * .88f, reach = r * u * (2 - u);
                    bit.transform.position = Design.World(x + reach * Mathf.Cos(angle), y + reach * Mathf.Sin(angle) + 45 * u * u);
                    bit.transform.localRotation = Quaternion.Euler(0, 0, 360 * u + 50 * a);
                    bit.color = Design.Hex(dye, 1 - u * u);
                }, Ease.Linear).OnComplete(() => { if (bit != null) Object.Destroy(bit.gameObject); });
            }
        }

        void Signature(string name)
        {
            if (name == "Firestorm")
            {
                Fx.CastCircle(world, Target, Ground, 0xff842f, 600);
                for (int i = -1; i <= 1; i++)
                {
                    int k = i;
                    Anim.After((k + 1) * .075f, () =>
                    {
                        var at = new Vector2(Target + k * 65, aim + 36);
                        _ = Fx.Projectile(world, at + new Vector2(-155, -245), at, Fx.Colors("fire"), 195, "fire");
                        Anim.After(.195f, () => Fx.ElementBurst(world, at.x, at.y, "fire", .85f));
                    });
                }
                Fan(Target, aim, 0xffcd6b, 16);
            }
            else if (name == "Breaker")
            {
                Fx.Shockwave(world, Target, Ground, 0xffb03e, 3.8f, .32f);
                Fx.Lightning(world, new Vector2(Target - 58, 206), new Vector2(Target, Ground), 0xffd469, 2);
                Fan(Target, aim, 0xffdc83, 18);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    Anim.After(k * .09f, () => Fx.Slash(world, Target + (k - 1) * 47, aim + k * 14, k == 1 ? -1 : 1,
                        k == 1 ? 0xb9ff6c : 0xd5a3ff, 30 * (k - 1), true));
                }
                Fan(Target, aim, 0xb4e86a, 14);
            }
            Sfx.Play("explode");
        }

        public void Show(List<BattleEvent> events)
        {
            bool big = false;
            foreach (var e in events)
            {
                switch (e.Kind)
                {
                    case "special":
                    case "run":
                        big = e.Left == 3 || e.Kind == "special";
                        Gesture(big);
                        if (big)
                        {
                            Fx.HitStop(38 * Anim.Speed);
                            GameRoot.I.Shake(.14f, 5);
                            if (e.Success) Ui.FloatText(home - 104, chest - 70, "Flow +15%", Design.Hex(0xffdf83), 25, jitterX: 0);
                        }
                        if (e.Kind == "special") Signature(e.Move);
                        else if (e.Move == "Shout" || e.Move == "Guard")
                        {
                            Fx.Aura(world, home, Ground, e.Move == "Shout" ? 0xffb445 : 0x85e2ff);
                            Sfx.Play("charge");
                        }
                        break;
                    case "miss":
                    case "hit":
                        bool outgoing = e.Source == "player";
                        if (e.MoveId == "swing") { big = false; Gesture(false); }
                        if (!outgoing)
                        {
                            lunge = 1;
                            if (e.Move == "Root Crush")
                            {
                                Fx.Shockwave(world, home, Ground, 0xff885c, 3.8f);
                                Fx.Dust(world, home, Ground, 12);
                                GameRoot.I.Shake(.16f, 7);
                            }
                            if (ranged || e.DamageType == "magic")
                                _ = Fx.Projectile(world, new Vector2(Target - 50, aim), new Vector2(home, chest), Fx.Colors(e.Element), 170, e.Element);
                        }
                        else if (ranged)
                            _ = Fx.Projectile(world, new Vector2(home + 66, chest - 50), new Vector2(Target, aim), Fx.Colors(e.Element), 155, e.Element);
                        float x = outgoing ? Target : home, y = outgoing ? aim : chest;
                        if (e.Kind == "miss") { Ui.FloatText(x, y, "Miss", Felt.Cream, 25); Sfx.Play("miss"); break; }
                        if (outgoing)
                        {
                            recoil = 1;
                            paper?.Hit(x + Random.Range(-36, 36), y + Random.Range(-30, 30), big ? .85f : .28f, e.Element);
                            paper?.Wounded((float)(f.Enemy.Hp / f.Enemy.MaxHp));
                            if (e.Element != null) Fx.ElementBurst(world, x, y, e.Element, big ? 1 : .48f);
                            else if (!ranged) Fx.Slash(world, x, y, 1, e.Move == "Poison" ? 0xaaff75 : 0xffeaae, Random.Range(-34, 34), big);
                            if (big) Fx.CritFlare(world, x, y, 0xffda73);
                        }
                        else if (f.Cover <= 0 && f.Shield <= 0)
                        {
                            gesture++;
                            doll?.Play("hit");
                            hero.Bend?.Pose(-13, .12f, .1f);
                        }
                        Fx.HitSparks(world, x, y, e.DamageType == "magic", e.Crit);
                        Fx.WhiteFlash(outgoing ? foe : hero, big ? 110 : 55);
                        // A hit that did nothing says why, never a bare "0": the foe's resist ate it, or the hero's guard did.
                        string said = e.Absorbed ? "Absorbed" : e.Damage >= .5 ? e.Damage.ToString("0") : outgoing ? "Resisted" : "Blocked";
                        Ui.FloatText(x, y - 28, said, outgoing ? e.Crit ? Design.Hex(0xffca49) : Felt.Cream :
                            Design.Hex(0xff947f), said.Length > 4 ? 27 : big || e.Crit ? 43 : 31, said.Length > 4 ? null : e.Payoff != null ? Db.Status(e.Payoff)?.Name ?? e.Payoff : e.Crit ? "Critical" : null,
                            207, (lane++ % 3 - 1) * 42);
                        Sfx.Play(big || e.Crit ? "crit" : outgoing && !ranged ? "slash" : "hit");
                        break;
                    case "heal":
                        Fx.HealSparkles(world, home, Ground);
                        Fx.HealPluses(world, home, Ground, 0x91f58a);
                        Ui.FloatText(home, chest, e.Hp > 0 ? $"+{e.Hp}" : "Full HP", Design.Hex(0xbaff97));
                        Sfx.Play("heal");
                        break;
                    case "tick":
                        bool foeTick = e.Target == "enemy";
                        Fx.StatusPuff(world, foeTick ? Target : home, foeTick ? aim : chest, Db.Status(e.Status).Tint ?? 0xff9944);
                        // A tick can be a heal (Regen): show the heal, never a "0".
                        if (e.Heal > 0 && e.Damage <= 0)
                            Ui.FloatText(foeTick ? Target : home, foeTick ? aim : chest, $"+{e.Heal:0}", Design.Hex(0xbaff97), 24, Db.Status(e.Status).Name);
                        else if (e.Damage > 0)
                            Ui.FloatText(foeTick ? Target : home, foeTick ? aim : chest, e.Damage.ToString("0"), Design.Hex(0xfad680), 24, Db.Status(e.Status).Name);
                        break;
                    case "defend":
                        Fx.Aura(world, home, Ground, 0x89eaff);
                        Fx.CastCircle(world, home, Ground, 0x89eaff, 500);
                        Sfx.Play("equip");
                        break;
                    case "clean":
                        Fx.Deflect(world, home + 45, chest, -1, 0x95edff);
                        Fan(home, chest, 0x9df6ff, 10);
                        Ui.FloatText(home, chest - 50, "Clean block!", Ice, 27);
                        Sfx.Play("block");
                        break;
                    case "full": Ui.FloatText(948, 531, "Full: lost", Design.Hex(0xffc28d), 22); break;
                    case "buff": Fx.Aura(world, Target, Ground, 0xb1cd75); break;
                    case "phase":
                    case "enrage":
                        Ui.FloatText(641, 202, e.Kind == "phase" ? "The Thornheart quickens!" : $"Enraged  +{f.Battle.Enrage:P0}",
                            Design.Hex(0xffdfa0), 29);
                        Sfx.Play("omen");
                        Fx.Shockwave(world, Target, Ground, 0xff782e, 4);
                        break;
                }
            }
        }

        static readonly Color Ice = Design.Hex(0x9df6ff);

        public void Finish()
        {
            gesture++;
            warning.color = Color.clear;
            looks.Clear("player");
            looks.Clear("enemy");
            Sfx.Play(f.Won ? "victory" : "defeat");
            if (!f.Won) { doll?.Play("die"); hero.Bend?.Pose(-28, .8f); return; }
            foe.Bend?.Pose(0, 0);
            if (paper != null) _ = paper.Fold(Ground, (x, w) => Fx.Dust(world, x, Ground, 12));
            else Fx.DeathPoof(world, Target, aim, 0x92bb65);
        }
    }
}
