using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// Who stays at home (2026-12-24, his "maybe some idle fishing or farming or whatever, like what can masks do"; made plain on 2026-12-25): they stand by
    /// the great tree at ease, smaller than the three who fight, "At home" on the strip under each. What they brought in while the others
    /// fought flies from them to the count when he comes back. A press on one leads to his page. Whoever is not his yet is not in the street:
    /// the sign at the tree speaks of him. Whoever has just been left at home comes through the air to his place.
    /// </summary>
    internal sealed class RoadTownWork
    {
        /// <summary>How big they are here, farther back than the three.</summary>
        const float Big = .62f;
        const int Order = 18600;
        /// <summary>Their heads are this far over their feet.</summary>
        const float Head = RoadTownStage.High * Big;
        /// <summary>The places, by his number among those at home (RoadGains.Rest): who goes home gets the number of the one who goes along for him, so everybody
        /// else stays where he is. So far apart that their plates do not meet, nor one's hammer the other's tail.</summary>
        internal static readonly Vector2[] Places = { new Vector2(904, 537), new Vector2(1056, 533), new Vector2(752, 536) };

        /// <summary>Their names lie on one line, whoever stands a little farther back.</summary>
        const float Plates = 552;

        sealed class One
        {
            public int Kind, Place;
            public RoadHero Hero;
            public VisualElement Hit;
            public RoadKit.NamePlate Name;
            public bool Over;
            public RoadTownFlight Flight;
        }

        readonly VisualElement layer;
        readonly RoadGains gains;
        readonly Func<int, RoadHero> make;
        readonly Func<bool> ready;
        readonly Action<int> look;
        readonly List<One> all = new List<One>();
        /// <summary>They stand this far from their places: out of the picture while the tree's page is open.</summary>
        public Vector2 Off;

        public RoadTownWork(VisualElement layer, RoadGains gains, Func<int, RoadHero> make, Func<bool> ready, Action<int> look)
        {
            (this.layer, this.gains, this.make, this.ready, this.look) = (layer, gains, make, ready, look);
            for (int i = 0; i < gains.Rest.Length; i++) if (gains.Owns(gains.Rest[i])) Stand(gains.Rest[i], i);
        }

        One Stand(int kind, int place)
        {
            var feet = Places[place];
            var hero = make(kind);
            hero.Of.X = feet.x;
            hero.Stands = feet.y;
            hero.Big = Big;
            hero.Layer = Order + 100 * place;
            var one = new One { Kind = kind, Place = place, Hero = hero };
            one.Hit = RoadCut.Feels(layer, feet.x - 52, feet.y - Head, 104, Plates + RoadKit.NamePlate.High - feet.y + Head, "road-hero-" + kind, on => { one.Over = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready()) look(kind); });
            one.Name = new RoadKit.NamePlate(layer, feet.x, Plates);
            one.Name.Say(ClimbBook.MaskNames[kind], "At home");
            all.Add(one);
            return one;
        }

        /// <summary>He holds another weapon now: another body.</summary>
        public void Anew(int kind)
        {
            var one = all.Find(o => o.Kind == kind);
            if (one == null) return;
            Gone(kind);
            var now = Stand(kind, one.Place).Hero;
            now.Step(0, false);
            now.Paid();
        }

        /// <summary>He does not stand here any more: he goes along.</summary>
        public void Gone(int kind)
        {
            var one = all.Find(o => o.Kind == kind);
            if (one == null) return;
            one.Hero.Drop();
            one.Hit.RemoveFromHierarchy();
            one.Name.RemoveFromHierarchy();
            all.Remove(one);
        }

        /// <summary>He stays at home from now on (the rules know it already) and comes here through the air: from `feet`, `air` px over that line, `small`
        /// as big; `high` and `wait`: his way (RoadTownFlight). `anew`: he has just come out of the tree, a dark shape that turns over on its way.</summary>
        public void Comes(int kind, Vector2 feet, float air, float small, float high, float wait, bool anew)
        {
            Gone(kind);
            var one = Stand(kind, Mathf.Max(0, Array.IndexOf(gains.Rest, kind)));
            one.Name.style.opacity = 0;
            one.Flight = new RoadTownFlight(one.Hero, feet, air, small, high, wait, anew ? 1 : .9f, () => { one.Name.style.opacity = 1; one.Hero.Paid(); });
            if (anew) one.Hero.TurnsOver(wait + .45f, "rare");
            one.Hero.Step(0, false);
        }

        /// <summary>What they caught while the others fought, each from his own place, and how much it was over his head.</summary>
        public void Give(int[] caught, RoadPaper paper, float wait)
        {
            foreach (var one in all)
            {
                int n = caught[one.Kind];
                if (n <= 0) continue;
                float at = wait + .26f * one.Place;
                paper.Bring(n, Places[one.Place] - new Vector2(0, 60), at, Mathf.Min(3, n));
                Rises(one, n, at);
            }
        }

        /// <summary>What he brings goes up over his head, `wait` seconds from now.</summary>
        void Rises(One one, int n, float wait)
        {
            var at = Places[one.Place];
            var row = RoadKit.Row(layer, at.x - 60, 0, 120, 30);
            // On a strip of its own, as his name is: roofs and sky behind it are light.
            var strip = RoadKit.Row(row, 0, 0, 120, 30);
            strip.style.position = Position.Relative;
            strip.style.width = StyleKeyword.Auto;
            strip.style.paddingLeft = strip.style.paddingRight = 9;
            strip.style.backgroundColor = new Color(RoadKit.Panel.r, RoadKit.Panel.g, RoadKit.Panel.b, .86f);
            strip.style.borderTopLeftRadius = strip.style.borderTopRightRadius = strip.style.borderBottomLeftRadius = strip.style.borderBottomRightRadius = 3;
            strip.Add(RoadKit.In("+" + n, 21, RoadKit.Text, true));
            strip.Add(RoadKit.SignIn("paper", 22, 4));
            row.style.opacity = 0;
            Anim.Float(0, 1, 2, u =>
            {
                row.style.opacity = Mathf.Clamp01(u * 9) * (1 - MaskClimbScreen.Smooth(.82f, 1, u));
                row.style.top = at.y - Head - 34 - 22 * (1 - (1 - u) * (1 - u) * (1 - u));
            }, Ease.Linear, wait).OnComplete(() => row.RemoveFromHierarchy());
        }

        /// <summary>One frame. `live`: the pointer means something here.</summary>
        public void Step(float dt, bool live)
        {
            foreach (var one in all)
            {
                one.Hero.Off = Off;
                if (one.Flight != null && one.Flight.Step(dt)) one.Flight = null;
                one.Name.Lit = one.Hero.Pointed = live && one.Over;
                one.Hero.Step(dt, live && one.Over);
            }
        }
    }
}
