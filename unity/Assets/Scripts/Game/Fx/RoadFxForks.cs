using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What the talents of a hero's seventh level look like on the road (2026-12-25; their rules: Rules/RoadForks.cs), each in its hero's own paper: the road splits
    // from Stone's wall on, ice stands round the three who may be bitten now, leaves turn round those who strike faster, a big one goes on burning, falls on its
    // back or stands there with arrows through its feet.
    internal sealed partial class RoadFx
    {
        static readonly Color[] Split = Inks(Line, 0x3a2c26, 0x7a6350);

        void StepForks(float dt, IEnumerable<RoadHero> heroes)
        {
            StepRound(skins, fight.Skin, heroes, dt, true);
            StepRound(saps, fight.Sap, heroes, dt, false);
            StepSmoulder();
            StepNails();
        }

        // --- Stone ---

        /// <summary>The whole road shakes: it tears open from the wall on.</summary>
        public void Quake(float x)
        {
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector2(x + 50 + i * 165, RoadStage.Floor + (i % 2 == 0 ? -6 : 8));
                Raise(PaperShape.Torn, at.x, at.y, 200 - 12 * i, Split, 1.0f, MaskClimbScreen.CutOrder, 8, Random.Range(-20f, 20f), .04f * i, default, .05f, .35f, PaperLight.Squash, 3);
                Dust(at.x, RoadStage.Floor + 8, 6);
                Shed(at.x, RoadStage.Floor - 10, 3, 60, 460, Rubble, Form.Chip, 1.2f);
            }
            Shock(new Vector2(x + 60, RoadStage.Floor), Stone, 3);
            Sfx.Play("quake");
            GameRoot.I.Kick(6, 16);
        }

        /// <summary>The smaller wall behind the first one comes up (StepWall draws it).</summary>
        public void Second()
        {
            Dust(wallAt + 36, RoadStage.Floor + 8, 5);
            Shed(wallAt + 36, RoadStage.Floor - 20, 5, 120, 300, Rubble, Form.Chip);
            Sfx.Play("block", .85f);
        }

        // --- Frost, "Cold skin", and Thorn, "Fresh sap": something stands round all three for a while ---

        sealed class Round { public CutPiece[] P; public float Shown; }
        readonly Dictionary<RoadHero, Round> skins = new Dictionary<RoadHero, Round>(), saps = new Dictionary<RoadHero, Round>();
        readonly List<RoadHero> ended = new List<RoadHero>();

        void StepRound(Dictionary<RoadHero, Round> all, double left, IEnumerable<RoadHero> heroes, float dt, bool cold)
        {
            if (left <= 0 && all.Count == 0) return;
            if (left > 0)
                foreach (var h in heroes)
                {
                    if (h.Of.Down || all.ContainsKey(h) || fight.Yard && h.Of != fight.Stands) continue;
                    var r = all[h] = new Round();
                    r.P = cold
                        ? new[]
                        {
                            Hold(Raise(PaperShape.Spikes, h.At.x, h.Floor, 10, Ices, 1, Design.Depth(h.Floor) + 4, 4, up: .1f, line: 3)),
                            Hold(Raise(PaperShape.Spikes, h.At.x, h.Floor, 10, Ices, 1, Design.Depth(h.Floor) + 4, 3, up: .1f, line: 3))
                        }
                        : new[] { Hold(Raise(PaperShape.Wreath, h.At.x, h.At.y, 10, Thorns, 1, Behind, 9, up: .1f, line: 3)) };
                }
            ended.Clear();
            foreach (var kv in all)
            {
                var (h, r) = (kv.Key, kv.Value);
                bool on = left > 0 && !h.Of.Down;
                r.Shown = Mathf.MoveTowards(r.Shown, on ? 1 : 0, dt * 7);
                if (!on && r.Shown <= 0) { ended.Add(h); continue; }
                float u = Soft(0, 1, r.Shown), shake = left < .5 ? Mathf.Sin(time * 70) * 2.5f : 0;
                if (cold)
                    for (int i = 0; i < 2; i++)
                    {
                        r.P[i].At = new Vector2(h.At.x + (i == 0 ? 44 : -46) + shake, h.Floor + 9);
                        r.P[i].Size = (i == 0 ? 78 : 58) * u;
                    }
                else
                {
                    r.P[0].At = new Vector2(h.At.x, h.At.y + 12);
                    r.P[0].Size = 92 * u * (1 + .05f * Mathf.Sin(time * 9));
                    r.P[0].Turn = time * 190;
                }
                foreach (var p in r.P) p.Age = Mathf.Min(p.Age, .5f);
            }
            foreach (var h in ended)
            {
                foreach (var p in all[h].P) p.Kill();
                all.Remove(h);
                if (cold) Shed(h.At.x + 30, h.Floor - 24, 4, 120, 300, Splinters, Form.Shard);
                else Shed(h.At.x, h.At.y, 3, 60, 300, Leaves, Form.Leaf);
            }
        }

        /// <summary>They stand round them from now on: how it begins.</summary>
        public void Skinned(IEnumerable<RoadHero> heroes)
        {
            foreach (var h in heroes) if (!h.Of.Down) Glow(new Vector2(h.At.x, h.Floor), Light(Frost), .9f, 240, .5f, 90);
            Sfx.Play("freeze", 1.4f);
        }

        public void Sapped(IEnumerable<RoadHero> heroes)
        {
            foreach (var h in heroes)
            {
                if (h.Of.Down) continue;
                Glow(new Vector2(h.At.x, h.Floor), Light(Thorn), .9f, 240, .5f, 90);
                Shed(h.At.x, h.At.y, 5, 120, 460, Leaves, Form.Leaf);
            }
            Sfx.Play("wind", 1.3f);
        }

        // --- Fire, "Embers" ---

        readonly Dictionary<int, (RoadFoe foe, CutPiece[] p)> smoulder = new Dictionary<int, (RoadFoe, CutPiece[])>();

        void StepSmoulder()
        {
            foreach (var u in fight.Foes)
            {
                if (u.Embers <= 0 || u.Down || smoulder.ContainsKey(u.Id)) continue;
                var f = Find(u.Id);
                if (f == null || !f.Made) continue;
                var p = new CutPiece[3];
                for (int i = 0; i < 3; i++) p[i] = Hold(Raise(PaperShape.Tongue, f.Heart.x, f.Heart.y, 10, FireInk, 1, f.Fig.Order + 4, 3, wait: .05f * i, up: .1f));
                smoulder[u.Id] = (f, p);
            }
            if (smoulder.Count == 0) return;
            gone.Clear();
            foreach (var kv in smoulder)
            {
                var (f, p) = kv.Value;
                if (f.Of.Down || f.Of.Embers <= 0 || !f.Made) { gone.Add(kv.Key); continue; }
                float left = Mathf.Clamp01((float)(f.Of.Embers / RoadFight.EmberTime)), tall = f.Tall;
                for (int i = 0; i < p.Length; i++)
                {
                    p[i].At = f.Feet + new Vector2((i - 1) * tall * .24f, -f.Lift - tall * (i == 1 ? .62f : .34f));
                    p[i].Size = tall * (i == 1 ? .50f : .38f) * (.5f + .5f * left) * (1 + .10f * Mathf.Sin(time * 17 + i * 2));
                    p[i].Order = f.Fig.Order + 4;
                    p[i].Age = Mathf.Min(p[i].Age, .3f);
                }
            }
            foreach (int id in gone) { foreach (var p in smoulder[id].p) p.Drop(.15f); smoulder.Remove(id); }
        }

        // --- Ranger ---

        /// <summary>His ring is broken and he comes down flat on whoever stands round him.</summary>
        public void Toppled(RoadFoe f, float far)
        {
            f.Slip();
            var at = new Vector2(f.Feet.x, RoadStage.Floor);
            Shock(at, Bow, 3);
            Dust(at.x - far * .5f, RoadStage.Floor + 6, 7);
            Dust(at.x + far * .5f, RoadStage.Floor + 6, 7);
            Shed(at.x, at.y - 20, 8, 300, 380, Rubble, Form.Chip);
            Sfx.Play("quake", 1.25f);
            GameRoot.I.Kick(2, 12);
        }

        readonly Dictionary<int, (RoadFoe foe, SpriteRenderer[] a)> nails = new Dictionary<int, (RoadFoe, SpriteRenderer[])>();
        static readonly Vector2[] Pins = { new Vector2(-.30f, -68), new Vector2(.26f, -104) };

        /// <summary>Arrows through both its feet: there it stays.</summary>
        public void Nail(RoadFoe f)
        {
            if (!f.Made || f.Of.Down || nails.ContainsKey(f.Of.Id)) return;
            var a = new SpriteRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                a[i] = Shaft();
                if (a[i] == null) return;
                a[i].transform.SetParent(world, false);
                a[i].transform.localScale = Vector3.one * Mathf.Clamp(f.Tall / 105, .78f, 1.5f);
            }
            nails[f.Of.Id] = (f, a);
            Dust(f.Feet.x, f.Feet.y, 2);
            Sfx.Once("thud", 1.5f, .05f);
        }

        void StepNails()
        {
            if (nails.Count == 0) return;
            gone.Clear();
            foreach (var kv in nails)
            {
                var (f, a) = kv.Value;
                if (f.Of.Down || f.Of.Nailed <= 0 || !f.Made) { gone.Add(kv.Key); continue; }
                for (int i = 0; i < a.Length; i++)
                {
                    a[i].transform.position = Design.World(f.Feet.x + Pins[i].x * (float)f.Of.Wide * 2, f.Feet.y + 7);
                    // It tears at them before they give.
                    a[i].transform.localRotation = Quaternion.Euler(0, 0, Pins[i].y + (f.Of.Nailed < .5 ? 5 * Mathf.Sin(time * 60 + i) : 0));
                    a[i].sortingOrder = f.Fig.Order + 7;
                }
            }
            foreach (int id in gone)
            {
                foreach (var a in nails[id].a) if (a != null) Loosen(a, Design.FromWorld(a.transform.position), new Vector2(Random.Range(-160f, 160f), -420), Random.Range(-600f, 600f), .4f);
                nails.Remove(id);
            }
        }
    }
}
