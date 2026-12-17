using System;
using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>
    /// The block fight in the main game: the build a hero fights with on a map (from his saved books, BlockBooks), which fights it
    /// takes, and a fight made ready with the story fight's own settings (reward scale, the gate guard's lesson, the zone
    /// for gather drops). The screens are Game/Screens/BlockMapFight.cs and BlockBattleScreen; the end is FightPay + FightEnd.
    /// </summary>
    public static class BlockMain
    {
        /// <summary>
        /// The block weapon rule for a weapon item, whoever holds it: the block weapon named by its kind (Db.WeaponKind: sword,
        /// axe, dagger, darts, staff, wand), from any class's list, so a warrior with a staff swings the staff's way; a kind
        /// with none (hammer) or no weapon at all gets the class's starting weapon. Its hits gain from the holder's own class
        /// stat (Player.HitStat), as all gear does.
        /// </summary>
        public static BlockWeapon WeaponFor(ItemDef weapon, string classId)
        {
            var w = weapon != null && weapon.IsWeapon ? Rule(Db.WeaponKind(weapon)) : null;
            if (w != null) return w;
            var cls = Db.Data.Blocks.Classes[classId];
            return cls.Weapon(cls.Start.Weapon);
        }

        /// <summary>The block weapon of this kind from any class's list, or null.</summary>
        public static BlockWeapon Rule(string kind) =>
            kind == null ? null : kind == "bow" ? Db.Data.Blocks.Ranger.Weapon :
            Db.Data.Blocks.Classes.Values.SelectMany(c => c.Weapons).FirstOrDefault(w => w.Id == kind);

        /// <summary>True when this weapon item has its own block weapon (false: it falls to the class's starting one).</summary>
        public static bool HasOwnRule(ItemDef weapon) => weapon != null && weapon.IsWeapon && Rule(Db.WeaponKind(weapon)) != null;

        /// <summary>
        /// The build a hero fights with on a map, made fresh each time: the three kinds and the Special he set (BlockBooks;
        /// the class's start until he sets them), the weapon in his hand's rule.
        /// </summary>
        public static BlockBuild Build(Player hero)
        {
            var b = BlockBuild.Of(hero.Data.ClassId, BlockBooks.Loadout(hero));
            b.Weapon = WeaponFor(hero.Weapon, hero.Data.ClassId);
            return b;
        }

        /// <summary>
        /// Why a fight stays on the old (turn-based) fight, or null: it is a block fight. `def` is the monster before an Elite
        /// affix (an affix adds numbers and a status on hit, both shown). The block fight does not show or run yet: a Heroic
        /// rematch, a monster that runs away (the Lucky Impling), changes form or element, has a shell, heals itself, or stuns
        /// or freezes the hero. A Spire floor (`towerFloor`) is judged by its floor's monster, twists and all (FloorOldReason).
        /// </summary>
        public static string OldFightReason(MonsterDef def, bool heroic = false, int towerFloor = 0)
        {
            if (towerFloor > 0) return FloorOldReason(towerFloor);
            // A Spire floor's Heroic boss is a floor monster like any other (its pay is the floor's): only a rematch waits.
            if ((heroic || def.IsHeroic) && def.Tower == null) return "a Heroic rematch";
            if (Monsters.IsLucky(def.Id) || def.Lucky || (def.EscapeAfter ?? 0) > 0) return "it runs away";
            if (def.Tower != null) return null;
            if (def.Phase != null) return "it changes form";
            if (def.Shell != null) return "it has a shell";
            var attacks = def.Attacks.Concat(def.Phase?.Attacks ?? new List<MonsterAttack>());
            if (attacks.Any(a => (a.Heal ?? 0) != 0)) return "it heals itself";
            if (attacks.Any(a => a.Applies != null && a.Applies.Any(x => !x.Self && Db.Status(x.Status).Stun))) return "it stuns";
            return null;
        }

        /// <summary>Why a Spire floor stays on the old fight, or null: its monster as the floor makes it (a Shell twist is a shell).</summary>
        public static string FloorOldReason(int floor) => OldFightReason(Tower.FloorMonster(floor));

        /// <summary>
        /// A Spire floor's monster in a block fight: the floor's monster (moved up the level curve, Heroic for a boss floor,
        /// twists on), then the map's block numbers for its kind (Scaled), then the Spire's (BlockData.Tower): its flight's,
        /// whose damage rises by Rise a floor above the flight's first; a Heroic boss floor takes `boss` instead. One
        /// monster: a floor's data names one.
        /// </summary>
        public static MonsterDef Floor(int floor)
        {
            var raw = Tower.FloorMonster(floor);
            var m = Scaled(raw, "spire_foot");
            var t = Db.Data.Blocks.Tower;
            var fl = Tower.FlightOf(floor);
            bool boss = Tower.FloorDef(floor).Heroic;
            if (t == null || !t.TryGetValue(boss ? "boss" : fl.Id, out var s)) return m;
            double damage = s.Damage * (boss ? 1 : 1 + s.Rise * (floor - fl.First));
            double hp = s.Hp;
            if (t.TryGetValue("floor_" + floor, out var adjustment))
            {
                hp *= adjustment.Hp;
                damage *= adjustment.Damage;
            }
            if (hp == 1 && damage == 1) return m;
            var c = m.Clone();
            c.Hp = Math.Max(1, JsMath.Round(m.Hp * hp));
            c.Damage = new[] { JsMath.Round(m.Damage[0] * damage), JsMath.Round(m.Damage[1] * damage) };
            return c;
        }

        /// <summary>
        /// A Spire floor as a block fight, ready to run: this hero as he stands (TowerPanel.StartFloor fills his HP first; the
        /// end puts back what he came with), his build, the floor's monster (Floor). It pays nothing of its own (the floor
        /// monster has no rewards: SpireHunt pays through FightEnd); no gather drops, no mana. Its twists ride
        /// on the monster (MonsterDef.Tower): the starting statuses start on (timed from the first moment), the enrage turn
        /// is the block fight's turn clock (Rules.Turn seconds a turn), No Potions turns the Potion button off.
        /// </summary>
        public static BlockFight StartFloor(Player hero, int floor, IRng rng, bool board)
        {
            var f = new BlockFight(hero, Build(hero), new List<MonsterDef> { Floor(floor) }, rng, board, "spire_foot", campaign: true);
            foreach (var b in f.Line)
            {
                b.ZoneId = null;
                b.NoMana = true;
            }
            return f;
        }

        /// <summary>Seconds into a fight a monster starts to enrage (its enrage turn on the block fight's turn clock).</summary>
        public static double EnrageSeconds(MonsterDef m) =>
            (m.Tower?.EnrageAt ?? (int)(m.Boss ? Db.B.Enrage.BossTurns : Db.B.Enrage.Turns)) * Db.Data.Blocks.Turn;

        /// <summary>
        /// A twist's line as the block fight has it: a turn count becomes seconds (Short Fuse's enrage, a starting status's
        /// length); Unshakable (no stun or Freeze: none in a block fight) keeps its cast from being pushed back (BlockFight);
        /// the rest reads as written.
        /// </summary>
        public static string TwistText(TwistDef tw)
        {
            double turn = Db.Data.Blocks.Turn;
            if (tw.Unshakable) return "Its cast can't be pushed back.";
            if (tw.Shell != null) return tw.Text + " A damaging triple or Special also cracks it.";
            if (tw.ShortFuse) return $"Enrages after {Math.Round(Db.B.Tower.ShortFuse * turn)} s.";
            if (tw.Starts != null && tw.Starts.Count > 0)
                return $"{tw.Text.TrimEnd('.')} for {Math.Round(tw.Starts.Max(a => a.Turns) * turn)} s.";
            return tw.Text;
        }

        /// <summary>A map fight's kind for its block numbers (BlockData.Main): guard (a road's gate guard), boss, tough or normal.</summary>
        public static string Kind(MonsterDef m, string roomId) =>
            m.Boss && Db.HasRoom(roomId) && Travel.IsGuard(Db.Room(roomId)) ? "guard" : m.Boss ? "boss" : m.Tough ? "tough" : "normal";

        /// <summary>
        /// The monster as a map's block fight has it: HP and damage scaled by its kind's block numbers, on a copy (the
        /// data and the turn-based fight keep the monster's own; the id, rewards and everything else stay).
        /// </summary>
        public static MonsterDef Scaled(MonsterDef m, string roomId)
        {
            var main = Db.Data.Blocks.Main;
            if (main == null || !main.TryGetValue(Kind(m, roomId), out var s) || (s.Hp == 1 && s.Damage == 1)) return m;
            var c = m.Clone();
            c.Hp = Math.Max(1, JsMath.Round(m.Hp * s.Hp));
            c.Damage = new[] { JsMath.Round(m.Damage[0] * s.Damage), JsMath.Round(m.Damage[1] * s.Damage) };
            return c;
        }

        /// <summary>
        /// The line a map fight brings: the monster as Scaled makes it, split into copies sharing its HP when its kind's block
        /// numbers say so (BlockScale.Each: about that much HP a monster, at most Most). A boss, an Elite and a mimic keep
        /// their size and come alone. The line pays the monster's own reward once, at its end (the last Battle's rewards).
        /// </summary>
        public static List<MonsterDef> Line(MonsterDef m, string roomId)
        {
            var one = Scaled(m, roomId);
            var main = Db.Data.Blocks.Main;
            if (main == null || !main.TryGetValue(Kind(m, roomId), out var s) || s.Each <= 0 || m.Boss || m.Elite != null
                || m.ChestLoot || m.Id == "mimic")
                return new List<MonsterDef> { one };
            int count = Math.Max(1, Math.Min(Math.Max(1, s.Most), (int)JsMath.Round(one.Hp / s.Each)));
            if (count == 1) return new List<MonsterDef> { one };
            var each = one.Clone();
            each.Hp = Math.Max(1, JsMath.Round(one.Hp / (double)count));
            return Enumerable.Repeat(each, count).ToList();
        }

        /// <summary>The story fight's reward scale (BattleScreen.Enter): a boss no quest wants is a rematch, a gate guard never is.</summary>
        public static double RewardScale(Player hero, MonsterDef monster, string roomId)
        {
            if (monster.IsHeroic) return Db.B.Heroic.Rewards;
            if (monster.Boss && !Quests.NeedsKill(hero, monster.Id) && !(Db.HasRoom(roomId) && Travel.IsGuard(Db.Room(roomId))))
                return Db.B.BossRepeatRewards;
            return 1;
        }

        /// <summary>A gate guard not beaten yet: the fight is the lesson (BattleScreen.Enter's Tutorial).</summary>
        public static bool Lesson(Player hero, string roomId) =>
            Db.HasRoom(roomId) && Travel.IsGuard(Db.Room(roomId)) && !hero.Data.GuardsBeaten.Contains(roomId);

        /// <summary>A copy with its HP and damage scaled (the quick feed's boss and Elite numbers, a patrol's leader).</summary>
        static MonsterDef Tougher(MonsterDef m, double hp, double damage)
        {
            var c = m.Clone();
            c.Hp = Math.Max(1, JsMath.Round(m.Hp * hp));
            if (damage != 1) c.Damage = new[] { JsMath.Round(m.Damage[0] * damage), JsMath.Round(m.Damage[1] * damage) };
            return c;
        }

        /// <summary>
        /// A map fight against the line a monster brings (Line), ready to run: this hero as he stands (HP, gear, bag), his build, the story fight's
        /// settings on its Battle. A gate guard's lesson gives one Health Potion to a hero with none (`potionGiven`).
        /// </summary>
        public static BlockFight Start(Player hero, MonsterDef monster, string zoneId, string roomId, IRng rng, bool board,
            out bool potionGiven)
        {
            potionGiven = false;
            bool lesson = Lesson(hero, roomId);
            if (lesson && hero.CountItem("health_potion") == 0)
            {
                hero.AddItem("health_potion", 1);
                potionGiven = true;
            }
            var line = Line(monster, roomId);
            List<OpeningRun.Spawn> pack = null;
            BlockPatrol patrol = null;
            var stream = Db.Data.Blocks.Stream;
            bool fast = OpeningRun.Wood.Cleared(hero);
            // The quick feed (BlockFight.FastHand) makes a story boss far shorter than it was set for: it gets its own scale there.
            if (fast && stream?.Fast != null && Kind(monster, roomId) == "boss" && line.Count == 1)
            {
                line[0] = Tougher(line[0], stream.Fast.BossHp, stream.Fast.BossDamage);
            }
            // An Elite after the opening: it leads its zone's patrol (the same waves), its HP x Fast.EliteHp; in a zone without
            // one it gets only that scale. Its affix, rewards and pick of three stay (PackLeader is the Elite as met).
            bool elite = fast && !lesson && monster.Elite != null && !monster.Boss && stream?.Fast != null;
            bool elitePatrol = elite && zoneId != null && stream.Patrols != null && stream.Patrols.ContainsKey(zoneId);
            if (elite && !elitePatrol && line.Count == 1)
            {
                line[0] = Tougher(line[0], stream.Fast.EliteHp, stream.Fast.EliteDamage);
            }
            if (fast && !lesson && !monster.Boss && (monster.Elite == null || elitePatrol) && !monster.ChestLoot && monster.Id != "mimic")
            {
                // Lines normally share a definition. A moving target needs its own identity and clock.
                pack = new List<OpeningRun.Spawn>();
                // Each spawn's gap after the one before it: a later wave's first one waits the patrol's Every (the opening's clock).
                var gaps = new List<double>();
                if (!monster.Lucky && zoneId != null && stream.Patrols.TryGetValue(zoneId, out patrol))
                {
                    // A leader's HP scale: the patrol's Hp, or its monster's own LeaderHp. An Elite takes Fast.EliteHp times its
                    // monster's share of that (LeaderHp / Hp: an Ash Imp, which shrugs off Fire, leads lighter as an Elite too).
                    double own = patrol.LeaderHp != null && patrol.LeaderHp.TryGetValue(monster.Id, out double o) ? o : patrol.Hp;
                    var leader = monster.Elite != null
                        ? Tougher(Scaled(monster, roomId), stream.Fast.EliteHp * (patrol.Hp > 0 ? own / patrol.Hp : 1), stream.Fast.EliteDamage)
                        : Tougher(Scaled(monster, roomId), own, 1);
                    line = new List<MonsterDef> { leader };
                    gaps.Add(stream.PackGap);
                    var waves = patrol.AllWaves;
                    for (int w = 0; w < waves.Count; w++)
                        for (int k = 0; k < waves[w].Count; k++)
                        {
                            var follower = Scaled(Db.Monster(waves[w][k]), roomId).Clone();
                            follower.Hp = Math.Max(1, JsMath.Round(follower.Hp * patrol.FollowerHp));
                            line.Add(follower);
                            gaps.Add(w > 0 && k == 0 ? patrol.Every ?? stream.Every : stream.PackGap);
                        }
                }
                for (int i = 0; i < line.Count; i++)
                {
                    line[i] = line[i].Clone();
                    pack.Add(new OpeningRun.Spawn { Def = line[i], Index = i, Gap = i < gaps.Count ? gaps[i] : stream.PackGap,
                        CastScale = patrol?.Cast ?? 1, Small = patrol != null && i > 0 });
                }
            }
            var f = new BlockFight(hero, Build(hero), line, rng, board, roomId, spawns: pack, campaign: true);
            foreach (var b in f.Line)
            {
                if (patrol != null) b.PackLeader = monster;
                b.ZoneId = zoneId;
                b.RewardScale = RewardScale(hero, monster, roomId);
                b.Tutorial = lesson;
                b.NoMana = true;
            }
            return f;
        }
    }
}
