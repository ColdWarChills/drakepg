using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// How the hare rides (2026-12-26; the rules: Rules/RoadHare.cs, RoadBell.cs). As he leaps the little stamp in his hand grows and he steps up on it, his hand on its knob; so he
    /// comes down on them, it gives and swings back, and on his way home it is small again and in his hand. With the bell he hangs from its loop and leaves it where it has come
    /// down. Sums only: RoadHero stands him up there, RoadFxHare.cs draws what is under him.
    /// </summary>
    internal sealed class RoadRide
    {
        /// <summary>px, for a hero of 200: half as wide as the one in his hand; so far ahead of him he holds it; so far behind its middle he stands on it, or hangs from the bell.</summary>
        const float Held = 21, Hand = 67, Stands = 58, Hangs = 69;
        /// <summary>The upper face of the stamp and the bell's loop: so high over the lower edge, parts of its half width. His fist over his soles, at rest and riding, px.</summary>
        public const float Face = .504f, Loop = 1.967f;
        const float FistRests = 47, FistRides = 73;

        readonly RoadUnit of;
        RoadLeap leap;
        MaskClimbScreen.Spring give;
        float wide;
        // Beside the spot and over the ground, px: where he was as this leap began, where he comes down (a giant's head), and now.
        Vector2 from, to, perch;

        public RoadRide(RoadUnit of) => this.of = of;

        /// <summary>How big it is, 0 (as in his hand) to 1; how far he has stepped up on it.</summary>
        public float Grow { get; private set; }
        public float On { get; private set; }
        /// <summary>It is the bell; that one stays where it has come down, and he goes home with an empty hand.</summary>
        public bool Bell { get; private set; }
        public bool Left { get; private set; }
        /// <summary>Half as wide as it is now, px.</summary>
        public float Half { get; private set; } = Held;
        /// <summary>px its lower edge is over the ground, and beside where the rules have him.</summary>
        public float Foot { get; private set; }
        public float Beside => perch.x;
        /// <summary>He comes down, or has, on somebody's head.</summary>
        public bool OnHead => to.y > 0;
        /// <summary>So much flatter it is than it was made, part of its height (less than 0: higher).</summary>
        public float Squash { get; private set; }
        /// <summary>-1: he goes up, 1: he comes down.</summary>
        public float Falls { get; private set; }
        /// <summary>px his soles are over the ground.</summary>
        public float Soles { get; private set; }

        /// <summary>Somebody's head is where he comes down: its middle, px beside the spot and over the ground. RoadScene says so before the picture.</summary>
        public Vector2? Head;
        /// <summary>So high over the ground his soles may go before the edge of the picture takes his ears; that too it says.</summary>
        public float Room = 10000;
        /// <summary>So high before it takes his eyes. Where there is no room for his ears at all (the heroes' page, whose plates lie over the road) he leaps lower and his bell is smaller.</summary>
        public float Eyes = 10000;
        /// <summary>px his soles will be over the ground once he is down.</summary>
        public float Rests { get; private set; }

        /// <summary>As high as he leaps by the rules, and flatter the less room there is over him. What he leaps from and what he comes down on stays where it is.</summary>
        float Flatter(float high, float face)
        {
            float whole = Mathf.Max(.6f * (Room - face), Mathf.Max(from.y, to.y)), most = Mathf.Max(Room - face, whole + Mathf.Clamp(Eyes - face - whole, 8, 40));
            return high <= whole ? high : whole + (most - whole) * (1 - Mathf.Exp((whole - high) / (most - whole)));
        }

        /// <summary>px he stands behind the middle of it, on the side he looks to; px that middle is ahead of where the rules have him.</summary>
        public float Behind => (Bell ? Hangs : Stands) * On;
        public float Ahead => Hand * (1 - Grow);

        /// <summary>It has come down: it gives.</summary>
        public void Lands(float much)
        {
            give.Offset = Mathf.Max(give.Offset, much);
            give.Speed = 0;
        }

        /// <summary>He has his bell again.</summary>
        public void Takes() => Left = false;

        static float Smooth(float a, float b, float x) => MaskClimbScreen.Smooth(a, b, x);

        public void Step(float dt)
        {
            var l = of.Leap;
            bool goes = l != null && !l.Home;
            float u = l == null || l.Time <= 0 ? 1 : Mathf.Clamp01((float)(l.T / l.Time));
            if (l != leap)
            {
                from = perch;
                to = Vector2.zero;
                if (Bell && leap != null && leap.Landed)
                {
                    // From up there he leaps; a new one grows in his hand if he goes on.
                    from.y = Soles;
                    Left = true;
                    Grow = 0;
                    give = default;
                }
                if (goes)
                {
                    if (Grow <= 0) wide = (float)l.Wide;
                    Bell = l.Bell;
                    Left = false;
                }
                leap = l;
            }
            if (goes)
            {
                float up = Smooth(0, .5f, u);
                Grow = Mathf.Max(Grow, up);
                On = Mathf.Max(On, up);
                wide = Mathf.Lerp((float)l.Wide, wide, Mathf.Exp(-dt * 26));
                if (Head is Vector2 head) to = Bell ? head - new Vector2(0, .75f * wide) : head;
            }
            else
            {
                Grow = Mathf.MoveTowards(Grow, 0, dt / .12f);
                On = Mathf.MoveTowards(On, 0, dt / .12f);
            }
            perch = from * (1 - Smooth(0, goes ? .6f : .9f, u)) + to * Smooth(.5f, 1, u);
            Half = Mathf.Lerp(Held, Mathf.Min(wide, Bell ? (Eyes + FistRides) / Loop : Eyes / Face), Grow);
            Squash = Mathf.Clamp(give.Step(dt, 0, 40, .36f), -.16f, .4f);
            Falls = !goes || l.Landed ? 0 : Mathf.Lerp(-1, 1, Smooth(.2f, .7f, u));
            float face = (Bell ? Mathf.Max(0, Half * Loop * (1 - Squash) - Mathf.Lerp(FistRests, FistRides, On)) : Half * Face * (1 - Squash)) * (Left ? 0 : Smooth(0, .6f, Grow));
            Foot = Flatter((l != null ? (float)l.High : 0) + perch.y, face);
            Soles = Foot + face;
            Rests = to.y + face;
        }
    }
}
