using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>Each monster walks in on its own attack clock. The camera follows the road between kills.</summary>
    internal sealed partial class BlockEffects
    {
        const float ScrollTime = .55f;
        float cam, camVel, roadClock;
        // Bodies still on the ground (a monster's fall, until its figure is hidden or 2.4 s): the road waits for them.
        readonly List<(Figure fig, float until)> bodies = new List<(Figure fig, float until)>();

        void HoldRoad(Foe t)
        {
            if (Opening && t.Fig != null) bodies.Add((t.Fig, roadClock + 2.4f));
        }
        bool marching, scrolling;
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

        float SetOutW(Foe t)
        {
            var cfg = f.Stream;
            int index = f.IndexOf(t.Def);
            bool initial = index < f.RunStage.Def.Start;
            float x = initial ? cfg.StartX + index * cfg.StartGap : Design.Width + FoeWidth(t) / 2 + cfg.Beyond;
            t.Departure = x + cam;
            return t.Departure;
        }

        void PromoteOpening()
        {
            foe.Slot = foe.Goal = 0;
            foe.WasFront = true;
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

        // Keep a small offset between shoulders, never a full body's width.
        // A shorter monster steps in front of a taller one so both silhouettes survive the overlap.
        float Contact(Foe t, int i) => home + f.Stream.Contact + Mathf.Max(0, FoeWidth(t) * .44f - 43) + i * 22;

        void Repel(Foe t)
        {
            t.RepelFrom = t.W;
            t.Departure = t.W + f.Stream.Push;
            t.Repelling = true;
            t.Lunge = 0;
            t.Tilt = -18;
        }

        bool March(Foe t, int i, float dt)
        {
            if (t.Down || t.Battle.Enemy.Hp <= 0 || f.Over) return false;
            float was = t.W;
            float u = (float)f.ApproachOf(t.Battle);
            float contact = Contact(t, i);
            if (t.Repelling && u < .11f)
            {
                t.W = Mathf.Lerp(t.RepelFrom, t.Departure, EaseBeat(u / .11f));
                return false;
            }
            if (t.Repelling) u = Mathf.InverseLerp(.11f, 1, u);
            // Fast through the edge, then ease into range. No monster or falling body blocks the road.
            float stride = 1 - (1 - u) * (1 - u);
            float goal = Mathf.Lerp(Mathf.Max(t.Departure - cam, contact), contact, stride);
            // A promotion closes only the shoulder gap. Keep the feet continuous through it.
            t.W = Mathf.MoveTowards(was - cam, goal, dt * 1650) + cam;
            return was - t.W > dt * 8;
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
            marching = March(foe, 0, dt);
        }

        // Stagger the feet as they converge. The one striking comes forward through the pack.
        float DepthOffset(Foe t, int i)
        {
            float near = Mathf.InverseLerp(340, 0, t.W - cam - Contact(t, i));
            return near * ((i % 2 == 0 ? 1 : -1) * (i + 1) * 4);
        }

        int CrowdOrder(Foe t, int i)
        {
            int layer = f.IsSmall(t.Def) ? 12 : 0;
            if (t.Lunge > .4f || t.Gather > .3f) layer += 6;
            return Design.Depth(Ground) + (layer - i) * 4;
        }

        readonly List<Vector2> crowdBars = new List<Vector2>();
        Battle nextBlow;

        void BeginCrowdBars()
        {
            crowdBars.Clear();
            nextBlow = f.NextAttacker;
            if (nextBlow.Intent.Power <= 0 || f.SecondsTo(nextBlow) > f.Rules.Defend) nextBlow = null;
        }

        // Put damaged monsters' bars above the whole cluster. A gold rim picks out the next attacker.
        void PlaceCrowdBar(Foe t)
        {
            bool next = t.Battle == nextBlow;
            bool close = t.X - home < 380;
            bool full = t.Battle.Enemy.Hp + t.Held >= t.Battle.Enemy.MaxHp;
            bool visible = !t.Down && (!close || next || !full);
            t.Bar.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;
            t.Bar.style.backgroundColor = Design.Hex(next ? 0xffc530 : 0xfff3dc);
            float y = Ground - t.Top0 - 26;
            foreach (var other in lineUp)
                if (Mathf.Abs(t.X - other.X) < (BarW + FoeWidth(other)) * .5f)
                    y = Mathf.Min(y, Ground - other.Top0 - 26);
            // At most one extra row per body. A gap also leaves room for the status marks.
            for (int i = 0; i < crowdBars.Count; i++)
            {
                bool clear = true;
                foreach (var p in crowdBars)
                    if (Mathf.Abs(p.x - t.X) < BarW + 8 && Mathf.Abs(p.y - y) < 34) { clear = false; break; }
                if (clear) break;
                y -= 34;
            }
            crowdBars.Add(new Vector2(t.X, y));
            Ui.Place(t.Bar, t.X - BarW / 2 - 3, y);
        }
    }
}
