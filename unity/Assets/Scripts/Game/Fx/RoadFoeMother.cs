using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The Bogmother's trick as one sees it (2026-12-26, the designer's "do more of those"; its rules: Rules/RoadMother.cs). Reared up for her blow she loses her
    // balance and lands on her back, the sour face upside down and four short legs in the air. Her small ones run up and push, heave by heave; she rocks farther
    // every time, and out of the last one she comes back over all of them. Drawing only: nobody is held for it.
    internal sealed partial class RoadFoe
    {
        /// <summary>So far from where she stood she lies, px; so far a rock of one degree carries her; so deep she sinks into her own moss.</summary>
        const float LiesOff = 78, RockPx = 2.6f, MossDeep = 46;
        /// <summary>So long after her fall the first heave comes, and so long one takes; at most three.</summary>
        const float HeaveFrom = .40f, HeaveTakes = .38f;
        // How much of her turn goes about her middle instead of her feet; how fast she rocks as she begins to roll, degrees a second; when the ice let go of her.
        float balled, spun, thawed;
        int heaves;
        bool landed;
        /// <summary>How far she is rocked away from those who push, degrees.</summary>
        public float Rocked { get; private set; }
        /// <summary>The one it helps up; how much of its pushing shows; it has turned its back on the three.</summary>
        RoadFoe mother;
        float strain, stoodAt;
        bool about_, sits;

        /// <summary>It drops everything and runs to help this one up.</summary>
        public bool Helping => mother != null;
        public void Goes(RoadFoe to)
        {
            if (to == null || !Made) return;
            mother = to;
            stoodAt = (float)Of.X;
        }

        void StepMother(float dt, ref float x, ref float angle, ref float up, ref float crouch)
        {
            if (Of.Of.Tips > 0) StepOver(dt, ref x, ref angle, ref up);
            else if (mother != null) StepHeave(dt, ref x, ref angle, ref up, ref crouch);
        }

        void StepOver(float dt, ref float x, ref float angle, ref float up)
        {
            balled = Mathf.MoveTowards(balled, Of.OnBack > 0 ? 1 : 0, dt * 10);
            var m = Fig.Monster;
            if (Of.OnBack <= 0)
            {
                if (m != null) m.Paddle = Mathf.MoveTowards(m.Paddle, 0, dt * 9);
                Rocked = spun = 0;
                heaves = 0;
                landed = false;
                return;
            }
            float t = (float)Of.Lain, left = (float)Of.OnBack, tips = (float)RoadFight.TipsIn, rolls = (float)RoadFight.RollsUpIn, turned, off, hop = 0;
            if (t < tips)
            {
                // Slowly past the point where she could still catch herself, then over.
                float u = t / tips, e = u * u;
                turned = 180 * e;
                off = LiesOff * e;
                hop = 46 * Mathf.Sin(u * Mathf.PI);
                thawed = 0;
            }
            else if (left > rolls)
            {
                float since = t - tips;
                if (!landed)
                {
                    landed = true;
                    squash.Speed += 11;
                    fx.OnHerBack(this);
                }
                // (Frozen she lies as she fell, and whoever pushes does so in vain.)
                if (Of.Ice > 0) { thawed = since + .10f; heaves = 0; }
                float from = Mathf.Max(HeaveFrom, thawed), all = Mathf.Max(.2f, since + left - rolls - from), v = Mathf.Clamp01((since - from) / all);
                int often = Mathf.Clamp(Mathf.RoundToInt(all / HeaveTakes), 1, 3), now = v <= 0 ? 0 : 1 + Mathf.FloorToInt(v * (often - .5f));
                // One heave after the other, each farther; after the last she comes back and does not stop any more.
                float swing = (2 * often - 1) * Mathf.PI, far = 8 + 16 * v;
                // (Rocked just as the ice came she stays so, and comes down as it goes.)
                Rocked = v > 0 ? far * Mathf.Sin(v * swing) : Of.Ice > 0 ? Rocked : Mathf.MoveTowards(Rocked, 0, dt * 260);
                spun = 24 * swing / all;
                if (now > heaves) { heaves = now; fx.Heave(this, now); }
                turned = 180 + Rocked + 8 * Mathf.Sin(since * 27) * Mathf.Exp(-since * 9);
                off = LiesOff + RockPx * Rocked;
            }
            else
            {
                float u = 1 - left / rolls, fast = Mathf.Clamp01(spun * rolls / 180), e = 1 - fast * u - (1 - fast) * u * u;
                turned = 180 * e;
                off = LiesOff * e;
                hop = 40 * Mathf.Sin(u * Mathf.PI);
                Rocked = -24 * u;
            }
            angle -= turned;
            x += off;
            up += hop - MossDeep * .5f * (1 - Mathf.Cos(turned * Mathf.Deg2Rad));
            if (m != null && Of.Ice <= 0) m.Paddle = Mathf.MoveTowards(m.Paddle, t > tips * .5f && left > rolls ? 1 : 0, dt * 7);
        }

        void StepHeave(float dt, ref float x, ref float angle, ref float up, ref float crouch)
        {
            bool on = Of.Helps != 0 && mother.Made;
            // It looks where it runs, and at her once it is there.
            float went = (float)Of.X - stoodAt;
            stoodAt = (float)Of.X;
            bool back = on && (Of.Heaves || (Mathf.Abs(went) < .01f ? about_ : went > 0));
            if (back != about_)
            {
                about_ = back;
                Fig.SetFacing((small ? 1 : -1) * Side * (back ? -1 : 1));
            }
            strain = Mathf.MoveTowards(strain, on && Of.Heaves ? 1 : 0, dt * 9);
            if (!on) { if (strain <= 0) mother = null; }
            if (strain <= 0 || mother == null) return;
            // Down on its hind legs, and with all it has against her.
            float push = Mathf.Clamp01(mother.Rocked / 9);
            x += strain * RockPx * .9f * Mathf.Max(-9, mother.Rocked);
            angle += strain * (13 + 15 * push + 2.4f * Mathf.Sin(time * 44 + Of.Id));
            up += strain * 7 * push * Mathf.Abs(Mathf.Sin(time * 21 + Of.Id));
            crouch += strain * (.13f * (1 - push) - .08f * push);
        }

        /// <summary>What of her is lower than the road she lies on is not seen: it is her own grass, pressed flat.</summary>
        void Sits(bool on)
        {
            if (!on && !sits) return;
            sits = on;
            foreach (var r in Fig.Renderers) if (r != null && r != round) Cuts(r, on ? new Vector4(1, Feet.y + 11, 0, -2) : Vector4.zero);
        }

        /// <summary>While she comes back over them she is before everybody.</summary>
        bool ComesOver => Of.OnBack > 0 && Of.OnBack < RoadFight.RollsUpIn;

        /// <summary>Who lies flat under her is seen before her feet.</summary>
        void UnderHer()
        {
            if (mother == null || !mother.Made) return;
            Fig.Order = Design.Depth(mother.Feet.y + 26 + Of.Id % 5);
        }
    }
}
