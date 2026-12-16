using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The opening's stage (BlockFight.RunStage): a stream of monsters on a road two screens wide. Every monster has its own
    /// place on the road (Foe.W, design px of the world); the screen shows the world moved by `cam`, the road's scroll, which
    /// moves the landscape and every monster's feet together while the hero walks at the same pace (no sliding feet). The one
    /// in front walks up to the hero on its cast's clock (from where it stood when it took the front) and is thrown back by a
    /// clean Defend; each one behind walks toward its place behind the one ahead of it; a new one sets out far past the right
    /// edge. Sizes never change: a small one is drawn small from the start (BlockFight.SizeOf).
    /// </summary>
    internal sealed partial class BlockEffects
    {
        // Walking pace of the ones on the way, how fast one is pushed back, the front one's pace up to the hero, and how far
        // past the right edge one sets out.
        const float StreamWalk = 165, StreamRush = 760, FrontWalk = 330, StreamFar = 40;
        // The front one stops this far right of the hero; the road scrolls over about this many seconds per kill.
        const float ContactGap = 215, ScrollTime = .55f;
        float cam, camVel, startW, roadClock;
        // Bodies still on the ground (a monster's fall, until its figure is hidden or 2.4 s): the road waits for them.
        readonly List<(Figure fig, float until)> bodies = new List<(Figure fig, float until)>();

        void HoldRoad(Foe t)
        {
            if (Opening && t.Fig != null) bodies.Add((t.Fig, roadClock + 2.4f));
        }
        bool marching, repelled, inContact, scrolling;
        SpriteRenderer landscape;
        float span, centreY;

        bool Opening => f.RunStage != null;

        Color OpeningLandscape()
        {
            var stage = f.RunStage;
            var sprite = Resources.Load<Sprite>("Opening/" + stage.Art);
            if (sprite == null)
            {
                Debug.LogError("Missing opening landscape: " + stage.Art);
                return BlockStage.Room(world, f.Room ?? f.Encounter.Room).light;
            }
            var go = new GameObject(stage.Name);
            go.transform.SetParent(world, false);
            landscape = go.AddComponent<SpriteRenderer>();
            landscape.sprite = sprite;
            landscape.sortingOrder = -32000;
            var size = Art.Size(sprite);
            float scale = Design.Height / size.y;
            go.transform.localScale = new Vector3(scale, scale, 1);
            span = size.x * scale - Design.Width;
            bool wood = stage == OpeningRun.Wood;
            centreY = wood ? 239 : 360;
            Scroll();
            Fx.Ambient(world, wood ? new[] { "leaves", "fireflies" } : new[] { "dust" }, -30000);
            return Design.Hex(wood ? 0xfff3d9 : 0xffebdc);
        }

        // The landscape at the road's scroll (its left edge at the screen's at 0, its right edge at the screen's at span).
        void Scroll()
        {
            if (landscape != null)
                landscape.transform.position = Design.World(Design.Width / 2 + span * .5f - cam, centreY, 5);
        }

        /// <summary>The road's scroll so far (design px), for the clip tools.</summary>
        public float RoadScroll => cam;

        // Room between two on the road by their widths: a little more than the campaign's line (wide art, a tail, a raised
        // weapon), and close between two small ones (a pack walks together).
        float GapOf(Foe a, Foe b) => (FoeWidth(a) + FoeWidth(b)) / 2 + (f.IsSmall(a.Def) && f.IsSmall(b.Def) ? 6 : LineGap + 24);

        // The furthest right one may stand once it has walked in: all of it on screen (where Shown counts it seen).
        float RightOf(Foe t) => Design.Width - FoeWidth(t) / 2 - 1;

        // Where one stops rushing in from past the edge (then it walks to its place): just inside the screen.
        float EntryOf(Foe t) => Design.Width - FoeWidth(t) / 2 - 3;

        // Where a new one sets out: just past the right edge (the rules count it unseen for Stream.Unseen s; it rushes in
        // within that time). The start's line stands at its places from the first frame.
        float SetOutW(Foe t)
        {
            Foe last = null;
            for (int i = lineUp.Count - 1; i >= 0 && last == null; i--)
                if (lineUp[i] != t) last = lineUp[i];
            // the start's line (never set out on the clock) stands at its places
            if (t.Battle != null && f.OutFor(t.Battle) > 50 && last != null) return last.W + GapOf(last, t);
            float x = Design.Width + FoeWidth(t) / 2 + StreamFar;
            if (last != null) x = Mathf.Max(x, last.W - cam + GapOf(last, t));
            return x + cam;
        }

        // How far right each one may stand so the whole line fits on screen (from the back: each its own limit, or the one
        // behind's limit less their gap). Ones still rushing in from past the edge are not held to it.
        readonly List<float> limits = new List<float>();

        void Limits()
        {
            limits.Clear();
            for (int i = 0; i < lineUp.Count; i++) limits.Add(float.MaxValue);
            float next = float.MaxValue;
            for (int i = lineUp.Count - 1; i >= 0; i--)
            {
                var t = lineUp[i];
                bool coming = t.Battle != null && !f.OnScreen(t.Battle) || t.W - cam > EntryOf(t) + 1;
                if (coming) { next = float.MaxValue; continue; }
                float own = RightOf(t);
                if (i + 1 < lineUp.Count && next < float.MaxValue) own = Mathf.Min(own, next - GapOf(t, lineUp[i + 1]));
                limits[i] = own;
                next = own;
            }
        }

        // The one behind took the front: it carries on from where it stands, its walk up to the hero timed by its new cast,
        // from no further right than the front's stand (one that took the front near the edge walks in at once, so the
        // ones behind it have room on screen).
        void PromoteOpening()
        {
            repelled = inContact = false;
            foe.Slot = foe.Goal = 0;
            foe.WasFront = true;
            startW = Mathf.Min(foe.W, Target + cam);
        }

        // Whether the screen shows this one of the rules' line (BlockFight.Seen): all of it inside the right edge. One the
        // stage has not drawn yet (its "sight" still on its way) is not shown.
        bool Shown(Battle b)
        {
            foreach (var t in lineUp)
                if (t.Battle == b && t.Fig != null) return t.X + FoeWidth(t) / 2 <= Design.Width + 2;
            // not drawn (its sight still on its way, or the stage lost track of it): the clock decides, so a lost one can
            // never make the fight unwinnable
            if (!shownWarned && f.Line.Contains(b) && f.OnClock(b))
            {
                shownWarned = true;
                Debug.LogWarning($"Line: {b.Enemy.Def.Id} set out {f.OutFor(b):0.00}s ago and is still not drawn; the clock counts it seen");
            }
            return f.OnClock(b);
        }
        bool shownWarned;

        // Something still falling that a monster walking left must not walk through (gone once its fall has begun): it
        // stops short of it, never pushed back by it (`was`: where it stood a frame ago).
        float Floor(Foe t, float x, float was)
        {
            foreach (var d in dying)
            {
                if (d == t || d.Fallen || d.Fig == null) continue;
                float dx = d.W - cam;
                if (dx < x + 1) x = Mathf.Max(x, Mathf.Min(dx + GapOf(d, t), was));
            }
            return x;
        }

        void StepOpening(float dt)
        {
            marching = false;
            if (dt <= 0) return;
            // The road scrolls a step after each kill, eased (a chased value, so kills close together never jump it). It
            // eases to a stop while one is still falling, so a body never slides along the ground.
            float goal = span * Mathf.Clamp01(f.Beaten / (float)Mathf.Max(1, f.Chain.Count));
            roadClock += dt;
            bodies.RemoveAll(b => b.fig == null || !b.fig.gameObject.activeInHierarchy || roadClock > b.until);
            if (bodies.Count > 0)
            {
                camVel = Mathf.MoveTowards(camVel, 0, dt * 2400);
                cam += camVel * dt;
            }
            else cam = Mathf.SmoothDamp(cam, goal, ref camVel, ScrollTime, Mathf.Infinity, dt);
            if (Mathf.Abs(goal - cam) < .05f && Mathf.Abs(camVel) < .5f) { cam = goal; camVel = 0; }
            Scroll();
            // The hero walks while the road moves under him (never cutting a move short), at the road's pace.
            bool walk = Mathf.Abs(camVel) > 14 && !f.Over;
            if (doll != null)
            {
                if (walk && (doll.Resting || doll.Walking)) { doll.Walk(BlockStage.Pace(hero, Mathf.Abs(camVel))); scrolling = true; }
                else if (scrolling && !walk) { doll.Stand(); scrolling = false; }
            }
            if (f.Over || foe == null || foe.Down) return;
            // The one in front.
            var t = foe;
            float x = t.W - cam, contact = home + ContactGap + Mathf.Max(0, FoeWidth(t) / 2 - 90);
            float was = x;
            Limits();
            float back = Mathf.Max(contact, Mathf.Min(Target, limits.Count > 0 ? limits[0] : Target));
            if (repelled)
            {
                // thrown back to its stand, or as far as the line behind it leaves room on screen
                inContact = false;
                x = Mathf.MoveTowards(x, Mathf.Max(x, back), dt * 1050);
                if (x >= back - .5f) { repelled = false; startW = x + cam; }
            }
            else
            {
                // Frost, Focus and delays all change the same clock that times the blow.
                float progress = Mathf.Clamp01((float)(f.Cast / f.CastTime) * 1.12f);
                if (progress >= 1) inContact = true;
                float plan = inContact ? contact : Mathf.Lerp(Mathf.Max(contact, startW - cam), contact, Mathf.SmoothStep(0, 1, progress));
                x = Mathf.MoveTowards(x, plan, dt * (plan < x ? FrontWalk : 520));
                x = Mathf.Max(x, contact);
            }
            // still past the edge (it took the front on its way in): it rushes in first
            if (was > EntryOf(t)) x = Mathf.Min(x, Mathf.MoveTowards(was, EntryOf(t), dt * StreamRush));
            x = Floor(t, x, was);
            t.W = x + cam;
            marching = Mathf.Abs(was - x) > dt * 8;
        }

        // One on its way: past the edge it rushes in (it must be seen within Stream.Unseen s), then walks to its place behind
        // the one ahead of it and slows as it gets there. It never stands closer to the one ahead than their gap (pushed at
        // once if that one is thrown back into it). Returns whether it walks.
        bool StepStreamer(Foe t, int i, float dt)
        {
            var ahead = lineUp[i - 1];
            float x = t.W - cam, goal = ahead.W - cam + GapOf(ahead, t);
            float was = x;
            if (x > goal) x = Mathf.MoveTowards(x, goal, dt * Mathf.Min(StreamWalk, 25 + 4 * (x - goal)));
            if (was > EntryOf(t)) x = Mathf.Min(x, Mathf.Max(goal, Mathf.MoveTowards(was, EntryOf(t), dt * StreamRush)));
            x = Floor(t, x, was);
            x = Mathf.Max(x, goal);
            t.W = x + cam;
            // it walks only forward; pushed back by the one ahead it is carried, not walking
            return was - x > dt * 6;
        }
    }
}
