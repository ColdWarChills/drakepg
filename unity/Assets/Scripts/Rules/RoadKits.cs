using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>One hero of the road (his "follow Crusaders Quest and build from it", 2026-12-23): a mask. His number is his
    /// mask's (MaskClimb.Bow 0, Fire 1 ... Fang 9).</summary>
    public sealed class RoadKit
    {
        public int Kind;
        /// <summary>Where he walks: the lowest of the three in front, the highest behind.</summary>
        public int Place;
        /// <summary>Half of the blocks are the one's who leads: the highest of the three.</summary>
        public int Leads;
        public double Hp, Might;
        /// <summary>Seconds between the blows he strikes by himself (0: he strikes none); how far they reach, px before the one in front; half his width.</summary>
        public double Every, Reach, Wide = 44;
        /// <summary>Strikes from behind the one in front.</summary>
        public bool Shoots;
        /// <summary>So many of his own blocks used, and his round block comes.</summary>
        public int Calls = 5;
        /// <summary>Weapons there are for him (RoadGains.Holds).</summary>
        public int Arms = 1;
        /// <summary>What each of his other weapons costs in the shop (RoadGainsTree.cs).</summary>
        public int ArmPrice;
        /// <summary>The great tree offers him once so many others have joined (0: from its first blossom on).</summary>
        public int After;
    }

    /// <summary>
    /// One kind of monster on the road. The small ones run up and bite the one in front. The big ones do one thing: they draw back,
    /// a ring closes round them, and then a heavy blow falls on all three (`Heavy`). `Art`: its picture; `Tall`: how high it is
    /// drawn, px.
    /// </summary>
    public sealed class RoadFoeKind
    {
        public string Art;
        public double Tall, Hp, Might, Every, Reach, Speed, Wide, Weight = 1;
        /// <summary>The one at the road's end: he bites and has his heavy blow.</summary>
        public bool Boss;
        /// <summary>Seconds it takes to raise its bite.</summary>
        public double Wind = .3;
        /// <summary>Scraps of paper it leaves when it falls (a small one: RoadStop.Scraps).</summary>
        public int Paper;
        /// <summary>The heavy blow: what it takes from each of them, seconds from one to the next, seconds until the ring has closed.</summary>
        public double Heavy, HeavyEvery, HeavyWind = 1.2;
        /// <summary>It comes charging, this fast, and its first heavy blow is the ram (0: it walks up).</summary>
        public double Charge;
        /// <summary>So many small ones it swallows until it is full (RoadToad.cs).</summary>
        public int Gulps;
        /// <summary>So many small ones stick on its back as it charges through them (RoadBoar.cs).</summary>
        public int Spikes;
        /// <summary>Its helmet can be turned back to front: then its heavy blow comes down so many px behind it (RoadHelmet.cs).</summary>
        public double Blunder;
        /// <summary>So many raccoons stand on each other in its coat (RoadCoat.cs).</summary>
        public int Coat;
        /// <summary>It can catch its own tail: then it rolls once round the three, so many px from the middle; on the road back along it (RoadHoop.cs).</summary>
        public double Hoops;
        /// <summary>It can be tipped over: so many seconds until it stands again, and so many small ones come to help it up (RoadMother.cs).</summary>
        public double Tips;
        public int Helpers;
        /// <summary>It has a cold: its heavy blow is a sneeze, and a wall that goes up in the last moment sends it back over its own (RoadSneeze.cs).</summary>
        public bool Sneezes;
        /// <summary>So many small ones of its wave walk in its lee and stay there as long as it stands.</summary>
        public int Gang;
        /// <summary>So far behind the big one before it it stands, px: the longer it is, the more. From so far off its heavy blow reaches them.</summary>
        public double Room = 90, Far = 330;
        /// <summary>One of the crowd: a block of Fire's fells it, and there it bursts.</summary>
        public bool Small => Hp < 40;
        /// <summary>How much of a fight it is beside one of the crowd.</summary>
        public int Share => Boss ? 0 : HeavyEvery > 0 ? 10 : Small ? 1 : 3;
    }

    /// <summary>One fight of the road: who comes, wave after wave, and how strong they are.</summary>
    public sealed partial class RoadStop
    {
        /// <summary>Where it is: 0 the wood, 1 the fen, 2 the mountain in snow (RoadStage.Look).</summary>
        public int Place;
        /// <summary>Health and blows of the big ones, times this; and of the others. A fight is made for heroes of its own number: up to the seventh
        /// it stays behind what that level gives them, the tenth is as strong as the last level there is (RoadGains.Power).</summary>
        public double Strong = 1, Crowd = 1;
        /// <summary>Seconds after a heavy blow in which no other ring closes.</summary>
        public double Calm = 2.2;
        /// <summary>Paper each small one leaves (half a scrap: every second one leaves one).</summary>
        public double Scraps = .143;
        /// <summary>The kind whose fight it is: its head stands for it on the way.</summary>
        public int Face;
        /// <summary>Who comes together. The giant is alone in his last one.</summary>
        public (int kind, int many)[][] Waves;
        /// <summary>A fast fight: the row, their feet and the waves are quicker (RoadFight.FastEvery).</summary>
        public bool Fast;
        /// <summary>The first three raccoons of each lot in a wave come in one coat (RoadCoat.cs).</summary>
        public bool Coat;
        /// <summary>Who runs to the giant's help as long as he stands, and how often.</summary>
        public (int kind, int many)[] Help;
        public double HelpEvery = 4;
        /// <summary>While so many coats stand there nobody else comes (0: however many).</summary>
        public int HelpMost;

        /// <summary>Of so many of this kind in one lot of a wave the first three come in one coat.</summary>
        public bool Dresses(int kind, int many) => Coat && kind == RoadKits.Bandit && many >= RoadKits.Foes[RoadKits.Coat].Coat;

        /// <summary>Every kind that comes in it: the giant's helpers and the coat too.</summary>
        public SortedSet<int> Comes()
        {
            var kinds = new SortedSet<int>();
            foreach (var wave in Waves) foreach (var (kind, _) in wave) kinds.Add(kind);
            if (Help != null) foreach (var (kind, _) in Help) kinds.Add(kind);
            if (Coat) kinds.Add(RoadKits.Coat);
            return kinds;
        }
    }

    public static class RoadKits
    {
        public static readonly RoadKit Stone = new RoadKit { Kind = 6, Place = 0, Leads = 1, Hp = 620, Might = 10, Every = 1.05, Reach = 58, Wide = 50, Calls = 4, Arms = 3, ArmPrice = 70 };
        public static readonly RoadKit Fire = new RoadKit { Kind = 1, Place = 5, Leads = 6, Hp = 200, Might = 8, Every = 1, Reach = 260, Shoots = true, Calls = 8, Arms = 2, ArmPrice = 70 };
        public static readonly RoadKit Ranger = new RoadKit { Kind = 0, Place = 7, Leads = 3, Hp = 200, Might = 7, Every = .72, Reach = 430, Shoots = true, Calls = 4, Arms = 2, ArmPrice = 70 };
        public static readonly RoadKit Ram = new RoadKit { Kind = 8, Place = 1, Leads = 5, Hp = 430, Might = 12, Every = .95, Reach = 60, Wide = 48, Calls = 5, Arms = 2, ArmPrice = 70 };
        public static readonly RoadKit Thorn = new RoadKit { Kind = 3, Place = 6, Leads = 0, Hp = 240, Might = 6, Every = .95, Reach = 380, Shoots = true, Calls = 5, Arms = 2, ArmPrice = 70 };
        public static readonly RoadKit Frost = new RoadKit { Kind = 5, Place = 3, Leads = 4, Hp = 240, Might = 8, Every = .85, Reach = 330, Shoots = true, Calls = 5, Arms = 2, ArmPrice = 70 };

        /// <summary>The one who sows madness (2026-12-26, RoadFace.cs): he is no mask of the older climb, his number comes after theirs.</summary>
        public static readonly RoadKit Hyena = new RoadKit { Kind = 10, Place = 4, Leads = 7, Hp = 240, Might = 8, Every = .9, Reach = 330, Shoots = true, Calls = 5, Arms = 2, ArmPrice = 70, After = 2 };

        /// <summary>The one who joins in (2026-12-26, the designer's "Build the chaser", RoadHare.cs): asleep on his feet, he strikes nobody by himself; another one's joined blocks
        /// wake him, and he leaps to where they struck. He never leads: without the others' blocks he is nothing.</summary>
        public static readonly RoadKit Hare = new RoadKit { Kind = 11, Place = 8, Leads = -1, Hp = 220, Might = 9, Every = 0, Reach = 330, Shoots = true, Calls = 4, Arms = 2, ArmPrice = 70, After = 3 };

        /// <summary>The speedy one (2026-12-27, the designer's "one speedy hero, with life steal on hits", RoadMosquito.cs): he strikes twice as often as anybody else, only softly, and every
        /// sting gives health. Whoever cannot hit back is what he lives on, and it is the others who see to that: so nearly everybody leads before him.</summary>
        public static readonly RoadKit Mosquito = new RoadKit { Kind = 12, Place = 2, Leads = 2, Hp = 230, Might = 4, Every = .45, Reach = 330, Shoots = true, Calls = 5, Arms = 2, ArmPrice = 70, After = 4 };

        /// <summary>The one who ties them together (2026-12-27, the designer's "it's often about the combination", RoadLlama.cs): he strikes nearly nobody. What another one's block does to
        /// one of them, all of them feel who hang on his thread. He never leads: without the others' blocks he is nothing.</summary>
        public static readonly RoadKit Llama = new RoadKit { Kind = 13, Place = 9, Leads = -2, Hp = 240, Might = 6, Every = .9, Reach = 330, Shoots = true, Calls = 5, Arms = 2, ArmPrice = 70, After = 4 };

        /// <summary>So many numbers there are for masks on the road (the older climb has the first ten of them, MaskClimb.Kinds): all that is kept by a mask's number is as long.</summary>
        public const int Kinds = MaskClimb.Kinds + 4;

        /// <summary>The first team; the ones he can take in; all of them.</summary>
        public static readonly RoadKit[] First = { Stone, Fire, Ranger }, Guests = { Ram, Frost, Thorn, Hyena, Hare, Mosquito, Llama }, All = { Stone, Fire, Ranger, Ram, Frost, Thorn, Hyena, Hare, Mosquito, Llama };

        /// <summary>The hero with this mask, or null: it walks no road yet.</summary>
        public static RoadKit Of(int kind)
        {
            foreach (var k in All) if (k.Kind == kind) return k;
            return null;
        }

        /// <summary>So much paper falls in this fight when all of them are felled (0 the first one). Whoever runs to a giant's help leaves a little more; where his helpers
        /// are the crowd itself (RoadStop.HelpMost), about three times as many come as stand there at most (in the real game 131 paper after 58 s).</summary>
        public static int Pays(int fight) => Pays(Road[fight]);
        public static int Pays(RoadStop stop)
        {
            double small = 0;
            int big = 0;
            foreach (var wave in stop.Waves)
                foreach (var (kind, many) in wave)
                    if (Foes[kind].Small) small += many * stop.Scraps; else big += many * Foes[kind].Paper;
            if (stop.HelpMost > 0) foreach (var (kind, many) in stop.Help) big += 3 * stop.HelpMost * many * Foes[kind].Paper;
            return big + (int)(small + 1e-6);
        }

        /// <summary>Which of these leads: his place among them.</summary>
        public static int Leader(System.Collections.Generic.IList<RoadKit> team)
        {
            int best = 0;
            for (int i = 1; i < team.Count; i++) if (team[i].Leads > team[best].Leads) best = i;
            return best;
        }

        public const int Sprout = 0, Mossling = 1, Bandit = 2, Boar = 3, Thornheart = 4, Tadpole = 5, Toad = 6, Lurker = 7, Revenant = 8, Bogmother = 9, Coat = 10, Penguin = 11, Mammoth = 12;
        public static readonly RoadFoeKind[] Foes =
        {
            new RoadFoeKind { Art = "mini_cut_sprout", Tall = 96, Hp = 20, Might = 4, Every = 1.2, Reach = 16, Speed = 270, Wide = 33 },
            new RoadFoeKind { Art = "mon_cut_mossling", Tall = 162, Hp = 240, Reach = 20, Speed = 150, Wide = 66, Weight = 1.7, Paper = 3, Heavy = 45, HeavyEvery = 4, HeavyWind = 1.3, Charge = 700 },
            new RoadFoeKind { Art = "mon_cut_bramble_bandit", Tall = 178, Hp = 60, Might = 8, Every = 1.1, Reach = 24, Speed = 330, Wide = 52, Weight = 1.3, Paper = 1 },
            new RoadFoeKind { Art = "mon_cut_thornback_boar", Tall = 186, Hp = 240, Reach = 22, Speed = 170, Wide = 104, Weight = 2.4, Paper = 7, Heavy = 55, HeavyEvery = 4.5, Charge = 860, Spikes = 6 },
            new RoadFoeKind { Art = "mon_cut_thornheart", Tall = 470, Hp = 2300, Might = 20, Every = 2.4, Reach = 46, Speed = 210, Wide = 215, Weight = 6, Boss = true, Wind = .7, Paper = 60, Heavy = 65,
                HeavyEvery = 8, HeavyWind = 2 },
            new RoadFoeKind { Art = "mini_cut_tadpole", Tall = 92, Hp = 20, Might = 6, Every = 1.1, Reach = 16, Speed = 300, Wide = 40 },
            new RoadFoeKind { Art = "mon_cut_mire_toad", Tall = 158, Hp = 300, Gulps = 6, Reach = 26, Speed = 190, Wide = 84, Weight = 1.8, Paper = 5, Heavy = 48, HeavyEvery = 3.8 },
            new RoadFoeKind { Art = "mon_cut_bog_lurker", Tall = 104, Hp = 180, Reach = 24, Speed = 220, Wide = 118, Weight = 1.6, Paper = 6, Heavy = 52, HeavyEvery = 4.5, Charge = 910, Hoops = 265 },
            new RoadFoeKind { Art = "mon_cut_sunken_revenant", Tall = 208, Hp = 380, Reach = 28, Speed = 150, Wide = 96, Weight = 2.8, Paper = 12, Heavy = 62, HeavyEvery = 4, Blunder = 420 },
            new RoadFoeKind { Art = "mon_cut_bogmother", Tall = 430, Hp = 2500, Might = 21, Every = 2.3, Reach = 46, Speed = 210, Wide = 225, Weight = 7, Boss = true, Wind = .7, Paper = 120, Heavy = 66,
                HeavyEvery = 7.5, HeavyWind = 1.9, Tips = 2.2, Helpers = 11 },
            // (Three of the raccoons: their health together, the blows of as many as are in it. It leaves nothing itself.)
            new RoadFoeKind { Art = "mon_cut_long_coat", Tall = 380, Hp = 180, Might = 8, Every = 1.1, Reach = 24, Speed = 330, Wide = 62, Weight = 2.2, Coat = 3 },
            new RoadFoeKind { Art = "mini_cut_penguin", Tall = 96, Hp = 20, Might = 6, Every = 1.1, Reach = 16, Speed = 290, Wide = 36 },
            new RoadFoeKind { Art = "mon_cut_mammoth", Tall = 350, Hp = 560, Reach = 230, Speed = 200, Wide = 180, Weight = 3.4, Paper = 14, Heavy = 66, HeavyEvery = 4.4, HeavyWind = 1.7,
                Blunder = 640, Sneezes = true, Gang = 12, Room = 210, Far = 600 }
        };

        static RoadKits() { for (int i = 0; i < Road.Length; i++) Road[i].Level = i + 1; }

        /// <summary>What lies behind the tenth: the mountain in snow, so far one fight of it (2026-12-26, the designer's "Build it"). It is no part of the climb yet: the road goes
        /// on to it only where all fights are open to look at (RoadGains.Beyond). The wool of its big one is so thick that cold and thorns do next to nothing to it.</summary>
        public static readonly RoadStop[] Beyond =
        {
            new RoadStop
            {
                Level = 10, Hard = Mammoth, Dull = new[] { 5, 3 }, Place = 2, Face = Mammoth, Strong = 4.1, Crowd = 2.8, Calm = 2, Scraps = .3, Waves = new[]
                {
                    new[] { (Penguin, 22) }, new[] { (Penguin, 24), (Mammoth, 1) }, new[] { (Penguin, 28) }, new[] { (Bandit, 6), (Penguin, 18) }, new[] { (Penguin, 26), (Mammoth, 1) },
                    new[] { (Penguin, 30) }, new[] { (Penguin, 30), (Mammoth, 2) }, new[] { (Penguin, 30) }, new[] { (Bandit, 6), (Penguin, 20) }, new[] { (Penguin, 26), (Mammoth, 1) }
                }
            }
        };

        /// <summary>A fight by its number, from 0: those of the road and what lies behind them.</summary>
        public static RoadStop At(int fight) => fight < Road.Length ? Road[System.Math.Max(0, fight)] : Beyond[System.Math.Min(fight - Road.Length, Beyond.Length - 1)];

        /// <summary>The road, fight by fight: each brings one new monster, the fifth and the tenth a giant. The sixth and the ninth are fast, in the eighth they come from
        /// all sides; in the last two the big one it is about shrugs off two of the masks: from the eighth on who goes along counts (2026-12-25).</summary>
        public static readonly RoadStop[] Road =
        {
            new RoadStop
            {
                Face = Sprout, Calm = 2.5, Waves = new[]
                {
                    new[] { (Sprout, 15), (Mossling, 1) }, new[] { (Sprout, 20) }, new[] { (Sprout, 18), (Mossling, 1) }, new[] { (Sprout, 25) }, new[] { (Sprout, 20), (Mossling, 1) },
                    new[] { (Sprout, 28) }, new[] { (Sprout, 18), (Mossling, 2) }, new[] { (Sprout, 25) }, new[] { (Sprout, 34) }, new[] { (Sprout, 21), (Mossling, 2) }
                }
            },
            new RoadStop
            {
                Face = Mossling, Strong = 1.25, Waves = new[]
                {
                    new[] { (Sprout, 18), (Mossling, 1) }, new[] { (Sprout, 18), (Mossling, 1) }, new[] { (Sprout, 28) }, new[] { (Sprout, 18), (Mossling, 2) }, new[] { (Sprout, 25) },
                    new[] { (Sprout, 18), (Mossling, 2) }, new[] { (Sprout, 34) }, new[] { (Sprout, 20), (Mossling, 2) }, new[] { (Sprout, 28) }, new[] { (Sprout, 20), (Mossling, 3) }
                }
            },
            new RoadStop
            {
                Face = Bandit, Strong = 1.5, Waves = new[]
                {
                    new[] { (Bandit, 3), (Sprout, 14) }, new[] { (Sprout, 24) }, new[] { (Sprout, 18), (Mossling, 1) }, new[] { (Bandit, 5), (Sprout, 14) }, new[] { (Sprout, 29) },
                    new[] { (Bandit, 3), (Sprout, 14), (Mossling, 2) }, new[] { (Bandit, 7), (Sprout, 11) }, new[] { (Sprout, 34) }, new[] { (Bandit, 3), (Sprout, 18), (Mossling, 1) },
                    new[] { (Bandit, 6), (Sprout, 18), (Mossling, 2) }
                }
            },
            new RoadStop
            {
                Face = Boar, Strong = 1.75, Waves = new[]
                {
                    new[] { (Sprout, 18), (Boar, 1) }, new[] { (Sprout, 24) }, new[] { (Bandit, 5), (Sprout, 14) }, new[] { (Sprout, 18), (Boar, 1) }, new[] { (Sprout, 29) },
                    new[] { (Sprout, 20), (Mossling, 2) }, new[] { (Bandit, 3), (Sprout, 14), (Boar, 1) }, new[] { (Sprout, 34) }, new[] { (Bandit, 6), (Sprout, 17) },
                    new[] { (Sprout, 20), (Boar, 2) }
                }
            },
            new RoadStop
            {
                Face = Thornheart, Strong = 2, Scraps = .357, Help = new[] { (Sprout, 10) }, Waves = new[]
                {
                    new[] { (Sprout, 24) }, new[] { (Bandit, 4), (Sprout, 15) }, new[] { (Sprout, 25), (Mossling, 2) }, new[] { (Thornheart, 1) }
                }
            },
            new RoadStop
            {
                Fast = true, Coat = true, Place = 1, Face = Tadpole, Strong = 2.4, Crowd = 1.3, Calm = 1.8, Scraps = .16, Waves = new[]
                {
                    new[] { (Tadpole, 24) }, new[] { (Tadpole, 22) }, new[] { (Tadpole, 20), (Mossling, 1) }, new[] { (Tadpole, 26) }, new[] { (Bandit, 5), (Tadpole, 16) },
                    new[] { (Tadpole, 28) }, new[] { (Tadpole, 20), (Mossling, 1) }, new[] { (Tadpole, 26) }, new[] { (Bandit, 6), (Tadpole, 16) }, new[] { (Tadpole, 30) },
                    new[] { (Tadpole, 20), (Mossling, 2) }, new[] { (Tadpole, 28) }, new[] { (Bandit, 6), (Tadpole, 18) }, new[] { (Tadpole, 30) }, new[] { (Tadpole, 22), (Mossling, 2) },
                    new[] { (Tadpole, 34) }
                }
            },
            new RoadStop
            {
                Place = 1, Face = Toad, Strong = 2.8, Crowd = 1.6, Calm = 2, Scraps = .25, Waves = new[]
                {
                    new[] { (Tadpole, 20), (Toad, 1) }, new[] { (Tadpole, 25) }, new[] { (Tadpole, 22), (Toad, 2) }, new[] { (Tadpole, 28) }, new[] { (Bandit, 6), (Tadpole, 18) },
                    new[] { (Tadpole, 24), (Toad, 2) }, new[] { (Tadpole, 31) }, new[] { (Tadpole, 21), (Toad, 1), (Mossling, 1) }, new[] { (Tadpole, 25) },
                    new[] { (Tadpole, 28), (Toad, 3) }
                }
            },
            new RoadStop
            {
                Around = true, Place = 1, Face = Lurker, Strong = 3.2, Crowd = 2, Calm = 1.9, Scraps = .37, Waves = new[]
                {
                    new[] { (Tadpole, 20) }, new[] { (Tadpole, 20), (Lurker, 1) }, new[] { (Tadpole, 27) }, new[] { (Bandit, 4), (Tadpole, 16) }, new[] { (Tadpole, 20), (Lurker, 1) },
                    new[] { (Tadpole, 30) }, new[] { (Tadpole, 20), (Lurker, 2) }, new[] { (Bandit, 6), (Tadpole, 18) }, new[] { (Tadpole, 32) }, new[] { (Tadpole, 24), (Lurker, 2) }
                }
            },
            new RoadStop
            {
                Fast = true, Hard = Revenant, Dull = new[] { 6, 8 }, Place = 1, Face = Revenant, Strong = 3.5, Crowd = 2.2, Calm = 1.8, Scraps = .19, Waves = new[]
                {
                    new[] { (Tadpole, 22), (Revenant, 1) }, new[] { (Tadpole, 26) }, new[] { (Tadpole, 18), (Lurker, 1) }, new[] { (Tadpole, 28) }, new[] { (Tadpole, 18), (Revenant, 1) },
                    new[] { (Bandit, 6), (Tadpole, 16) }, new[] { (Tadpole, 30) }, new[] { (Tadpole, 18), (Lurker, 2) }, new[] { (Tadpole, 26) }, new[] { (Tadpole, 18), (Revenant, 1) },
                    new[] { (Bandit, 6), (Tadpole, 18) }, new[] { (Tadpole, 30) }, new[] { (Tadpole, 18), (Lurker, 1), (Revenant, 1) }, new[] { (Tadpole, 28) }, new[] { (Tadpole, 22), (Revenant, 2) }
                }
            },
            new RoadStop
            {
                Hard = Bogmother, Dull = new[] { 6, 1 }, Place = 1, Face = Bogmother, Strong = 4.1, Crowd = 2.8, Scraps = .5, Help = new[] { (Tadpole, 11) }, Waves = new[]
                {
                    new[] { (Tadpole, 28) }, new[] { (Tadpole, 18), (Lurker, 2) }, new[] { (Tadpole, 31), (Toad, 2) }, new[] { (Bogmother, 1) }
                }
            }
        };
    }
}
