using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    /// <summary>
    /// A played run leaves the row toward the hero, and its size shows on the way, before the blow lands: one tile flies
    /// to him and shrinks away; two slide together into one on the way; three fuse in their middle into one big glowing
    /// tile that swells, then flies. Only a picture: the play itself has already happened (it never waits on this).
    /// Seen from the rules' run counts, so a play from anywhere (a click, a key, the bot) shows.
    /// </summary>
    internal sealed partial class BlockRow
    {
        // Send the tile up the outside edge of the hero's shoulder, clear of the legs.
        Vector2 Rally => new Vector2((f.Hero.WeaponDamageType == "magic" || f.Kit.Weapon.Reach == "far" ? 280 : 500) - 125, 323);

        sealed class Flyer
        {
            public VisualElement[] Parts;
            public Vector2[] From;
            public Vector2 Meet;
            public VisualElement Big, Glow;
            public int N;
            public float Age;
        }

        readonly List<Flyer> flyers = new List<Flyer>();
        readonly int[] seenRuns = new int[4];
        bool seenSet;

        void Launch(float dt)
        {
            Spot();
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                var fl = flyers[i];
                fl.Age += dt;
                if (!Step(fl))
                {
                    foreach (var p in fl.Parts) p.RemoveFromHierarchy();
                    fl.Big?.RemoveFromHierarchy();
                    fl.Glow?.RemoveFromHierarchy();
                    flyers.RemoveAt(i);
                }
            }
        }

        // A run just played: which size (from the rules' counts) and where it stood (even with two identical groups).
        void Spot()
        {
            if (!seenSet)
            {
                Array.Copy(f.Runs, seenRuns, 4);
                seenSet = true;
                return;
            }
            int n = 0;
            for (int s = 1; s <= 3; s++)
                if (f.Runs[s] != seenRuns[s]) n = s;
            Array.Copy(f.Runs, seenRuns, 4);
            if (n == 0 || previous.Count == 0) return;
            int start = f.LastPlayedSlot;
            if (start + n > previous.Count) return;
            var move = Kind(previous[start]);
            // A linked single opens like a fan before the three leaves fold together.
            bool link = n == 1 && (lit & (1 << start)) != 0;
            if (link) n = 3;
            var fl = new Flyer { N = n, Parts = new VisualElement[n], From = new Vector2[n] };
            for (int j = 0; j < n; j++)
            {
                float x = link ? SlotX(start) + (j - 1) * 28 : SlotX(start + j);
                fl.Parts[j] = Chip(x, Top, Tile, High, move, 90 + j);
                fl.From[j] = new Vector2(x + Tile / 2, Top + High / 2);
            }
            fl.Meet = (fl.From[0] + fl.From[n - 1]) / 2;
            if (n == 3)
            {
                float w = Tile * 1.25f, h = High * 1.25f;
                fl.Glow = Ui.Rect(panel, fl.Meet.x - w / 2 - 12, fl.Meet.y - h / 2 - 12, w + 24, h + 24, Design.Hex(0xfff0a0, .85f), 18);
                fl.Glow.pickingMode = PickingMode.Ignore;
                fl.Glow.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50));
                fl.Big = Chip(fl.Meet.x - w / 2, fl.Meet.y - h / 2, w, h, move, 97);
                Ui.Rect(fl.Big, 4, 4, w - 8, h - 8, Color.clear, 7, 4, Design.Hex(0xfff6c8));
                fl.Glow.style.opacity = 0;
                fl.Big.style.opacity = 0;
            }
            flyers.Add(fl);
            Step(fl);
        }

        VisualElement Chip(float x, float y, float w, float h, Rules.BlockMove move, int seed)
        {
            var chip = Felt.MakePatch(panel, x, y, w, h, seed, new Felt.Patch { Cloth = Dye(move), Thick = 6, Snip = 8, Wobble = 1.8f }, 0, false);
            float icon = Mathf.Min(w, h) * .55f;
            Felt.Icon(chip.Content, w / 2 - icon / 2, h / 2 - icon / 2 - 4, icon, IconOf(move));
            chip.Root.pickingMode = PickingMode.Ignore;
            return chip.Root;
        }

        static void Put(VisualElement e, Vector2 from, Vector2 at, float scale, float alpha, float turn = 0)
        {
            e.style.translate = new Translate(at.x - from.x, at.y - from.y);
            e.style.scale = new Scale(new Vector3(scale, scale, 1));
            e.style.rotate = new Rotate(turn);
            e.style.opacity = alpha;
        }

        // Up and over into his chest: a curve from `a` to the aim.
        Vector2 Toward(Vector2 a, float u)
        {
            var b = Rally;
            var c = new Vector2(Mathf.Lerp(a.x, b.x, .47f), Mathf.Min(a.y, b.y) - 121);
            float v = 1 - u;
            return v * v * a + 2 * v * u * c + u * u * b;
        }

        static float Out(float u) => 1 - (1 - u) * (1 - u);

        // One frame of a flyer; false when it is over.
        bool Step(Flyer fl)
        {
            float t = fl.Age;
            switch (fl.N)
            {
                case 1:
                {
                    // a tap: straight off, small and quick
                    const float fly = .13f;
                    float u = Mathf.Clamp01(t / fly);
                    Put(fl.Parts[0], fl.From[0], Toward(fl.From[0], Out(u)), Mathf.Lerp(.9f, .35f, u), u < .7f ? 1 : (1 - u) / .3f);
                    return t < fly;
                }
                case 2:
                {
                    // a double: the two slide into one, then fly as one
                    const float meet = .04f, fly = .115f;
                    if (t < meet)
                    {
                        float u = Out(t / meet);
                        for (int j = 0; j < 2; j++)
                            Put(fl.Parts[j], fl.From[j], Vector2.Lerp(fl.From[j], fl.Meet, u), 1 + .08f * u, 1, (j == 0 ? -6 : 6) * u);
                        return true;
                    }
                    float v = Mathf.Clamp01((t - meet) / fly);
                    for (int j = 0; j < 2; j++)
                        Put(fl.Parts[j], fl.From[j], Toward(fl.Meet, Out(v)) + new Vector2(j == 0 ? -5 : 5, 0) * (1 - v), Mathf.Lerp(1.08f, .5f, v),
                            v < .7f ? 1 : (1 - v) / .3f, (j == 0 ? -6 : 6) * (1 - v));
                    return t < meet + fly;
                }
                default:
                {
                    // a finisher: the three fuse into one big glowing tile, it swells, then flies
                    const float meet = .043f, swell = .036f, fly = .09f;
                    if (t < meet)
                    {
                        float u = Out(t / meet);
                        for (int j = 0; j < 3; j++) Put(fl.Parts[j], fl.From[j], Vector2.Lerp(fl.From[j], fl.Meet, u), 1, 1);
                        return true;
                    }
                    foreach (var p in fl.Parts) p.style.opacity = 0;
                    var from = fl.Meet;
                    if (t < meet + swell)
                    {
                        float u = (t - meet) / swell;
                        float pop = 1 + .35f * Mathf.Sin(Mathf.Min(1, u * 1.4f) * Mathf.PI * .5f) + .05f * Mathf.Sin(u * 30);
                        Put(fl.Big, from, from, pop, 1);
                        Put(fl.Glow, from, from, pop * (1 + .12f * u), .9f * (1 - .3f * u));
                        return true;
                    }
                    float v = Mathf.Clamp01((t - meet - swell) / fly);
                    var at = Toward(from, Out(v));
                    float a = v < .35f ? 1 : (1 - v) / .65f;
                    Put(fl.Big, from, at, Mathf.Lerp(1.35f, .21f, v), a);
                    Put(fl.Glow, from, at, Mathf.Lerp(1.5f, .25f, v), .6f * a);
                    return t < meet + swell + fly;
                }
            }
        }
    }
}
