using System.Collections.Generic;
using System.Linq;

namespace Drakepg.Rules
{
    /// <summary>A feature on the Menu page: open for this hero or not, and what opens it ("Opens after The Bogmother").</summary>
    public class HubFeature
    {
        public FeatureDef Def;
        public bool Open;
        public string Lock;
    }

    /// <summary>
    /// One card of the Menu page's "What opens" row: the first town visit (Boss null) or a story boss, with the features
    /// it opens and the class skill book its quest gives.
    /// </summary>
    public class HubStep
    {
        /// <summary>Null on the first town card.</summary>
        public BossRow Boss;
        public List<HubFeature> Features = new List<HubFeature>();
        /// <summary>The skill whose book the quest gives this hero's class, or null.</summary>
        public SkillDef Book;
        /// <summary>The book is handed over at the turn-in, not on the kill.</summary>
        public bool BookGiven;
        /// <summary>The boss beaten (its quest's objective met), or on the first card: everything on it open.</summary>
        public bool Done;
    }

    /// <summary>A town service on the Menu page: the rooms its person stands in, and whether it is open for this hero.</summary>
    public class HubService
    {
        /// <summary>The NPC role kind: shop, guild, coach or tower.</summary>
        public string Kind;
        public List<RoomDef> Rooms = new List<RoomDef>();
        public bool Open;
        /// <summary>What opens it, when it is locked.</summary>
        public string Lock;
        /// <summary>Where the hero stands with it, in its own panel's words ("Rank F", "Best floor: 12 / 30"), or null.</summary>
        public string Mark;
    }

    /// <summary>
    /// The Menu page's rules (pure: HubPanel only draws them), all read from the data and the save: what the first town
    /// visit and each story boss open (switched-off features left out), whether each is open, the class book of each
    /// boss quest, and where each town service's person stands.
    /// </summary>
    public static class Hub
    {
        /// <summary>The town services in page order (NPC role kinds; "bank" has no person and opens in any town).</summary>
        public static readonly string[] ServiceKinds = { "shop", "guild", "bank", "coach", "tower" };

        /// <summary>The first town: where chapter starts and lost saves land (Brindlemoor).</summary>
        public static string FirstTown => Db.Data.TownStart.RoomId;

        /// <summary>"Opens after The Bogmother" (a boss quest) or "Opens in Reedwatch or Hearthold" (a first visit).</summary>
        public static string LockLine(FeatureDef f)
        {
            if (f.UnlockedBy != null)
            {
                var quest = Db.Quest(f.UnlockedBy);
                var boss = quest.Objective.MonsterId != null ? Db.Monster(quest.Objective.MonsterId).Name : quest.Name;
                return $"Opens after {boss}";
            }
            var rooms = (f.UnlockedByVisit ?? new List<string>()).Select(id => Db.Room(id).Name).ToList();
            return "Opens in " + Either(rooms);
        }

        /// <summary>"A", "A or B", "A, B or C".</summary>
        public static string Either(List<string> names) =>
            names.Count <= 1 ? string.Join("", names) : string.Join(", ", names.Take(names.Count - 1)) + " or " + names[names.Count - 1];

        static HubFeature Feature(Player player, FeatureDef f) => new HubFeature { Def = f, Open = Features.On(player, f.Id), Lock = LockLine(f) };

        /// <summary>The "What opens" row: the first town visit, then every story boss in story order (level order, as the Guild's Bosses list).</summary>
        public static List<HubStep> Steps(Player player)
        {
            var enabled = Db.Features().Where(f => !f.Disabled).ToList();
            var town = new HubStep
            {
                Features = enabled.Where(f => f.UnlockedBy == null && f.UnlockedByVisit != null && f.UnlockedByVisit.Contains(FirstTown))
                    .Select(f => Feature(player, f)).ToList(),
            };
            town.Done = town.Features.Count > 0 && town.Features.All(f => f.Open);
            var steps = new List<HubStep> { town };
            foreach (var row in BossBoard.Rows(player))
            {
                var quest = Db.Quest(row.QuestId);
                string book = null;
                quest.Rewards.ClassBooks?.TryGetValue(player.Data.ClassId, out book);
                steps.Add(new HubStep
                {
                    Boss = row,
                    Features = enabled.Where(f => f.UnlockedBy == row.QuestId).Select(f => Feature(player, f)).ToList(),
                    Book = book != null && Db.HasSkill(book) ? Db.Skill(book) : null,
                    BookGiven = Quests.Done(player, row.QuestId),
                    Done = row.Beaten,
                });
            }
            return steps;
        }

        /// <summary>The town services in page order: the rooms whose people have that role (a switched-off person left out), open or what opens it.</summary>
        public static List<HubService> Services(Player player)
        {
            var list = new List<HubService>();
            foreach (var kind in ServiceKinds)
            {
                var s = new HubService { Kind = kind, Open = true };
                // The bank has no person: no rooms listed (it opens in any town), gated by its own feature.
                FeatureDef gate = kind == "bank" ? Db.Feature("bank") : null;
                foreach (var room in kind == "bank" ? Enumerable.Empty<RoomDef>() : Db.Data.Rooms)
                {
                    var people = (room.Npcs ?? new List<NpcDef>()).Where(n => n.Role?.Kind == kind).ToList();
                    people = people.Where(n => n.Feature == null || !Db.Feature(n.Feature).Disabled).ToList();
                    if (people.Count == 0) continue;
                    s.Rooms.Add(room);
                    gate ??= people.Where(n => n.Feature != null).Select(n => Db.Feature(n.Feature)).FirstOrDefault();
                }
                if (gate != null)
                {
                    s.Open = Features.On(player, gate.Id);
                    if (!s.Open) s.Lock = LockLine(gate);
                }
                if (s.Open) s.Mark = kind == "guild" ? RankMark(player) : kind == "tower" ? SpireMark(player) : null;
                list.Add(s);
            }
            return list;
        }

        /// <summary>The hero's Guild rank as the Guild board writes it: "Rank F".</summary>
        public static string RankMark(Player player) => $"Rank {Guild.RankId(player.Data.Guild.Rank)}";

        /// <summary>The hero's best Spire floor as the Spire's panel writes it ("Best floor: 12 / 30"); null while he has not climbed.</summary>
        public static string SpireMark(Player player)
        {
            var best = player.Data.Tower?.Best ?? 0;
            return best > 0 ? $"Best floor: {best} / {Tower.LastFloor}" : null;
        }

        /// <summary>
        /// Where the next level skill's book stands (level skills come as books, Books.HandOverLevelBook): one unread in the
        /// bag or bank ("Unread book: Second Wind"), one reached by level and waiting on won fights ("War Cry book: 2 more
        /// wins"; "soon" once it is due), else the next one ahead ("Level 3: War Cry book"). Null when none is left.
        /// </summary>
        public static string NextSkill(Player player)
        {
            var unread = Books.HeldLevelBook(player);
            if (unread != null) return $"Unread book: {unread.Name}";
            var levelSkills = player.ClassDef.Skills.Where(s => s.Level > 1 && !player.KnowsSkill(s.SkillId)).OrderBy(s => s.Level).ToList();
            var reached = levelSkills.FirstOrDefault(s => s.Level <= player.Level);
            if (reached != null)
            {
                var wait = player.Data.BookWait;
                var name = Db.Skill(reached.SkillId).Name;
                return wait > 0 ? $"{name} book: {wait} more win{(wait == 1 ? "" : "s")}" : $"{name} book: soon";
            }
            var next = levelSkills.FirstOrDefault();
            return next == null ? null : $"Level {next.Level}: {Db.Skill(next.SkillId).Name} book";
        }

        /// <summary>This service's person standing in this room, if any (the first, when a room has two).</summary>
        public static NpcDef PersonIn(RoomDef room, string kind) =>
            (room.Npcs ?? new List<NpcDef>()).FirstOrDefault(n => n.Role?.Kind == kind && (n.Feature == null || !Db.Feature(n.Feature).Disabled));
    }
}
