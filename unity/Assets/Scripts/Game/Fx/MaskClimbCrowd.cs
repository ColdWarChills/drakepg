using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The crowd on the screen (2026-12-22, his "maybe there should be way more enemies coming from further away"; its rules
    // are Rules/MaskClimb.Crowd.cs). A small one is one little cut-out that hops along its road in its pack's ranks and leaps
    // at the mask it goes for. No bar, no chips, no number over it: any block fells it. Drawing only.
    public sealed partial class MaskClimbScreen
    {
        static readonly string[] SmallArt = { "mini_climb_sprout", "mini_climb_toadstool", "mini_climb_tadpole", "mini_climb_puff",
            "mini_climb_ember", "mini_climb_snowball" };
        // Stage px high in full size, by kind, and the two colours of the plain shape when the picture is missing.
        static readonly float[] SmallHigh = { 86, 84, 70, 78, 84, 80 };
        static readonly long[] SmallInk = { 0x7fae45, 0xd9573f, 0x4fa08a, 0xb9c4e8, 0xf07a2c, 0xe9f6ff };
        static readonly Dictionary<int, Look> smallLooks = new Dictionary<int, Look>();

        static float SmallTall(int source) => SmallHigh[Mathf.Clamp(source - Sprout, 0, SmallHigh.Length - 1)];

        static Look SmallLook(int source)
        {
            if (smallLooks.TryGetValue(source, out var look)) return look;
            int i = Mathf.Clamp(source - Sprout, 0, SmallArt.Length - 1);
            return smallLooks[source] = new Look { Shape = "slime", Color = SmallInk[i], Accent = 0xfff3dc, Art = new List<string> { SmallArt[i] } };
        }

        Actor SpawnSmall(Foe e)
        {
            var f = Figure.Create(World, e.X, Ground, SmallLook(e.Source), -1);
            if (ClimbFrameLog.Running) ClimbFrameLog.First("spawn:" + e.Source);
            f.SetLight(light);
            var shadow = f.ArtRoot.Find("shadow");
            if (shadow != null) shadow.SetParent(f.transform, false);
            // A bar nobody sees: it stands in no layout.
            var made = new Actor { Fig = f, Meter = new UnityEngine.UIElements.VisualElement(), Shadow = shadow, PreviousX = e.X };
            SizeActor(e, made);
            PaperShadow(made);
            return made;
        }

        /// <summary>This climb's small ones drawn once unseen, with the monsters (WarmBody).</summary>
        void WarmSmall(List<Figure> made)
        {
            for (int s = Sprout; s <= Snowball; s++)
            {
                if (Run.Tier != (s <= Toadstool ? 1 : s == Tadpole ? Run.Tier < 3 ? Run.Tier : 1 : s == Puff ? 2 : 3)) continue;
                var f = Figure.Create(World, view.Centre.x, view.Centre.y, SmallLook(s), -1);
                f.SetAlpha(.004f);
                foreach (var r in f.Renderers) if (r != null && r.name == "shadow") r.enabled = false;
                made.Add(f);
            }
        }

        // The hit being drawn is on a small one: no number, a light kick (React).
        bool hitSmall;

        static float Unlike(int id, float by) => (Mathf.Repeat(Mathf.Sin(id * 12.9898f) * 43758.5453f, 1) - .5f) * 2 * by;

        /// <summary>Its place in its pack: three abreast; every other row the other way round, so a shot sweeps through the
        /// pack and never jumps back.</summary>
        static void SmallRank(Foe e, ref Spot s)
        {
            int row = e.File / MaskClimb.Abreast, col = e.File % MaskClimb.Abreast;
            s.Across = (col - 1) * (row % 2 == 0 ? 52 : -52) + Unlike(e.Id, 8);
            s.Along = Unlike(e.Id * 3 + 1, 11);
        }

        // Short quick hops, no two of a pack at once.
        static float SmallHop(Foe e, float lane, float speed) => Mathf.Abs(Mathf.Sin(lane * .052f + e.File * 1.1f + e.Id * .3f)) * speed * 20;
        static float SmallLean(Foe e, float lane, float speed) => Mathf.Cos(lane * .052f + e.File * 1.1f + e.Id * .3f) * speed * 8;

        static bool Leaping(Foe e) => e != null && e.Small && e.X < LeapFrom;

        /// <summary>The floor under a small one in its leap, from where it left the road to the mask, and how high it is.</summary>
        Vector2 LeapAt(Foe e, out float high)
        {
            float u = Mathf.Clamp01((LeapFrom - e.X) / (LeapFrom - Front));
            var from = view.Feet(LeapFrom, SpotOf(e));
            int kind = e.Hp <= 0 && e.LastHit >= 0 ? e.LastHit : e.Target;
            int slot = kind >= 0 ? Mathf.Max(0, SlotOf(kind)) : 1;
            var home = view.MaskHome(slot);
            var to = new Vector2(home.x + (from.x >= home.x ? 1 : -1) * MaskSide * .34f, view.MaskFloor(slot));
            // Up over a hump and down onto the mask's face.
            high = (to.y - home.y - MaskSide * .22f) * u + 4 * 74 * u * (1 - u);
            return Vector2.Lerp(from, to, u);
        }

        /// <summary>How high over its floor a monster is.</summary>
        float LiftOf(Foe e)
        {
            if (!Leaping(e)) return e.Height;
            LeapAt(e, out float high);
            return high;
        }

        /// <summary>One got through: it crumples on the mask and bounces off; a ward throws it off harmless.</summary>
        void SmallBump(Foe e, int amount)
        {
            int kind = e.LastHit;
            var m = kind >= 0 && kind < Kinds ? masks[kind] : null;
            var back = view.Out(LeapFrom, SpotOf(e));
            var floor = FeetOf(e);
            if (m != null)
            {
                m.Way = new Vector2(back.x >= 0 ? 1 : -1, 0);
                m.Kick.Speed -= amount > 0 ? 430 : 170;
                m.Tilt.Speed += (back.x >= 0 ? 1 : -1) * (amount > 0 ? 260 : 90);
                if (place != null) PaperLight.Flash(new Vector2(m.At.x, floor.y), amount > 0 ? Design.Hex(0xff6a3c) : Light(Shell), .4f, 130, .26f, 50);
            }
            Sfx.Once(amount > 0 ? "hit" : "block", amount > 0 ? 1.42f : 1.5f, .08f);
            if (!actors.TryGetValue(e, out var a)) return;
            EndFlash(a);
            actors.Remove(e);
            DropEdge(a.Fig);
            Shed(floor.x, floor.y - LiftOf(e), 2, 200, 420);
            if (place != null && cuts != null) PaperEnd(a, back, floor.y, view.MaskOrder(0) + 9, Crushed);
            else Knockout(a, e.Id, back, floor.y, view.MaskOrder(0) + 9);
        }
    }
}
