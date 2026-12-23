namespace Drakepg.Rules
{
    /// <summary>One hero of the road (his "follow Crusaders Quest and build from it", 2026-12-23): a mask. His number is his
    /// mask's (MaskClimb.Bow 0, Fire 1 ... Fang 9).</summary>
    public sealed class RoadKit
    {
        public int Kind;
        /// <summary>Where he walks: 0 in front, 1 in the middle, 2 behind.</summary>
        public int Place;
        public double Hp, Might;
        /// <summary>Seconds between the blows he strikes by himself; how far they reach, px before the one in front; half his width.</summary>
        public double Every, Reach, Wide = 44;
        /// <summary>How near the first monster must be before he lets go of a skill. Until then he holds it up and all three run.</summary>
        public double Let;
        /// <summary>Strikes from behind the one in front.</summary>
        public bool Shoots;
        /// <summary>So many of his own blocks used, and his round block comes.</summary>
        public int Calls = 5;
    }

    /// <summary>One kind of monster on the road. They all do the same: walk up and strike. `Art`: its picture; `Tall`: how high
    /// it is drawn, px.</summary>
    public sealed class RoadFoeKind
    {
        public string Art;
        public double Tall, Hp, Might, Every, Reach, Speed, Wide, Weight = 1;
        /// <summary>The one at the road's end.</summary>
        public bool Boss;
        /// <summary>Seconds it takes to raise its blow: the time to see it coming.</summary>
        public double Wind = .45;
        /// <summary>Scraps of paper it leaves when it falls.</summary>
        public int Paper = 1;
        /// <summary>A giant's big blow, on all of them: how hard, seconds from one to the next, seconds he rears up for it.</summary>
        public double BigMight, BigEvery, BigWind = 2;
    }

    /// <summary>Monsters that stand together somewhere on the road: who, how far behind the first (px), how near the eye (-1 to 1).</summary>
    public sealed class RoadGroup
    {
        public double At;
        public (int kind, double behind, double lane)[] Who;
    }

    public static class RoadKits
    {
        public static readonly RoadKit Stone = new RoadKit { Kind = 6, Place = 0, Hp = 620, Might = 10, Every = 1.05, Reach = 58, Wide = 50, Let = 150, Calls = 4 };
        public static readonly RoadKit Fire = new RoadKit { Kind = 1, Place = 1, Hp = 200, Might = 8, Every = 1, Reach = 260, Shoots = true, Let = 330, Calls = 8 };
        public static readonly RoadKit Ranger = new RoadKit { Kind = 0, Place = 2, Hp = 200, Might = 7, Every = .72, Reach = 430, Shoots = true, Let = 420, Calls = 4 };

        /// <summary>The first team.</summary>
        public static readonly RoadKit[] First = { Stone, Fire, Ranger };

        public const int Sprout = 0, Mossling = 1, Bandit = 2, Boar = 3, Thornheart = 4, Tadpole = 5, Toad = 6, Lurker = 7, Revenant = 8, Bogmother = 9;
        public static readonly RoadFoeKind[] Foes =
        {
            new RoadFoeKind { Art = "mini_climb_sprout", Tall = 96, Hp = 40, Might = 4, Every = 1.5, Reach = 16, Speed = 100, Wide = 33 },
            new RoadFoeKind { Art = "mon_climb_mossling", Tall = 162, Hp = 150, Might = 9, Every = 1.8, Reach = 20, Speed = 70, Wide = 66, Weight = 1.7, Wind = .55, Paper = 3 },
            new RoadFoeKind { Art = "mon_climb_bramble_bandit", Tall = 178, Hp = 105, Might = 8, Every = 1.25, Reach = 24, Speed = 135, Wide = 52, Weight = 1.3, Wind = .35, Paper = 2 },
            new RoadFoeKind { Art = "mon_climb_thornback_boar", Tall = 186, Hp = 270, Might = 14, Every = 1.9, Reach = 22, Speed = 90, Wide = 104, Weight = 2.4, Wind = .5, Paper = 5 },
            new RoadFoeKind { Art = "mon_climb_thornheart", Tall = 470, Hp = 2400, Might = 40, Every = 2.4, Reach = 46, Speed = 60, Wide = 215, Weight = 6, Boss = true, Wind = .9,
                Paper = 25, BigMight = 130, BigEvery = 9 },
            new RoadFoeKind { Art = "mini_climb_tadpole", Tall = 92, Hp = 76, Might = 7, Every = 1.3, Reach = 16, Speed = 125, Wide = 40, Paper = 2 },
            new RoadFoeKind { Art = "mon_climb_mire_toad", Tall = 158, Hp = 270, Might = 15, Every = 1.8, Reach = 26, Speed = 80, Wide = 84, Weight = 1.8, Wind = .5, Paper = 6 },
            new RoadFoeKind { Art = "mon_climb_bog_lurker", Tall = 104, Hp = 210, Might = 14, Every = 1.2, Reach = 24, Speed = 140, Wide = 118, Weight = 1.6, Wind = .35, Paper = 4 },
            new RoadFoeKind { Art = "mon_climb_sunken_revenant", Tall = 208, Hp = 520, Might = 24, Every = 2, Reach = 28, Speed = 72, Wide = 96, Weight = 2.8, Wind = .55, Paper = 10 },
            new RoadFoeKind { Art = "mon_climb_bogmother", Tall = 430, Hp = 5000, Might = 62, Every = 2.4, Reach = 46, Speed = 60, Wide = 225, Weight = 7, Boss = true, Wind = .9,
                Paper = 60, BigMight = 200, BigEvery = 8.5 }
        };

        /// <summary>The first road: the wood, four waves and the thorn giant at its end.</summary>
        public static readonly RoadGroup[] Wood =
        {
            new RoadGroup { At = 800, Who = new[] { (Sprout, 0.0, .1), (Sprout, 40.0, -.7), (Sprout, 75.0, .7), (Sprout, 120.0, -.2), (Sprout, 160.0, .5), (Sprout, 205.0, -.6) } },
            new RoadGroup { At = 1500, Who = new[] { (Sprout, 0.0, -.5), (Sprout, 34.0, .5), (Mossling, 90.0, 0), (Sprout, 130.0, .8), (Sprout, 165.0, -.7), (Sprout, 200.0, .3), (Sprout, 240.0, -.4), (Sprout, 275.0, .7) } },
            new RoadGroup { At = 2200, Who = new[] { (Bandit, 0.0, .4), (Bandit, 70.0, -.5), (Sprout, 110.0, .8), (Sprout, 140.0, -.1), (Mossling, 200.0, .2), (Bandit, 260.0, -.6), (Sprout, 300.0, .6), (Mossling, 360.0, -.2) } },
            new RoadGroup { At = 2920, Who = new[] { (Sprout, 0.0, .6), (Sprout, 30.0, -.6), (Boar, 90.0, .1), (Sprout, 130.0, .8), (Sprout, 170.0, -.8), (Bandit, 220.0, .4), (Sprout, 250.0, -.3), (Bandit, 300.0, -.6), (Sprout, 330.0, .7) } },
            new RoadGroup { At = 3680, Who = new[] { (Thornheart, 0.0, 0.0), (Sprout, -260.0, .7), (Sprout, -225.0, -.7), (Sprout, 250.0, .5), (Sprout, 285.0, -.5), (Sprout, 330.0, .2) } }
        };

        /// <summary>Behind the thorn giant: the fen, and what sits at its end.</summary>
        public static readonly RoadGroup[] Fen =
        {
            new RoadGroup { At = 800, Who = new[] { (Tadpole, 0.0, .2), (Tadpole, 36.0, -.7), (Tadpole, 72.0, .7), (Tadpole, 112.0, -.2), (Tadpole, 150.0, .5), (Tadpole, 190.0, -.6), (Tadpole, 230.0, .3) } },
            new RoadGroup { At = 1520, Who = new[] { (Toad, 0.0, .1), (Tadpole, 60.0, -.7), (Tadpole, 95.0, .7), (Toad, 170.0, -.4), (Tadpole, 215.0, .5), (Tadpole, 250.0, -.2) } },
            new RoadGroup { At = 2240, Who = new[] { (Lurker, 0.0, .5), (Lurker, 90.0, -.5), (Tadpole, 130.0, .8), (Tadpole, 165.0, 0), (Toad, 240.0, .2), (Lurker, 330.0, -.6), (Tadpole, 370.0, .7) } },
            new RoadGroup { At = 2980, Who = new[] { (Tadpole, 0.0, .6), (Tadpole, 32.0, -.6), (Revenant, 110.0, .1), (Tadpole, 160.0, .8), (Lurker, 240.0, -.5), (Toad, 330.0, .4), (Tadpole, 380.0, -.2), (Tadpole, 415.0, .7) } },
            new RoadGroup { At = 3760, Who = new[] { (Bogmother, 0.0, 0.0), (Tadpole, -270.0, .7), (Tadpole, -235.0, -.7), (Tadpole, 250.0, .5), (Tadpole, 285.0, -.5), (Tadpole, 325.0, .2) } }
        };

        /// <summary>The road, giant by giant: he who is down opens the next stretch, and it is begun behind him.</summary>
        public static readonly RoadGroup[][] Stretches = { Wood, Fen };
    }
}
