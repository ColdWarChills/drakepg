using System;
using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The pieces of the run ladder (BlockLadder.cs): a third of the screen wide when a run of three lands, drawn big so
    /// they stay sharp at full size. Flat cut-paper shapes with soft edges, white so they are tinted when drawn.
    /// </summary>
    public static partial class Fx
    {
        static Canvas LadderArt(string key)
        {
            const float d = Density;
            Canvas c;
            switch (key)
            {
                // Strike's finisher: one long thin sweep, thick in the middle, a hair at both ends (it opens downward).
                case "sweep":
                    c = new Canvas(-232, -78, 232, 78);
                    c.Fill(Minus(Oval(0, 0, 226, 70, 0, d), Oval(0, 30, 222, 64, 0, d)), 0xffffff, 1);
                    break;
                case "sweep_rim":
                    c = new Canvas(-232, -78, 232, 78);
                    c.Fill(Minus(Oval(0, -2, 230, 75, 0, d), Oval(0, 32, 218, 63, 0, d)), 0xffffff, 1);
                    break;
                case "sweep_core":
                    c = new Canvas(-232, -78, 232, 78);
                    c.Fill(Minus(Oval(0, 6, 214, 62, 0, d), Oval(0, 26, 214, 60, 0, d)), 0xffffff, 1);
                    break;
                // A long torn mark on the ground (a lens), and its pale rim.
                case "gash":
                    c = new Canvas(-114, -7, 114, 7);
                    c.Fill(Lens(110, 4.5f, d), 0xffffff, 1);
                    break;
                case "gash_rim":
                    c = new Canvas(-118, -10, 118, 10);
                    c.Fill(Lens(116, 8, d), 0xffffff, 1);
                    break;
                // Guard's knock: an upright slab with round ends, standing on its foot (the pivot is its foot: the canvas is doubled downward, empty).
                case "lslab":
                    c = new Canvas(-14, -128, 14, 128);
                    c.Fill(Segment(0, -114, 0, -12, 22, d), 0xffffff, 1);
                    break;
                case "lslab_rim":
                    c = new Canvas(-18, -132, 18, 132);
                    c.Fill(Segment(0, -116, 0, -11, 30, d), 0xffffff, 1);
                    break;
                // Guard's finisher: a tall kite shield standing on its point (the pivot is the point: the canvas is doubled downward, empty).
                case "kite":
                    c = new Canvas(-84, -236, 84, 236);
                    c.Fill(Inside(d, Poly(-70, -220, 70, -220, 76, -120, 0, -6, -76, -120)), 0xffffff, 1);
                    break;
                case "kite_rim":
                    c = new Canvas(-90, -236, 90, 236);
                    c.Fill(Inside(d, Poly(-78, -228, 78, -228, 85, -120, 0, 2, -85, -120)), 0xffffff, 1);
                    break;
                case "kite_line":
                    c = new Canvas(-84, -236, 84, 236);
                    c.Fill(Union(Segment(0, -206, 0, -26, 7, d), Segment(-52, -150, 52, -150, 7, d)), 0xffffff, 1);
                    break;
                // Bash's knock seen flat: a wide ring on the ground plane racing forward.
                case "flat":
                    c = new Canvas(-112, -40, 112, 40);
                    c.Fill(Minus(Oval(0, 0, 106, 34, 0, d), Oval(-14, 0, 84, 22, 0, d)), 0xffffff, 1);
                    break;
                case "flat_rim":
                    c = new Canvas(-116, -44, 116, 44);
                    c.Fill(Minus(Oval(0, 0, 111, 39, 0, d), Oval(-14, 0, 80, 19, 0, d)), 0xffffff, 1);
                    break;
                // A forward chevron (>).
                case "chev":
                    c = new Canvas(-20, -28, 20, 28);
                    c.Fill(Union(Segment(-12, -20, 10, 0, 10, d), Segment(10, 0, -12, 20, 10, d)), 0xffffff, 1);
                    break;
                // A plain square: the stage's colour wash, scaled over it.
                case "sq":
                    c = new Canvas(-4, -4, 4, 4);
                    c.Fill((x, y) => 1, 0xffffff, 1);
                    break;
                default:
                    return null;
            }
            return c;
        }
    }
}
