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
        const float StreamWalk = 165, StreamPush = 900, FrontWalk = 330, StreamFar = 230;
        // The front one stops this far right of the hero; the road scrolls over about this many seconds per kill.
        const float ContactGap = 215, ScrollTime = .55f;
        float cam, camVel, startW, roadClock;
        // Bodies still on the ground (a monster's fall, until its figure is hidden or 2.4 s): the road waits for them.
        readonly System.Collections.Generic.List<(Figure fig, float until)> bodies = new System.Collections.Generic.List<(Figure fig, float until)>();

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

        // A little more room between two on the road than in the campaign's line (wide art, a tail, a raised weapon).
        float GapOf(Foe a, Foe b) => (FoeWidth(a) + FoeWidth(b)) / 2 + LineGap + 28;

        // Where a new one sets out: past the right edge, never on top of the last one on the road.
        float SetOutW(Foe t)
        {
            float x = Design.Width + FoeWidth(t) / 2 + StreamFar;
            for (int i = lineUp.Count - 1; i >= 0; i--)
                if (lineUp[i] != t)
                {
                    x = Mathf.Max(x, lineUp[i].W - cam + GapOf(lineUp[i], t));
                    break;
                }
            return x + cam;
        }

        // The one behind took the front: it carries on from where it stands, its walk up to the hero timed by its new cast.
        void PromoteOpening()
        {
            repelled = inContact = false;
            foe.Slot = foe.Goal = 0;
            foe.WasFront = true;
            startW = foe.W;
        }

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
            if (repelled)
            {
                inContact = false;
                x = Mathf.MoveTowards(x, Mathf.Max(x, Target), dt * 1050);
                if (x >= Target - .5f) { repelled = false; startW = x + cam; }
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
            x = Floor(t, x, was);
            t.W = x + cam;
            marching = Mathf.Abs(was - x) > dt * 8;
        }

        // One on its way: toward its place behind the one ahead of it, at a walk (pushed back at once if that one is thrown
        // back into it). Returns whether it walks.
        bool StepStreamer(Foe t, int i, float dt)
        {
            var ahead = lineUp[i - 1];
            float x = t.W - cam, goal = ahead.W - cam + GapOf(ahead, t);
            float was = x;
            if (x > goal) x = Mathf.MoveTowards(x, goal, dt * Mathf.Min(StreamWalk, 25 + 4 * (x - goal)));
            else x = Mathf.MoveTowards(x, goal, dt * StreamPush);
            x = Floor(t, x, was);
            t.W = x + cam;
            return Mathf.Abs(was - x) > dt * 6;
        }
    }
}
