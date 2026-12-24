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
    /// flowers, Stone breaks a rock, Fire keeps the lanterns, Ranger shoots fruit into his basket. What they brought in while the others fought flies to
    /// the count when he comes back. Nothing is written on them (his "too much info in city"): under the pointer one says who he is and what he
    /// brings in a fight. No clock runs and there is nothing to tend. A press on one leads to his page.
    /// Whoever is not his yet stands there from the first minute, a shape of dark paper that does nothing (his "early on we have locked stuff behind
    /// shiloutte"). Whoever has just been left at home comes through the air to his place, and only then is there what he works at.
    /// </summary>
    internal sealed class RoadTownWork
    {
        const int Bow = 0, Fire = 1, Thorn = 3, Frost = 5, Stone = 6, Ram = 8;
        /// <summary>How big they are here, farther back than the three.</summary>
        const float Big = .60f;
        const int Order = 18600;
        /// <summary>The places: left on the square; at the trunk, before it, so that his horns are clear of the tree's word (Ram's alone); right of the trunk; at the far left. What each
        /// works at stands right of him.</summary>
        static readonly Vector2[] Places = { new Vector2(446, 434), new Vector2(664, 447), new Vector2(884, 424), new Vector2(262, 444) }, Props = { new Vector2(520, 439), new Vector2(712, 451), new Vector2(958, 429), new Vector2(336, 449) };
        /// <summary>The ice is small enough to lie between him and the trunk; its hole, from the middle of its lower edge.</summary>
        const float IceSize = .76f;
        static readonly Vector2 Hole = new Vector2(-35, -34) * IceSize;

        /// <summary>The place of whoever is the `slot`th of those at home (RoadGains.Rest), his or not: Ram needs the trunk, the others have the place their
        /// number in that row gives them. Who goes home gets the number of the one who goes along for him, so everybody else stays where he is.</summary>
        internal static int PlaceOf(int kind, int slot) => kind == Ram ? 1 : slot == 0 ? 3 : slot == 1 ? 0 : 2;

        /// <summary>What he works at. Ram has the trunk.</summary>
        static string Prop(int kind) => kind == Frost ? "ui_work_ice" : kind == Thorn ? "ui_work_bed" : kind == Fire ? "ui_work_lamps" : kind == Bow ? "ui_work_basket" : kind == Stone ? "cut_stone" : null;
        /// <summary>The rock's picture is far bigger than it lies here: how wide it is made.</summary>
        const float Rock = 74;

        sealed class Worker
        {
            public int Kind, Place;
            public RoadHero Hero;
            /// <summary>What he works at, and its shade.</summary>
            public SpriteRenderer Prop, Sole;
            /// <summary>Paper that lies beside it: what the rock is good for.</summary>
            public readonly List<VisualElement> Heap = new List<VisualElement>();
            public VisualElement Hit, Gain;
            /// <summary>Who he is and what he brings in a fight, over his head while the pointer is on him, and how far it is there.</summary>
            public Label Earns;
            public float Told;
            public bool Over;
            public float Next, Beat;
            /// <summary>Where what he works at stands.</summary>
            public Vector2 Spot;
            /// <summary>He is his (else he is a dark shape, and does nothing: painted once, he stays as he is).</summary>
            public bool His, Painted;
            /// <summary>He is on his way here; how far what he works at has come up since; so long yet his words say that he stays at home now.</summary>
            public RoadTownFlight Flight;
            public float Up = 1, Says;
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
        readonly RoadTownTree tree;
        readonly Func<int, RoadHero> make;
        readonly Func<bool> ready;
        readonly Action<int> look;
        readonly List<Worker> all = new List<Worker>();
        readonly List<Toss> tosses = new List<Toss>();

        public RoadTownWork(Transform world, VisualElement layer, RoadGains gains, RoadTownTree tree, Func<int, RoadHero> make, Func<bool> ready, Action<int> look)
        {
            this.world = world;
            this.layer = layer;
            this.gains = gains;
            this.tree = tree;
            this.make = make;
            this.ready = ready;
            this.look = look;
            for (int i = 0; i < gains.Rest.Length; i++) Stand(gains.Rest[i], PlaceOf(gains.Rest[i], i));
        }

        /// <summary>He holds another weapon now.</summary>
        public void Anew(int kind)
        {
            var w = all.Find(one => one.Kind == kind);
            if (w == null) return;
            Gone(kind);
            // He has a place and a picture first: the light falls on where he stands.
            var now = Stand(kind, w.Place).Hero;
            now.Step(0, false);
            now.Paid();
        }

        /// <summary>He does not stand here any more: he goes along, or his dark shape makes room for himself.</summary>
        public void Gone(int kind)
        {
            var w = all.Find(one => one.Kind == kind);
            if (w == null) return;
            Drop(w);
            all.Remove(w);
        }

        /// <summary>He stays at home from now on (the rules know it already) and comes here through the air: from `feet`, `air` px over that line, `small`
        /// as big; `high` and `wait`: his way (RoadTownFlight). `anew`: he has just come out of the tree, a dark shape that turns over on its way.</summary>
        public void Comes(int kind, Vector2 feet, float air, float small, float high, float wait, bool anew)
        {
            Gone(kind);
            var w = Stand(kind, PlaceOf(kind, Array.IndexOf(gains.Rest, kind)));
            w.Up = 0;
            Rests(w);
            w.Flight = new RoadTownFlight(w.Hero, feet, air, small, high, wait, anew ? 1 : .9f, () =>
            {
                w.Up = .001f;
                w.Says = Says;
                w.Hero.Paid();
                Rests(w);
            });
            if (anew) w.Hero.TurnsOver(wait + .45f, "rare");
            w.Hero.Step(0, false);
        }

        /// <summary>So long his words stand there when he has come, seconds.</summary>
        const float Says = 3.5f;

        /// <summary>What he works at is there, or not yet.</summary>
        static void Rests(Worker w)
        {
            bool there = w.Up > 0;
            if (w.Prop != null) w.Prop.enabled = there;
            if (w.Sole != null) w.Sole.enabled = there;
            foreach (var e in w.Heap) e.style.display = there ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Drop(Worker w)
        {
            w.Hero.Drop();
            if (w.Prop != null) Object.Destroy(w.Prop.transform.parent.gameObject);
            if (w.Sole != null) Object.Destroy(w.Sole.gameObject);
            foreach (var e in w.Heap) e.RemoveFromHierarchy();
            w.Hit.RemoveFromHierarchy();
            w.Gain.RemoveFromHierarchy();
        }

        Worker Stand(int kind, int place)
        {
            var feet = Places[place];
            var hero = make(kind);
            hero.Of.X = feet.x;
            hero.Stands = feet.y;
            hero.Big = Big;
            hero.Layer = Order + 100 * place + 10;
            var w = new Worker { Kind = kind, Place = place, Hero = hero, Next = 1.2f + .9f * place, His = gains.Owns(kind) };
            hero.Dark = !w.His;
            string key = w.His ? Prop(kind) : null;
            if (key != null && Art.Has(key))
            {
                var art = Art.Get(key);
                var size = Art.Size(art);
                if (kind == Frost) size *= IceSize;
                if (kind == Stone) size *= Rock / size.x;
                w.Prop = RoadTownTree.Put(world, art, Order + 100 * place + 20, size.x, size.y, new Vector2(size.x * .5f, size.y - 3));
                // The torch stands free of the lanterns' post.
                w.Spot = Props[place] + new Vector2(kind == Fire ? 16 : 0, 0);
                w.Prop.transform.parent.position = Design.World(w.Spot.x, w.Spot.y);
                // The ice lies in the ground.
                float k = size.x / art.bounds.size.x;
                if (kind != Frost) MaskClimbScreen.LayShade(w.Sole = MaskClimbScreen.MakeShade(world, "work"), art, w.Spot, size.y * .5f - 3, k, k, size.y, .55f, RoadStage.Hard, RoadStage.Fall);
            }
            else w.Spot = Props[place];
            if (kind == Stone && w.His)
                foreach (var (x, y, turn) in new[] { (39f, -5f, -24f), (54f, -1f, 38f), (45f, 3f, 8f) })
                {
                    var scrap = new PaperScrap(layer, w.Spot.x + x, w.Spot.y + y, 17);
                    scrap.style.rotate = new Rotate(new Angle(turn));
                    w.Heap.Add(scrap);
                }
            w.Hit = RoadCut.Feels(layer, feet.x - 48, feet.y - 118, 96, 134, "road-hero-" + kind, on => { w.Over = on; if (on) Sfx.Once("tap", 1.2f, .05f); }, () => { if (ready()) look(kind); });
            // Over his head: at his feet it lay on what he works at. At the trunk hangs the tree's word, right of it that one and the shop's roof are near.
            var says = feet + (place == 1 ? new Vector2(0, 22) : new Vector2(place == 2 ? 92 : 0, -146));
            w.Earns = RoadCut.Strip(layer, says.x, says.y, "", 20, RoadCut.Cream, out w.Gain);
            w.Gain.style.opacity = 0;
            all.Add(w);
            return w;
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
                Rises(w, $"+{n} paper", at);
            }
        }

        static readonly Color Brought = Design.Hex(0xffe3a0);

        /// <summary>What he brings goes up over his head, `wait` seconds from now.</summary>
        void Rises(Worker w, string text, float wait)
        {
            var at = Places[w.Place];
            // At the trunk beside the tree's word, not under it.
            RoadCut.Strip(layer, at.x - (w.Place == 1 ? 62 : 0), 0, text, 20, Brought, out var line);
            line.style.opacity = 0;
            float half = line.style.height.value.value * .5f;
            Anim.Float(0, 1, 2, u =>
            {
                line.style.opacity = Mathf.Clamp01(u * 9) * (1 - MaskClimbScreen.Smooth(.82f, 1, u));
                line.style.top = at.y - 120 - half - 20 * (1 - (1 - u) * (1 - u) * (1 - u));
            }, Ease.Linear, wait).OnComplete(() => line.RemoveFromHierarchy());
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
            else Scrap(prop + new Vector2(0, w.Kind == Stone ? -44 : -18), prop + new Vector2(Random.Range(34f, 52f), 2), 44, .75f);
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
            foreach (var w in all)
            {
                bool lit = live && w.Over;
                if (w.Flight != null) { if (w.Flight.Step(dt)) w.Flight = null; }
                else if (w.His) Swing(w, dt);
                if (w.His || !w.Painted) w.Hero.Step(w.His ? dt : 0, lit);
                w.Painted = true;
                // Under a page nobody reads it.
                if (live) w.Says = Mathf.Max(0, w.Says - dt);
                bool says = w.Says > 0;
                if ((lit || says) && w.Told <= 0)
                    w.Earns.text = !w.His ? "From the tree" : $"{ClimbBook.MaskNames[w.Kind]}{(says ? " stays home" : "")}: {gains.Earns(w.Kind)} paper a fight";
                w.Told = Mathf.MoveTowards(w.Told, lit || says ? 1 : 0, dt * 6);
                w.Gain.style.opacity = w.Told;
                w.Beat = Mathf.Max(0, w.Beat - dt * 3);
                if (w.Up > 0 && w.Up < 1) w.Up = Mathf.Min(1, w.Up + dt * 3.6f);
                if (w.Prop == null) continue;
                float jolt = Mathf.Sin(w.Beat * Mathf.PI) * w.Beat, up = w.Up >= 1 ? 1 : 1 + 2.7f * Mathf.Pow(w.Up - 1, 3) + 1.7f * Mathf.Pow(w.Up - 1, 2);
                w.Prop.transform.parent.localScale = new Vector3(up * (1 + .05f * jolt), Mathf.Max(.01f, up) * (1 - .07f * jolt), 1);
            }
            foreach (var t in tosses) Move(t, dt);
        }
    }
}
