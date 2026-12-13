using System;
using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A fight a map starts, as a block fight (BlockBattleScreen with this as its Map): the monster made as the story
    /// fight makes it (a mimic sized to the zone, an Elite's affix), the hero as he stands (BlockMain.Start), the flee rule
    /// on the pause card, and the end through FightEnd, shared with the turn-based fight. No chest, page or tier.
    /// </summary>
    public sealed class MapFight
    {
        public readonly BattleSetup Setup;
        /// <summary>The monster as fought (an Elite's or a mimic's copy).</summary>
        public readonly MonsterDef Monster;
        public readonly BlockFight Fight;
        readonly bool potionGiven;
        PayoutSlip payout;
        bool done;

        /// <summary>
        /// The screen for a fight a room starts: a block fight while BlockMode.Fights is on and the block fight can run this
        /// one honestly (BlockMain.OldFightReason), else the turn-based BattleScreen as before.
        /// </summary>
        public static GameScreen Screen(BattleSetup setup)
        {
            if (!BlockMode.Fights || !Session.HasPlayer || setup.TowerFloor > 0) return new BattleScreen(setup);
            var baseDef = Db.Monster(setup.Mimic ? "mimic" : setup.MonsterId);
            if (BlockMain.OldFightReason(baseDef, setup.Heroic, setup.TowerFloor) != null) return new BattleScreen(setup);
            return new BlockBattleScreen(new MapFight(setup));
        }

        MapFight(BattleSetup setup)
        {
            Setup = setup;
            var zone = Db.Zone(setup.ZoneId);
            var baseDef = setup.Mimic ? Monsters.MakeMimic(zone, Dice.Rng) : Db.Monster(setup.MonsterId);
            Monster = setup.Elite != null ? Monsters.MakeElite(baseDef, setup.Elite) : baseDef;
            Fight = BlockMain.Start(Session.Player, Monster, setup.ZoneId, setup.RoomId, Dice.Rng, BlockMode.Board, out potionGiven);
        }

        /// <summary>The screen is up: the play record's start, what the monster brings (Elite, grit, the lesson's potion) said once, its notes on hover.</summary>
        public void Entered(BlockBattleScreen screen)
        {
            PlayLog.FightStart(Setup, Monster, Fight.Hero);
            var affix = Monster.Elite != null ? Db.Affix(Monster.Elite.Affix) : null;
            if (affix != null) Ui.Toast($"Elite {affix.Name}: {affix.Description}", Palette.TextGold);
            double grit = Fight.Battle.Grit;
            if (grit > 0) Ui.Toast($"Your grit from earlier tries: +{Math.Round(grit * 100)}% damage.", Palette.TextGood);
            if (potionGiven) Ui.Toast("You get a Health Potion for this fight.", Palette.TextGood);
            // The monster's sheet: hover it for what it does (its trait, an Elite's affix, Tough, grit).
            var lines = new List<string>();
            if (affix != null) lines.Add($"{affix.Name}: {affix.Description}");
            if (Monster.Tough) lines.Add("Tough: it hits hard. Hit it where it is weak.");
            if (!string.IsNullOrEmpty(Monster.Trait)) lines.Add(Monster.Trait);
            if (grit > 0) lines.Add($"Grit: you deal +{Math.Round(grit * 100)}% damage to it.");
            if (lines.Count == 0) return;
            var hover = Ui.Rect(screen.Root, 836, 16, 430, 112, new Color(0, 0, 0, 0));
            hover.pickingMode = PickingMode.Position;
            hover.name = "foe-notes";
            Tooltip.Attach(hover, Monster.Name, string.Join("\n", lines));
        }

        /// <summary>
        /// The pause card's way out, by the story fight's flee rule: a boss can't be run from; otherwise a roll at the
        /// fight's flee chance. Got away: back in the room (the monster stays). Not: the card closes and the monster's blow
        /// lands at once (the turn the old fight gives it).
        /// </summary>
        public void PauseCard(VisualElement panel, Dictionary<string, Action> clicks, Action resume)
        {
            var b = Fight.Battle;
            if (!b.CanFlee)
            {
                new UiButton(panel, 280, 308, "No running from a boss", () => { }, 300, 44, 19).SetEnabled(false);
                return;
            }
            string text = $"Run away  {Math.Round(b.FleeChance * 100)}%";
            void Run()
            {
                if (done || Fight.Over) return;
                if (Dice.Rng.Chance(b.FleeChance))
                {
                    done = true;
                    b.BlockFled();
                    Anim.Speed = 1;
                    Sfx.Play("swish");
                    FightEnd.Finish(b, Setup, Monster, true, null, Fight.Real);
                    return;
                }
                resume();
                Ui.Toast("You could not get away!", Palette.TextBad);
                Fight.Cast = Math.Max(Fight.Cast, Fight.CastTime);
            }
            new UiButton(panel, 280, 308, text, Run, 260, 44, 19);
            clicks[text] = Run;
        }

        /// <summary>The fight is over (the finish has played): the story fight's ending, then the shared end path.</summary>
        public void Over(BlockBattleScreen screen)
        {
            if (done) return;
            done = true;
            Fight.Battle.BlockEnd();
            // Loot hops from where the monster fell (BlockEffects' foe spot, a little above the ground).
            FightEnd.Finish(Fight.Battle, Setup, Monster, true,
                r => payout = PayoutSlip.Show(screen.Root, Fight.Hero, r, new Vector2(950, 440)), Fight.Real);
        }

        public void Tick() => payout?.Tick();

        /// <summary>The screen closed before the end (play stopped): the record still closes the fight.</summary>
        public void Left() => PlayLog.FightLeft(Fight.Battle.Turn);
    }
}
