using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The Toad's trick on the road (his "build the toad", 2026-12-25; its rules: Rules/RoadToad.cs, its body: RoadFoeBelly.cs): the tongue that shoots out and
    // comes back with a small one, the burst in a slime nobody else has the colour of, what it spits at the three.
    internal sealed partial class RoadFx
    {
        // (Purple as the small ones it has eaten: lime was read as Thorn's doing.)
        static readonly Color[] SlimeInk = Inks(0x2c1650, 0x6a3fb0, 0xa67bf0, 0xeadcff), Slimed = Inks(0x24123f, 0x53308c, 0x7a50bd, 0xb794ee);
        static readonly long[] Slime = { 0x8a5fd0, 0x6a3fb0, 0xa67bf0 };

        static Sprite tongueArt, tongueEnd;
        /// <summary>A bit of the tongue, as long as one makes it; its sticky end.</summary>
        static Sprite TongueArt => tongueArt ??= Snip(16, 64, 16, new Vector2(0, .5f), p =>
        {
            var c = Color.clear;
            float d = Mathf.Abs(p.y) - 20;
            Lay(ref c, Rim, d - 7);
            Lay(ref c, 0x8e2f48, d);
            Lay(ref c, 0xc25566, Mathf.Max(d, -9 - p.y));
            Lay(ref c, 0xe58b8f, Mathf.Max(d, 9 - p.y));
            return c;
        });
        static Sprite TongueEnd => tongueEnd ??= Snip(96, 96, 46, new Vector2(.5f, .5f), p =>
        {
            var c = Color.clear;
            float d = p.magnitude - 33 - 3.5f * Mathf.Sin(Angle(p.y, p.x) * 3 + .8f);
            Lay(ref c, Rim, d - 7);
            Lay(ref c, 0x8e2f48, d);
            Lay(ref c, 0xc25566, Mathf.Max(d, (p - new Vector2(5, 7)).magnitude - 27));
            Lay(ref c, 0xe58b8f, (p - new Vector2(9, 14)).magnitude - 10);
            return c;
        }, 1.2f);

        sealed class Licking
        {
            public RoadTongue Of;
            public RoadFoe By, Prey;
            public readonly SpriteRenderer[] Bits = new SpriteRenderer[TongueBits];
            public SpriteRenderer End;
            /// <summary>Where it caught him; where its end is now; seconds since it came back with nobody.</summary>
            public Vector2 Hit, Tip;
            public float Home = -1;
        }
        const int TongueBits = 8;
        const float Snaps = .08f;
        readonly Dictionary<int, Licking> licks = new Dictionary<int, Licking>();

        /// <summary>Behind the black: what three tongues at once are made of.</summary>
        void AheadToads()
        {
            bool toads = false;
            foreach (var wave in fight.Stop.Waves) foreach (var (kind, _) in wave) toads |= RoadKits.Foes[kind].Gulps > 0;
            if (!toads) return;
            _ = TongueArt;
            _ = TongueEnd;
            int want = snips.Count + 4 * (TongueBits + 1);
            while (snips.Count < want) Stow(NewSnip());
        }

        /// <summary>Whether he hangs on a tongue: where its end is, and how much of the way back it is (0 to 1).</summary>
        public bool OnTongue(RoadUnit prey, out Vector2 at, out float back)
        {
            foreach (var l in licks.Values)
            {
                if (l.Of.Prey != prey || !l.Of.Has || !fight.Tongues.Contains(l.Of)) continue;
                back = Mathf.Clamp01((float)((l.Of.T - RoadTongue.Out) / RoadTongue.Back));
                at = Vector2.Lerp(l.Hit, l.By.Mouth, back * back);
                return true;
            }
            at = default;
            back = 0;
            return false;
        }

        void StepTongues(float dt)
        {
            foreach (var t in fight.Tongues)
            {
                if (licks.ContainsKey(t.Id) || !(Find?.Invoke(t.Of.Id) is RoadFoe by) || !by.Made || !(Find(t.Prey.Id) is RoadFoe prey)) continue;
                var l = licks[t.Id] = new Licking { Of = t, By = by, Prey = prey, Hit = prey.Heart, Tip = by.Mouth, End = Put(TongueEnd, Over + 8) };
                for (int i = 0; i < TongueBits; i++) l.Bits[i] = Put(TongueArt, Over + 7);
                Sfx.Once("swish", Random.Range(1.5f, 1.7f), .06f);
            }
            gone.Clear();
            foreach (var kv in licks)
            {
                var l = kv.Value;
                l.By.TongueOut = true;
                var mouth = l.By.Made ? l.By.Mouth : l.Tip;
                if (fight.Tongues.Contains(l.Of))
                {
                    if (OnTongue(l.Of.Prey, out var at, out _)) l.Tip = at;
                    else
                    {
                        l.Hit = l.Prey.Made ? l.Prey.Heart : l.Hit;
                        l.Tip = Vector2.Lerp(mouth, l.Hit, Mathf.Clamp01((float)(l.Of.T / RoadTongue.Out)));
                    }
                }
                else
                {
                    // Down its throat; or it missed him, and snaps back.
                    l.Home = Mathf.Max(0, l.Home) + dt;
                    if (l.Of.Has || l.Home >= Snaps || !l.By.Made || l.By.Of.Down) { gone.Add(kv.Key); continue; }
                    l.Tip = Vector2.Lerp(l.Tip, mouth, l.Home / Snaps);
                }
                var way = l.Tip - mouth;
                float far = way.magnitude, bow = Mathf.Min(26, far * .10f);
                Vector2 On(float u) => mouth + way * u + new Vector2(0, -bow * 4 * u * (1 - u));
                for (int i = 0; i < TongueBits; i++)
                {
                    Vector2 a = On(i / (float)TongueBits), b = On((i + 1f) / TongueBits), step = b - a;
                    Set(l.Bits[i], a, Points(step), (step.magnitude + 1.5f) / 16, .72f);
                }
                Set(l.End, l.Tip, Points(way), .82f, .82f);
            }
            foreach (int id in gone)
            {
                licks[id].By.TongueOut = false;
                foreach (var r in licks[id].Bits) Stow(r);
                Stow(licks[id].End);
                licks.Remove(id);
            }
        }

        /// <summary>The tongue has him.</summary>
        public void Licked(RoadFoe prey)
        {
            Unstick(prey);
            Raise(PaperShape.Pow, prey.Heart.x, prey.Heart.y, 34, SlimeInk, .16f, Over + 9, 6, Random.Range(0, 60f), more: new Vector4(.2f, .5f), down: 0);
        }

        /// <summary>It is down; every one sounds deeper than the one before.</summary>
        public void Gulped(RoadFoe f, int many)
        {
            Sfx.Once("gulp", 1.35f - .09f * many, .03f);
            if (many < f.Of.Of.Gulps) return;
            Dust(f.Feet.x, f.Feet.y, 6);
            GameRoot.I.Kick(0, 3);
        }

        /// <summary>Three joined have struck it with so many in it.</summary>
        public void Burst(RoadFoe f, int many, float far)
        {
            var at = f.Heart;
            var floor = new Vector2(f.Feet.x, RoadStage.Floor);
            Raise(PaperShape.Blast, at.x, at.y, far * 1.1f, SlimeInk, .40f, Over + 3, 13, Random.Range(-30f, 30f), more: new Vector4(.12f, .56f), up: .04f, down: 0);
            Raise(PaperShape.Wave, floor.x, floor.y + 4, far * 1.35f, SlimeInk, .42f, MaskClimbScreen.CutOrder + 1, 7, more: new Vector4(.24f, 0), up: 0, down: 0, flat: .19f);
            Lay(PaperShape.Patch, floor, far, Slimed, 1.3f, up: .06f, down: .5f);
            Shed(at.x, at.y, 10 + 2 * many, 120, 900, Slime, Form.Lump, 1.5f);
            Shed(at.x, at.y, 8, 120, 700, Skins[Mathf.Clamp(f.Of.Kind, 0, Skins.Length - 1)], Form.Lump, 2.2f);
            PaperLight.Press(floor, -2.4f, far, .7f);
            PaperLight.Ripple(floor, 2.6f, far * 2.2f, 120, .7f, 30);
            Glow(floor, SlimeInk[2], 1.7f, far * 2.6f, .45f, 130);
            Sfx.Play("splat", .62f);
            Sfx.Play("explode", .9f);
            GameRoot.I.Kick(4, 12);
        }

        /// <summary>They fly out of its mouth: at the three, or as it falls.</summary>
        public void Out(RoadFoe f, bool spits)
        {
            var at = f.Mouth;
            Raise(PaperShape.Pow, at.x, at.y, spits ? 96 : 70, SlimeInk, .22f, Over + 5, 9, Random.Range(0, 60f), more: new Vector4(.3f, .5f), down: 0);
            Shed(at.x, at.y, spits ? 9 : 6, spits ? -420 : 60, 460, Slime, Form.Lump, 1.2f);
            Sfx.Play("splat", spits ? .8f : 1);
        }
    }
}
