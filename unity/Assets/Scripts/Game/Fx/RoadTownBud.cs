using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// What the great tree is for: the next hero (2026-12-24, his "some other meta loop"). In its fork stands a bud that swells with every scrap that comes
    /// home, and from two of its boughs hangs a sign that says so in the way every game does (2026-12-25): "Next hero", a bar, "538 / 700" with the tree's own
    /// sign, for what it has grown cannot be spent. When enough has come home the bud opens and the line round the sign turns gold: "New hero". A press on either, or on the tree, leads to its page, where he chooses whom. Whom he
    /// has chosen comes out of it (Taken), and it closes for the next one: four times, and never more than three are offered (RoadGains.Offered). When all of them are here blossom and sign are gone: the tree is whole.
    /// </summary>
    internal sealed class RoadTownBud
    {
        /// <summary>The heart of the crown; the sign's upper left and size.</summary>
        static readonly Vector2 At = new Vector2(701, 262), SignAt = new Vector2(478, 340);
        const float Half = 90, SignW = 172, SignH = 82, Shake = .42f, Folds = .24f;

        enum Is { Shut, Bursts, Open, Folds, Whole }

        readonly VisualElement layer;
        readonly RoadGains gains;
        readonly RoadTownTree tree;
        readonly Action press;
        VisualElement shut, blossom, feels, sign, gold, scrap;
        Label title, much;
        RoadKit.Meter bar;
        Is state;
        int said = -1, of;
        // `has`: so much paper has come home as far as he has seen it; `leaves`: seconds until he who was chosen is out of it, and it goes on.
        float t = 9, time, has, poke, wait, leaves, comes = 1;
        bool over;

        /// <summary>A new hero waits to be chosen, and he has seen it open.</summary>
        public bool Open => state == Is.Open && leaves <= 0;
        /// <summary>The middle of the blossom: there a new one comes out.</summary>
        public static Vector2 Heart => At;
        /// <summary>The pointer is on the tree or its sign.</summary>
        public bool Over;
        /// <summary>How much of the sign is to be seen, 0 to 1: from near its page says the same.</summary>
        public float Sign { set { if (sign == null) return; sign.style.opacity = value; tree.Chains = value; } }

        /// <summary>`home`: so much had come home when he last saw it. `came`: he has just come back from a fight. `press`: it is pressed, open or not.</summary>
        public RoadTownBud(VisualElement layer, RoadGains gains, RoadTownTree tree, int home, bool came, Action press)
        {
            (this.layer, this.gains, this.tree, this.press, has) = (layer, gains, tree, press, home);
            if (Away == 0) { state = Is.Whole; tree.Chains = 0; return; }
            Hang();
            wait = came ? .95f : 0;
            if (has >= Ripe) { state = Is.Open; Blooms(); }
            else { state = Is.Shut; Closed(); }
        }

        /// <summary>So many are not here yet.</summary>
        int Away => RoadKits.Guests.Length - gains.Joined;

        /// <summary>So much paper brought home, and it opens.</summary>
        int Ripe => RoadGains.Blossom(gains.Joined);

        /// <summary>How near that is, for the bud's size: from the last blossom to the next.</summary>
        float Full => Mathf.Clamp01((float)gains.Swells(Mathf.RoundToInt(has)));

        void Hang()
        {
            sign = RoadCut.Part(layer, SignAt.x, SignAt.y, SignW, SignH);
            sign.usageHints = UsageHints.DynamicTransform;
            sign.style.transformOrigin = new TransformOrigin(SignW * .5f, -60);
            RoadKit.Frame(sign, 0, 0, SignW, SignH);
            gold = RoadKit.Frame(sign, 0, 0, SignW, SignH, gold: true);
            title = RoadKit.Mid(sign, 0, 11, SignW, "Next hero", 18, RoadKit.Text, true);
            bar = new RoadKit.Meter(sign, 20, 38, SignW - 40, 9, 0);
            // How much paper has come home, and how much it takes.
            var row = RoadKit.Row(sign, 0, 50, SignW, 22);
            row.Add(scrap = RoadKit.SignIn("tree", 18));
            row.Add(much = RoadKit.In("", 16, RoadKit.Dim, false, 5));
        }

        void Closed()
        {
            shut = RoadCut.Part(layer, At.x - Half, At.y - Half, 2 * Half, 2 * Half);
            shut.usageHints = UsageHints.DynamicTransform;
            shut.style.transformOrigin = new TransformOrigin(Half, Half + 44);
            RoadKit.Pic(shut, "ui_tree_bud", Half - 38, Half - 54, 76, 106);
            Feels(shut, 44);
        }

        void Blooms()
        {
            blossom = RoadCut.Part(layer, At.x - Half, At.y - Half, 2 * Half, 2 * Half);
            blossom.usageHints = UsageHints.DynamicTransform;
            blossom.style.transformOrigin = new TransformOrigin(Half, Half);
            RoadKit.Pic(blossom, "ui_tree_bud_open", Half - 66, Half - 66, 132, 132);
            if (state == Is.Open) Feels(blossom, 62);
        }

        /// <summary>The bud, or the blossom, feels the pointer this far round its middle.</summary>
        void Feels(VisualElement on, float far)
        {
            over = false;
            feels = RoadCut.Feels(on, Half - far, Half - far, 2 * far, 2 * far, "road-bud", o => { over = o; if (o) Sfx.Once("tap", 1.2f, .05f); }, press);
        }

        /// <summary>He has chosen one, who comes out of it now: then it closes, and what the next one takes stands on the sign. It stays open if there is paper
        /// enough for that one too.</summary>
        public void Taken()
        {
            if (state != Is.Open) return;
            feels?.RemoveFromHierarchy();
            feels = null;
            over = false;
            leaves = .5f;
            has = gains.Home;
            if (Away > 0) return;
            sign.RemoveFromHierarchy();
            sign = null;
            tree.Chains = 0;
        }

        void Goes()
        {
            if (Away > 0 && has >= Ripe) Feels(blossom, 62);
            else { state = Is.Folds; t = 0; }
        }

        /// <summary>He is at the tree: with paper enough it opens before his eyes, whatever is still on its way here.</summary>
        public void Now()
        {
            if (state != Is.Shut || !gains.Open) return;
            wait = 0;
            comes = 1;
            has = gains.Home;
        }

        /// <summary>It gives a hop.</summary>
        public void Wink() => poke = 1;

        public void Step(float dt)
        {
            time += dt;
            t += dt;
            poke = Mathf.Max(0, poke - dt * 1.7f);
            comes = Mathf.Min(1, comes + dt * 2.6f);
            if (wait > 0) wait -= dt;
            else if (has < gains.Home) has = Mathf.MoveTowards(has, gains.Home, dt * Mathf.Max(24, (gains.Home - has) * 2.4f));
            if (leaves > 0 && (leaves -= dt) <= 0) Goes();
            if (state == Is.Folds && t >= Folds)
            {
                // Its petals are in: the bud of the next one grows there.
                blossom.RemoveFromHierarchy();
                blossom = null;
                state = Away == 0 ? Is.Whole : Is.Shut;
                comes = 0;
                if (state == Is.Shut) Closed();
            }
            if (state == Is.Shut || state == Is.Bursts) StepShut();
            bool on = over || Over;
            if (blossom != null)
            {
                float size = (state == Is.Folds ? 1 - MaskClimbScreen.Smooth(0, 1, t / Folds) : Out(Mathf.Clamp01(t / .42f))) * (1 + .015f * Mathf.Sin(time * 1.9f)) * (on && state == Is.Open ? 1.05f : 1);
                blossom.style.scale = new Scale(new Vector3(size, size, 1));
                blossom.style.opacity = Mathf.Clamp01(size * 2);
                blossom.style.rotate = new Rotate(new Angle(6 * poke * Mathf.Sin(time * 26)));
            }
            if (sign == null) return;
            bool open = state == Is.Open && leaves <= 0;
            gold.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            Tell(title, open ? "New hero" : "Next hero");
            int now = open ? -Away : Mathf.Min(Mathf.RoundToInt(has), Ripe);
            if (now != said || of != Ripe)
            {
                much.text = open ? gains.Offered.Count > 1 ? "Choose one" : "Free" : $"{now} / {Ripe}";
                much.style.color = open ? RoadKit.Green : RoadKit.Dim;
            }
            (said, of) = (now, Ripe);
            scrap.style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
            bar.Part = open ? 1 : Mathf.Clamp01(has / Ripe);
            // It swings a little on its chains, more when it is pressed.
            sign.style.rotate = new Rotate(new Angle(.5f * Mathf.Sin(time * 1.1f) + 3 * poke * Mathf.Sin(time * 20)));
            sign.style.scale = new Scale(Vector3.one * (on ? 1.03f : 1));
        }

        static void Tell(Label l, string text) { if (l.text != text) l.text = text; }

        void StepShut()
        {
            if (state == Is.Shut && has >= Ripe && comes >= 1) { state = Is.Bursts; t = 0; Sfx.Play("glint", .8f); }
            float burst = state == Is.Bursts ? Mathf.Clamp01(t / Shake) : 0;
            float size = (.72f + .28f * Full) * (1 + .012f * Mathf.Sin(time * 2.2f)) * (1 + .22f * burst * burst) * Mathf.Max(.001f, MaskClimbScreen.Smooth(0, 1, comes)) * (over || Over ? 1.05f : 1);
            shut.style.scale = new Scale(new Vector3(size, size, 1));
            shut.style.rotate = new Rotate(new Angle(1.6f * Mathf.Sin(time * .9f) + 7 * poke * Mathf.Sin(time * 26) * (1 - burst) + 9 * burst * Mathf.Sin(t * 60)));
            if (burst < 1) return;
            state = Is.Open;
            t = 0;
            shut.RemoveFromHierarchy();
            shut = null;
            Blooms();
            poke = .6f;
            tree.Shiver(At, 1);
            Sfx.Play("rare");
            Sfx.Play("paper_land", 1.2f);
        }

        static float Out(float u)
        {
            const float s = 1.5f;
            u -= 1;
            return Mathf.Max(.001f, u * u * ((s + 1) * u + s) + 1);
        }
    }
}
