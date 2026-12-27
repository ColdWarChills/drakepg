using System;
using System.Collections.Generic;

namespace Drakepg.Rules
{
    /// <summary>The llama's scarf, as long as it lies round the other two (RoadScarf.cs).</summary>
    public sealed class RoadScarf
    {
        /// <summary>As big as so many joined the other one's skill is that goes along; so many blocks more it holds; seconds since he threw it.</summary>
        public int Size, Holds;
        public double T;
    }

    /// <summary>
    /// The llama's second weapon (2026-12-27): an endless knitted scarf. With it he ties the other two heroes together: whichever of them is pressed next, the other one is dragged along
    /// and does his skill as well, as big as the scarf's block was.
    ///  - So a block of his is worth exactly one block of somebody else's, at the moment another one's goes off: a wall with the arrows, ice with the ball.
    ///  - A second scarf over the first makes it bigger, never more than three joined.
    ///  - Whoever is dragged along does his skill and no more: it brings his round block no nearer and calls nobody else.
    ///  - Only one of the two still stands: he goes twice.
    /// </summary>
    public sealed partial class RoadFight
    {
        /// <summary>So long after the press the other one is there.</summary>
        const double DragIn = .12;

        /// <summary>The scarf that lies round the two now, null: none.</summary>
        public RoadScarf Scarf { get; private set; }
        /// <summary>So many were dragged along so far.</summary>
        public int Dragged { get; private set; }
        readonly List<(double at, int seat, int size)> drags = new List<(double, int, int)>();

        /// <summary>As big as so many joined is what goes along after a block of his this big, with this talent of his third level.</summary>
        public static int Scarfs(int size, int pick) => pick == 1 && size == 1 ? 2 : Math.Min(size, 3);

        void Throws(RoadUnit h, int size)
        {
            if (Binds(h, size)) Bind(h);
            int as_ = Scarfs(size, h.Pick), holds = h.Pick == 2 && size > 1 ? 2 : 1;
            if (Scarf == null) Scarf = new RoadScarf { Size = as_, Holds = holds };
            else
            {
                Scarf.Size = Math.Min(3, Scarf.Size + as_);
                Scarf.Holds = Math.Max(Scarf.Holds, holds);
                Scarf.T = 0;
            }
            Events.Add(new RoadEvent(RoadCue.Scarfed, h.Id, h.Gx, Scarf.Size, Scarf.Holds, h.Seat, z: h.Gz));
            if (h.Fork == 2 && size > 1) foreach (var f in Foremost(Ties(size))) Blindfolds(f, size);
        }

        /// <summary>Who goes along with a block of this one: the third of them, or he himself once more.</summary>
        RoadUnit Mate(RoadUnit h) => Yard ? Second(h) : Heroes.Find(o => o != h && o != llama && !o.Down) ?? h;

        /// <summary>A block of his has gone off: the scarf is drawn tight.</summary>
        void Drags(RoadUnit h)
        {
            if (Scarf == null || h == llama) return;
            var o = Mate(h);
            drags.Add((Time + DragIn, o.Seat, Scarf.Size));
            Events.Add(new RoadEvent(RoadCue.Dragged, o.Id, o.Gx, Scarf.Size, by: h.Seat, z: o.Gz));
            if (--Scarf.Holds <= 0) Scarf = null;
        }

        void StepScarf()
        {
            for (int i = 0; i < drags.Count; i++)
            {
                var (at, seat, size) = drags[i];
                if (Time < at - 1e-9) continue;
                drags.RemoveAt(i--);
                var o = Heroes[seat];
                if (o.Down && !Yard || Won || Lost) continue;
                Dragged++;
                if (Yard) { Lends(o, size, false); continue; }
                o.press = ++presses;
                Skill(o, size);
            }
        }
    }
}
