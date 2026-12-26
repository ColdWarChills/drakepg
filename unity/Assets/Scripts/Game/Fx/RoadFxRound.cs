using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What the heroes do where they are attacked from all sides (2026-12-25; RoadRing.cs in the rules, RoadStageRound.cs the place). Every skill is the road's own
    // picture: what goes all around stands or runs in a circle round the three, what goes out to one side goes the way the hero faces. A thing that stands on
    // the deck is as deep in the picture as its foot (Design.Depth), so whoever stands before it hides it and the three are never behind their own effects.
    internal sealed partial class RoadFx
    {
        /// <summary>They are attacked from all sides.</summary>
        bool Around => fight.Around;
        /// <summary>The spot the three stand round there, stage px.</summary>
        static Vector2 Heart => RoadStage.Heart;

        /// <summary>The spot of the deck so many px from the middle of the three on that side (RoadUnit.Turn), stage px.</summary>
        static Vector2 Out(double far, double turn) => RoadStage.At(RoadFight.Start + System.Math.Cos(turn) * far, System.Math.Sin(turn) * far);

        /// <summary>That way on the screen, 1 long; and the angle a piece is turned by to point there (CutPiece.Turn).</summary>
        static Vector2 Toward(double turn) => new Vector2((float)System.Math.Cos(turn), (float)System.Math.Sin(turn) * RoadStage.Lean).normalized;

        /// <summary>In the picture right behind this hero and right before him.</summary>
        int Under(RoadHero h) => Around ? h.Order - 1 : Behind;
        int Fore(RoadHero h) => Around ? h.Order + 1 : Before;

        /// <summary>How flat a wave lies that runs out over the floor.</summary>
        float Low => Around ? PaperLight.Squash : .19f;

        /// <summary>The floor under somebody: on the road its middle line, there where he stands.</summary>
        Vector2 Under(RoadFoe f) => Around ? f.Feet : new Vector2(f.Heart.x, RoadStage.Floor);

        // --- How far a press reaches ---

        // Each hero's colour with a dark line round it, by the mask's number (made at the start, Paint).
        static Color[][] swept;
        static Color[][] Swept => swept ??= System.Array.ConvertAll(Dyed, two => Inks(Line, two[1], two[0]));

        /// <summary>At the press the deck shows what this block strikes: all around the three, a part of the ring, a lane; in the hero's colour, under everybody's feet and gone in half a
        /// second (2026-12-26, the designer's "really cool, but need better indications on what does what"). Never before the press.</summary>
        void Sweeps(RoadHero h, int size, double off)
        {
            var (how, far, wide) = fight.Swath(h.Of, size, off);
            if (how == RoadSwath.None || far <= RoadFight.Hold) return;
            const float rim = (float)RoadFight.Rim, from = (float)RoadFight.Hold - 24;
            float to = Mathf.Min((float)far, rim), life = .42f + .05f * Mathf.Min(size, 3);
            var at = Heart;
            if (how == RoadSwath.All) Swath(h.Of.Kind, at, to, life, 0, new Vector4(4, from, 0, 0));
            else if (how == RoadSwath.Arc) Swath(h.Of.Kind, at, to, life, TurnOf(h.Of.Turn), new Vector4((float)wide, from, 0, 0));
            else
            {
                var lane = new Vector4(4, 60, (float)wide, rim);
                Swath(h.Of.Kind, at, to, life, how == RoadSwath.Through ? 0 : TurnOf(h.Of.Turn), lane);
                if (how == RoadSwath.Through) Swath(h.Of.Kind, at, to, life, 180, lane);
            }
        }

        /// <summary>The same for what strikes round one spot of the deck.</summary>
        void Sweeps(int kind, Vector2 at, double far, float life = .46f)
        {
            if (Around && far > 0) Swath(kind, at, (float)far, life, 0, new Vector4(4, -20, 0, 0));
        }

        CutPiece Swath(int kind, Vector2 at, float far, float life, float turn, Vector4 more) =>
            Raise(PaperShape.Reach, at.x, at.y, far, Swept[kind], life, MaskClimbScreen.CutOrder + 1, 1, turn, 0, more, 0, 0, RoadStage.Lean, 3.5f);

        /// <summary>Water flies up where one climbs out of it or falls into it.</summary>
        public void Splash(float x, float y, int much)
        {
            Raise(PaperShape.Puff, x, y + 4, 16 + 5 * much, WaterInk, .26f + .02f * much, Design.Depth(y) + 2);
            Shed(x, y - 8, much, 40, 300 + 30 * much, Drops, Form.Spark, .8f);
        }
        static readonly Color[] WaterInk = Inks(Line, 0x3f7f86, 0x86bfb4, 0xdcefd8);
        static readonly long[] Drops = { 0xdcefd8, 0x9fd0c4, 0x6fb0ae };

        // --- Stone: the wall stands all around the three ---

        /// <summary>px from the middle to the wall; the side the last blow on it came from.</summary>
        const float WallOut = 150;
        double wallTurn;

        /// <summary>A Stone's block, one, two or three joined: the deck breaks up in a circle.</summary>
        void StoneRound(int size, bool great)
        {
            int big = Mathf.Min(3, size);
            Shock(Heart, Stone, big);
            int n = 5 + big;
            for (int i = 0; i < n; i++)
            {
                double a = (i + .5) * 2 * System.Math.PI / n;
                var at = Out(WallOut + 34, a);
                Dust(at.x, at.y + 8, 2 + 2 * big);
                Shed(at.x, at.y - 16, great ? 2 : 1, 200 + 60 * big, 380 + 80 * big, i % 2 == 0 ? Rubble : clods, Form.Chip, great ? 1.3f : 1);
            }
        }

        /// <summary>Before the three it is low, behind them it stands high: nobody is hidden by it.</summary>
        void RaiseRound()
        {
            bool great = wallOf >= RoadFight.Round;
            int n = great ? 13 : 7 + 2 * wallOf;
            float most = great ? 196 : 104 + 26 * wallOf;
            for (int i = 0; i < n; i++)
            {
                // One right behind them, then round to the front on both sides.
                double a = -System.Math.PI / 2 + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 2 * System.Math.PI / n;
                float near = .5f + .5f * (float)System.Math.Sin(a);
                var at = Out(WallOut + (i % 2 == 0 ? 0 : 7), a);
                var p = Raise(PaperShape.Rocks, at.x, at.y + 6, Mathf.Lerp(most, Mathf.Min(74, most * .55f), Mathf.Pow(near, .8f)), Stones, 1, Design.Depth(at.y) + 2, near > .7f ? 4 : 3, wait: .009f * i, more: new Vector4(great ? 1 : 0, 0), up: .05f);
                p.Held = true;
                wall.Add((p, at));
            }
        }

        void StepWallRound(float dt)
        {
            bool stands = fight.Wall > 0 && fight.Front != null;
            if (stands && wall.Count > 0 && fight.WallSize > wallOf) Sink(.06f);
            if (stands && wall.Count == 0)
            {
                wallAt = Heart.x;
                wallOf = fight.WallSize;
                RaiseRound();
            }
            if (wall.Count == 0) { jolt = give = 0; return; }
            jolt = Mathf.Max(0, jolt - dt * 6);
            bool trembles = wallOf >= RoadFight.Round && fight.Wall < .5;
            give = Mathf.Lerp(trembles ? 0 : -13 * jolt * Mathf.Cos(jolt * 9), give, Mathf.Exp(-dt * 70));
            // Where the blow fell it gives way, on the other side it stands.
            var way = Toward(wallTurn);
            float shake = trembles ? Mathf.Sin(time * 70) * 3 : 0;
            foreach (var (p, at) in wall)
            {
                float on = Mathf.Clamp01(Vector2.Dot((at - Heart).normalized, way) * 1.6f - .3f);
                p.At = new Vector2(at.x + way.x * give * on + shake, at.y + 6 + way.y * give * on);
            }
            if (stands) return;
            bool great = wallOf >= RoadFight.Round;
            Sink(great ? .22f : .16f);
            if (great) { Crumbs(14, WallOut + 10, 1.4f); Sfx.Play("shatter", .9f); }
        }

        /// <summary>Pieces of the wall fly from all of it.</summary>
        void Crumbs(int n, float far, float big)
        {
            for (int i = 0; i < n; i++)
            {
                var at = Out(far, (i + Random.Range(-.3f, .3f)) * 2 * System.Math.PI / n);
                Shed(at.x, at.y - 50, 1, 180, 330, Rubble, Form.Chip, big);
            }
        }

        /// <summary>A blow breaks on it, on the side it came from.</summary>
        void StoppedRound(RoadFoe by, bool heavy)
        {
            if (by != null) wallTurn = by.Of.Turn;
            jolt = heavy ? 1 : Mathf.Max(jolt, .35f);
            var at = Out(WallOut + (heavy ? 34 : 16), wallTurn);
            Mark(Stone, at.x + Random.Range(-8f, 8f), at.y - Random.Range(40f, 78f), heavy ? 104 : 46, heavy ? .3f : .2f, Before);
        }

        /// <summary>The heavy blow falls: on the wall where the striker stands, or the deck breaks up under all three.</summary>
        void SmashRound(RoadFoe f, bool stopped)
        {
            if (f != null) wallTurn = f.Of.Turn;
            var way = Toward(wallTurn);
            var at = Out(WallOut + 20, wallTurn);
            Shock(at, Fire, 1);
            Dust(at.x, at.y, 7);
            Sfx.Play("quake", 1.1f);
            GameRoot.I.Kick((stopped ? 5 : -7) * way.x, (stopped ? 5 : -7) * way.y + 3);
            if (stopped) { Shed(at.x, at.y - 70, 4, 220, 380, Rubble, Form.Chip); return; }
            Shed(at.x, at.y - 10, 7, 60, 520, clods, Form.Chip);
            Lay(PaperShape.Torn, Heart + new Vector2(0, 6), 400, Riven, .7f, 17, up: .06f, down: .4f);
            Lay(PaperShape.Torn, Heart + new Vector2(0, 2), 330, Riven, .7f, 13, 74, .06f, .4f);
        }

        // --- Fire's round block: the sun comes down over the three, and all of them burn but these ---

        void SunkRound()
        {
            Lay(PaperShape.Scorch, Heart, 430, Burnt, 1.4f, up: .1f, down: .6f);
            // It goes off behind them, and once more in the sky over them.
            Raise(PaperShape.Blast, Heart.x, Heart.y - 190, 380, FireInk, .55f, Design.Depth(Heart.y - 60) - 40, 17, Random.Range(-30f, 30f), more: new Vector4(.12f, .56f), up: .04f, down: 0);
            for (int ring = 0, n = 0; ring < 2; ring++)
            {
                int many = ring == 0 ? 9 : 13;
                for (int i = 0; i < many; i++, n++)
                {
                    var at = Out(ring == 0 ? 235 : 400, (i + .5 * ring + Random.Range(-.15f, .15f)) * 2 * System.Math.PI / many);
                    FlameAt(at + new Vector2(0, 4), Random.Range(96f, 150f), .03f + .07f * ring, .72f);
                }
            }
            Shock(Heart, Fire, 3);
            for (int i = 0; i < 10; i++)
            {
                var at = Out(180, i * .2 * System.Math.PI);
                Shed(at.x, at.y - 40, 2, 380, 640, Embers, Form.Spark, 1.3f);
            }
            Sfx.Play("explode", .7f);
            GameRoot.I.Kick(0, 14);
        }

        // --- Ram: his run goes the way he faces, his herd comes in again on the other side ---

        /// <summary>The herd runs on both sides of him, over the whole breadth of its way.</summary>
        static float HerdAt(int i) => RoadStage.Floor + Herds[i].y * 74;

        // --- Thorn and Frost: out of the deck in circles ---

        void RootsRound(int size)
        {
            bool own = size >= RoadFight.Round;
            int big = Mathf.Min(size, 3), arms = 7 + big + (own ? 3 : 0), n = 0;
            float from = (float)RoadFight.Hold + 40, far = Mathf.Min(560, (float)(RoadFight.Hold + RoadFight.Far(Thorn, size)));
            float step = Mathf.Max(own ? 118 : 84, (far - from) / 3.6f), first = Random.Range(0, 1f);
            for (int arm = 0; arm < arms; arm++)
            {
                double a = (arm + first) * 2 * System.Math.PI / arms;
                // What breaks open on the deck before the thorns come out of it.
                if (arm % 2 == 0 || big > 1) Lay(PaperShape.Torn, Out((from + far) * .5f, a), far - from + 60, Rooted, .7f + .15f * big, 6 + big, TurnOf(a), .10f, .4f);
                float r = from + (arm % 2) * step * .45f;
                for (int i = 0; r <= far + 8; i++, r += step, n++)
                {
                    var at = Out(r + Random.Range(-8f, 8f), a + Random.Range(-.05f, .05f));
                    Raise(own ? PaperShape.Bramble : PaperShape.Horns, at.x, at.y + 8, (own ? 140 : 70 + 20 * big) * Random.Range(.85f, 1.12f), Thorns, .5f + .13f * big + (own ? .4f : 0),
                        Design.Depth(at.y) + 3, own ? 5 : 3 + big / 2, wait: .045f * i, up: .11f, down: .24f);
                }
            }
            Glow(Heart, Light(Thorn), .8f + .25f * big, 300 + 130 * big, .45f + .1f * big, 80);
            for (int i = 0; i < 3 + 2 * big; i++)
            {
                var at = Out(from + 40, i * 2 * System.Math.PI / (3 + 2 * big));
                Shed(at.x, at.y - 30, 1, 160, 460, Leaves, Form.Leaf);
            }
            Sfx.Play("rip", 1.2f - .12f * big);
            GameRoot.I.Kick(0, 2 + 2 * big);
        }

        void WinterRound(int size)
        {
            bool own = size >= RoadFight.Round;
            int big = Mathf.Min(size, 3), n = 0;
            float from = (float)RoadFight.Hold + 46, far = Mathf.Min(own ? 640 : 540, (float)(RoadFight.Hold + RoadFight.Far(Frost, size)));
            Lay(PaperShape.Patch, Heart + new Vector2(0, 2), far * .82f, Frozen, .7f + .2f * big, 19, up: .16f, down: .45f);
            for (float r = from; r <= far + 6 && n < 40; r += 122)
            {
                int many = Mathf.RoundToInt(5 + r / 62);
                float first = Random.Range(0, 1f);
                for (int i = 0; i < many; i++, n++)
                {
                    var at = Out(r + Random.Range(-14f, 14f), (i + first + Random.Range(-.2f, .2f)) * 2 * System.Math.PI / many);
                    Raise(PaperShape.Spikes, at.x, at.y + 8, (46 + 11 * big + (own ? 26 : 0)) * Random.Range(.8f, 1.15f), Ices, .6f + .2f * big, Design.Depth(at.y) + 3, 3 + n % 2, wait: (r - from) * .00035f, up: .11f, down: .3f, line: 3.4f);
                }
            }
            Glow(Heart, Light(Frost), .9f + .25f * big, 320 + 130 * big, .5f + .1f * big, 90);
            Sfx.Play("freeze", 1.25f - .13f * big);
            GameRoot.I.Kick(0, 1 + big);
        }

        /// <summary>The angle of a cut in the deck that runs out to this side (CutPiece.Turn: in the plane of the floor, y up).</summary>
        static float TurnOf(double turn) => -(float)turn * Mathf.Rad2Deg;
    }
}
