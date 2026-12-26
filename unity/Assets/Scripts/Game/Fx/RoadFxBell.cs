using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The hare's second weapon, an old cracked bell (2026-12-26; its rules: Rules/RoadBell.cs). He comes down in it hanging from its loop; those small ones who are under it lift it a
    // hand's breadth and run off with it on their little legs, right through their own crowd, until it tips over and spills them. Or it sits on a big one's head and sways with it.
    internal sealed partial class RoadFx
    {
        /// <summary>The picture, px of the file: how big it is; the middle of its mouth, half as wide as that. A leg: how big, the spot it hangs from, how far down its sole is.</summary>
        const float BellPicture = 640, BellHigh = 700, BellMid = 616, BellHalf = 306, LegPicture = 90, LegHigh = 150, LegHang = 31, LegSole = 139;
        /// <summary>px they lift it; a leg from hip to sole; steps a second; degrees a leg swings.</summary>
        const float BellUp = 19, LegLong = 44, LegBeat = 5.2f, LegSwings = 40;
        const int MostLegs = 8;
        static readonly long[] BellBits = { 0x4fa587, 0x6e6337, 0xa9964a };
        static readonly Color[] BellInk = Inks(0x4d4526, 0xa9964a, 0xe9dda0, 0xffffff);

        /// <summary>One that has come down.</summary>
        sealed class Ringer
        {
            public RoadBell Of;
            public SpriteRenderer R, Shade;
            public readonly List<SpriteRenderer> Legs = new List<SpriteRenderer>(MostLegs);
            /// <summary>Half as wide as it is; how far they have it up (0 to 1); how it has been turned; seconds since it tipped over.</summary>
            public float Half, Up, Turn, Over;
            public MaskClimbScreen.Spring Give, Sway;
            public Vector2 Foot;
            /// <summary>It sat on somebody's head: from there it falls.</summary>
            public float High;
            public int Way = 1, Kind;
            public bool Tipped;
        }
        readonly List<Ringer> ringers = new List<Ringer>();
        readonly Stack<Ringer> ringersReady = new Stack<Ringer>();

        // While he rides it down it hangs under his fist.
        void Slings(RoadHero h, bool on)
        {
            if (!on || !(Drawn("road_bell") is Sprite art))
            {
                if (slung == null) return;
                Stow(slung);
                if (slungShade != null) RoadFoe.Give(slungShade, world);
                slung = slungShade = null;
                return;
            }
            if (slung == null) { slung = Put(art, Over); slungShade = RoadFoe.TakeShade(world); }
            var ride = h.Ride;
            var ground = h.Under;
            Rings(slung, ground - new Vector2(0, ride.Foot), ride.Half, ride.Squash, -6 * ride.Falls * h.Way);
            slung.sortingOrder = h.Order - 4;
            RoadHero.Oval(slungShade, ground.x, ground.y + 2, 2.1f * ride.Half, ride.Foot, 1);
        }

        /// <summary>The bell with the middle of its mouth there, turned about it.</summary>
        static void Rings(SpriteRenderer r, Vector2 mouth, float half, float squash, float turn)
        {
            float k = half / BellHalf, wide = k * (1 + .3f * squash), tall = k * (1 - squash), rad = turn * Mathf.Deg2Rad, up = (BellMid - BellHigh * .5f) * tall;
            Fit(r, mouth + new Vector2(-Mathf.Sin(rad), -Mathf.Cos(rad)) * up, turn, BellPicture * wide, BellHigh * tall);
        }

        /// <summary>It has come down; under it are so many, or it sits on a head.</summary>
        public void Rung(RoadHero h, RoadEvent e)
        {
            RoadBell of = null;
            foreach (var b in fight.Bells) if (b.Id == e.Who) of = b;
            int size = Mathf.Clamp(e.Size, 1, 3);
            var at = Lies(e.X, e.Z);
            h.Ride?.Lands(.18f + .04f * size);
            float half = h.Ride != null ? Mathf.Max(40, h.Ride.Half) : 60;
            // It came down on somebody's head and has felled that one: from up there it falls over.
            bool falls = of != null && of.On <= 0 && of.Under.Count == 0 && h.Ride != null && h.Ride.OnHead;
            if (of != null && of.On <= 0 && !falls) { Shock(at, Hare, size); Dust(at.x - half, at.y + 5, 3 + size); Dust(at.x + half, at.y + 7, 3 + size); }
            Shed(at.x, at.y - 30, 2 + size, 0, 320, BellBits, Form.Chip, .8f);
            Sfx.Play("oldbell", 1.25f - .14f * size);
            GameRoot.I.Kick(0, Shakes * (3 + 2 * size));
            if (of == null || !(Drawn("road_bell") is Sprite art)) return;
            var one = ringersReady.Count > 0 ? ringersReady.Pop() : new Ringer();
            one.Of = of;
            one.R = Put(art, Over);
            one.Shade = RoadFoe.TakeShade(world);
            one.Half = half;
            one.Up = one.Turn = one.Over = 0;
            one.High = falls ? h.Ride.Spot.y : 0;
            one.Tipped = false;
            one.Give = one.Sway = default;
            one.Give.Offset = .22f;
            one.Foot = RoadStage.At(of.X, of.Z) + new Vector2(falls ? h.Ride.Spot.x : 0, 0);
            one.Way = h.Way;
            one.Kind = of.Under.Count > 0 ? of.Under[0].Kind : 0;
            if (Drawn("road_bell_leg") is Sprite leg)
                for (int i = 0; i < Mathf.Min(MostLegs, 2 * of.Under.Count); i++)
                {
                    var r = Put(leg, Over);
                    // Each pair in the colour of whoever they belong to; those on the far side a shade darker.
                    var skin = Design.Hex(Skins[Mathf.Clamp(of.Under[i / 2].Kind, 0, Skins.Length - 1)][0]);
                    r.color = i % 2 == 0 ? skin : Color.Lerp(skin, Color.black, .3f);
                    one.Legs.Add(r);
                }
            ringers.Add(one);
        }

        /// <summary>It tips over, and out they fall.</summary>
        public void Tipsover(RoadEvent e)
        {
            foreach (var b in ringers)
            {
                if (b.Of == null || b.Of.Id != e.Who || b.Tipped) continue;
                b.Tipped = true;
                b.Over = 0;
                Sfx.Play("oldbell", 1.5f - .12f * b.Of.Size);
                Dust(b.Foot.x, b.Foot.y + 4, 3 + b.Of.Size);
                if (e.Amount > 0) Shed(b.Foot.x + 30 * b.Way, b.Foot.y - 30, 2 + (int)e.Amount, 200 * b.Way, 360, BellBits, Form.Chip, .8f);
                // One short arc goes out from it on each side.
                for (int way = -1; way <= 1; way += 2) Raise(PaperShape.Brow, b.Foot.x + way * (b.Half + 24), b.Foot.y - b.Half, 30, BellInk, .22f, Over - 7, turn: way < 0 ? 180 : 0, up: .02f, down: .10f);
            }
        }

        const float BellTips = .20f, BellRests = .42f, BellShrinks = .12f;

        void StepBells(RoadHero h, float dt)
        {
            for (int i = ringers.Count - 1; i >= 0; i--)
            {
                var b = ringers[i];
                bool there = fight.Bells.Contains(b.Of);
                // (Another one stands on the heroes' page: it is gone without a word.)
                if (!there && !b.Tipped || b.Tipped && b.Over > BellTips + BellRests + BellShrinks) { ringers.RemoveAt(i); Away(b); continue; }
                Shows(b, dt);
            }
            // He has it in his hand again.
            if (h?.Ride != null && h.Ride.Left && ringers.Count == 0) h.Ride.Takes();
        }

        void Away(Ringer b)
        {
            Stow(b.R);
            foreach (var r in b.Legs) Stow(r);
            b.Legs.Clear();
            if (b.Shade != null) RoadFoe.Give(b.Shade, world);
            b.R = b.Shade = null;
            b.Of = null;
            ringersReady.Push(b);
        }

        void Shows(Ringer b, float dt)
        {
            var of = b.Of;
            float squash = Mathf.Clamp(b.Give.Step(dt, 0, 42, .30f), -.18f, .35f);
            var on = !b.Tipped && of.On > 0 ? Find(of.On) : null;
            bool head = on != null && on.Made;
            if (!b.Tipped)
            {
                var ground = RoadStage.At(of.X, of.Z);
                float gone = ground.x - b.Foot.x;
                if (Mathf.Abs(gone) > .4f) b.Way = gone > 0 ? 1 : -1;
                if (head)
                {
                    // Down over its eyes; it sways after the head.
                    var top = on.Crest;
                    var spot = new Vector2(top.x, top.y + .75f * b.Half);
                    b.Sway.Speed += Mathf.Clamp((spot.x - b.Foot.x) * 14, -260, 260);
                    b.Foot = new Vector2(spot.x, ground.y);
                    b.High = ground.y - spot.y;
                }
                else if (b.High <= 0 || of.Under.Count > 0) { b.Foot = ground; b.High = 0; }
                bool runs = of.Under.Count > 0 && of.T > RoadFight.BellLifts * .4;
                b.Up = Mathf.MoveTowards(b.Up, runs ? 1 : 0, dt / (float)(RoadFight.BellLifts * .6));
            }
            else b.Over += dt;
            float sway = b.Sway.Step(dt, 0, 15, .22f), size = 1, high = b.High, turn, beat = (float)of.T * LegBeat;
            if (b.Tipped)
            {
                // Over its edge and down on its side, once more up a little; from a head it falls first.
                float u = Mathf.Clamp01(b.Over / BellTips), back = Mathf.Clamp01((b.Over - BellTips) / .16f);
                b.Up = Mathf.MoveTowards(b.Up, 0, dt * 14);
                turn = -b.Way * (100 * u * u - 13 * Mathf.Sin(back * Mathf.PI));
                high = b.High * (1 - u * u);
                size = 1 - MaskClimbScreen.Smooth(BellTips + BellRests, BellTips + BellRests + BellShrinks, b.Over);
            }
            else turn = head ? sway + 4 * Mathf.Sin(time * 9) : b.Up * -b.Way * (5 + 6 * Mathf.Sin(beat * Mathf.PI * 2));
            float up = BellUp * b.Up * (1 + .28f * Mathf.Abs(Mathf.Sin(beat * Mathf.PI * 2))), half = b.Half * size;
            int order = head ? on.Fig.Order + 30 : Around ? Design.Depth(b.Foot.y + half * RoadStage.Lean) : Over - 12;
            var mouth = b.Foot - new Vector2(0, up + high);
            if (b.Tipped)
            {
                // About the edge it goes over, not about its middle.
                float rad = turn * Mathf.Deg2Rad;
                var edge = b.Foot + new Vector2(b.Way * half, 0) - new Vector2(0, high);
                mouth = edge + new Vector2(-b.Way * half * Mathf.Cos(rad), b.Way * half * Mathf.Sin(rad));
            }
            Rings(b.R, mouth, half, squash, turn);
            b.R.sortingOrder = order;
            RoadHero.Oval(b.Shade, b.Foot.x + (b.Tipped ? b.Way * half * .8f : 0), b.Foot.y + 3, 2.1f * half, head ? high : up, head ? .3f : 1);
            float k = LegLong / LegSole;
            for (int i = 0; i < b.Legs.Count; i++)
            {
                var r = b.Legs[i];
                bool seen = b.Up > .05f && !head;
                if (r.enabled != seen) r.enabled = seen;
                if (!seen) continue;
                // Pairs beside each other under its whole width; the two of a pair go against each other.
                int pairs = Mathf.Max(1, b.Legs.Count / 2), pair = i / 2;
                float along = pairs == 1 ? 0 : Mathf.Lerp(-.62f, .62f, pair / (pairs - 1f)), step = beat * Mathf.PI * 2 + pair * 1.9f + (i % 2) * Mathf.PI;
                float swing = LegSwings * Mathf.Sin(step) * b.Way, lifts = 7 * Mathf.Max(0, Mathf.Cos(step));
                var hip = new Vector2(b.Foot.x + along * half + (i % 2 == 0 ? 6 : -6) * b.Way, b.Foot.y - LegLong * .93f - lifts + (i % 2 == 0 ? 5 : -3));
                // The picture hangs from a spot at its upper edge: turned about that.
                float rad = swing * Mathf.Deg2Rad, dx = (LegPicture * .5f - LegHang) * k * b.Way, dy = LegHigh * .5f * k;
                var mid = hip + new Vector2(dx * Mathf.Cos(rad) + dy * Mathf.Sin(rad), dy * Mathf.Cos(rad) - dx * Mathf.Sin(rad));
                Fit(r, mid, swing, LegPicture * k * b.Way, LegHigh * k);
                r.sortingOrder = order - 1 - i % 2;
            }
        }
    }
}
