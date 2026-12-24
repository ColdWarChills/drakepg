using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// The blossom in the heart of the great tree (2026-12-24, his "some other meta loop", then "Choose one chain hook or paper? why is that?"): it
    /// brings a new hero, and nothing else. Closed, it stands in the fork of the tree and swells with every scrap that comes home, and the strip that
    /// hangs under it says "Next hero" over a bar (pointed at: how much paper it still takes). Open, the strip is gold, "New hero", and he chooses whom
    /// on a page of its own (RoadTownPanel). Whom he has chosen comes out of it (Taken), and it closes for the next one. When all of them are here it
    /// stays open and says nothing: the tree is whole.
    /// </summary>
    internal sealed class RoadTownBud
    {
        /// <summary>The heart of the crown, and the strip right under it.</summary>
        static readonly Vector2 At = new Vector2(740, 190), Foot = new Vector2(740, 293);
        const float Half = 74, Shake = .42f, Told = 2.4f, Folds = .24f;
        /// <summary>Nothing is said of it before his second fight.</summary>
        const int From = 2;

        enum Is { None, Shut, Bursts, Open, Folds, Whole }

        readonly VisualElement layer;
        readonly RoadGains gains;
        readonly RoadTownStage stage;
        readonly RoadTownTree tree;
        readonly Action choose;
        RoadTownStrip strip;
        VisualElement shut, blossom, feels;
        Is state;
        // `leaves`: seconds until he who was chosen is out of it, and it goes on.
        float t = 9, time, full, goal, grows = 1, poke, wait, stays, leaves;
        bool over;

        /// <summary>He has been told of it.</summary>
        public bool There => strip != null;
        /// <summary>A new hero waits to be chosen.</summary>
        public bool Open => state == Is.Open && leaves <= 0;
        /// <summary>The middle of the blossom: there a new one comes out.</summary>
        public static Vector2 Heart => At;
        /// <summary>How much of its word is to be seen.</summary>
        public float Seen { set { if (strip != null) strip.Seen = value; } }

        /// <summary>`home`: so much had come home when he last saw it. `came`: he has just come back from a fight. `choose`: the open one is pressed.</summary>
        public RoadTownBud(VisualElement layer, RoadGains gains, RoadTownStage stage, RoadTownTree tree, int home, bool came, Action choose)
        {
            this.layer = layer;
            this.gains = gains;
            this.stage = stage;
            this.tree = tree;
            this.choose = choose;
            if (gains.Away.Count == 0) { state = Is.Whole; Blooms(); return; }
            if (gains.Fights < From) return;
            full = (float)gains.Swells(home);
            goal = (float)gains.Swells(gains.Home);
            strip = new RoadTownStrip(layer, Foot.x, Foot.y, 196, "road-tree", true, Press);
            if (full >= 1) { state = Is.Open; Blooms(); return; }
            state = Is.Shut;
            wait = came ? .95f : 0;
            Closed();
            // The first time it grows before his eyes.
            if (!came || gains.Fights > From) return;
            grows = 0;
            strip.There = false;
        }

        void Closed()
        {
            shut = RoadCut.Part(layer, At.x - Half, At.y - Half, 2 * Half, 2 * Half);
            shut.usageHints = UsageHints.DynamicTransform;
            shut.style.transformOrigin = new TransformOrigin(Half, Half + 52);
            const string key = "ui_tree_bud";
            if (Art.Has(key))
            {
                var size = Art.Size(Art.Get(key));
                float k = 114 / size.y;
                Ui.Image(shut, Half - size.x * k * .5f, Half - size.y * k * .5f + 1, size.x * k, size.y * k, key);
            }
            else RoadCut.Part(shut, 0, 0, 2 * Half, 2 * Half, ctx => RoadCut.Fill(ctx, RoadCut.Circle(new Vector2(Half, Half), 34), Design.Hex(0xf08a5c), Design.Hex(0xffc27a)));
            Feels(shut, Half, 52);
        }

        void Blooms()
        {
            const string key = "ui_tree_bud_open";
            blossom = RoadCut.Part(layer, At.x - 110, At.y - 110, 220, 220);
            blossom.usageHints = UsageHints.DynamicTransform;
            blossom.style.transformOrigin = new TransformOrigin(110, 110);
            if (Art.Has(key))
            {
                var size = Art.Size(Art.Get(key));
                Ui.Image(blossom, 110 - size.x * .5f, 110 - size.y * .5f, size.x, size.y, key).pickingMode = PickingMode.Ignore;
            }
            if (state == Is.Open) Feels(blossom, 110, 68);
        }

        /// <summary>The bud, or the blossom, feels the pointer this far round its middle.</summary>
        void Feels(VisualElement on, float mid, float far)
        {
            over = false;
            feels = RoadCut.Feels(on, mid - far, mid - far, 2 * far, 2 * far, "road-bud", o => { over = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, Press);
        }

        /// <summary>He has chosen one, who comes out of it now: then it closes, and what the next one takes begins to fill up. It stays open if there is paper
        /// enough for that one too, and for good when this was the last.</summary>
        public void Taken()
        {
            if (state != Is.Open || strip == null) return;
            feels?.RemoveFromHierarchy();
            feels = null;
            over = false;
            leaves = .5f;
            full = goal = (float)gains.Swells(gains.Home);
            if (gains.Away.Count > 0) return;
            strip.There = false;
            strip = null;
        }

        void Goes()
        {
            if (gains.Away.Count == 0) state = Is.Whole;
            else if (full >= 1) Feels(blossom, 110, 68);
            else { state = Is.Folds; t = 0; }
        }

        void Press()
        {
            if (Open) { choose(); return; }
            poke = 1;
            stays = Told;
            Sfx.Play("tap", .9f);
        }

        public void Wink()
        {
            poke = 1;
            strip?.Wink();
        }

        /// <summary>One frame. `calls`: choosing the new one is the next thing to do.</summary>
        public void Step(float dt, bool calls)
        {
            time += dt;
            t += dt;
            poke = Mathf.Max(0, poke - dt * 1.7f);
            stays = Mathf.Max(0, stays - dt);
            if (grows < 1 && time > .6f)
            {
                if (grows <= 0) { strip.There = true; Sfx.Play("paper_land", 1.2f); }
                grows = Mathf.Min(1, grows + dt * 2.6f);
            }
            if (wait > 0) wait -= dt;
            else if (full < goal) full = Mathf.MoveTowards(full, goal, dt * Mathf.Max(.22f, (goal - full) * 2.4f));
            if (leaves > 0 && (leaves -= dt) <= 0) Goes();
            if (state == Is.Folds && t >= Folds)
            {
                // Its petals are in: the bud of the next one grows there.
                blossom.RemoveFromHierarchy();
                blossom = null;
                state = Is.Shut;
                grows = .01f;
                Closed();
            }
            if (state == Is.Shut || state == Is.Bursts) StepShut(dt);
            if (blossom != null)
            {
                float size = (state == Is.Folds ? 1 - MaskClimbScreen.Smooth(0, 1, t / Folds) : Over(Mathf.Clamp01(t / .42f))) * (1 + .015f * Mathf.Sin(time * 1.9f)) * (over ? 1.03f : 1);
                blossom.style.scale = new Scale(new Vector3(size, size, 1));
                blossom.style.opacity = Mathf.Clamp01(size * 2);
                blossom.style.rotate = new Rotate(new Angle(6 * poke * Mathf.Sin(time * 26)));
            }
            if (strip == null) return;
            strip.Over = over;
            // While it still fills up only the bar speaks.
            bool still = full >= goal - .002f && wait <= 0;
            strip.Say(Open ? "New hero" : still && full < 1 && (stays > 0 || strip.On || over) ? $"Earn {gains.Until} more paper" : "Next hero", Open && calls, full);
            strip.Step(dt);
        }

        void StepShut(float dt)
        {
            if (state == Is.Shut && full >= 1 && grows >= 1) { state = Is.Bursts; t = 0; Sfx.Play("glint", .8f); }
            float burst = state == Is.Bursts ? Mathf.Clamp01(t / Shake) : 0;
            float size = (.80f + .20f * full) * (1 + .012f * Mathf.Sin(time * 2.2f)) * (1 + .22f * burst * burst) * Mathf.Max(.001f, MaskClimbScreen.Smooth(0, 1, grows)) * (over ? 1.04f : 1);
            float turn = 1.6f * Mathf.Sin(time * .9f) + 7 * poke * Mathf.Sin(time * 26) * (1 - burst) + 9 * burst * Mathf.Sin(t * 60);
            shut.style.scale = new Scale(new Vector3(size, size, 1));
            shut.style.rotate = new Rotate(new Angle(turn));
            if (burst < 1) return;
            state = Is.Open;
            t = 0;
            shut.RemoveFromHierarchy();
            shut = null;
            Blooms();
            stage.Beat = 1;
            tree.Shiver(At, 1);
            PaperLight.Flash(At + new Vector2(0, 160), Design.Hex(0xffd08a), 1.3f, 620, .9f, 160);
            Sfx.Play("rare");
            Sfx.Play("paper_land", 1.2f);
        }

        static float Over(float u)
        {
            const float s = 1.5f;
            u -= 1;
            return Mathf.Max(.001f, u * u * ((s + 1) * u + s) + 1);
        }
    }
}
