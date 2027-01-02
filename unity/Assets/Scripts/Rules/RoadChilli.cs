using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>
    /// Thorn's chilli seeds, found in a fight (RoadFinds.cs) and made to be used with Fire: the plants grow and spit as those out of the seed bag do, and any block of Fire's sets all of them
    /// that stand there alight at once. Each spits a ball of fire in the same moment, and goes on spitting fire for five seconds more. So first Thorn, then Fire. Without Fire they are
    /// the plants of the seed bag.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>So long they burn, seconds.</summary>
        const double LitTime = 5;
        /// <summary>What a ball does to everybody it reaches, times what Fire strikes with, and how far round it reaches, px: from a small plant and from the big one of three joined.</summary>
        const double PepperHits = 3, BigPepperHits = 4, PepperWide = 45, BigPepperWide = 90;

        /// <summary>Fire's block goes off: every chilli plant that is not burning yet does now.</summary>
        void Kindles(RoadUnit h)
        {
            foreach (var w in Flowers)
            {
                if (!w.Hot || w.Lit) continue;
                w.Lit = true;
                w.litBy = h.Seat;
                w.Left = w.Of = LitTime;
                w.cool = SpitEvery;
                Events.Add(new RoadEvent(RoadCue.Lit, w.Id, w.X, w.Big ? 3 : 1, LitTime, h.Seat, z: w.Z));
                if ((w.Big ? Biggest() : Rained(null)) is RoadUnit t) Flares(w, t, 0);
            }
        }

        /// <summary>It spits a ball of fire at this one: that is Fire's doing.</summary>
        void Flares(RoadFlower w, RoadUnit t, double wait)
        {
            var h = Heroes[w.litBy];
            var s = Lob(h, RoadLook.Pepper, w.Big ? 2 : 1, (t.Gx, t.Gz), .1 + Between(t, w.X, w.Z) / 2400, w.Big ? 34 : 56, h.Might * (w.Big ? BigPepperHits : PepperHits), w.Big ? BigPepperWide : PepperWide);
            s.X0 = s.X = w.X + (Around && t.Gx < w.X ? -1 : 1) * (w.Big ? 26 : 16);
            s.Z0 = s.Z = w.Z;
            s.Y0 = s.Y = w.Big ? 214 : 92;
            s.Wait = wait;
            s.press = 0;
            s.aim = t;
            t.meant += Feels(t, s) * Part(t, s.By);
        }

        /// <summary>What is struck now is struck by such a ball: whoever falls by it burns up, nobody bursts.</summary>
        bool peppers;

        /// <summary>A ball of fire has come down: it burns whoever stands there. It is no press and no block of Fire's: it breaks no ring, bursts nobody and sets no big one on fire.</summary>
        void Scorches(RoadShot s)
        {
            if (s.aim != null) s.aim.meant = Math.Max(0, s.aim.meant - Feels(s.aim, s) * Part(s.aim, s.By));
            foreach (var f in Foes.FindAll(f => !f.Down && !f.Aloft && Between(f, s.X1, s.Z1) - f.Wide <= s.Radius))
            {
                seeds = peppers = true;
                Hurt(f, Feels(f, s), s.By, s.Size, burns: true);
                seeds = peppers = false;
            }
        }

        /// <summary>For the preview of a block of Fire's: whom the first balls of the plants it sets alight burn.</summary>
        void Kindled(List<RoadUnit> hit)
        {
            List<RoadUnit> aims = null;
            List<double> were = null;
            foreach (var w in Flowers)
            {
                if (!w.Hot || w.Lit || !((w.Big ? Biggest() : Rained(null)) is RoadUnit t)) continue;
                aims ??= new List<RoadUnit>();
                were ??= new List<double>();
                if (!aims.Contains(t)) { aims.Add(t); were.Add(t.meant); }
                double power = Heroes.Find(h => h.Kind == Fire).Might * (w.Big ? BigPepperHits : PepperHits), wide = w.Big ? BigPepperWide : PepperWide;
                t.meant += Feels(t, power) * Part(t, Heroes.Find(h => h.Kind == Fire).Seat);
                foreach (var f in Foes) if (!f.Down && !f.Aloft && Between(f, t.Gx, t.Gz) - f.Wide <= wide && !hit.Contains(f)) hit.Add(f);
            }
            if (aims == null) return;
            for (int i = 0; i < aims.Count; i++) aims[i].meant = were[i];
        }
    }
}
