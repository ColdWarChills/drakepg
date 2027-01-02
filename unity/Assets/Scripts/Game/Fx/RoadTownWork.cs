using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// Who stays at home (2026-12-24, his "maybe some idle fishing or farming or whatever, like what can masks do"). They go about far back, between the great tree and the houses
    /// (RoadStroll), small, in the dusk there, without a name and nothing to press: the town belongs to the three who fight and to what can be done in it (2027-01-02, the designer:
    /// "don't just show all of the heroes randomly standing in the town. just show squad and what is important"). Until then seven stood in a row before the tree and the shop, each on a plate
    /// "At home"; who they are and what becomes of them is on the page "Heroes". What they brought in while the others fought flies from them to the count when he comes back.
    /// </summary>
    internal sealed class RoadTownWork
    {
        /// <summary>Over their own shadows, behind the shop and the tree (RoadTownStage, RoadTownTree).</summary>
        const int Order = 100;
        /// <summary>They are painted so much coarser than the three: a third as big, nobody can tell.</summary>
        public const float Fine = .45f;
        /// <summary>The square lies in the shade back there, and the air on it: the strong colours and the black line stay with the three in front.</summary>
        static readonly Color Dusk = new Color(.82f, .76f, .85f), Line = Design.Hex(0x43313d);

        sealed class One
        {
            public int Kind, Number;
            public RoadHero Hero;
            public RoadStroll.One Goes;
        }

        readonly Func<int, int, RoadHero> make;
        readonly RoadStroll stroll;
        readonly List<One> all = new List<One>();

        /// <summary>`make`: the figure of this hero, the how manieth it is (so that no two breathe together).</summary>
        public RoadTownWork(RoadGains gains, Func<int, int, RoadHero> make)
        {
            this.make = make;
            var home = Array.FindAll(gains.Rest, gains.Owns);
            stroll = new RoadStroll(home.Length, RoadDock.Recruits(gains), new System.Random());
            for (int i = 0; i < home.Length; i++) all.Add(new One { Kind = home[i], Number = i, Hero = Far(home[i], i), Goes = stroll.All[i] });
        }

        RoadHero Far(int kind, int number)
        {
            var h = make(kind, number);
            (h.Air, h.Line) = (Dusk, Line);
            return h;
        }

        /// <summary>He holds another weapon now: another body.</summary>
        public void Anew(int kind)
        {
            var one = all.Find(o => o.Kind == kind);
            if (one == null) return;
            one.Hero.Drop();
            one.Hero = Far(kind, one.Number);
        }

        /// <summary>What they caught while the others fought flies to the count, each one's from where he is; if the shop hides him, from its corner.</summary>
        public void Give(int[] caught, RoadPaper paper, float wait)
        {
            foreach (var one in all)
            {
                int n = caught[one.Kind];
                if (n > 0) paper.Bring(n, new Vector2(Mathf.Min(one.Goes.At.x, RoadStroll.Hides), one.Goes.At.y - 30), wait + .2f * one.Number, Mathf.Min(3, n));
            }
        }

        public void Step(float dt)
        {
            stroll.Step(dt);
            foreach (var one in all)
            {
                var (h, at) = (one.Hero, one.Goes.At);
                h.Of.X = at.x;
                h.Stands = at.y;
                h.Big = RoadStroll.Size(at.y);
                h.Looks = one.Goes.Way;
                h.Gone = one.Goes.Gone;
                // Whoever is nearer goes before the others.
                h.Layer = Order + 10 * Mathf.RoundToInt((at.y - RoadStroll.Back) * 4) + one.Number;
                h.Step(dt, false);
            }
        }
    }
}
