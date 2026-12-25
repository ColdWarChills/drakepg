using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // Stone's frying pan on the road (2026-12-26, the designer's "a few more funny weapons"; its rules: Rules/RoadPan.cs, those it tosses: RoadFoePan.cs). The wall
    // is a huge pan: down it comes from over the picture onto its rim, rings when a blow meets it, goes up again when its time is over, and flies off turning when
    // a blow was too much for it. Attacked from all sides the wall stays the ring of rocks. Its picture is a file (road_pan); without it the rocks stand there too.
    internal sealed partial class RoadFx
    {
        /// <summary>The picture: its size, and the spot of it that stands on the road, px of it; two of them are one of the stage.</summary>
        const float PanWide = 364, PanTall = 616, PanFootX = 169, PanFootY = 613;
        /// <summary>Seconds it takes down and up; how far from the edge of the one in front it stands.</summary>
        const float PanFalls = .09f, PanGoes = .22f, PanOff = 42;
        /// <summary>How big it is for one, two and three joined.</summary>
        static readonly float[] PanBig = { .82f, 1, 1.15f };
        static readonly long[] PanBits = { 0xdfeaf2, 0x8fa9c9, 0xffe6a8 };
        static readonly Color[] SteamInk = Inks(0xb9c6d6, 0xdfe8ef, 0xf4f8fb, 0xffffff);

        sealed class Pan
        {
            public SpriteRenderer R, Shade;
            public int Size;
            public float T, Big, X;
            public MaskClimbScreen.Spring Grow, Ring, Squash;
            public bool Down, Flung;
            /// <summary>Seconds since it was let go (less than 0: it stands), and its way when it is flung.</summary>
            public float Gone = -1, Turn;
            public Vector2 P, V;
        }
        Pan pan;
        /// <summary>It is drawn once behind the black (First).</summary>
        SpriteRenderer firstPan;
        /// <summary>Those on their way up or away.</summary>
        readonly List<Pan> pansGone = new List<Pan>(4);
        readonly Stack<Pan> pansReady = new Stack<Pan>(4);
        float rang = -9;

        static Sprite panArt;
        /// <summary>The huge pan, its pivot where it stands on the road; null: there is no such picture.</summary>
        static Sprite PanArt()
        {
            if (panArt != null) return panArt;
            if (!Art.Has("road_pan") || !(Art.Get("road_pan") is Sprite art)) return null;
            var r = art.textureRect;
            panArt = Sprite.Create(art.texture, r, new Vector2(PanFootX / PanWide, 1 - PanFootY / PanTall), r.width / (PanWide * .5f) * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            panArt.hideFlags = HideFlags.DontSave;
            return panArt;
        }

        /// <summary>Stone goes with the pan.</summary>
        bool Fries
        {
            get
            {
                foreach (var h in fight.Heroes) if (h.Kind == Stone) return h.Arm == 2;
                return false;
            }
        }

        /// <summary>The wall of so many joined is the pan here, not rocks.</summary>
        bool IsPan(int size) => size < RoadFight.Round && !Around && Fries && PanArt() != null;

        /// <summary>What flies off the wall when it is struck.</summary>
        long[] Crumbles => pan != null ? PanBits : Rubble;

        void AheadPan()
        {
            if (!Fries || PanArt() == null) return;
            while (snips.Count < 4) Stow(NewSnip());
            while (pansReady.Count < 4) pansReady.Push(new Pan());
        }

        /// <summary>He tosses it: the pan in his hand goes up, and whoever is in reach with it (RoadPose, StepPan).</summary>
        void Tosses(int size)
        {
            Sfx.Play("flip", 1.12f - .08f * size);
            if (PanArt() == null) MaskClimbScreen.BlowSound(Stone, size == 3);
        }

        /// <summary>So many small ones go up off the road before the wall.</summary>
        public void Toss(int size, int many)
        {
            if (many <= 0) return;
            // What throws them up, under them: it is gone before they come down.
            void Up(Vector2 at, float wide, float turn)
            {
                var brow = Raise(PaperShape.Brow, at.x, at.y, wide, SteelInk, .20f, Over - 8, turn: turn, up: .02f, down: .10f);
                brow.Move = (p, dt) => p.At -= new Vector2(0, 620 * dt * (1 - p.U));
            }
            float reach = 66 + 22 * size;
            if (!Around)
            {
                Up(new Vector2(wallAt + 60 + reach * .6f, RoadStage.Floor - 34), reach, 90);
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                var at = Out(WallOut + 70, (i + .5) * System.Math.PI / 2);
                Up(at - new Vector2(0, 26), 74, 90);
            }
        }

        /// <summary>The pan as it stands this moment. True: it is the wall now, no rocks (StepWall).</summary>
        bool StandPan(bool stands, float line, float dt)
        {
            if (!stands || !IsPan(fight.WallSize))
            {
                if (pan != null) LetGo(false);
                return false;
            }
            // The great wall stands already: that one stays.
            if (wall.Count > 0) return false;
            if (pan == null)
            {
                wallAt = line;
                wallOf = fight.WallSize;
                jolt = give = 0;
                pan = pansReady.Count > 0 ? pansReady.Pop() : new Pan();
                pan.R = Put(PanArt(), Behind + 2);
                pan.R.enabled = false;
                pan.Shade = RoadFoe.TakeShade(world);
                pan.Size = wallOf;
                pan.T = 0;
                pan.Big = PanBig[wallOf - 1];
                pan.Grow = pan.Ring = pan.Squash = default;
                pan.Down = pan.Flung = false;
                pan.Gone = -1;
                pan.Turn = 0;
            }
            else if (fight.WallSize > wallOf)
            {
                // One more joins it while it stands: it is as big as both together, in a tenth of a second.
                wallOf = fight.WallSize;
                pan.Grow.Offset += PanBig[pan.Size - 1] - PanBig[wallOf - 1];
                pan.Size = wallOf;
                pan.Squash.Speed -= 5;
                Dust(wallAt + PanOff + 60, RoadStage.Floor + 8, 3 + wallOf);
                Sfx.Once("clang", 1.16f - .1f * wallOf, .05f);
            }
            wallAt = Mathf.Lerp(line, wallAt, Mathf.Exp(-dt * 12));
            pan.X = wallAt + PanOff + 8 * pan.Size;
            return true;
        }

        /// <summary>Its time is over and up it goes, or a blow was too much for it (`flung`) and it flies away.</summary>
        void LetGo(bool flung)
        {
            var p = pan;
            pan = null;
            if (p == null) return;
            p.Gone = 0;
            p.Flung = flung;
            p.P = new Vector2(p.X, RoadStage.Floor + 4);
            // About its middle, or its handle would sweep through the road.
            p.V = new Vector2(Random.Range(420f, 560f), -Random.Range(1150f, 1300f));
            pansGone.Add(p);
        }

        void StepPan(float dt)
        {
            if (pan != null) Shows(pan, dt);
            for (int i = pansGone.Count - 1; i >= 0; i--)
            {
                var p = pansGone[i];
                p.Gone += dt;
                if (p.Gone < (p.Flung ? 1.05f : PanGoes)) { Shows(p, dt); continue; }
                pansGone.RemoveAt(i);
                Stow(p.R);
                if (p.Shade != null) RoadFoe.Give(p.Shade, world);
                p.R = p.Shade = null;
                pansReady.Push(p);
            }
        }

        void Shows(Pan p, float dt)
        {
            if (p.R == null) return;
            p.T += dt;
            p.Big = PanBig[p.Size - 1] + p.Grow.Step(dt, 0, 34, .5f);
            // From over the picture: in five pictures it is there.
            float drop = RoadStage.Floor - Mathf.Min(RoadStage.Floor - 620, Sky != null ? Sky() : -300), u = Mathf.Clamp01(p.T / PanFalls), over = drop * (1 - u * u);
            if (!p.Down && u >= 1)
            {
                p.Down = true;
                Lands(p);
            }
            float squash = p.Squash.Step(dt, 0, 38, .34f), ring = p.Ring.Step(dt, 0, 42, .15f), turn = ring, size = p.Big;
            var at = new Vector2(p.X, RoadStage.Floor + 4 - over);
            if (p.Gone >= 0 && !p.Flung)
            {
                // Down on its rim once more, and up.
                float g = p.Gone / PanGoes;
                at.y -= drop * 1.25f * g * g * g;
                squash += .10f * Mathf.Sin(Mathf.Clamp01(g * 3) * Mathf.PI);
            }
            else if (p.Flung)
            {
                p.V.y += 1500 * dt;
                p.P += p.V * dt;
                p.Turn -= 640 * dt;
                turn += p.Turn;
                size *= 1 - MaskClimbScreen.Smooth(.72f, 1.05f, p.Gone);
                float half = PanTall * .22f * p.Big, rad = turn * Mathf.Deg2Rad;
                // (`P` is its foot as it stood; it turns about the middle of the bowl.)
                at = p.P - new Vector2(0, half) + new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * half;
            }
            Set(p.R, at, turn, size * (1 + .55f * squash), size * (1 - squash));
            p.R.sortingOrder = Behind + (p.Flung ? 3 : 2);
            p.R.enabled = true;
            float lift = RoadStage.Floor + 4 - at.y;
            RoadHero.Oval(p.Shade, at.x, RoadStage.Floor + 6, PanWide * .5f * p.Big, Mathf.Max(0, lift), p.Flung ? 1 - Mathf.Clamp01(p.Gone * 3) : 1 - .6f * Mathf.Clamp01(lift / 400));
        }

        /// <summary>There it stands, on its rim.</summary>
        void Lands(Pan p)
        {
            int size = p.Size;
            var at = new Vector2(p.X, RoadStage.Floor);
            p.Squash.Speed += 4.5f + size;
            p.Ring.Speed += (size % 2 == 0 ? -1 : 1) * 60;
            Shock(at, Stone, size);
            Dust(at.x + 62, at.y + 10, 3 + 2 * size);
            Dust(at.x - 58, at.y + 8, 2 + size);
            Sfx.Play("clang", 1.1f - .1f * size);
            GameRoot.I.Kick(size, 2 + 2 * size);
        }

        /// <summary>A blow meets it, and it rings: it shakes and calms within half a second, two short arcs beside it.</summary>
        void Rings(bool heavy)
        {
            Sfx.Once("gong", heavy ? .82f : Random.Range(1.25f, 1.4f), heavy ? .05f : .16f);
            // (Struck in the very picture it was called for, it is not to be seen yet.)
            if (pan == null) return;
            pan.Ring.Speed = Mathf.Clamp(pan.Ring.Speed - (heavy ? 230 : 80), -240, 240);
            if (!heavy && time - rang < .14f) return;
            rang = time;
            float half = PanWide * .25f * pan.Big, high = RoadStage.Floor - 92 * pan.Big;
            for (int way = -1; way <= 1; way += 2)
                for (int i = 0; i < (heavy ? 2 : 1); i++)
                {
                    int side = way;
                    var arc = Raise(PaperShape.Brow, pan.X + way * (half + 24 + 20 * i), high, (heavy ? 32 : 24) + 11 * i, SteelInk, .20f + .05f * i, way < 0 ? Behind + 1 : Behind + 3, turn: way < 0 ? 180 : 0,
                        wait: .05f * i, up: .02f, down: .10f);
                    arc.Move = (p, dt) => p.At += new Vector2(150 * side * dt, 0);
                }
        }

        /// <summary>It has held all it could.</summary>
        void Bursts()
        {
            Dust(pan.X + 20, RoadStage.Floor + 8, 5 + 2 * pan.Size);
            Shed(pan.X, RoadStage.Floor - 110, 6, 200, 420, PanBits, Form.Spark);
            LetGo(true);
            Sfx.Play("gong", 1.15f);
            Sfx.Play("clang", .8f);
        }

        // --- Those it has tossed ---

        /// <summary>One more comes down flat, in the pile as the so many-th from below (less than 0: in none): each splats a little higher.</summary>
        public void Splat(RoadFoe f, int place)
        {
            var at = f.Heart;
            Sfx.Once("splat", .84f + .055f * Mathf.Max(0, place), .02f);
            // Two crumbs to the sides, none of it over the pile.
            Shed(at.x, at.y + 6, 2, 170, 240, Skins[Mathf.Clamp(f.Of.Kind, 0, Skins.Length - 1)], Form.Lump, .55f, Mathf.Max(0, f.Feet.y - at.y));
            if (place == 0) Sfx.Once("sizzle", Random.Range(.95f, 1.05f), .3f);
            if (place < 0) Dust(at.x, f.Feet.y, 3);
            else GameRoot.I.Kick(0, 1.2f);
        }

        /// <summary>A small cloud of steam goes up from over the topmost one.</summary>
        public void Steam(Vector2 top)
        {
            float to = Random.Range(-16f, 16f);
            var p = Raise(PaperShape.Puff, top.x + Random.Range(-22f, 22f), top.y - 12, Random.Range(9f, 13f), SteamInk, .55f, Over - 9, up: .12f, down: .3f, line: 2);
            p.Move = (q, dt) => q.At += new Vector2(to, -74) * dt;
        }
    }
}
