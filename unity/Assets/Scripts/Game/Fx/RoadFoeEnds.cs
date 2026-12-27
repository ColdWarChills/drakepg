using System.Collections.Generic;
using System.Linq;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // How a monster of the road goes (2026-12-24, his "more juicy killings"): by the hero who felled it. In Fire's skill it swells up
    // red-hot and bursts, Ranger cuts it in two and the halves fly on, Stone and Ram knock it clean out of the picture, whoever
    // stands in Frost's ice breaks like it. Nothing holds the fight for it. Drawing only; what is left of it draws Resources/Fx/PaperGone.cginc: the quarter on
    // its kind asks for hard edges and a line of ink where it is cut.
    internal sealed partial class RoadFoe
    {
        const int Bow = 0, Fire = 1, Frost = 5, Stone = 6, Ram = 8, MostFlung = 34;

        /// <summary>It is out of the fight. `by`: whose blow it was (the mask's number, -1 nobody's); `size`: the skill, 0 his own blow;
        /// `bursts`: it was the first weapon (in Fire's ball it goes off, in the flames of his lantern it only burns; the hare's stamp presses it flat, his bell does not).</summary>
        public void Fall(int by, int size, bool bursts = true)
        {
            if (!Made) return;
            // (A wheel lets go of itself first.)
            if (Wheels) Turns(false);
            // (The hyena's poster comes off it and flutters down, the llama's hat hops off: RoadFoeFace.cs, RoadFoeHat.cs.)
            Strip(true);
            White(false);
            Tint(Color.white);
            Stains(by, size);
            if (Of.Of.Boss) GoOver();
            else if (bursting) Pop();
            // Under the raccoons' coat (RoadFoeCoat.cs).
            else if (pressed) Flatten();
            // Emptied by the mosquito, in ice too (RoadFoeDry.cs).
            else if (by == RoadFight.Mosquito && DryArt is Sprite empty) Dries(empty);
            else if (slid && by == Frost) SlipOut();
            else if (frost > .2f) Shatter();
            // Out of the hare's bell it flies head over heels; under his stamp it stays where it is, flat (RoadFoeFlat.cs).
            else if (spilled) Fling(.8f);
            else if (by == RoadFight.Hare && size > 0 && bursts) Flatten(FlatStays);
            // Sneezed off the road: far, low, over and over, and it honks (RoadFoeSneeze.cs).
            else if (Swept && blown) { Honk(); Fling(1.15f, new Vector2(sweptTo * Random.Range(700f, 1500f), -Random.Range(260f, 820f)), .35f, sweptIn); }
            // By one of its own (RoadFoeHelmet.cs, RoadFoeSpikes.cs).
            else if (Swept && !Skittled) Fling(1.1f, new Vector2(sweptTo * Random.Range(420f, 980f), -Random.Range(420f, 900f)));
            // (Up, and behind the wheel: going its way they would hide it.)
            else if (Swept) Fling(1.1f, new Vector2(sweptTo * Random.Range(60f, 420f), -Random.Range(640f, 1080f)), .1f);
            else if (by == Frost && size > 0) Shatter();
            else if (by == Fire && size > 0 && size < RoadFight.Round && small && bursts) Burst();
            else if (by == Fire && size > 0 && (!small || bursts)) { fx.Blast(this); Burn(); }
            else if (by == Fire) Burn();
            else if (by == Bow) Halve(size);
            else if (by == Stone || by == Ram || small) Fling(by == Stone || by == Ram ? 1 + .25f * Mathf.Min(3, size) : .8f);
            else GoOver();
        }

        /// <summary>Whom a block has felled keeps some of that hero's colour as it goes: a crowd that flies off says whose block that was. (Fire's burn in it as it is.)</summary>
        void Stains(int by, int size) => Hue(RoadHue.Of(by), by < 0 || size <= 0 ? 0 : by == Fire ? .28f : small ? .55f : .42f);

        // What every end needs: the picture's middle in its own units, px a unit, how tall it is.
        Vector4 Mid(SpriteRenderer body, out float unit)
        {
            unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit;
            return new Vector4(0, Tall * .5f / Mathf.Max(.01f, unit), unit, Tall);
        }

        /// <summary>A tenth of a second it swells, brighter and brighter; then the rules let it burst (RoadCue.Pop) and it is gone.</summary>
        void Burst()
        {
            var art = Fig.ArtRoot;
            var from = art.localScale;
            var at = art.localPosition;
            float lift = 14 / (Design.PixelsPerUnit * Fig.transform.localScale.y);
            Anim.Float(0, 1, (float)RoadFight.PopIn, u =>
            {
                if (Fig == null) return;
                art.localScale = from * (1 + .34f * u * u);
                art.localPosition = at + new Vector3(0, lift * u, 0);
                Tint(Color.Lerp(Color.white, new Color(2.1f, 1.15f, .45f, 1), u));
                foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, Feet.x, Feet.y, 0, 0);
                Shade(1 - .5f * u);
            }, Ease.Linear).OnComplete(Drop);
        }

        /// <summary>It is ice for a blink, and in pieces.</summary>
        void Shatter()
        {
            var art = Fig.ArtRoot;
            var from = art.localScale;
            fx.Splinter(this);
            Anim.Float(0, 1, .08f, u =>
            {
                if (Fig == null) return;
                art.localScale = from * (1 + .10f * u);
                Tint(Color.Lerp(new Color(.8f, 1.05f, 1.4f, 1), new Color(1.1f, 1.4f, 1.7f, 1), u));
                foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, Feet.x, Feet.y, 0, 0);
            }, Ease.Linear).OnComplete(Drop);
        }

        /// <summary>Eaten away from its feet up.</summary>
        void Burn()
        {
            var body = Fig.Body;
            if (body == null) { Drop(); return; }
            var mid = Mid(body, out _);
            float seed = Random.Range(1f, 50f);
            fx.Lick(Feet, Tall);
            Anim.Float(0, 1, small ? .5f : .75f, u =>
            {
                if (Fig == null || body == null) return;
                foreach (var r in Fig.Renderers)
                {
                    if (r == null || r == round) continue;
                    Going(r, Feet.x, Feet.y, 1.25f, u, seed, 0, mid);
                }
                Shade(1 - Smooth(.35f, .9f, u));
            }, Ease.Linear).OnComplete(Drop);
        }

        static readonly MaterialPropertyBlock goes = new MaterialPropertyBlock();
        static readonly int CardAtId = Shader.PropertyToID("_CardAt"), CardInId = Shader.PropertyToID("_CardIn"), GoneId = Shader.PropertyToID("_CardGone"), MidId = Shader.PropertyToID("_CardMid");

        // MaskClimbScreen.CardOn (without a cut side and a lit edge) and GoneOn in one: the renderer's block is read and written once, not twice.
        static void Going(SpriteRenderer r, float x, float floor, float kind, float u, float seed, float line, Vector4 mid)
        {
            if (r == null) return;
            var card = MaskClimbScreen.CardMaterial;
            if (card != null && r.sharedMaterial != card) r.sharedMaterial = card;
            r.GetPropertyBlock(goes);
            goes.SetVector(CardAtId, new Vector4(x, floor, 0, 0));
            goes.SetVector(CardInId, new Vector4(1, 0, 0, 0));
            goes.SetVector(GoneId, new Vector4(kind, u, seed, line));
            goes.SetVector(MidId, mid);
            r.SetPropertyBlock(goes);
        }

        // `Lie`: how flat it lies, 0 to 1.
        sealed class Half { public Transform Pivot; public SpriteRenderer R; public Vector2 At, Speed; public float Spin, Turn, Kind, Lie; public bool Lies; }

        // --- What is used again ---
        // A skill that fells a crowd made some eighty objects in its own frame and threw away twice as many in one frame a second later. The halves and
        // the pivots of the flung ones lie ready, and so do the bodies: whoever is gone leaves his to the next of his kind. In a fast fight four hundred
        // come and go, and nothing is made or thrown away for them (why that counts in Unity's own window: RoadStage.Quiet).

        // The world they all hang in: they go with it, and a new one begins with nothing.
        static Transform home;
        static readonly Stack<Half> halvesReady = new Stack<Half>();
        static readonly Stack<Transform> pivotsReady = new Stack<Transform>();
        static readonly Dictionary<string, Stack<Figure>> bodiesReady = new Dictionary<string, Stack<Figure>>();
        static readonly Stack<SpriteRenderer> shadesReady = new Stack<SpriteRenderer>();

        static void Belong(Transform world)
        {
            if (home == world) return;
            home = world;
            halvesReady.Clear();
            pivotsReady.Clear();
            bodiesReady.Clear();
            shadesReady.Clear();
        }

        /// <summary>Behind the black: the halves and pivots of a crowd, and of every kind of this fight as many bodies as are there at once.</summary>
        public static void Ahead(Transform world, RoadStop stop)
        {
            Belong(world);
            while (halvesReady.Count < 2 * (MostFlung + 1)) halvesReady.Push(NewHalf(world));
            while (pivotsReady.Count < MostFlung + 1) pivotsReady.Push(NewPivot(world, "flung"));
            // The waves run into each other, and the last ones still fall as the next ones come: as many as four in a row bring, or a giant's helpers.
            const int InRow = 4, MostSmall = 120, MostBig = 12, MostCoats = 20;
            var most = new Dictionary<int, int>();
            void Need(int kind, int many) => most[kind] = Mathf.Max(many, most.TryGetValue(kind, out int had) ? had : 0);
            for (int i = 0; i < stop.Waves.Length; i++)
            {
                var now = new Dictionary<int, int>();
                void Also(int kind, int many) => Need(kind, now[kind] = many + (now.TryGetValue(kind, out int had) ? had : 0));
                for (int k = i; k < Mathf.Min(i + InRow, stop.Waves.Length); k++)
                    foreach (var (kind, many) in stop.Waves[k])
                    {
                        Also(kind, many);
                        if (stop.Dresses(kind, many)) Also(RoadKits.Coat, 1);
                    }
            }
            // (Round the three nobody runs into the others: with slow hands all its big ones are there at once.)
            if (stop.Around)
                foreach (var big in stop.Waves.SelectMany(w => w).Where(w => RoadKits.Foes[w.kind].HeavyEvery > 0).GroupBy(w => w.kind)) Need(big.Key, big.Sum(w => w.many));
            // (Where a giant's helpers come in coats: as many as may stand there, and those who are just falling.)
            if (stop.Help != null) foreach (var (kind, many) in stop.Help)
            {
                int lots = Mathf.Max(InRow, stop.HelpMost + 3);
                Need(kind, lots * many);
                if (stop.Dresses(kind, many)) Need(RoadKits.Coat, lots);
            }
            int all = 0;
            foreach (var kv in most)
            {
                var of = RoadKits.Foes[kv.Key];
                // Each coat has three raccoons in it, and they are there from the start: where they come in coats they are a crowd, though none of them is small.
                int many = of.Boss ? 1 : Mathf.Min(of.Small || stop.Coat && kv.Key == RoadKits.Bandit ? MostSmall : of.Coat > 0 ? MostCoats : MostBig, kv.Value);
                Bodies(world, of.Art, many);
                if (of.Gulps > 0 && Art.Has(FullArt(of))) Bodies(world, FullArt(of), many);
                if (of.Hoops > 0 && Art.Has(HoopArt(of))) Bodies(world, HoopArt(of), many);
                if (of.Coat > 0 && Art.Has(TwoArt(of))) Bodies(world, TwoArt(of), many);
                if (of.Coat > 0 && Art.Has(EmptyArt)) Bodies(world, EmptyArt, many);
                all += many;
            }
            while (shadesReady.Count < all && MaskClimbScreen.MakeShade(world, "foe") is SpriteRenderer one) Give(one, world);
        }

        static void Bodies(Transform world, string art, int many)
        {
            var made = new List<Figure>();
            while (made.Count < many) made.Add(NewBody(world, art));
            foreach (var one in made) Give(one, world);
        }

        /// <summary>With `art` as its picture, looking to the right and as big as it was painted.</summary>
        static Figure NewBody(Transform world, string art)
        {
            var f = Figure.Create(world, 0, 0, new Look { Shape = "blob", Color = 0x6a8a4a, Accent = 0xf2e6c8, Art = new List<string> { art } });
            f.gameObject.SetActive(false);
            // The road's own flat spot lies under it, not the soft round one.
            f.Shadow.enabled = false;
            return RoadStage.Quiet(f);
        }

        /// <summary>A body as good as new, so tall and turned that way, whoever had it before. It is switched off, and its feet are anywhere.</summary>
        static Figure TakeBody(Transform world, string art, float tall, int facing)
        {
            Belong(world);
            Figure f = null;
            if (bodiesReady.TryGetValue(art, out var pile)) while (f == null && pile.Count > 0) f = pile.Pop();
            if (f == null) f = NewBody(world, art);
            var root = f.ArtRoot;
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one;
            var card = MaskClimbScreen.CardMaterial;
            foreach (var r in f.Renderers)
            {
                if (r == f.Shadow) continue;
                r.enabled = true;
                r.color = Color.white;
                // How the last one went, and how deep it stood in the water.
                r.SetPropertyBlock(null);
                if (card != null) r.sharedMaterial = card;
            }
            // (While it flew it was before or behind everybody.)
            f.Body.sortingOrder = 10;
            f.Monster?.Anew();
            f.SetFacing(facing);
            f.SetScale(1);
            f.SetScale(tall / Mathf.Max(1, f.TopY));
            return f;
        }

        // Out of sight at once, and the next of its kind has it.
        static void Give(Figure f, Transform world)
        {
            if (home != world) { Object.Destroy(f.gameObject); return; }
            f.gameObject.SetActive(false);
            string art = f.Look.Art[0];
            if (!bodiesReady.TryGetValue(art, out var pile)) bodiesReady[art] = pile = new Stack<Figure>();
            pile.Push(f);
        }

        /// <summary>The flat spot under one of them, unseen until it is laid (RoadHero.Oval); null: this machine cannot draw it.</summary>
        internal static SpriteRenderer TakeShade(Transform world)
        {
            Belong(world);
            SpriteRenderer r = null;
            while (r == null && shadesReady.Count > 0) r = shadesReady.Pop();
            return r != null ? r : MaskClimbScreen.MakeShade(world, "foe");
        }

        internal static void Give(SpriteRenderer shade, Transform world)
        {
            if (home != world) { Object.Destroy(shade.gameObject); return; }
            shade.enabled = false;
            shadesReady.Push(shade);
        }

        static Transform NewPivot(Transform world, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(world, false);
            return RoadStage.Quiet(t);
        }

        static Half NewHalf(Transform world)
        {
            var h = new Half { Pivot = NewPivot(world, "half") };
            var go = new GameObject("card");
            go.transform.SetParent(h.Pivot, false);
            h.R = go.AddComponent<SpriteRenderer>();
            h.R.enabled = false;
            return h;
        }

        /// <summary>A half as good as new, unseen: whoever takes it gives it its picture and its place.</summary>
        static Half TakeHalf(Transform world)
        {
            Belong(world);
            Half h = null;
            while (h == null && halvesReady.Count > 0) if ((h = halvesReady.Pop()).R == null) h = null;
            h ??= NewHalf(world);
            h.Speed = h.At = Vector2.zero;
            h.Spin = h.Turn = h.Kind = h.Lie = 0;
            h.Lies = false;
            h.Pivot.localRotation = Quaternion.identity;
            h.Pivot.localScale = Vector3.one;
            return h;
        }

        // Its picture is another's: nothing of that stays on it.
        static void Give(Half h, Transform world)
        {
            if (h.R == null) return;
            if (home != world) { Object.Destroy(h.Pivot.gameObject); return; }
            h.R.enabled = false;
            h.R.sprite = null;
            h.R.SetPropertyBlock(null);
            halvesReady.Push(h);
        }

        static Transform TakePivot(Transform world)
        {
            Belong(world);
            Transform t = null;
            while (t == null && pivotsReady.Count > 0) t = pivotsReady.Pop();
            if (t == null) return NewPivot(world, "flung");
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return t;
        }

        // Nothing hangs on it any more: Drop has taken the figure's picture off it.
        static void Give(Transform pivot, Transform world)
        {
            if (pivot == null) return;
            if (home != world) Object.Destroy(pivot.gameObject);
            else pivotsReady.Push(pivot);
        }

        /// <summary>Cut through the middle: the upper half flies on with the arrow, the lower one is knocked off its feet.</summary>
        void Halve(int size)
        {
            var body = Fig.Body;
            if (body == null || small && fx.Flung > MostFlung) { Drop(); return; }
            fx.Flung++;
            var mid = Mid(body, out _);
            var heart = Design.FromWorld(body.transform.TransformPoint(new Vector3(mid.x, mid.y, 0)));
            float floor = Feet.y, seed = Random.Range(1f, 50f), hard = 1 + .2f * size, line = Random.Range(-.5f, .5f), tall = Tall;
            bool mirrored = body.transform.lossyScale.x < 0;
            var halves = new Half[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                var out_ = new Vector2(-Mathf.Sin(line), Mathf.Cos(line)) * side;
                var h = halves[i] = TakeHalf(world);
                h.Kind = 2.25f * side;
                h.At = heart + new Vector2(mirrored ? -out_.x : out_.x, -out_.y) * tall * .1f;
                h.Pivot.position = Design.World(h.At.x, h.At.y);
                h.R.sprite = body.sprite;
                h.R.flipX = body.flipX;
                h.R.color = skin;
                h.R.sharedMaterial = MaskClimbScreen.CardMaterial;
                Fx.BindTexture(h.R);
                h.R.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
                h.R.transform.localScale = body.transform.lossyScale;
                h.R.sortingOrder = Design.Depth(floor) + (i == 0 ? 640 : 20);
                h.Speed = i == 0 ? new Vector2(Random.Range(300f, 520f) * hard, -Random.Range(420f, 640f) * hard) : new Vector2(Random.Range(60f, 170f) * hard, -Random.Range(120f, 240f));
                h.Spin = i == 0 ? -Random.Range(320f, 620f) : Random.Range(60f, 190f);
                h.Speed.x *= Aside;
                h.Spin *= Side;
                Going(h.R, h.At.x, floor, h.Kind, 0, seed, line, mid);
                if (size > 0) Hue(h.R, RoadHue.Of(Bow), .5f);
                // Cut while it swam: what was under the water stays unseen there.
                if (cut) Cuts(h.R, new Vector4(1, this.line, 0, 0));
                h.R.enabled = true;
            }
            // The halves show the figure's own picture, and that goes with the figure: it stays, unseen, until they are gone.
            foreach (var r in Fig.Renderers) if (r != null) r.enabled = false;
            if (shade != null) shade.enabled = false;
            const float life = .95f;
            float last = 0;
            Anim.Float(0, 1, life, u =>
            {
                float dt = (u - last) * life;
                last = u;
                foreach (var h in halves)
                {
                    if (h.R == null) return;
                    // Taken off the road before it is over: its picture is somebody else's from now on.
                    if (Fig == null) { h.R.enabled = false; continue; }
                    if (h.Lies)
                    {
                        // Down it lies flat within .05 s, and so long it still slides and turns, less and less.
                        h.Lie = Mathf.Min(1, h.Lie + dt * 20);
                        h.At.x += h.Speed.x * dt * (1 - h.Lie);
                        h.Turn += h.Spin * dt * (1 - h.Lie);
                    }
                    else
                    {
                        h.Speed.y += 1900 * dt;
                        h.At += h.Speed * dt;
                        h.Turn += h.Spin * dt;
                        if (h.At.y > floor - tall * .08f && h.Speed.y > 0)
                        {
                            h.At.y = floor - tall * .08f;
                            h.Lies = true;
                            if (Of.InRing && Plunges(h.At.x)) h.R.enabled = false;
                            else if (cut) Cuts(h.R, Vector4.zero);
                        }
                    }
                    // On the road it lies flat, and is gone.
                    float gone = 1 - Smooth(.78f, 1, u);
                    h.Pivot.position = Design.World(h.At.x, h.At.y);
                    h.Pivot.localRotation = Quaternion.Euler(0, 0, h.Turn);
                    h.Pivot.localScale = new Vector3(gone, gone * (1 - .4f * h.Lie), 1);
                    Going(h.R, h.At.x, floor, h.Kind, u, seed, line, mid);
                }
            }, Ease.Linear).OnComplete(() =>
            {
                fx.Flung--;
                foreach (var h in halves) Give(h, world);
                Drop();
            });
        }

        /// <summary>Knocked out of the picture: up and away, over and over, one in five right past the eye (more of them hid what the next block did). `wait`: so many seconds it still
        /// stands there.</summary>
        void Fling(float hard, Vector2? way = null, float past = .2f, float wait = 0)
        {
            var body = Fig.Body;
            if (fx.Flung > MostFlung || body == null) { Drop(); return; }
            fx.Flung++;
            float floor = Feet.y, unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit, tall = Tall;
            Wet(false);
            var at = Heart;
            var pivot = TakePivot(world);
            pivot.position = Design.World(at.x, at.y);
            Fig.ArtRoot.SetParent(pivot, true);
            var start = pivot.localScale;
            // (Where they stand in the middle there is a crowd on every side: nobody flies past the eye there.)
            bool near = Random.value < past && !Of.InRing;
            body.sortingOrder = near ? RoadHero.Top + 60 : Design.Depth(floor) - 200;
            var speed = (way ?? new Vector2(Random.Range(240f, 640f) * Aside, -Random.Range(560f, 940f))) * hard;
            float spin = -Random.Range(300f, 760f) * Side, flip = Random.Range(8f, 15f), phase = Random.Range(-.5f, .5f), life = Random.Range(.85f, 1.1f), last = 0, angle = 0, there = 1;
            // On the road it falls out of the light over the edge in front. Where they stand in the middle there is deck and water on every side: it comes down on
            // them and is gone, and only who flies past the eye falls out of the picture.
            bool ring = Of.InRing, lands = ring && !near;
            bool flies = false;
            Anim.Float(0, 1, life + wait, all =>
            {
                // (Taken off the road before it is over, its body is somebody else's.)
                if (pivot == null || Fig == null) return;
                float u = (all * (life + wait) - wait) / life;
                if (u < 0) return;
                if (!flies) { flies = true; Does(Gang.Flies); }
                float dt = (u - last) * life;
                last = u;
                speed.y += 1750 * dt;
                at += speed * dt;
                angle += spin * dt;
                // Whoever is still in the picture at the end shrinks away.
                if (lands && speed.y > 0 && at.y > Lowest(at.x)) { lands = false; Plunges(at.x); there = .99f; }
                if (there < 1) there = Mathf.Max(0, there - dt * 14);
                // (Folded into a plane by the hare: that flies on, and nothing is left of it here.)
                float over = Mathf.Cos(phase + u * life * flip), size = Folds ? 0 : Mathf.Lerp(1, near ? 1.5f : .6f, u) * (1 - Smooth(.86f, 1, u)) * there;
                pivot.position = Design.World(at.x, at.y);
                pivot.localRotation = Quaternion.Euler(0, 0, angle);
                pivot.localScale = new Vector3(start.x * size * (Mathf.Abs(over) < .12f ? .12f : over), start.y * size, 1);
                MaskClimbScreen.CardOn(body, at.x, floor, 0, 0, dark: ring ? Smooth(RoadStage.Floor + 400, RoadStage.Floor + 580, at.y) * .92f : Smooth(floor + 20, floor + 190, at.y) * .92f);
                RoadHero.Oval(shade, at.x, floor, tall * .8f, floor - at.y, Folds ? 0 : 1 - Smooth(.12f, .5f, u));
            }, Ease.Linear).OnComplete(() =>
            {
                fx.Flung--;
                Drop();
                Give(pivot, world);
            });
        }

        /// <summary>Over it goes, lies there for a moment, and is gone in its own dust.</summary>
        void GoOver()
        {
            var body = Fig.Body;
            if (body == null) { Drop(); return; }
            bool boss = Of.Of.Boss;
            Sits(false);
            float tall = Tall;
            var art = Fig.ArtRoot;
            // As it stands right now: leaning, reared up and bigger. From there it goes over.
            var rest = art.localPosition;
            var grown = art.localScale;
            float lean = Mathf.DeltaAngle(0, art.localEulerAngles.z);
            // (Off her back she tips on, not all the way round over her feet: RoadFoeMother.cs.)
            if (lean < -90) lean += 360;
            float thick = body.sprite.bounds.size.x * .17f * Mathf.Abs(body.transform.lossyScale.x) / Mathf.Max(.01f, Mathf.Abs(Fig.transform.localScale.y) * Mathf.Abs(grown.x));
            float life = boss ? 1.9f : .95f, down = boss ? .52f : .36f;
            bool landed = false, dusted = false;
            Fig.Order -= 160;
            Anim.Float(0, 1, life, u =>
            {
                if (Fig == null || body == null) return;
                // Slow off its feet, then faster and faster, and one small bounce.
                float t = Mathf.Clamp01(u / down), fall = t * t * t, bounce = u > down ? Mathf.Sin(Mathf.Clamp01((u - down) / .16f) * Mathf.PI) * 6 : 0;
                float shake = boss && t < .5f ? Mathf.Sin(u * life * 70) * 3 * (1 - t * 2) : 0;
                art.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(lean, 84, fall) - bounce + shake);
                art.localPosition = Vector3.Lerp(rest, new Vector3(0, thick, 0), t);
                art.localScale = Vector3.Lerp(grown, Vector3.one, t);
                if (!landed && t >= 1)
                {
                    landed = true;
                    fx.Dust(Feet.x + Side * tall * .45f, Feet.y, boss ? 13 : 4);
                    if (boss) Sfx.Play("thud", .6f); else Sfx.Once("thud", .95f, .05f);
                    if (boss) GameRoot.I?.Kick(0, 14);
                }
                float gone = Smooth(.84f, 1, u);
                if (!dusted && gone > 0)
                {
                    dusted = true;
                    for (int i = 0; i < (boss ? 4 : 2); i++) fx.Dust(Feet.x + Side * tall * (.15f + .28f * i), Feet.y + 6 - 5 * (i % 2), boss ? 12 : 6);
                }
                art.localScale *= 1 - gone;
                foreach (var r in Fig.Renderers)
                {
                    if (r == null || r == round) continue;
                    MaskClimbScreen.CardOn(r, Feet.x, Feet.y, 0, 0);
                }
                Shade((1 - .8f * Smooth(0, down, u)) * (1 - gone));
            }, Ease.Linear).OnComplete(Drop);
        }

        public void Drop()
        {
            if (Fig != null)
            {
                // What sticks in it is not its own, and neither is the pivot its picture hangs on while it flies.
                fx.Unstick(this);
                Leave();
                Spill();
                stuck?.Clear();
                DropFull();
                DropTwo();
                DropHoop();
                Strip(false);
                var art = Fig.ArtRoot;
                if (art != null && art.parent != Fig.transform) art.SetParent(Fig.transform, false);
                Give(Fig, world);
            }
            if (shade != null) Give(shade, world);
            Fig = null;
            shade = null;
        }
    }
}
