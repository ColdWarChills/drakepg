using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// Who stays at home works by the great tree (2026-12-24, his "maybe some idle fishing or farming or whatever, like what can masks do"),
    /// each in his own way: Frost fishes scraps out of a hole in the ice, Ram butts the trunk until something falls out of the crown, Thorn grows
    /// flowers, Stone breaks stones, Fire keeps the lanterns, Ranger shoots fruit into his basket. What they brought in while the others fought flies to
    /// the count when he comes back; how much that is for a fight he says under the pointer. No clock runs and there is nothing to tend. A press on
    /// one leads to his page.
    /// </summary>
    internal sealed class RoadTownWork
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        /// <summary>How big they are here, farther back than the three.</summary>
        const float Big = .60f, TagW = 92, TagH = 27;
        const int Order = 18600;
        /// <summary>The three places: at the left edge of the square, left of the trunk, right of it; and what each works at stands right of him.</summary>
        static readonly Vector2[] Places = { new Vector2(52, 440), new Vector2(674, 416), new Vector2(838, 416) }, Props = { new Vector2(124, 445), new Vector2(720, 420), new Vector2(908, 420) };
        /// <summary>The ice is small enough to lie between him and the three; its hole, from the middle of its lower edge.</summary>
        const float IceSize = .76f;
        static readonly Vector2 Hole = new Vector2(-35, -34) * IceSize;

        /// <summary>How gladly he works there, 0 best: Ram needs the trunk, the hole in the ice is at the edge.</summary>
        static int Fits(int kind, int place)
        {
            switch (kind)
            {
                case Ram: return place == 1 ? 0 : 50;
                case Frost: return place == 0 ? 0 : place == 2 ? 2 : 6;
                case Thorn: return place == 2 ? 0 : place == 0 ? 1 : 4;
                case Stone: return place == 2 ? 1 : place;
                case Fire: return place == 1 ? 1 : place == 2 ? 0 : 2;
                default: return place == 0 ? 1 : place == 2 ? 0 : 5;
            }
        }

        static string Prop(int kind) => kind == Frost ? "ui_work_ice" : kind == Thorn ? "ui_work_bed" : kind == Stone ? "ui_work_stones" : kind == Fire ? "ui_work_lamps" : kind == Bow ? "ui_work_basket" : null;

        sealed class Worker
        {
            public int Kind, Place;
            public RoadHero Hero;
            public SpriteRenderer Prop;
            public VisualElement Tag, Sheet, Hit, Gain;
            /// <summary>What he brings in a fight, over his head while the pointer is on him, and how far it is there.</summary>
            public Label Earns;
            public float Told;
            public bool Over;
            public float Next, Up = 1, Lift, Drawn = -1, Beat;
            /// <summary>Where what he works at stands.</summary>
            public Vector2 Spot;
        }

        /// <summary>Something they have brought to light: up and over in an arc, then gone.</summary>
        sealed class Toss
        {
            public SpriteRenderer R;
            public PaperScrap E;
            public Vector2 From, To;
            public float High, T, Time, Turn, Size;
            public Action Lands;
        }

        readonly Transform world;
        readonly VisualElement layer;
        readonly RoadGains gains;
        readonly RoadTownStage stage;
        readonly RoadTownTree tree;
        readonly Func<int, RoadHero> make;
        readonly Func<bool> ready;
        readonly Action<int> look;
        readonly List<Worker> all = new List<Worker>();
        readonly List<Toss> tosses = new List<Toss>();
        /// <summary>He is on his way down from the tree (-1: nobody).</summary>
        int comes = -1;

        public RoadTownWork(Transform world, VisualElement layer, RoadGains gains, RoadTownStage stage, RoadTownTree tree, Func<int, RoadHero> make, Func<bool> ready, Action<int> look)
        {
            this.world = world;
            this.layer = layer;
            this.gains = gains;
            this.stage = stage;
            this.tree = tree;
            this.make = make;
            this.ready = ready;
            this.look = look;
            Settle();
        }

        public RoadHero At(int kind) => all.Find(w => w.Kind == kind)?.Hero;

        /// <summary>Where he works, or will.</summary>
        public Vector2 Where(int kind)
        {
            foreach (var (k, place) in Laid()) if (k == kind) return Places[place] - new Vector2(0, 50);
            return RoadTownStage.Tree;
        }

        /// <summary>Who works where: whoever is his and rests, all of them as gladly as can be; nobody moves for nothing.</summary>
        List<(int kind, int place)> Laid()
        {
            var who = new List<int>();
            foreach (int k in gains.Rest) if (gains.Owns(k) && who.Count < 3) who.Add(k);
            List<(int, int)> best = null;
            int least = int.MaxValue;
            foreach (var order in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } })
            {
                int cost = 0;
                var laid = new List<(int, int)>();
                for (int i = 0; i < who.Count; i++)
                {
                    var now = all.Find(w => w.Kind == who[i]);
                    cost += 10 * Fits(who[i], order[i]) + (now != null && now.Place != order[i] ? 1 : 0);
                    laid.Add((who[i], order[i]));
                }
                if (cost < least) { least = cost; best = laid; }
            }
            return best;
        }

        /// <summary>Everybody to his place; whoever stands there already goes on with his work.</summary>
        void Settle()
        {
            var laid = Laid();
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var w = all[i];
                if (w.Kind != comes && laid.Contains((w.Kind, w.Place))) continue;
                Drop(w);
                all.RemoveAt(i);
            }
            foreach (var (kind, place) in laid)
                if (kind != comes && all.Find(w => w.Kind == kind) == null) Stand(kind, place);
        }

        /// <summary>He is his from now on, but still on his way down.</summary>
        public void Expect(int kind) => comes = kind;

        /// <summary>He is there and stands up at his work.</summary>
        public void Arrive(int kind)
        {
            comes = -1;
            var had = all.ConvertAll(w => (w.Kind, w.Place));
            Settle();
            foreach (var w in all)
            {
                if (had.Contains((w.Kind, w.Place)) && w.Kind != kind) continue;
                w.Up = 0;
                w.Hero.Risen = 0;
            }
            Sfx.Play("levelup");
            PaperLight.Flash(Where(kind), Design.Hex(0xffd98a), 1, 320, .7f, 90);
        }

        /// <summary>He holds another weapon now.</summary>
        public void Anew(int kind)
        {
            var w = all.Find(one => one.Kind == kind);
            if (w == null) return;
            Drop(w);
            all.Remove(w);
            Stand(kind, w.Place);
            // He has a place and a picture first: the light falls on where he stands.
            var now = At(kind);
            now?.Step(0, false);
            now?.Paid();
        }

        void Drop(Worker w)
        {
            w.Hero.Drop();
            if (w.Prop != null) Object.Destroy(w.Prop.transform.parent.gameObject);
            w.Tag.RemoveFromHierarchy();
            w.Hit.RemoveFromHierarchy();
            w.Gain.RemoveFromHierarchy();
            stage.Discs[RoadTownStage.Home + w.Place].Size = 0;
        }

        void Stand(int kind, int place)
        {
            var feet = Places[place];
            var hero = make(kind);
            hero.Of.X = feet.x;
            hero.Stands = feet.y;
            hero.Big = Big;
            hero.Hop = 0;
            hero.Layer = Order + 100 * place + 10;
            var w = new Worker { Kind = kind, Place = place, Hero = hero, Next = 1.2f + .9f * place };
            string key = Prop(kind);
            if (key != null && Art.Has(key))
            {
                var art = Art.Get(key);
                var size = Art.Size(art);
                if (kind == Frost) size *= IceSize;
                w.Prop = RoadTownTree.Put(world, art, Order + 100 * place + 20, size.x, size.y, new Vector2(size.x * .5f, size.y - 3));
                // Left of the trunk the wide things stand as far from him as at the other places, before the trunk.
                w.Spot = place == 1 ? new Vector2(feet.x + 27 + size.x * .5f, Props[1].y) : Props[place];
                w.Prop.transform.parent.position = Design.World(w.Spot.x, w.Spot.y);
            }
            else w.Spot = Props[place];
            Name(w);
            stage.Discs[RoadTownStage.Home + place].At = feet;
            all.Add(w);
        }

        /// <summary>His name under him, and what feels the pointer.</summary>
        void Name(Worker w)
        {
            var feet = Places[w.Place];
            float x = Mathf.Max(6, feet.x - TagW * .5f), y = feet.y + 11;
            w.Hit = RoadCut.Feels(layer, x, feet.y - 112, TagW, 112 + 11 + TagH, "road-hero-" + w.Kind, on => { w.Over = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready()) look(w.Kind); });
            w.Tag = RoadCut.Part(layer, x, y, TagW, TagH + 5);
            w.Tag.usageHints = UsageHints.DynamicTransform;
            w.Sheet = RoadCut.Part(w.Tag, 0, 0, TagW, TagH + 5, ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, TagW, TagH, 4), 3, .6f * w.Lift));
            RoadCut.Word(w.Tag, TagW * .5f, 13, ClimbBook.MaskNames[w.Kind], 20, RoadCut.Of(w.Kind), .5f, true);
            w.Earns = RoadCut.Strip(layer, Mathf.Max(88, feet.x), feet.y - 126, "", 19, Brought, out w.Gain);
            w.Gain.style.opacity = 0;
        }

        /// <summary>What they caught while the others fought, each from his own place, and how much it was over his head.</summary>
        public void Give(int[] caught, RoadPaper paper, float wait)
        {
            foreach (var w in all)
            {
                int n = caught[w.Kind];
                if (n <= 0) continue;
                float at = wait + .26f * w.Place;
                paper.Bring(n, w.Spot - new Vector2(0, 30), at, Mathf.Min(3, n));
                w.Next = at - .2f;
                Rises(w.Kind, $"+{n} paper", at);
            }
        }

        static readonly Color Brought = Design.Hex(0xffe3a0);
        /// <summary>By mask, he may have stood up somewhere else meanwhile: what went up over him so far, and how much of it is not gone yet.</summary>
        readonly int[] rose = new int[MaskClimb.Kinds], lines = new int[MaskClimb.Kinds];
        /// <summary>Something stands over one beside the trunk now, right under the words of the bud.</summary>
        public bool Tells => all.Exists(w => w.Place > 0 && (lines[w.Kind] > 0 || w.Told > 0));

        /// <summary>What he brings or gets goes up over his head, `wait` seconds from now.</summary>
        public void Rises(int kind, string text, float wait)
        {
            var w = all.Find(one => one.Kind == kind);
            if (w == null) return;
            int place = w.Place, mine = 0;
            float Mid() => Mathf.Max(58, Places[place].x);
            float from = Mid(), left = 1;
            RoadCut.Strip(layer, from, 0, text, 20, Brought, out var line);
            line.style.opacity = 0;
            float half = line.style.height.value.value * .5f;
            lines[kind]++;
            Anim.Float(0, 1, 2, u =>
            {
                // What still stands there from a moment ago makes room. It goes with him to another place.
                if (mine == 0) mine = ++rose[kind];
                if (mine != rose[kind]) left = Mathf.Max(0, left - Time.deltaTime * 9);
                var now = all.Find(one => one.Kind == kind);
                if (now != null) place = now.Place;
                line.style.opacity = Mathf.Clamp01(u * 9) * (1 - MaskClimbScreen.Smooth(.82f, 1, u)) * left;
                line.style.top = Places[place].y - 112 - half - 20 * (1 - (1 - u) * (1 - u) * (1 - u));
                line.style.translate = new Translate(Mid() - from, 0);
            }, Ease.Linear, wait).OnComplete(() => { lines[kind]--; line.RemoveFromHierarchy(); });
        }

        /// <summary>Everybody who can be looked at gives a hop, one after the other.</summary>
        public void Wink(float later)
        {
            foreach (var w in all) w.Hero.Wink(later + .07f * w.Place);
        }

        // --- At work ---

        /// <summary>His own blow, on what he works at.</summary>
        void Swing(Worker w, float dt)
        {
            var u = w.Hero.Of;
            if (u.Doing == RoadAct.Blow)
            {
                u.T += dt;
                if (!u.Struck && u.T >= u.Wind) { u.Struck = true; Hit(w); }
                if (u.T >= u.Wind + u.Tail) u.Doing = RoadAct.None;
                return;
            }
            if ((w.Next -= dt) > 0) return;
            w.Next = Random.Range(2.3f, 3.9f);
            u.Doing = RoadAct.Blow;
            u.T = 0;
            u.Wind = u.Kit.Shoots ? .18 : .22;
            u.Tail = .28;
            u.Struck = false;
            u.Size = 0;
        }

        void Hit(Worker w)
        {
            w.Beat = 1;
            var prop = w.Spot;
            if (w.Kind == Ram)
            {
                tree.Shiver(new Vector2(700, 260), .45f);
                Scrap(Above(prop), new Vector2(prop.x + 16, prop.y - 8), -6, 1.1f);
            }
            else if (w.Kind == Frost) Thing("ui_work_fish", prop + Hole, prop + new Vector2(Random.Range(8f, 26f), -16), 62, .8f, w);
            else if (w.Kind == Bow) Thing("ui_work_fruit", Above(prop), prop + new Vector2(0, -20), -6, .7f, w);
            else if (w.Kind == Fire) PaperLight.Flash(prop, Design.Hex(0xffa65c), .7f, 260, .6f, 60);
            else Scrap(prop + new Vector2(0, -18), prop + new Vector2(Random.Range(20f, 36f), 2), 44, .75f);
        }

        /// <summary>Where something falls out of the crown beside him: from its lowest open leaves, but nearly straight down, so it crosses nobody
        /// who stands next to him.</summary>
        Vector2 Above(Vector2 prop)
        {
            var low = tree.Low(prop);
            low.x = Mathf.Clamp(low.x, prop.x + 4, prop.x + 40);
            return low;
        }

        void Scrap(Vector2 from, Vector2 to, float high, float time)
        {
            var t = tosses.Find(o => o.E != null && o.T >= o.Time);
            if (t == null)
            {
                tosses.Add(t = new Toss { E = new PaperScrap(layer, 0, 0, 19) });
                Ui.Place(t.E, -9.5f, -9.5f);
                t.E.usageHints = UsageHints.DynamicTransform;
            }
            Start(t, from, to, high, time);
        }

        void Thing(string key, Vector2 from, Vector2 to, float high, float time, Worker w)
        {
            if (!Art.Has(key)) { Scrap(from, to, high, time); return; }
            var t = tosses.Find(o => o.R != null && o.R.name == key && o.T >= o.Time);
            if (t == null)
            {
                var art = Art.Get(key);
                var size = Art.Size(art);
                tosses.Add(t = new Toss { R = RoadTownTree.Put(world, art, Order + 100 * w.Place + 15, size.x, size.y, size * .5f) });
                t.R.name = key;
            }
            Start(t, from, to, high, time);
        }

        static void Start(Toss t, Vector2 from, Vector2 to, float high, float time)
        {
            t.From = from;
            t.To = to;
            t.High = high;
            t.Time = time;
            t.T = 0;
            t.Turn = Random.Range(-160f, 160f);
        }

        void Move(Toss t, float dt)
        {
            bool was = t.T < t.Time;
            t.T += dt;
            float u = Mathf.Clamp01(t.T / t.Time), fall = t.High < 0 ? u * u : u, much = Mathf.Clamp01(u * 10) * (1 - MaskClimbScreen.Smooth(.82f, 1, u));
            var at = Vector2.Lerp(t.From, t.To, fall) + new Vector2(t.High < 0 ? 9 * Mathf.Sin(u * 7) : 0, -Mathf.Max(0, t.High) * Mathf.Sin(Mathf.PI * u));
            if (t.E != null)
            {
                t.E.style.display = was ? DisplayStyle.Flex : DisplayStyle.None;
                if (!was) return;
                t.E.style.translate = new Translate(at.x, at.y);
                t.E.style.rotate = new Rotate(new Angle(t.Turn * u));
                t.E.style.opacity = much;
                return;
            }
            if (t.R.enabled != was) t.R.enabled = was;
            if (!was) return;
            t.R.transform.parent.position = Design.World(at.x, at.y);
            t.R.transform.parent.localRotation = Quaternion.Euler(0, 0, -.4f * t.Turn * (u - .5f));
            t.R.color = new Color(1, 1, 1, much);
        }

        /// <summary>One frame. `live`: the pointer means something here.</summary>
        public void Step(float dt, bool live)
        {
            for (int i = 0; i < 3; i++) stage.Discs[RoadTownStage.Home + i].Size = 0;
            foreach (var w in all)
            {
                if (w.Up < 1) w.Up = Mathf.MoveTowards(w.Up, 1, dt * 3.4f);
                float up = Over(w.Up);
                w.Hero.Risen = up;
                Swing(w, dt);
                bool lit = live && w.Over;
                w.Hero.Step(dt, lit);
                w.Lift = Mathf.MoveTowards(w.Lift, lit ? 1 : 0, dt * 8);
                if (Mathf.Abs(w.Lift - w.Drawn) > .02f) { w.Drawn = w.Lift; w.Sheet.MarkDirtyRepaint(); }
                w.Tag.style.translate = new Translate(0, -3 * w.Lift);
                w.Tag.style.opacity = Mathf.Clamp01(w.Up * 2 - 1);
                bool tells = lit && lines[w.Kind] == 0;
                if (tells && w.Told <= 0) w.Earns.text = $"+{gains.Earns(w.Kind)} paper a fight";
                // The words of the bud go first.
                w.Told = Mathf.MoveTowards(w.Told, tells ? 1 : 0, dt * 4.5f);
                w.Gain.style.opacity = Mathf.Clamp01(w.Told * 2 - 1);
                stage.Discs[RoadTownStage.Home + w.Place].Size = Big * Mathf.Clamp01(w.Up * 1.4f);
                w.Beat = Mathf.Max(0, w.Beat - dt * 3);
                if (w.Prop == null) continue;
                float jolt = Mathf.Sin(w.Beat * Mathf.PI) * w.Beat;
                w.Prop.transform.parent.localScale = new Vector3(1 + .05f * jolt, up * (1 - .07f * jolt), 1);
            }
            foreach (var t in tosses) Move(t, dt);
        }

        static float Over(float u)
        {
            const float s = 1.6f;
            u -= 1;
            return Mathf.Max(.001f, u * u * ((s + 1) * u + s) + 1);
        }
    }
}
