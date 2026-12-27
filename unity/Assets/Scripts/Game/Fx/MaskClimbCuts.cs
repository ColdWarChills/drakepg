using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What the masks do to the paper (2026-12-22, docs/PLANS.md "The paper light box"). Each mask has one verb: the hawk
    // cuts, the fox burns, the skull punches, Thorn grows out of a slit, Storm tears, Frost snips and folds, Stone stacks,
    // Shell fans, Ram creases, Fang claws. One block marks only the one it struck; two work the floor under it and light
    // comes up through it; three light the whole stage: a wave through every sheet and the mask's light running out under
    // them. The shapes are PaperStack.cs, the light and the waves PaperLight.cs. Drawing only, on the fight's own time.
    public sealed partial class MaskClimbScreen
    {
        PaperStack cuts;
        /// <summary>Holes in the floor lie over the shadows, so their light shows.</summary>
        internal const int CutOrder = -4100;

        // --- Colours: each mask's five sheets, the outermost first; how much of the place's light the pile takes ---

        static readonly long[][] Reams =
        {
            new long[] { 0x123a5e, 0x1f84bd, 0x4fd6ff, 0xb9f4ff, 0xffffff },
            new long[] { 0x6e1220, 0xc92a1e, 0xf5631b, 0xffab2e, 0xffec9a },
            new long[] { 0x2a1452, 0x5a2fb2, 0x9060f2, 0xcbaeff, 0xf8f1ff },
            new long[] { 0x163818, 0x2f7d2d, 0x62bd4c, 0xabe576, 0xeaffbc },
            new long[] { 0x6b3606, 0xe0850e, 0xffc52e, 0xfff08c, 0xffffff },
            new long[] { 0x2b5698, 0x6fb7e6, 0xc3e9fc, 0xffffff, 0xe2f6ff },
            new long[] { 0x3b2c23, 0x86705a, 0xbba283, 0xe6d3ac, 0xfff4da },
            new long[] { 0x0f3b31, 0x1f806b, 0x48c7a5, 0xaaf2d8, 0xeffff8 },
            new long[] { 0x4b150c, 0xab3c1f, 0xea6a3b, 0xffb485, 0xfff2dc },
            new long[] { 0x17273f, 0x42709f, 0x93bce9, 0xdcebfb, 0xffffff }
        };
        static readonly long[] Lights = { 0x54dcff, 0xff7a26, 0x9a68ff, 0xa4f060, 0xffe04a, 0xbfeeff, 0xffcf8a, 0x5af0c8, 0xff8a50, 0xa8d0ff, 0xff62b0, 0x36e6bc, 0xd25aff, 0x7f97ff };
        // Things cut out of card have the pale border every figure has.
        internal static readonly long[] ThornCard = { 0xf3efd0, 0x2c7430, 0x86d65f }, CrystalCard = { 0xffffff, 0x5ea9de, 0xbde5fb, 0xf6fdff },
            SlabCard = { 0xf6ead3, 0x86705a, 0xe0caa0, 0x3b2c23 }, FanCard = { 0xf4fff8, 0x1c7a66, 0x63dcb8, 0xe2fff4 },
            GhostCard = { 0xf8f1ff, 0x3a1c78, 0xb596ff, 0xe0d0ff };
        static readonly Dictionary<long, Color[]> reams = new Dictionary<long, Color[]>();

        internal static Color Light(int kind) => Design.Hex(Lights[Mathf.Clamp(kind, 0, Lights.Length - 1)]);

        internal static Color[] Ream(int kind)
        {
            if (reams.TryGetValue(-1 - kind, out var had)) return had;
            // Fire and storm burn by themselves, the rest take a little of the place's light.
            return reams[-1 - kind] = Sheets(Reams[kind], kind == Fire || kind == Storm ? 0 : .35f);
        }

        internal static Color[] Sheets(long[] hex, float lit)
        {
            var c = new Color[hex.Length];
            for (int i = 0; i < c.Length; i++) c[i] = Design.Hex(hex[i]);
            c[0].a = lit;
            return c;
        }

        /// <summary>Five sheets of any one colour, dark outside, pale inside.</summary>
        internal static Color[] PaperOf(long color)
        {
            if (reams.TryGetValue(color, out var had)) return had;
            Color c = Design.Hex(color), deep = Color.Lerp(c, Design.Hex(0x1c1030), .62f);
            var r = new[] { deep, Color.Lerp(c, deep, .45f), c, Color.Lerp(c, Color.white, .5f), Color.Lerp(c, Color.white, .88f) };
            r[0].a = .2f;
            return reams[color] = r;
        }

        internal static Color[] Card(long[] hex)
        {
            long key = -100 - hex[1];
            return reams.TryGetValue(key, out var had) ? had : reams[key] = Sheets(hex, 1);
        }

        // A hole's sheets: its cut edge, and the two under the floor, tinted by what shines through them.
        Color[] Under3(int kind)
        {
            Color light = Light(kind);
            return new[] { Design.Hex(place.Edge), Color.Lerp(Design.Hex(place.Sheets[4]), light, .45f), Color.Lerp(Design.Hex(place.Sheets[6]), light, .30f) };
        }

        // --- Putting a piece on the stage ---

        /// <summary>A stack that stands up: (x, y) is its middle, or its foot for a flame, a thorn, a crystal, a slab, a fan.</summary>
        CutPiece Raise(PaperShape shape, float x, float y, float size, Color[] inks, float life, int order, float count = 9, float turn = 0,
            float wait = 0, float thick = 3, Vector4 more = default, float up = .06f, float down = .2f, float flat = 1, float glow = 0) =>
            cuts.Add(new CutPiece
            {
                Shape = shape, At = new Vector2(x, y), Size = size, Count = count, Turn = turn, Life = life, Wait = wait, Up = up, Down = down,
                Inks = inks, Sheets = inks.Length, Thick = thick, More = more, Order = order, Flat = flat,
                Glow = new Color(inks[Mathf.Min(2, inks.Length - 1)].r, inks[Mathf.Min(2, inks.Length - 1)].g, inks[Mathf.Min(2, inks.Length - 1)].b, glow)
            });

        /// <summary>A hole cut into the floor at a spot on it, the mask's light coming up through it.</summary>
        CutPiece CutIn(PaperShape shape, Vector2 at, float size, int kind, float life, float count = 6, float turn = 0, float wait = 0,
            float power = 1, Vector4 more = default, int sheets = 3, float up = .07f, float down = .3f, float thick = 4)
        {
            var light = Light(kind);
            light.a = power;
            return cuts.Add(new CutPiece
            {
                Shape = shape, At = at, Size = size, Count = count, Turn = turn, Life = life, Wait = wait, Up = up, Down = down, Inks = Under3(kind),
                Sheets = sheets, Thick = thick, More = more, Order = CutOrder, Flat = PaperLight.Squash, Glow = light
            });
        }

        /// <summary>A way on the screen as an angle in the floor's own plane.</summary>
        internal static float FloorTurn(Vector2 way) => Mathf.Atan2(-way.y / PaperLight.Squash, way.x) * Mathf.Rad2Deg;

        /// <summary>The spot `far` px from `at` on the floor, `angle` in radians round it.</summary>
        static Vector2 Round(Vector2 at, float angle, float far) => at + new Vector2(Mathf.Cos(angle) * far, Mathf.Sin(angle) * far * PaperLight.Squash);

        void FlameAt(Vector2 at, float high, float wait, float life) =>
            Raise(PaperShape.Flame, at.x, at.y, high, Ream(Fire), life, Design.Depth(at.y) + 2, wait: wait, thick: 2.6f, up: .09f, down: life * .5f);

        // --- What a blow does: one, two and three blocks ---

        /// <summary>Two blocks: the floor under the blow gives and a ring runs a little way.</summary>
        void FloorGives(Vector2 at, int kind, float deep = 1.5f)
        {
            PaperLight.Press(at, -deep, 125, .55f);
            PaperLight.Ripple(at, 1, 340, 62, .62f, 30);
            PaperLight.Flash(at, Light(kind), 1, 270, .5f, 70);
        }

        /// <summary>Three blocks: the whole stage moves, and the mask's light runs out under every sheet.</summary>
        void StageLights(Vector2 at, int kind, float high = 2.3f)
        {
            PaperLight.Press(at, -2.4f, 210, .8f);
            PaperLight.Ripple(at, high, 1300, 135, 1.1f, 50);
            PaperLight.Ripple(at, high * .5f, 900, 90, .95f, 20, .14f);
            PaperLight.RunOut(at, Light(kind), 1.15f, 1500, 300, 1, 40);
            PaperLight.Flash(at, Light(kind), 1.55f, 560, .8f, 90);
        }

        void PaperBlow(int kind, float x, float y, int size)
        {
            if (cuts == null) return;
            var at = new Vector2(x, hitFloor);
            float turn = FloorTurn(hitOut);
            int over = Fx.OrderFx + 2;
            bool big = size >= 3;
            if (size <= 1)
            {
                PaperLight.Flash(at, Light(kind), .5f, 150, .26f, 70);
                PaperLight.Ripple(at, .4f, 120, 34, .38f, 10);
            }
            else if (!big) FloorGives(at, kind, kind == Stone || kind == Ram ? 2.4f : 1.5f);
            if (size > 1)
            {
                BlowSound(kind, big);
                Shed(x, y, big ? 14 : 7, 400, 640, BitsOf(kind));
            }
            switch (kind)
            {
                case Bow:
                    if (size <= 1)
                    {
                        Raise(PaperShape.Star, x, y, 70, Ream(Bow), .28f, over, turn: Random.Range(-14f, 14f), thick: 2.4f);
                        CutIn(PaperShape.Slit, at, 130, Bow, .6f, 6, turn, sheets: 1);
                        break;
                    }
                    if (!big)
                    {
                        Raise(PaperShape.Star, x, y, 104, Ream(Bow), .3f, over, turn: Random.Range(-14f, 14f), thick: 3);
                        SkyDart(x - 30, .02f, false, hitFloor);
                        SkyDart(x + 32, .08f, false, hitFloor + 10);
                        break;
                    }
                    int darts = 0;
                    foreach (var e in OnHitRoad(5))
                    {
                        var under = FloorOf(e);
                        SkyDart(under.x + Random.Range(-12f, 12f), darts++ * .045f, true, under.y);
                    }
                    for (; darts < 3; darts++) SkyDart(x + (darts - 1) * 70, darts * .045f, true, hitFloor + (darts - 1) * 12);
                    var mid = PackMiddle(at);
                    Raise(PaperShape.Star, x, y, 170, Ream(Bow), .34f, over, turn: Random.Range(-10f, 10f), thick: 4);
                    CutIn(PaperShape.Wings, mid, 330, Bow, 1.15f, up: .22f, down: .4f, thick: 5);
                    StageLights(mid, Bow);
                    break;

                case Fire:
                {
                    float hole = size <= 1 ? 24 : big ? 108 : 56;
                    CutIn(PaperShape.Burn, at, hole, Fire, size <= 1 ? .85f : big ? 1.6f : 1.15f, sheets: size <= 1 ? 2 : 3, up: .12f, down: size <= 1 ? .35f : .55f, thick: big ? 6 : 4);
                    Raise(PaperShape.Burst, x, y, size <= 1 ? 66 : big ? 220 : 124, Ream(Fire), size <= 1 ? .34f : big ? .52f : .42f, over, size <= 1 ? 9 : big ? 16 : 12,
                        Random.Range(0, 60f), thick: big ? 5 : 3.2f, more: new Vector4(0, .60f), glow: .8f);
                    if (big) Raise(PaperShape.Burst, x, y, 112, Ream(Fire), .40f, over + 1, 9, wait: .06f, thick: 4, more: new Vector4(0, .55f));
                    int flames = size <= 1 ? 1 : big ? 8 : 4;
                    float a0 = Random.Range(0, 6.28f);
                    for (int i = 0; i < flames; i++)
                        FlameAt(size <= 1 ? at : Round(at, a0 + (i + Random.Range(-.2f, .2f)) * Mathf.PI * 2 / flames, hole * 1.02f),
                            (size <= 1 ? 52 : big ? 122 : 82) * Random.Range(.72f, 1.16f), i % 3 * .035f, size <= 1 ? .46f : big ? .95f : .72f);
                    if (big) StageLights(at, Fire);
                    break;
                }

                case Dead:
                    if (size <= 1)
                    {
                        Raise(PaperShape.Burst, x, y, 50, Ream(Dead), .32f, over, 8, Random.Range(0, 60f), more: new Vector4(1, .42f), thick: 2.6f);
                        CutIn(PaperShape.Dots, at, 54, Dead, .75f, 9, sheets: 1, up: .16f);
                        break;
                    }
                    if (big) at = PackMiddle(at);
                    CutIn(PaperShape.Lace, at, big ? 270 : 128, Dead, big ? 1.5f : 1.05f, up: big ? .34f : .22f, down: .4f, more: new Vector4(big ? 1 : 0, 0), thick: big ? 4 : 3, power: .95f);
                    Raise(PaperShape.Burst, x, y, big ? 150 : 96, Ream(Dead), big ? .44f : .36f, over, big ? 13 : 10, Random.Range(0, 60f), more: new Vector4(1, .40f), thick: big ? 4 : 3);
                    Shafts(at, big ? 270 : 128, big ? 330 : 190, Dead, big ? 1.2f : .8f);
                    foreach (var e in OnHitRoad(big ? 5 : 2))
                    {
                        var under = FloorOf(e);
                        GhostUp(under.x + Random.Range(-24f, 24f), under.y - 40, Random.Range(.05f, .2f), big ? 62 : 52);
                    }
                    for (int i = 0; i < (big ? 3 : 1); i++) { var p = Round(at, Random.Range(0, 6.28f), big ? 170 : 80); GhostUp(p.x, p.y, Random.Range(.1f, .35f), 50); }
                    if (big) StageLights(at, Dead);
                    break;

                case Thorn:
                    if (size <= 1)
                    {
                        CutIn(PaperShape.Slit, at, 110, Thorn, .7f, 6, turn, sheets: 1);
                        ThornsAt(at + new Vector2(0, 6), 74, 3, 0, .55f);
                        break;
                    }
                    CutIn(PaperShape.Tear, at, big ? 300 : 190, Thorn, big ? 1.1f : .85f, big ? 13 : 10, 8, thick: 4);
                    ThornsAt(at + new Vector2(0, 8), big ? 190 : 140, big ? 7 : 5, 0, big ? .95f : .75f);
                    if (!big) break;
                    int clumps = 0;
                    foreach (var e in OnHitRoad(8))
                    {
                        var under = FloorOf(e);
                        if (Vector2.Distance(under, at) < 60) continue;
                        CutIn(PaperShape.Slit, under, 170, Thorn, .9f, 9, 8, .05f + clumps * .05f, sheets: 2);
                        ThornsAt(under + new Vector2(0, 8), 140, 5, .06f + clumps * .05f, .8f);
                        if (++clumps >= 4) break;
                    }
                    StageLights(at, Thorn);
                    break;

                case Storm:
                    if (size <= 1)
                    {
                        Raise(PaperShape.Star, x, y, 66, Ream(Storm), .26f, over, turn: 22, thick: 2.4f);
                        CutIn(PaperShape.Tear, at, 130, Storm, .55f, 6, turn, sheets: 1);
                        break;
                    }
                    Raise(PaperShape.Burst, x, y, big ? 190 : 112, Ream(Storm), big ? .4f : .32f, over, big ? 13 : 9, Random.Range(0, 60f), thick: big ? 4.5f : 3, more: new Vector4(0, .74f), glow: .8f);
                    for (int i = 0; i < (big ? 4 : 2); i++)
                    {
                        float a = turn + (big ? i * 90 + Random.Range(-16f, 16f) : i * 180 + Random.Range(-14f, 14f));
                        var far = Round(at, a * Mathf.Deg2Rad * -1, big ? 170 : 90);
                        CutIn(PaperShape.Tear, far, big ? 340 : 190, Storm, big ? 1 : .75f, big ? 13 : 9, a, i * .03f, up: .1f, down: .4f);
                    }
                    if (big) StageLights(at, Storm);
                    break;

                case Frost:
                    if (size <= 1)
                    {
                        Raise(PaperShape.Star, x, y, 62, Ream(Frost), .3f, over, turn: 30, thick: 2.4f);
                        CrystalsAt(at + new Vector2(0, 6), 66, 3, 0, .6f);
                        break;
                    }
                    CutIn(PaperShape.Flake, at, big ? 270 : 140, Frost, big ? 1.4f : 1, up: big ? .34f : .24f, down: .4f, thick: 3.5f);
                    CrystalStar(x, y, big ? 170 : 108);
                    int spikes = 0;
                    for (float sx = -46; spikes < (big ? 7 : 4); sx += big ? 64 : 50, spikes++)
                    {
                        var p = at + new Vector2(hitOut.x, hitOut.y) * sx;
                        CrystalsAt(new Vector2(p.x + Random.Range(-12f, 12f), p.y + 6), (big ? 128 : 96) * Random.Range(.8f, 1.15f), 3, spikes * .035f, big ? .85f : .65f);
                    }
                    if (big) StageLights(at, Frost);
                    break;

                case Stone:
                    Raise(PaperShape.Burst, x, y, size <= 1 ? 60 : big ? 168 : 108, Ream(Stone), size <= 1 ? .3f : .42f, over, size <= 1 ? 6 : big ? 9 : 7, Random.Range(0, 60f), more: new Vector4(0, .58f, 1), thick: 3);
                    SlabsAt(at + new Vector2(0, 8), size <= 1 ? 62 : big ? 178 : 118, size <= 1 ? 1 : big ? 5 : 3, 0, size <= 1 ? .5f : big ? .95f : .75f);
                    if (!big) break;
                    for (int i = 0; i < 6; i++) SlabsAt(Round(at, i * Mathf.PI / 3 + .4f, 230), Random.Range(76f, 112f), 2, .06f + .02f * i, .8f);
                    StageLights(at, Stone, 3.2f);
                    break;

                case Shell:
                    Raise(PaperShape.Fan, x, y + (big ? 90 : 56), size <= 1 ? 76 : big ? 228 : 142, Card(FanCard), size <= 1 ? .36f : big ? .7f : .52f, over, size <= 1 ? 7 : big ? 15 : 11,
                        hitOut.x >= 0 ? -10 : 10, thick: 3, more: new Vector4(size <= 1 ? 1 : big ? 1.4f : 1.2f, 0), up: .12f, down: .18f);
                    if (size > 1) Raise(PaperShape.Crease, x, y, big ? 240 : 140, Ream(Shell), big ? .55f : .45f, over - 1, big ? 40 : 28, more: new Vector4(.17f, 0));
                    if (big) StageLights(at, Shell);
                    break;

                case Ram:
                    Raise(PaperShape.Crease, x, y, size <= 1 ? 78 : big ? 270 : 158, Ream(Ram), size <= 1 ? .36f : big ? .6f : .48f, over, size <= 1 ? 18 : big ? 40 : 28, more: new Vector4(.27f, 0), thick: 3);
                    if (big) Raise(PaperShape.Crease, x, y, 170, Ream(Ram), .5f, over + 1, 28, wait: .07f, more: new Vector4(.25f, 0));
                    if (big) StageLights(at, Ram, 3);
                    break;

                default:
                    Raise(PaperShape.Claws, x, y, size <= 1 ? 104 : big ? 290 : 196, Ream(Fang), size <= 1 ? .3f : big ? .5f : .4f, over, size <= 1 ? 4.5f : big ? 13 : 9, hitOut.x >= 0 ? 0 : 84, up: .1f, down: 0, thick: 2.4f);
                    if (size > 1)
                        for (int i = -1; i <= 1; i++)
                            CutIn(PaperShape.Slit, at + new Vector2(i * 16, i * (big ? 26 : 17)), big ? 330 : 190, Fang, big ? 1 : .75f, big ? 9 : 7, hitOut.x >= 0 ? -22 : 22, .03f * (i + 1), sheets: 2);
                    if (!big) break;
                    Raise(PaperShape.Claws, x + 10, y + 6, 250, Ream(Fang), .46f, over + 1, 11, hitOut.x >= 0 ? 84 : 0, .09f, up: .1f, down: 0, thick: 2.4f);
                    StageLights(at, Fang);
                    break;
            }
        }

        /// <summary>What a pair or a triple sounds like as it lands (the payoffs' own sounds).</summary>
        internal static void BlowSound(int kind, bool big)
        {
            var (name, low, high) = kind switch
            {
                Bow => ("gust", .9f, 1.05f), Fire => ("explode", .9f, 1.05f), Dead => ("void", .85f, 1), Thorn => ("rip", .85f, 1),
                Storm => ("quake", 1, 1.15f), Frost => ("freeze", .9f, 1.05f), Stone => ("quake", .95f, 1.1f), Shell => ("block", .9f, 1.05f),
                Ram => ("thud", .85f, 1), _ => ("slash", .9f, 1.05f)
            };
            Sfx.Play(name, big ? low : high);
            if (kind == Stone || kind == Storm) GameRoot.I?.Kick(0, big ? 3.5f : 2.2f);
        }

        /// <summary>Lightning from `a` to `b`: a pile of zigzags that jumps a dozen times a second, and the floor under its end torn.</summary>
        void PaperBolt(Vector2 a, Vector2 b, float floor, float thick)
        {
            var d = b - a;
            float len = Mathf.Max(30, d.magnitude);
            Raise(PaperShape.Bolt, a.x, a.y, len, Ream(Storm), .30f, Fx.OrderFx + 4, thick, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, thick: 3.4f,
                more: new Vector4(Mathf.Clamp(26 / len, .04f, .13f), 0), up: .03f, down: .17f, glow: 1);
            var at = new Vector2(b.x, floor);
            PaperLight.Flash(at, Light(Storm), thick > 14 ? 1.3f : .8f, thick > 14 ? 320 : 200, .34f, 90, .01f);
            CutIn(PaperShape.Tear, at, thick > 14 ? 210 : 130, Storm, .7f, thick > 14 ? 9 : 6, Random.Range(-26f, 26f), sheets: thick > 14 ? 2 : 1, up: .04f);
            if (thick > 14) PaperLight.Ripple(at, .8f, 300, 50, .5f, 14);
        }

        // The monster the blow being drawn fell on (React), and who stands in the light on its road.
        Foe hitFoe;
        readonly List<Foe> hitRoad = new List<Foe>();
        static readonly System.Comparison<Foe> BiggerFirst = (a, b) => a.Small != b.Small ? (a.Small ? 1 : -1) : a.X.CompareTo(b.X);
        bool OnRoadOf(Foe a, Foe b) => a == null || Run.RoadOf(a) == Run.RoadOf(b);

        /// <summary>Those the blow is for: in the light, on the road it fell on, the bigger ones first, at most so many.</summary>
        List<Foe> OnHitRoad(int most)
        {
            hitRoad.Clear();
            foreach (var e in Run.Pack) if (e.Visible && e.Hp > 0 && OnRoadOf(hitFoe, e)) hitRoad.Add(e);
            hitRoad.Sort(BiggerFirst);
            if (hitRoad.Count > most) hitRoad.RemoveRange(most, hitRoad.Count - most);
            return hitRoad;
        }

        /// <summary>The middle of those near the one struck, on their road (never beside it).</summary>
        Vector2 PackMiddle(Vector2 struck)
        {
            if (hitFoe == null) return struck;
            float sum = hitFoe.X;
            int n = 1;
            foreach (var e in Run.Pack)
                if (e != hitFoe && e.Visible && e.Hp > 0 && OnRoadOf(hitFoe, e) && Mathf.Abs(e.X - hitFoe.X) < 420) { sum += e.X; n++; }
            return view.Floor(sum / n, SpotOf(hitFoe));
        }

        void ThornsAt(Vector2 at, float size, int count, float wait, float life) =>
            Raise(PaperShape.Thorns, at.x, at.y, size, Card(ThornCard), life, Design.Depth(at.y) + 3, count, wait: wait, thick: 2.6f, up: .13f, down: life * .35f);
        void CrystalsAt(Vector2 at, float size, int count, float wait, float life) =>
            Raise(PaperShape.Crystals, at.x, at.y, size, Card(CrystalCard), life, Design.Depth(at.y) + 3, count, wait: wait, thick: 2.6f, up: .11f, down: life * .35f);
        void SlabsAt(Vector2 at, float size, int count, float wait, float life) =>
            Raise(PaperShape.Slabs, at.x, at.y, size, Card(SlabCard), life, Design.Depth(at.y) + 3, count, wait: wait, thick: 3, up: .1f, down: life * .35f);

        /// <summary>A star of ice snipped out of white paper.</summary>
        void CrystalStar(float x, float y, float size) =>
            Raise(PaperShape.Burst, x, y, size, Ream(Frost), .36f, Fx.OrderFx + 2, 8, Random.Range(0, 60f), thick: 3.4f, more: new Vector4(0, .78f), glow: .5f);

        /// <summary>Light standing over a punched floor.</summary>
        void Shafts(Vector2 at, float wide, float high, int kind, float life)
        {
            var c = Light(kind);
            c.a = .85f;
            cuts.Add(new CutPiece { Shape = PaperShape.Shafts, At = at, Size = high, Count = wide * .8f, Life = life, Up = .2f, Down = .4f, Inks = Ream(kind), Glow = c, Order = Design.Depth(at.y) + 1 });
        }

        /// <summary>A little paper ghost rises out of the floor, sways and is gone.</summary>
        void GhostUp(float x, float y, float wait, float size)
        {
            float rise = Random.Range(120f, 200f), seed = Random.Range(0, 6f);
            var g = Raise(PaperShape.Ghost, x, y, size, Card(GhostCard), .9f, Fx.OrderFx, wait: wait, thick: 2, up: .16f, down: .22f);
            g.Move = (p, dt) =>
            {
                float u = p.U;
                p.At = new Vector2(x + Mathf.Sin(seed + u * 6) * 18, y - rise * (1 - (1 - u) * (1 - u)));
                p.Turn = Mathf.Cos(seed + u * 6) * 10;
            };
        }

        /// <summary>A paper dart straight down out of the sky: it cuts the floor where it lands, stands in the cut for a moment
        /// and slips through it.</summary>
        void SkyDart(float x, float delay, bool big, float floor)
        {
            float top = SideView ? -180 : view.Top - 55;
            Anim.After(delay, () =>
            {
                if (World == null || cuts == null || place == null) return;
                float scale = big ? 1.3f : 1.05f, half = 61 * scale;
                var r = DartOf(World, Bow, Design.Depth(floor) + 20);
                if (r == null) return;
                var t = r.transform;
                t.localScale = new Vector3(scale, scale, 1);
                t.localRotation = Quaternion.Euler(0, 0, -90);
                t.position = Design.World(x, top);
                Anim.Float(0, 1, .16f, u =>
                {
                    if (r == null) return;
                    t.position = Design.World(x, Mathf.Lerp(top, floor - half * .8f, u));
                    CardOn(r, x, floor, 2.5f, 4);
                }, Ease.QuadIn).OnComplete(() =>
                {
                    if (World == null || cuts == null || place == null) { if (r != null) Object.Destroy(r.gameObject); return; }
                    var at = new Vector2(x, floor);
                    float turn = Random.Range(-32f, 32f);
                    CutIn(PaperShape.Slit, at, big ? 170 : 130, Bow, big ? .95f : .7f, big ? 11 : 8, turn, sheets: 2);
                    CutIn(PaperShape.Slit, at, big ? 120 : 90, Bow, big ? .95f : .7f, big ? 8 : 6, turn + 78, sheets: 1);
                    Raise(PaperShape.Star, x, floor - 14, big ? 78 : 60, Ream(Bow), .24f, Design.Depth(floor) + 24, thick: 2.4f, flat: .7f);
                    PaperLight.Flash(at, Light(Bow), .7f, big ? 190 : 150, .34f, 40);
                    PaperLight.Ripple(at, .6f, big ? 210 : 150, 40, .45f, 10);
                    Shed(x, floor - 20, 3, 0, 420, Ice, true, floor);
                    GameRoot.I?.Kick(0, big ? 2.5f : 1.5f);
                    float lean = Random.Range(-9f, 9f);
                    Anim.Float(0, 1, .5f, u =>
                    {
                        if (r == null) return;
                        // It shivers, stuck, then goes down through its own cut.
                        float go = Smooth(.5f, 1, u), left = 1 - go;
                        t.localRotation = Quaternion.Euler(0, 0, -90 + lean + Mathf.Sin(u * 38) * 7 * (1 - u) * (1 - u));
                        t.localScale = new Vector3(scale * left, scale * (1 - .3f * go), 1);
                        t.position = Design.World(x, floor - half * .8f * left);
                        CardOn(r, x, floor, 2.5f, 4);
                    }, Ease.Linear).OnComplete(() => { if (r != null) Object.Destroy(r.gameObject); });
                });
            });
        }

        /// <summary>What a mask throws as a card of its own (its picture), or null.</summary>
        internal static SpriteRenderer DartOf(Transform parent, int kind, int order)
        {
            var sprite = ShotArt(kind);
            if (sprite == null) return null;
            var go = new GameObject("paper dart");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        // --- The shot ---

        sealed class ShotPart
        {
            public CutPiece P;
            public Vector2 Off;
            /// <summary>Stays upright (a ghost).</summary>
            public bool Up;
        }

        Transform PaperShot(Shot s, out ShotLook look)
        {
            var root = new GameObject("Paper shot").transform;
            root.SetParent(World, false);
            bool ally = s.Caster != null;
            int kind = ally ? Dead : s.Kind, o = Fx.OrderFx + 3;
            int links = Mathf.Min(6, s.Links);
            float k = (.82f + .18f * s.Size) * (1 + .12f * links);
            root.localScale = new Vector3(k, k, 1);
            look = new ShotLook
            {
                Paper = true, Kind = kind, Born = Run.ClimbTime, Bits = ally ? Souls : BitsOf(s.Kind), ShedEvery = ally ? 0 : s.Size == 3 ? 64 : s.Size == 2 ? 115 : 0,
                TrackKind = ally ? -1 : kind == Bow || kind == Thorn || kind == Fang ? 0 : kind == Dead || kind == Frost ? 1 : kind == Storm ? 2 : kind == Fire ? 3 : -1,
                TrackWide = (kind == Dead || kind == Frost ? 2.6f : 2.2f) + 1.3f * s.Size
            };
            var parts = look.Parts;
            void Part(PaperShape shape, float size, Color[] inks, Vector2 off = default, int order = 0, float count = 9, bool up = false, float thick = 2.6f, Vector4 more = default, float glow = .7f)
            {
                var p = Raise(shape, -9999, -9999, size * k, inks, 1, o + order, count, thick: thick * Mathf.Min(1.5f, k), more: more, glow: glow, up: .05f);
                p.Held = true;
                parts.Add(new ShotPart { P = p, Off = off * k, Up = up });
            }
            // A chained cast trails the chain's own pink ribbons, one more with every second link.
            if (links > 0) Part(PaperShape.Streamers, 64 + 4 * Mathf.Min(8, links), PaperOf(0xff4f97), new Vector2(-8, 0), -2, Mathf.Min(2, 1 + (links + 1) / 2), glow: 0);
            if (ally) Part(PaperShape.Ghost, 48, Card(GhostCard), up: true, thick: 2);
            else if (ShotArt(kind) != null) look.Dart = DartOf(root, kind, o);
            else if (kind == Fire) Part(PaperShape.Comet, 19, Ream(Fire));
            else if (kind == Storm) Part(PaperShape.Zap, 94, Ream(Storm), new Vector2(-14, 0));
            else if (kind == Dead) Part(PaperShape.Moon, 37, Ream(Dead), new Vector2(-6, 0));
            else if (kind == Ram) { Part(PaperShape.Moon, 41, Ream(Ram), new Vector2(-6, 0)); Part(PaperShape.Moon, 27, Ream(Ram), new Vector2(-24, 0), -1); }
            else if (kind == Fang) { Part(PaperShape.Moon, 30, Ream(Fang), new Vector2(2, 14)); Part(PaperShape.Moon, 30, Ream(Fang), new Vector2(-10, -14)); }
            else Part(PaperShape.Star, 40, Ream(kind));
            // A gift rides along as a small flame of its own colour.
            if (!ally)
                for (int g = 0; g < Kinds; g++)
                    if (g != s.Kind && Has(s.Effects, g)) { Part(PaperShape.Comet, 9, Ream(g), new Vector2(-34, g % 2 == 0 ? 15 : -15), -1); break; }
            look.Lamp = PaperLight.Hold(new Vector2(-9999, -9999), links > 0 ? Color.Lerp(Light(kind), Design.Hex(0xff4f97), .5f) : Light(kind),
                ally ? .25f : .22f + .17f * s.Size, ally ? 90 : 100 + 42 * s.Size, 100);
            return root;
        }

        /// <summary>After the shot is moved for this frame: its pieces, its light and the cut it leaves in the floor follow.</summary>
        void PaperPlaced(Bolt b, float floor)
        {
            var look = b.Look;
            var at = Design.FromWorld(b.Art.position);
            float turn = b.Art.localEulerAngles.z, c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
            var ground = new Vector2(at.x, floor);
            foreach (var part in look.Parts)
            {
                part.P.At = at + new Vector2(part.Off.x * c - part.Off.y * s, -(part.Off.x * s + part.Off.y * c));
                part.P.Turn = part.Up ? Mathf.Clamp(-c * 14, -14, 14) : turn;
                if (part.Up) part.P.At.y += part.P.Size * .5f;
            }
            if (look.Dart != null)
            {
                // A stone and a shell tumble on their way.
                if (look.Kind == Stone || look.Kind == Shell) look.Dart.transform.localRotation = Quaternion.Euler(0, 0, -(Run.ClimbTime - look.Born) * 640);
                CardOn(look.Dart, at.x, floor, 2.5f, 4);
            }
            look.Lamp.At = ground;
            if (!look.Placed) { look.Placed = true; look.Last = at; }
            look.Travel += Vector2.Distance(at, look.Last);
            look.Last = at;
            if (look.ShedEvery > 0 && look.Travel >= look.ShedEvery)
            {
                look.Travel -= look.ShedEvery;
                Shed(at.x - 18, at.y, 1, -90, 60, look.Bits, true, floor);
            }
            if (look.TrackKind < 0) return;
            // A new leg of its way (it passed one and turns to the next) is a new cut.
            if (look.Track == null && look.TrackFrom == default || (b.FromAt - look.Leg).sqrMagnitude > 1)
            {
                EndTrack(look);
                look.Leg = b.FromAt;
                look.TrackFrom = ground;
            }
            var d = ground - look.TrackFrom;
            d.y /= PaperLight.Squash;
            float far = d.magnitude;
            if (far < 24) return;
            if (look.Track == null)
            {
                look.Track = CutIn(PaperShape.Trail, look.TrackFrom, 100, look.Kind, 1, look.TrackWide, more: new Vector4(far, 1, look.TrackKind, 9999), sheets: 1, up: .04f);
                look.Track.Held = true;
            }
            look.Track.At = look.TrackFrom;
            look.Track.Turn = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
            look.Track.More = new Vector4(far, 260, look.TrackKind, 9999);
        }

        /// <summary>The shot is gone from this cut: it goes on shutting from where it began.</summary>
        static void EndTrack(ShotLook look)
        {
            var p = look.Track;
            look.Track = null;
            if (p == null) return;
            p.More.w = p.More.x;
            p.Move = (q, dt) =>
            {
                q.More.x += 980 * dt;
                if (q.More.x - q.More.y > q.More.w) q.Kill();
            };
        }

        static void PaperRetire(ShotLook look)
        {
            foreach (var part in look.Parts) part.P.Drop(.06f);
            look.Parts.Clear();
            look.Lamp?.Drop(.16f);
            EndTrack(look);
        }

        /// <summary>The shot's own piece glances off armour: up and back the way it came, tumbling.</summary>
        void PaperGlance(Vector2 at, int kind, bool soul, Vector2 dir)
        {
            float speed = soul ? 520 : 760, size = soul ? 24 : 32;
            var inks = Ream(soul ? Dead : kind);
            var p = Raise(kind == Fire && !soul ? PaperShape.Comet : PaperShape.Moon, at.x, at.y, kind == Fire && !soul ? 13 : size, inks, .36f, Fx.OrderFx + 3, thick: 2, down: .16f);
            float spin = (dir.x >= 0 ? -1 : 1) * 900, start = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            p.Move = (q, dt) =>
            {
                q.At = at + dir * speed * q.Age + new Vector2(0, 900 * q.Age * q.Age);
                q.Turn = start + spin * q.Age;
            };
        }

        // --- The mask that casts ---

        /// <summary>A mask casts: the light under it flares in its own colour and the floor gives a little; a triple lifts its
        /// face out of the floor.</summary>
        void PaperCast(int kind, int size)
        {
            int slot = Mathf.Max(0, SlotOf(kind));
            var ground = new Vector2(MaskAt(kind).x, view.MaskFloor(slot));
            PaperLight.Flash(ground, Light(kind), .42f + .3f * size, 120 + 64 * size, .26f + .09f * size, 40);
            PaperLight.Ripple(ground, .34f * size, 80 + 110 * size, 28 + 12 * size, .34f + .08f * size, 24);
            if (size >= 3) MaskGhost(kind);
        }

        /// <summary>The mask's face stands up out of the floor behind the row like a page of a pop-up book, and folds down again.</summary>
        void PopUpFace(int kind, float part)
        {
            FinishArt();
            var picture = FaceOf(kind);
            if (picture == null) return;
            int slot = Mathf.Max(0, SlotOf(kind));
            float side = 300 * part, floor = view.MaskFloor(slot) - 60, x = MaskAt(kind).x;
            var go = new GameObject("mask face");
            go.transform.SetParent(World, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = picture;
            r.sortingOrder = Under - 60;
            var shade = MakeShade("face");
            PaperLight.Flash(new Vector2(x, floor + 24), Light(kind), 1.1f, 330, .55f, 120);
            Anim.Float(0, 1, .56f, u =>
            {
                if (r == null) return;
                float up = u < .16f ? Mathf.Lerp(0, 1.07f, 1 - (1 - u / .16f) * (1 - u / .16f)) : u < .26f ? Mathf.Lerp(1.07f, 1, (u - .16f) / .1f) : u < .68f ? 1 : 1 - Smooth(.68f, 1, u);
                float k = side / Design.PixelsPerUnit;
                r.transform.localScale = new Vector3(k * (1 + .03f * (1 - up)), k * up, 1);
                r.transform.position = Design.World(x, floor - side * .5f * up);
                CardOn(r, x, floor, 5, 9, .06f, 1, .55f);
                LayShade(shade, r.sprite, new Vector2(x, floor), side * .5f * up, side, side * up, side * up, .5f, 16);
            }, Ease.Linear).OnComplete(() =>
            {
                if (r != null) Object.Destroy(r.gameObject);
                if (shade != null) Object.Destroy(shade.gameObject);
            });
        }

        // --- The fight's other happenings, in paper: the same calls as the older look's lights ---

        /// <summary>A ring of light; on the paper floor a ring of creased card, or (flat on the floor) a ring through its sheets.</summary>
        void RingAt(float x, float y, long color, float size = 1.6f, float squash = .45f)
        {
            if (cuts == null || place == null) { Fx.Shockwave(World, x, y, color, size, squash); return; }
            var at = new Vector2(x, y);
            if (squash < .5f)
            {
                PaperLight.Ripple(at, .35f + .28f * size, 110 * size, 26 + 14 * size, .34f + .1f * size, 14);
                PaperLight.Flash(at, Design.Hex(color), .5f, 90 * size, .3f, 20);
                return;
            }
            Raise(PaperShape.Crease, x, y, 34 + 46 * size, PaperOf(color), .32f + .06f * size, Fx.OrderFx + 1, 14 + 7 * size, more: new Vector4(.19f, 0), thick: 2.4f);
            if (size > 2.6f) { var f = new Vector2(x, y + 60); PaperLight.Ripple(f, 1.4f, 900, 110, .95f, 40); PaperLight.RunOut(f, Design.Hex(color), .9f, 1300, 260, .95f, 40); }
        }

        void SparkAt(float x, float y, bool magic, bool crit, long[] palette = null)
        {
            if (cuts == null || place == null) { Fx.HitSparks(World, x, y, magic, crit, palette); return; }
            Raise(PaperShape.Star, x + Random.Range(-8f, 8f), y + Random.Range(-8f, 8f), crit ? 78 : 50, PaperOf(palette != null ? palette[1] : magic ? 0x9a68ff : 0xffb84a), .24f, Fx.OrderFx + 3,
                turn: Random.Range(0, 45f), thick: 2.2f);
        }

        // --- Sights: a ring of card with teeth pointing in, on the mask a blow is coming for and on a monster in the air ---

        CutPiece aimSight, crestSight;

        /// <summary>A sight's card: a pale border and its colour.</summary>
        static Color[] SightInk(long color)
        {
            long key = -100000 - color;
            if (reams.TryGetValue(key, out var had)) return had;
            return reams[key] = Sheets(new[] { 0xfff6e6, color }, .5f);
        }

        void SightAt(ref CutPiece p, Vector2 at, float radius, long color, int teeth, float tooth, float half, int order, float turn)
        {
            if (cuts == null) return;
            if (p == null || !p.Alive)
            {
                p = Raise(PaperShape.Sight, at.x, at.y, radius, SightInk(color), 1, order, teeth, thick: 2.2f, more: new Vector4(tooth, half, tooth * .5f, 0), up: 0);
                p.Held = true;
            }
            p.At = at; p.Size = radius; p.Inks = SightInk(color); p.Count = teeth; p.Turn = turn; p.Order = order;
            p.More = new Vector4(tooth, half, tooth * .5f, 0);
        }

        static void DropSight(ref CutPiece p)
        {
            p?.Kill();
            p = null;
        }

        void StabAt(float x, float y, int dir, long color)
        {
            if (cuts == null || place == null) { Fx.Stab(World, x, y, dir, color); return; }
            Raise(PaperShape.Star, x, y, 78, PaperOf(color), .24f, Fx.OrderFx + 3, turn: Random.Range(-10f, 10f), thick: 2.4f);
        }

        /// <summary>Dust; on the paper floor a puff of torn paper where a foot or a body comes down.</summary>
        void DustAt(float x, float y, int amount = 3, int? order = null)
        {
            if (cuts == null || place == null) { Fx.Dust(World, x, y, amount, order); return; }
            Raise(PaperShape.Burst, x, y - 4, 20 + 9 * amount, Sheets3(), .3f + .02f * amount, order ?? view.DustOrder(y), 7 + amount, Random.Range(0, 50f), more: new Vector4(1, .36f), thick: 2, flat: .5f);
            if (amount >= 3) PaperLight.Ripple(new Vector2(x, y), .22f * amount, 60 + 40 * amount, 26 + 6 * amount, .4f, 8);
        }
        // Puffs are the floor's own paper.
        Color[] puffSheets;
        PaperPlace puffOf;
        Color[] Sheets3()
        {
            if (puffOf == place && puffSheets != null) return puffSheets;
            puffOf = place;
            puffSheets = Sheets(new[] { place.Sheets[3], place.Sheets[2], place.Sheets[1], place.Sheets[0] }, 1);
            return puffSheets;
        }

        void BoomAt(float x, float y, long[] colors)
        {
            if (cuts == null || place == null) { Fx.Explosion(World, x, y, colors); return; }
            Raise(PaperShape.Burst, x, y, 116, Ream(Fire), .38f, Fx.OrderFx + 2, 11, Random.Range(0, 60f), more: new Vector4(0, .6f), thick: 3.4f, glow: .8f);
            CutIn(PaperShape.Burn, new Vector2(x, hitFloor), 40, Fire, 1, up: .12f, down: .45f);
            for (int i = 0; i < 2; i++) FlameAt(new Vector2(x + (i * 2 - 1) * 34, hitFloor + 6), Random.Range(58f, 78f), i * .04f, .6f);
            PaperLight.Flash(new Vector2(x, hitFloor), Light(Fire), .9f, 230, .4f, 80);
        }

        void ElementAt(float x, float y, string element, float power)
        {
            if (cuts == null || place == null) { Fx.ElementBurst(World, x, y, element, power); return; }
            if (element == "fire") Raise(PaperShape.Flame, x, y + 24, 44 + 40 * power, Ream(Fire), .36f, Fx.OrderFx + 2, thick: 2.4f, up: .08f, down: .22f);
            else Raise(PaperShape.Burst, x, y, 46 + 60 * power, Ream(Storm), .26f, Fx.OrderFx + 2, 8, Random.Range(0, 60f), more: new Vector4(0, .76f), thick: 2.6f);
        }

        /// <summary>Speed lines; on the paper floor three cuts drawn along the floor behind it.</summary>
        void RushAt(float x, float y, int dir, long color)
        {
            if (cuts == null || place == null) { Fx.SpeedLines(World, x, y, dir, color); return; }
            float turn = FloorTurn(hitOut);
            for (int i = -1; i <= 1; i++)
                CutIn(PaperShape.Slit, new Vector2(x, hitFloor) + new Vector2(-hitOut.y, hitOut.x) * i * 20 - hitOut * (50 + 14 * Mathf.Abs(i)), 170 - 40 * Mathf.Abs(i), Ram, .42f, 4, turn, sheets: 1, power: .8f, up: .05f);
        }

        void ClawAt(float x, float y, int dir, long color)
        {
            if (cuts == null || place == null) { Fx.ClawMarks(World, x, y, dir, color); return; }
            Raise(PaperShape.Claws, x, y, 118, PaperOf(color), .34f, Fx.OrderFx + 3, 6, dir >= 0 ? 0 : 84, up: .09f, down: 0, thick: 2);
        }

        void DeflectAt(float x, float y, int dir, long color)
        {
            if (cuts == null || place == null) { Fx.Deflect(World, x, y, dir, color); return; }
            Raise(PaperShape.Fan, x, y + 26, 74, Card(FanCard), .3f, Fx.OrderFx + 2, 8, dir >= 0 ? -58 : 58, more: new Vector4(1.05f, 0), up: .06f, down: .14f, thick: 2.2f);
            Raise(PaperShape.Star, x, y, 54, PaperOf(color), .22f, Fx.OrderFx + 3, turn: 20, thick: 2);
        }

        // --- What stays on a monster ---

        /// <summary>A burning one carries small flames, a chilled one stands in ice; a frozen one up to its chest.</summary>
        void PaperMarks(Foe e, Actor a, float x, float feet)
        {
            var m = a.Mark;
            if (m == null)
            {
                if (e.Burn <= 0 && e.Chill <= 0 && e.Stun <= 0) return;
                m = a.Mark = new Marks();
            }
            var f = a.Fig;
            float wide = f.DrawnWidth * Mathf.Abs(f.transform.localScale.x), up = e.Height + a.Hop;
            for (int i = 0; i < m.Flames.Length; i++)
            {
                var p = m.Flames[i];
                if (e.Burn <= 0) { if (p != null) { p.Drop(.2f); m.Flames[i] = null; } continue; }
                if (p == null)
                {
                    p = m.Flames[i] = Raise(PaperShape.Flame, x, feet, i == 0 ? 58 : 44, Ream(Fire), 1, f.Order + 4, thick: 2.2f, up: .15f);
                    p.Held = true;
                }
                p.At = new Vector2(x + (i == 0 ? .16f : -.22f) * wide, feet - f.TopY * (i == 0 ? .46f : .20f) - up);
                p.Order = f.Order + 4;
            }
            bool cold = e.Chill > 0 || e.Stun > 0;
            if (!cold) { if (m.Cold != null) { m.Cold.Drop(.2f); m.Cold = null; } return; }
            if (m.Cold == null)
            {
                m.Cold = Raise(PaperShape.Crystals, x, feet, 40, Card(CrystalCard), 1, f.Order + 5, 5, thick: 2.2f, up: .12f);
                m.Cold.Held = true;
            }
            float want = e.Stun > 0 ? Mathf.Max(90, f.TopY * .62f) : 46;
            m.Cold.Size = Mathf.MoveTowards(m.Cold.Size, want, Time.deltaTime * 900);
            m.Cold.At = new Vector2(x, feet + 8 - up);
            m.Cold.Order = f.Order + 5;
        }

        // --- Souls ---

        static Sprite soulSprite;

        /// <summary>A soul cut out of lilac paper with a pale border (the ones circling the skull).</summary>
        static Sprite SoulSprite()
        {
            if (soulSprite != null) return soulSprite;
            Color rim = Design.Hex(0xf8f1ff), skin = Design.Hex(0xa583fb), dark = Design.Hex(0x3a1c78);
            return soulSprite = MakeSprite(64, 64, (x, y) =>
            {
                float px = x + .5f - 32, py = y + .5f - 32;
                float head = Mathf.Sqrt(px * px + (py - 4) * (py - 4)) - 17;
                float tail = Mathf.Max(Mathf.Abs(px + Mathf.Sin(py * .16f) * 4) - Mathf.Lerp(3, 17, Mathf.InverseLerp(-26, 4, py)), Mathf.Max(-27 - py, py - 4));
                float d = Mathf.Min(head, tail);
                float eye = Mathf.Sqrt((Mathf.Abs(px) - 6.5f) * (Mathf.Abs(px) - 6.5f) + (py - 5) * (py - 5)) - 3.6f;
                var c = Color.Lerp(skin, rim, Mathf.Clamp01(d + 5));
                c = Color.Lerp(c, dark, Mathf.Clamp01(.5f - eye));
                c.a = Mathf.Clamp01(.5f - (d - 1));
                return c;
            });
        }

        /// <summary>One of every effect, drawn once too small to see, so the card has its shader before the first cast.</summary>
        void WarmCuts()
        {
            if (cuts == null) return;
            // One from each of the shader's three programs.
            foreach (var shape in new[] { PaperShape.Burst, PaperShape.Fan, PaperShape.Lace })
                cuts.Add(new CutPiece { Shape = shape, At = view.Centre, Size = 1, Life = .1f, Inks = Ream(Fire), Order = -31000, Flat = shape == PaperShape.Lace ? .55f : 1 });
        }
    }
}
