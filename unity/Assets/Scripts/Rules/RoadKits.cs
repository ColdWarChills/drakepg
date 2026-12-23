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
    }

    /// <summary>Monsters that stand together somewhere on the road: who, how far behind the first (px), how near the eye (-1 to 1).</summary>
    public sealed class RoadGroup
    {
        public double At;
        public (int kind, double behind, double lane)[] Who;
    }

    public static class RoadKits
    {
        public static readonly RoadKit Stone = new RoadKit { Kind = 6, Place = 0, Hp = 620, Might = 12, Every = 1.3, Reach = 58, Wide = 50, Let = 150 };
        public static readonly RoadKit Fire = new RoadKit { Kind = 1, Place = 1, Hp = 200, Might = 10, Every = 1.3, Reach = 260, Shoots = true, Let = 330 };
        public static readonly RoadKit Ranger = new RoadKit { Kind = 0, Place = 2, Hp = 200, Might = 8, Every = .85, Reach = 430, Shoots = true, Let = 420 };

        /// <summary>The first team.</summary>
        public static readonly RoadKit[] First = { Stone, Fire, Ranger };

        public const int Sprout = 0, Mossling = 1, Bandit = 2, Boar = 3, Thornheart = 4;
        public static readonly RoadFoeKind[] Foes =
        {
            new RoadFoeKind { Art = "mini_climb_sprout", Tall = 84, Hp = 40, Might = 4, Every = 1.5, Reach = 16, Speed = 100, Wide = 30 },
            new RoadFoeKind { Art = "mon_climb_mossling", Tall = 138, Hp = 150, Might = 9, Every = 1.8, Reach = 20, Speed = 70, Wide = 58, Weight = 1.7, Wind = .55 },
            new RoadFoeKind { Art = "mon_climb_bramble_bandit", Tall = 158, Hp = 105, Might = 8, Every = 1.25, Reach = 24, Speed = 135, Wide = 46, Weight = 1.3, Wind = .35 },
            new RoadFoeKind { Art = "mon_climb_thornback_boar", Tall = 160, Hp = 270, Might = 14, Every = 1.9, Reach = 22, Speed = 90, Wide = 92, Weight = 2.4, Wind = .5 },
            new RoadFoeKind { Art = "mon_climb_thornheart", Tall = 350, Hp = 1350, Might = 26, Every = 2.4, Reach = 46, Speed = 60, Wide = 165, Weight = 6, Boss = true, Wind = .9 }
        };

        /// <summary>The first road: the wood, four waves and the thorn giant at its end.</summary>
        public static readonly RoadGroup[] Wood =
        {
            new RoadGroup { At = 800, Who = new[] { (Sprout, 0.0, .1), (Sprout, 40.0, -.7), (Sprout, 75.0, .7), (Sprout, 120.0, -.2), (Sprout, 160.0, .5), (Sprout, 205.0, -.6) } },
            new RoadGroup { At = 1500, Who = new[] { (Sprout, 0.0, -.5), (Sprout, 34.0, .5), (Mossling, 90.0, 0), (Sprout, 130.0, .8), (Sprout, 165.0, -.7), (Sprout, 200.0, .3), (Sprout, 240.0, -.4), (Sprout, 275.0, .7) } },
            new RoadGroup { At = 2200, Who = new[] { (Bandit, 0.0, .4), (Bandit, 70.0, -.5), (Sprout, 110.0, .8), (Sprout, 140.0, -.1), (Mossling, 200.0, .2), (Bandit, 260.0, -.6), (Sprout, 300.0, .6), (Mossling, 360.0, -.2) } },
            new RoadGroup { At = 2920, Who = new[] { (Sprout, 0.0, .6), (Sprout, 30.0, -.6), (Boar, 90.0, .1), (Sprout, 130.0, .8), (Sprout, 170.0, -.8), (Bandit, 220.0, .4), (Sprout, 250.0, -.3), (Bandit, 300.0, -.6), (Sprout, 330.0, .7) } },
            new RoadGroup { At = 3680, Who = new[] { (Thornheart, 0.0, 0.0), (Sprout, -200.0, .7), (Sprout, -170.0, -.7), (Sprout, 190.0, .5), (Sprout, 220.0, -.5), (Sprout, 260.0, .2) } }
        };
    }
}
