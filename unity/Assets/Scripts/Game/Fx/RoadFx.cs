using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// What the heroes do on the road (2026-12-23), drawn with ink since 2026-12-25 (PaperStack's road shapes, RoadInk.shader): what is solid has a
    /// dark line round it, what is only power has none and three or four hard colours. Each has one picture and it
    /// only grows with two and three joined: a wall breaks out of the road before Stone, Fire's ball bursts and who dies in it
    /// bursts after it, Ranger's arrows go into the biggest one. A round block is another picture each: the great wall, Fire's sun,
    /// Ranger's great arrow. A ring that closes round a monster says when its heavy blow falls. It reads the rules' lists and
    /// events, it decides nothing. The ones he takes in and the other weapons: RoadFxSkills.cs.
    /// </summary>
    internal sealed partial class RoadFx
    {
        const int Bow = 0, Fire = 1, Stone = 6;
        /// <summary>Over the monsters, under the masks; just behind the masks; before them.</summary>
        public const int Over = 20902;
        const int Behind = RoadHero.Top - 24, Before = RoadHero.Top + 26;

        readonly Transform world;
        readonly RoadFight fight;
        readonly PaperStack cuts;
        /// <summary>The pieces behind the black (First), and the picture they are gone in.</summary>
        readonly List<CutPiece> first = new List<CutPiece>();
        int shown;
        // The road's own dust, what breaks up out of it and what flies out of it.
        readonly Color[] dustInk, earth;
        readonly long[] clods;
        float time;
        /// <summary>How many monsters fly through the air right now.</summary>
        public int Flung;
        /// <summary>How much of a knock the hare's landings give the view (less where he shows himself over and over).</summary>
        public float Shakes = 1;
        // Bursts in this frame: they shake the picture once, together.
        int bursts;

        public RoadFx(Transform world, RoadFight fight, FieldLook look)
        {
            this.world = world;
            this.fight = fight;
            bool fen = look == PaperField.Fen, snow = look == PaperField.Snow;
            // (The fen's was green once: that is Thorn's colour, and his skills are not everywhere. It is the planks' and the mud's now.)
            dustInk = snow ? Inks(Line, 0x86a6cf, 0xc3d8ec, 0xffffff) : fen ? Inks(Line, 0x7c6a58, 0xb09a80, 0xd8c6a8) : Inks(Line, 0xa87048, 0xe0b080, 0xf6d9b0);
            earth = snow ? Inks(Line, 0x5a7fae, 0x9dbbdd, 0xe6f0f9) : fen ? Inks(Line, 0x4c3c34, 0x7a6450, 0xa88e6e) : Inks(Line, 0x6b3d2a, 0xa0623c, 0xd08e56);
            clods = snow ? new long[] { 0xe6eff8, 0xa9c3e0 } : fen ? new long[] { 0x6e5844, 0x4a3a30 } : new long[] { 0x8a4f2e, 0x6b3a24 };
            // All of it is got ready behind the black: nothing is painted or made in the frame of a blow.
            Paint();
            if (PaperStack.Ready) cuts = new PaperStack(world, PaperStack.Most);
            for (int i = 0; i < MostBits; i++)
            {
                var go = new GameObject("bit");
                go.transform.SetParent(world, false);
                var b = new Bit { R = go.AddComponent<SpriteRenderer>() };
                b.R.sharedMaterial = Fx.AlphaMaterial;
                b.R.enabled = false;
                bits.Add(b);
            }
            // (Twice as many as one herd: the last one may still be running out of the picture.)
            if (fight.Heroes.Exists(h => h.Kind == Ram)) for (int i = 0; i < 2 * Herds.Length; i++) Rest(OneMore());
        }

        // --- Putting a piece on the stage ---

        /// <summary>The line round everything solid.</summary>
        const long Line = 0x1a1322;
        static Color[] Inks(params long[] hex)
        {
            var c = new Color[hex.Length];
            for (int i = 0; i < c.Length; i++) c[i] = Design.Hex(hex[i]);
            return c;
        }
        // What is power, from its deep edge to its white-hot middle: each hero has his own four colours, and nobody else has them.
        static readonly Color[] FireInk = Inks(0xb32a18, 0xf2701d, 0xffc23a, 0xfff3b0), SkyInk = Inks(0x1b4fb0, 0x3f9bf0, 0xaee6ff, 0xffffff),
            LeafInk = Inks(0x23692f, 0x58b03a, 0xb9e85c, 0xf3ffc4), BoltInk = Inks(0xc25a08, 0xffc21f, 0xfff7b8, 0xffffff), ColdInk = Inks(0x2a6fc0, 0x6cc4f2, 0xd2f3ff, 0xffffff),
            RamInk = Inks(0x8a1520, 0xdc3030, 0xff9d7a, 0xfff0d8), RockInk = Inks(0x54483f, 0xa8927a, 0xe6d3b0, 0xfff6e0), HurtInk = Inks(0x8e1420, 0xff4a36, 0xffe0c0, 0xffffff);
        // What is solid: its line, its side in the shade, its colour, its side in the light, one more.
        static readonly Color[] Stones = Inks(Line, 0x6b5f59, 0x9b8e84, 0xcdc1b2, 0x93a045), Ices = Inks(Line, 0x5aa7dd, 0xa9dcf8, 0xe4f8ff, 0xffffff),
            Thorns = Inks(Line, 0x2a6830, 0x4a9e3a, 0x9bd85a), Feathered = Inks(Line, 0x1f5cb8, 0x3f9bf0, 0x9fdcff), Seeds = Inks(Line, 0x4e2c18, 0x8f5a2c, 0xdba360);

        static Color[] Ream(int kind) => kind == Fire ? FireInk : kind == Thorn ? LeafInk : kind == Lightning ? BoltInk : kind == Frost ? ColdInk : kind == Stone ? RockInk : kind == Ram ? RamInk : kind == Hyena ? PinkInk : kind == Mosquito ? VioletInk : kind == Hare ? JadeInk : kind == Llama ? WoolInk : SkyInk;
        static Color Light(int kind) => RoadHue.Of(kind);

        CutPiece Raise(PaperShape shape, float x, float y, float size, Color[] inks, float life, int order, float count = 9, float turn = 0, float wait = 0,
            Vector4 more = default, float up = .06f, float down = .2f, float flat = 1, float line = 3.7f)
        {
            var p = new CutPiece
            {
                Shape = shape, At = new Vector2(x, y), Size = size, Count = count, Turn = turn, Life = life, Wait = wait, Up = up, Down = down, Inks = inks,
                More = more, Order = order, Flat = flat, Line = line
            };
            return cuts != null ? cuts.Add(p) : p;
        }

        /// <summary>One piece of what is solid and one of what is power, a few px small, in the pictures behind the black (GameRoot.Go waits for three): so the graphics card
        /// knows both before the first blow. On a PC that has never drawn them the first small block held the fight a sixth of a second. They go by
        /// pictures, not by time: a screen moves on once before its first picture is drawn.</summary>
        public void First(Vector2 at)
        {
            first.Add(Raise(PaperShape.Rocks, at.x, at.y, 8, Stones, 1, Over));
            first.Add(Raise(PaperShape.Blast, at.x, at.y, 8, FireInk, 1, Over));
            foreach (var p in first) p.Held = true;
            if (Fries && PanArt() is Sprite art)
            {
                firstPan = Put(art, Over);
                Set(firstPan, at, 0, .03f, .03f);
            }
            FirstFaces(at);
            FirstHare(at);
            FirstMosquito(at);
            FirstLlama(at);
            FirstFinds(at);
            shown = Time.frameCount + 2;
        }

        /// <summary>Something that lies on the road, under everybody's feet.</summary>
        CutPiece Lay(PaperShape shape, Vector2 at, float size, Color[] inks, float life, float count = 6, float turn = 0, float up = .07f, float down = .3f, Vector4 more = default) =>
            Raise(shape, at.x, at.y, size, inks, life, MaskClimbScreen.CutOrder, count, turn, 0, more, up, down, shape == PaperShape.Torn || Around ? PaperLight.Squash : Mathf.Min(PaperLight.Squash, RoadHalf / size), 3);
        /// <summary>px from the middle of the road to its edge: what lies on it does not hang over.</summary>
        const float RoadHalf = 52;

        static readonly Color[] Burnt = Inks(0x5a2c1e, 0x2a1418, 0xf2701d, 0xffc23a), Frozen = Inks(0x1f4f8c, 0x4f9ad4, 0x93d0f2, 0xd8f3ff), Rooted = Inks(Line, 0x2a6830, 0x9bd85a),
            Cracked = Inks(Line, 0xc25a08, 0xffe14a), Riven = Inks(Line, 0x8e1420, 0xff5a3a);

        /// <summary>The mark of a blow: a star with straight sides, each hero's another. `size`: px to its points.</summary>
        CutPiece Mark(int kind, float x, float y, float size, float life, int order, float wait = 0)
        {
            var had = Joined(PaperShape.Pow, Ream(kind), x, y, size, order);
            if (had != null) return had;
            // Ranger's is long and thin, as his arrows fly; Frost's has six points; Stone's is blunt, Ram's rough, Thorn's many leaves, the hyena's a star with five, the hare's one with six fat ones, the mosquito's four needles.
            float turn = kind == Bow ? Random.Range(-14f, 14f) : Random.Range(0, 60f), count = kind == Bow ? 4 : kind == Frost ? 6 : kind == Thorn ? 8 : kind == Stone ? 8 : kind == Hyena ? 5 : kind == Hare ? 6 : kind == Mosquito ? 4 : kind == Llama ? 7 : 10;
            var more = kind == Bow ? new Vector4(.12f, .80f, 0, .55f) : kind == Frost ? new Vector4(.15f, .66f) : kind == Thorn ? new Vector4(.2f, .52f) : kind == Stone ? new Vector4(.35f, .42f, .15f) : kind == Hyena ? new Vector4(.15f, .52f) : kind == Hare ? new Vector4(.28f, .56f) : kind == Mosquito ? new Vector4(.16f, .74f) : kind == Llama ? new Vector4(.34f, .50f) : new Vector4(.40f, .50f);
            return Noted(Raise(PaperShape.Pow, x, y, size, Ream(kind), life, order, count, turn, wait, more, down: 0));
        }

        /// <summary>Fire goes off.</summary>
        CutPiece Boom(float x, float y, float size, float life, int order, float count, float wait = 0) =>
            (wait > 0 ? null : Joined(PaperShape.Blast, FireInk, x, y, size, order)) ?? Noted(Raise(PaperShape.Blast, x, y, size, FireInk, life, order, count, Random.Range(-30f, 30f), wait, new Vector4(.12f, .56f), .04f, 0));

        // Many struck on one spot in one moment are one bigger mark, or nobody could read any of them.
        readonly List<CutPiece> marks = new List<CutPiece>();
        CutPiece Noted(CutPiece p) { marks.Add(p); return p; }
        CutPiece Joined(PaperShape shape, Color[] inks, float x, float y, float size, int order)
        {
            for (int i = marks.Count - 1; i >= 0; i--)
            {
                var p = marks[i];
                if (!p.Alive || p.Age > .16f) { marks.RemoveAt(i); continue; }
                if (p.Shape != shape || p.Inks != inks) continue;
                float far = (p.At - new Vector2(x, y)).magnitude;
                if (p.Order == order && p.Size < size * 1.9f && far < size * .95f) { p.Size = Mathf.Max(p.Size, Mathf.Min(size * 1.5f, p.Size * 1.09f)); return p; }
                if (p.Size >= size * 1.2f && far < p.Size * .75f) return p;
            }
            return null;
        }

        /// <summary>Its light on whoever stands round it: a breath of it, the colours of the thing itself do the rest.</summary>
        static void Glow(Vector2 at, Color colour, float power, float reach, float life, float high = 50) => PaperLight.Flash(at, colour, power * .22f, reach * .75f, life * .8f, high);

        void FlameAt(Vector2 at, float high, float wait, float life) =>
            Raise(PaperShape.Tongue, at.x, at.y, high, FireInk, life, Design.Depth(at.y) + 2, 3, wait: wait, up: .09f, down: life * .5f);

        /// <summary>The floor gives under a blow: `size` 1 to 3; from two on a wave of the hero's colour runs out along it.</summary>
        void Shock(Vector2 at, int kind, int size)
        {
            PaperLight.Press(at, -1.4f - .4f * size, 90 + 45 * size, .45f + .12f * size);
            PaperLight.Ripple(at, .8f + .7f * size, 240 + 90 * size, 40 + 30 * size, .5f + .2f * size, 30);
            Glow(at, Light(kind), .8f + .25f * size, 220 + 120 * size, .4f + .12f * size, 80);
            // (Where they stand in the middle the deck shows how far it goes: Sweeps.)
            if (size > 2 && !(Around && at == Heart)) Raise(PaperShape.Wave, at.x, at.y + 4, 90 + 75 * size, Ream(kind), .30f + .05f * size, MaskClimbScreen.CutOrder + 1, 4 + size, more: new Vector4(.24f, 0), up: 0, down: 0, flat: Low);
        }

        /// <summary>A puff of the road's dust where a foot or a body comes down.</summary>
        public void Dust(float x, float y, int amount)
        {
            float size = 20 + 6.5f * amount;
            Raise(PaperShape.Puff, x, y + 2, size, dustInk, .3f + .02f * amount, Design.Depth(y) + 1);
            // A footstep's little wave only where a place is free: it takes none from a blow's. A blow's own big dust always has one.
            if (amount >= 3 && (amount >= 8 || PaperLight.Room)) PaperLight.Ripple(new Vector2(x, y), .22f * amount, 60 + 40 * amount, 26 + 6 * amount, .4f, 8);
        }

        // --- What happens ---

        /// <summary>A hero strikes by himself.</summary>
        public void Blow(RoadHero h, RoadFoe at)
        {
            if (h.Of.Kind == Stone || h.Of.Kind == Ram)
            {
                var p = at != null ? at.Heart : h.Bodied ? h.Lands(0) : new Vector2(h.At.x + 90, h.Floor - 50);
                Mark(h.Of.Kind, p.x - 8 * h.Way, p.y, 46, .2f, Over);
                Sfx.Once("thud", Random.Range(1.05f, 1.2f), .08f);
            }
            // (The llama spits: that is heard as it leaves his mouth.)
            else if (h.Of.Kind != Llama) Sfx.Once(h.Of.Kind == Fire ? "burn" : "swish", Random.Range(1.05f, 1.25f), .09f);
        }

        /// <summary>A hero's skill happens. `off`: px from the one in front to the nearest of them.</summary>
        public void Act(RoadHero h, int size, float off)
        {
            // (What the hare does begins with his leap: Leaps.)
            if (h.Of.Kind == Hare) { Picked(h, size); return; }
            if (Around) Sweeps(h, size, off);
            Picked(h, size);
            // (What the mosquito does: Flurries, Pricked.)
            if (h.Of.Kind == Mosquito) return;
            if (h.Of.Kind == Llama) { Knits(h, size); return; }
            var at = new Vector2((float)(h.Of.X + h.Of.Wide), RoadStage.Floor);
            if (h.Of.Kind == Ram || h.Of.Kind == Thorn || h.Of.Kind == Frost)
            {
                if (fight.Front != null) at.x = (float)(fight.Front.X + fight.Front.Wide);
                Taken(h, size, at + new Vector2(off, 0));
                return;
            }
            if (h.Of.Kind == Hyena) { Pastes(h, size); return; }
            if (size == RoadFight.Round) { Own(h, at); return; }
            if (h.Of.Kind == Stone)
            {
                if (Around)
                {
                    StoneRound(size, false);
                    MaskClimbScreen.BlowSound(Stone, size == 3);
                    if (h.Of.Arm == 2) Sfx.Play("flip", 1.12f - .08f * size);
                    if (h.Of.Arm == 3) Swings(size);
                    GameRoot.I.Kick(0, 2 + 2 * size);
                    if (h.Of.Arm == 1) { Glow(Heart, Light(Lightning), 1 + .3f * size, 360 + 120 * size, .35f, 110); Sfx.Play("zap", 1.25f - .12f * size); }
                    return;
                }
                if (h.Of.Arm == 2) { Tosses(size); return; }
                // The wall itself is StepWall's; this is the road that breaks where it comes up.
                Shock(at + new Vector2(50, 0), Stone, size);
                Dust(at.x + 96 + 14 * size, at.y + 10, 3 + 2 * size);
                Shed(at.x + 60, at.y - 20, 2 + 2 * size, 220 + 60 * size, 460 + 80 * size, Rubble, Form.Chip);
                MaskClimbScreen.BlowSound(Stone, size == 3);
                GameRoot.I.Kick(size, 2 + 2 * size);
                if (h.Of.Arm == 3) Swings(size);
                if (h.Of.Arm != 1) return;
                Glow(at + new Vector2(150, 0), Light(Lightning), 1 + .3f * size, 300 + 120 * size, .35f, 110);
                Sfx.Play("zap", 1.25f - .12f * size);
            }
            else if (h.Of.Kind == Fire && h.Of.Arm == 1) Lit(h, size, at);
            else if (h.Of.Kind == Fire)
            {
                var p = h.Lands(size);
                Boom(p.x, p.y, 48 + 16 * size, .3f, Under(h), 7 + size);
                Sfx.Play(size == 3 ? "charge" : "fireball", size == 3 ? .8f : 1.15f - .12f * size);
            }
            else
            {
                var p = h.Lands(size);
                Mark(Bow, p.x, p.y, 62 + 22 * size, .3f, Under(h));
                Sfx.Play(size == 1 ? "whoosh" : "gust", size == 1 ? 1.15f : size == 2 ? 1 : .85f);
                if (size > 1) Shed(p.x, p.y, 2 * size, 40, 380, Feathers, Form.Feather);
                if (size < 3) return;
                Shock(new Vector2(h.At.x, Around ? h.Floor : RoadStage.Floor), Bow, 3);
                GameRoot.I.Kick(-4 * h.Way, 2);
            }
        }

        /// <summary>A monster is struck.</summary>
        public void Hit(RoadFoe f, RoadEvent e)
        {
            // (Bowled over by one of its own: RoadFxHoop.cs has drawn it.)
            if (f.Skittled) return;
            var at = f.Heart;
            var who = e.By >= 0 ? fight.Heroes[e.By] : null;
            if (who != null && fight.Treat > 0) struckAt[who.Seat % 3] = at;
            if (who != null && who.Kind == Llama) { Spat(f, e); return; }
            if (Along(f, e)) return;
            if (who != null && who.Kind == Mosquito) return;
            if (who != null && (who.Kind == Ram || who.Kind == Thorn || who.Kind == Frost)) { Taken(f, e, who.Kind); return; }
            if (who != null && who.Kind == Hyena) { Teased(f, e); return; }
            if (who != null && who.Kind == Hare) { Pressed(f, e); return; }
            bool bow = who != null && who.Kind == Bow;
            if (e.Size == RoadFight.Round)
            {
                if (bow) Pierced(at, Under(f)); else FlameAt(f.Feet + new Vector2(0, 4), Mathf.Clamp(f.Tall * .8f, 90, 230), Random.Range(0, .08f), .8f);
                Sfx.Once("hit", .9f, .05f);
                return;
            }
            bool stone = who != null && who.Kind == Stone;
            bool rolled = stone && e.Size == 3 && Rolled(e.By);
            if (stone && who.Arm == 1 && e.Size > 0 && !rolled) { Jump(at, e.Size); Sfx.Once("hit", Random.Range(1.1f, 1.3f), .04f); return; }
            // What the pan costs is seen by who flies and who lies where: no mark over any of them.
            if (stone && who.Arm == 2 && e.Size > 0 && !rolled) { Sfx.Once("hit", Random.Range(1, 1.2f), .06f); return; }
            if (bow)
            {
                Mark(Bow, at.x, at.y, e.Size == 0 ? 34 : who.Pick == 2 && who.Arm == 0 ? 56 : 80, .22f, Over + 1);
                if (e.Size > 0) Shed(at.x, at.y, 1, 120, 320, Feathers, Form.Feather);
            }
            else if (rolled && f.Of.Down) Shed(at.x, at.y, 2, 220, 420, Rubble, Form.Chip);
            else if (stone && e.Size > 0)
            {
                Mark(Stone, at.x - 14, at.y, 60 + 12 * Mathf.Min(3, e.Size), .24f, Over + 1);
                Shed(at.x, at.y, 1, 160, 340, Rubble, Form.Chip);
            }
            if (e.Size > 0) Sfx.Once("hit", Random.Range(1, 1.2f), .05f); else Sfx.Once("paper_light", Random.Range(.95f, 1.15f), .07f);
        }

        /// <summary>A small flame at the feet of one that burns.</summary>
        public void Lick(Vector2 feet, float tall) => FlameAt(feet + new Vector2(0, 4), Mathf.Clamp(tall * .95f, 80, 230), 0, .55f);

        /// <summary>One that died in Fire's skill bursts at this place of the ground and burns the ones beside it; every one of a chain a tone higher.</summary>
        public void Pop(double x, double z, int link)
        {
            var at = RoadStage.At(x, z);
            Boom(at.x, at.y - 48, 88, .3f, Over + 1, 8);
            Glow(at, Light(Fire), .9f, 230, .3f, 80);
            Shed(at.x, at.y - 60, 2, 220, 560, Embers, Form.Spark);
            Sfx.Once("explode", Mathf.Min(2, 1.25f + .09f * link), .025f);
            bursts++;
        }

        /// <summary>A big one goes up in Fire's skill.</summary>
        public void Blast(RoadFoe f)
        {
            var at = f.Heart;
            float wide = Mathf.Clamp(f.Tall * .85f, 120, 230);
            Boom(at.x, at.y, wide, .36f, Over + 1, 11);
            Glow(f.Feet, Light(Fire), 1.2f, 360, .4f, 100);
            Shed(at.x, at.y, 6, 320, 700, Embers, Form.Spark);
            Sfx.Once("explode", 1.05f, .04f);
            bursts += 2;
        }

        /// <summary>A monster strikes.</summary>
        public void Claw(RoadFoe f, float x)
        {
            Sfx.Once("swish", f.Of.Of.Boss ? .7f : Random.Range(.85f, 1), .1f);
            if (!f.Of.Of.Boss) return;
            Dust(x, RoadStage.Floor, 7);
            Sfx.Play("thud", .7f);
            GameRoot.I.Kick(-6, 6);
        }

        /// <summary>A hero is struck.</summary>
        public void Harm(RoadHero h, double amount)
        {
            Raise(PaperShape.Slash, h.At.x + 14 * h.Way, h.At.y, amount >= 20 ? 124 : 90, HurtInk, .28f, Before + 4, amount >= 20 ? 8 : 6, 84, up: .09f, down: 0);
            Sfx.Once("hit", .85f, .09f);
        }

        /// <summary>A shot comes down at this place of the ground.</summary>
        public void Land(RoadLook look, double x, double z, int size)
        {
            var at = RoadStage.At(x, z);
            if (look == RoadLook.Spark)
            {
                Boom(at.x, at.y - 46, 38, .28f, Over, 6);
                Sfx.Once("burn", 1.3f, .1f);
                return;
            }
            if (look == RoadLook.Seed) return;
            if (look == RoadLook.Pepper) { PepperLands(at, size); return; }
            if (look == RoadLook.Paste) { PasteLands(at); return; }
            if (look == RoadLook.Sun) { if (Around) SunkRound(); else Sunk(at); return; }
            if (look == RoadLook.Spike || look == RoadLook.RainArrow) { LandPick(look, at, size); return; }
            if (look != RoadLook.FireBall) return;
            // One: a burst. Two: a bigger one with flames round it. Three: two bursts, a ring of high flames, a wave along the road.
            float hole = size == 1 ? 60 : size == 2 ? 104 : 190, wide = size == 1 ? 96 : size == 2 ? 158 : 262, high = 66 + 30 * size, life = .3f + .1f * size;
            Sweeps(Fire, at, RoadFight.Covers(look, size));
            Lay(PaperShape.Scorch, at, hole, Burnt, .5f + .28f * size, up: .12f, down: .5f);
            Boom(at.x, at.y - 34 - 20 * size, wide, life, Over, 8 + 2 * size);
            if (size == 3) Boom(at.x + 30, at.y - 150, 150, .46f, Over + 1, 9, .06f);
            float a0 = Random.Range(0, 6.28f);
            int flames = 2 * size + (size == 3 ? 1 : 0);
            for (int i = 0; i < flames; i++)
            {
                float a = a0 + (i + Random.Range(-.2f, .2f)) * Mathf.PI * 2 / flames;
                FlameAt(at + new Vector2(Mathf.Cos(a) * hole * 1.05f, Mathf.Sin(a) * hole * 1.05f * PaperLight.Squash), high * Random.Range(.72f, 1.16f), i % 3 * .035f, .5f + .14f * size);
            }
            Shock(at, Fire, size);
            Shed(at.x, at.y - 50, 2 + 3 * size, 160 + 50 * size, 440 + 120 * size, Embers, Form.Spark);
            Sfx.Play("explode", 1.28f - .16f * size);
            GameRoot.I.Kick(1 + size, size == 3 ? 11 : 3 * size);
        }

        /// <summary>One of them is out: it goes up in scraps, a big one shakes the picture. `by`: whose block it was (the mask's number); what flies then is in his colour.</summary>
        public void Fell(RoadFoe f, int size, int by = -1)
        {
            bool boss = f.Of.Of.Boss, small = f.Of.Of.Tall < 100;
            // Lumps of its own colour and a puff, no cloud of snippets.
            var lumps = size > 0 && by >= 0 && by < Dyed.Length && !boss ? Dyed[by] : Skins[Mathf.Clamp(f.Of.Kind, 0, Skins.Length - 1)];
            Shed(f.Feet.x, f.Heart.y, boss ? 18 : small ? 1 : 5, 300 + 60 * Mathf.Min(3, size), 640 + 60 * Mathf.Min(3, size), lumps, Form.Lump, boss ? 1.9f : small ? .9f : 1.3f,
                Mathf.Max(0, f.Feet.y - f.Heart.y - 60));
            if (small && by != Hare) Raise(PaperShape.Puff, f.Feet.x, f.Feet.y - 14, 34, dustInk, .30f, Design.Depth(f.Feet.y) + 2);
            Sfx.Once(small ? "paper_crush" : "crinkle", Random.Range(.9f, 1.1f), .04f);
            if (boss) Shock(f.Feet, Fire, 3);
            else if (!small) { GameRoot.I.Kick(4, 5); Dust(f.Feet.x, f.Feet.y, 6); }
        }
        // Each hero's colour and a darker one of it, by the mask's number (RoadHue).
        static readonly long[][] Dyed =
        {
            new long[] { 0x55abff, 0x2f78c4 }, new long[] { 0xffb52e, 0xd0701c }, new long[] { 0xd9bfff, 0x9678c8 }, new long[] { 0xa4f060, 0x5c9c30 }, new long[] { 0xfff08c, 0xc8a83c }, new long[] { 0x7fecf5, 0x3c9cb8 },
            new long[] { 0xfff3dc, 0xb8a68c }, new long[] { 0x9ff0d6, 0x4ca48c }, new long[] { 0xff6a48, 0xb03824 }, new long[] { 0xcfe3fa, 0x7c94b4 }, new long[] { 0xff74d0, 0xb8307c }, new long[] { 0x14c8a2, 0x0c7a68 },
            new long[] { 0xc300ff, 0x8a0fc0 }, new long[] { 0x3a5cff, 0x2440c4 }
        };
        // Each monster's own two colours (RoadKits.Foes, in that order).
        static readonly long[][] Skins =
        {
            new long[] { 0x7b983c, 0x4c7432 }, new long[] { 0x82993e, 0x356a3c }, new long[] { 0xa04e2b, 0x5e3897 }, new long[] { 0x5f7294, 0xa8413f }, new long[] { 0x3f6b3a, 0x28563f },
            new long[] { 0x7650bd, 0x4b3090 }, new long[] { 0x2f8a7d, 0xbb7f40 }, new long[] { 0x5f4694, 0xbb7f40 }, new long[] { 0x3f8472, 0x246464 }, new long[] { 0x857ca3, 0xb48745 },
            new long[] { 0xd9a03a, 0x8d2f3f }, new long[] { 0x3d4a68, 0xf0ede6 }, new long[] { 0x7a5038, 0x4c3030 }
        };

        // --- What flies ---

        sealed class Flying
        {
            public RoadShot Of;
            /// <summary>The thing itself: an arrow, a thorn, a seed.</summary>
            public CutPiece Dart;
            public CutPiece Body;
            /// <summary>The hyena's poster, his dartboard or his box (RoadFxFace.cs); a paper plane, and its eyes (RoadFxHare.cs).</summary>
            public SpriteRenderer Sheet, Eyes;
            public float Grown;
            public PaperLight.Lamp Lamp;
            /// <summary>How far from its way its picture starts: at the flame, at the bow.</summary>
            public Vector2 Last, Off;
            /// <summary>An arrow of the rain (RoadFxPicks.cs): how far out in their fan (0 to 1; attacked from all sides under 0 to the left), where it set out, how long it was under way a frame
            /// ago, whether it goes straight on to another one.</summary>
            public float Beside;
            public Vector2 From;
            public double Was = -1;
            public bool Straight;
        }
        readonly Dictionary<int, Flying> flying = new Dictionary<int, Flying>();
        readonly List<int> gone = new List<int>();

        void StepShots(IEnumerable<RoadHero> heroes)
        {
            foreach (var s in fight.Shots)
            {
                if (s.Wait > 0) continue;
                if (!flying.TryGetValue(s.Id, out var v)) flying[s.Id] = v = Launch(s, heroes);
                var at = Way(v, s);
                var way = at - v.Last;
                if (way.sqrMagnitude < .01f) way = RoadStage.At(s.X1, s.Z1) - RoadStage.At(s.X0, s.Z0) - new Vector2(0, Mathf.Max(0, (float)s.High));
                float turn = Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg;
                // A skill goes before the masks, what they shoot by themselves behind them.
                int over = s.Size > 0 ? Before : Over - 6;
                if (v.Dart != null)
                {
                    v.Dart.Order = over + 2;
                    v.Dart.At = at;
                    v.Dart.Turn = turn;
                }
                if (v.Body != null)
                {
                    v.Body.At = at;
                    v.Body.Order = over;
                    v.Body.Turn = turn;
                    // The ball is small in his mouth and has its size when it comes down; the sun turns as it grows.
                    if (s.Look == RoadLook.FireBall) v.Body.Size = Ball(s.Size) * Mathf.Lerp(.55f, 1, (float)(s.T / s.Time));
                    else if (s.Look == RoadLook.Sun)
                    {
                        v.Body.Size = Mathf.Lerp(90, 170 + 13 * Mathf.Min(12, crowd), (float)(s.T / s.Time));
                        v.Body.Turn = time * 130;
                        // Whole until it is down: past that age a burst gets its hole.
                        v.Body.Age = Mathf.Min(v.Body.Age, .28f);
                    }
                }
                if (v.Sheet != null) { if (s.Look == RoadLook.Plane) StepPlane(v, s, at, turn); else if (s.Look == RoadLook.Spit) StepSpit(v, s, at, turn); else StepSheet(v, s, at); }
                if (v.Lamp != null) v.Lamp.At = new Vector2(at.x, RoadStage.At(s.X, s.Z).y);
                v.Last = at;
            }
            gone.Clear();
            foreach (var kv in flying) if (!fight.Shots.Contains(kv.Value.Of)) gone.Add(kv.Key);
            foreach (int id in gone)
            {
                var v = flying[id];
                flying.Remove(id);
                v.Dart?.Kill();
                Stow(v.Sheet);
                Stow(v.Eyes);
                v.Body?.Drop(.08f);
                v.Lamp?.Drop();
            }
        }

        static Vector2 Place(RoadShot s) => RoadStage.At(s.X, s.Z) - new Vector2(0, (float)s.Y);
        /// <summary>1 as it leaves the weapon, 0 once it is on its way.</summary>
        static float Leaving(RoadShot s) { float u = 1 - Mathf.Clamp01((float)(s.T / s.Time)); return u * u; }
        static float Ball(int size) => size == 1 ? 23 : size == 2 ? 40 : 66;

        // What flies, by the number the shader knows it by (RoadInk.cginc, Dart).
        const float Arrow = 0, Quarrel = 1, Prick = 2, Icicle = 3, Grain = 4;

        Flying Launch(RoadShot s, IEnumerable<RoadHero> heroes)
        {
            var at = Place(s);
            var v = new Flying { Of = s };
            foreach (var h in heroes)
                if (h.Of.Seat == s.By && h.Bodied && s.Look != RoadLook.Plane)
                    v.Off = h.Weapon - at;
            v.Last = at += v.Off * Leaving(s);
            CutPiece Held(CutPiece p) { p.Held = true; return p; }
            void Dart(float length, float what = Arrow, Color[] ink = null) => v.Dart = Held(Raise(PaperShape.Dart, at.x, at.y, length, ink ?? Feathered, 1, Over - 4, more: new Vector4(what, 0), up: 0, line: length < 100 ? 3 : 3.7f));
            void Streak(float thick, float length) => v.Body = Held(Raise(PaperShape.Streak, at.x, at.y, thick, SkyInk, 1, Over - 6, more: new Vector4(length, 0), up: .05f));
            switch (s.Look)
            {
                case RoadLook.Arrow: Dart(78); break;
                case RoadLook.Spine: Dart(62, Prick, Thorns); break;
                case RoadLook.Shard: Dart(60, Icicle, Ices); break;
                case RoadLook.Bolt:
                    Dart(150 + 28 * s.Size, Quarrel);
                    Streak(9 + 3.5f * s.Size, 200 + 60 * s.Size);
                    break;
                case RoadLook.LongArrow:
                    Dart(142 + 10 * s.Size);
                    Streak(9 + s.Size, 150 + 25 * s.Size);
                    break;
                case RoadLook.GreatArrow:
                    Dart(310);
                    Streak(26, 420);
                    break;
                case RoadLook.Sun:
                    crowd = 0;
                    foreach (var f in fight.Foes) if (!f.Down && f.X - f.Wide < (fight.Front?.X ?? 0) + RoadFight.View) crowd++;
                    v.Body = Held(Raise(PaperShape.Blast, at.x, at.y, 90, FireInk, 1, Before, 15, more: new Vector4(0, .34f)));
                    v.Lamp = PaperLight.Hold(at, Light(Fire), .9f, 640, 170);
                    break;
                case RoadLook.Spark:
                    v.Body = Held(Raise(PaperShape.Ball, at.x, at.y, 11, FireInk, 1, Over - 6));
                    break;
                case RoadLook.Seed: LaunchSeed(v, s); break;
                case RoadLook.Pepper: LaunchPepper(v, s); break;
                case RoadLook.Spike: case RoadLook.RainArrow: LaunchPick(v, s, heroes); break;
                case RoadLook.Paste: case RoadLook.Face: case RoadLook.Box: LaunchFace(v, s, at, heroes); break;
                case RoadLook.Plane: LaunchPlane(v, s, at); break;
                case RoadLook.Spit: Spits(v, s, heroes); break;
                default:
                    v.Body = Held(Raise(PaperShape.Ball, at.x, at.y, Ball(s.Size) * .55f, FireInk, 1, Over - 6));
                    v.Lamp = PaperLight.Hold(at, Light(Fire), .35f + .12f * s.Size, 180 + 70 * s.Size, 90);
                    break;
            }
            return v;
        }

        // --- The round blocks: Stone's wall, Fire's sun, Ranger's great arrow ---

        /// <summary>How many the sun in the air shines on: it is the bigger for it.</summary>
        int crowd;

        void Own(RoadHero h, Vector2 at)
        {
            if (h.Of.Kind == Stone)
            {
                if (Around) StoneRound(3, true);
                else
                {
                    Shock(at + new Vector2(30, 0), Stone, 3);
                    Shed(at.x + 40, at.y - 20, 8, 120, 620, clods, Form.Chip, 1.2f);
                }
                Sfx.Play("quake", .85f);
                Sfx.Play("stamp", .8f);
                GameRoot.I.Kick(0, 9);
            }
            else if (h.Of.Kind == Fire)
            {
                var p = h.Lands(3);
                Boom(p.x, p.y, 150, .42f, Under(h), 12);
                Glow(new Vector2(h.At.x, Around ? h.Floor : RoadStage.Floor), Light(Fire), 1, 500, .5f);
                Sfx.Play("charge", .7f);
                Sfx.Play("fireball", .8f);
            }
            else
            {
                var p = h.Lands(3);
                Mark(Bow, p.x, p.y, 170, .4f, Under(h));
                Shed(p.x, p.y, 8, -60, 460, Feathers, Form.Feather, 1.2f);
                Sfx.Play("gust", .75f);
                Sfx.Play("whoosh", .8f);
                GameRoot.I.Kick(-9 * h.Way, 1);
            }
        }

        /// <summary>The sun comes down on them.</summary>
        void Sunk(Vector2 at)
        {
            Lay(PaperShape.Scorch, at, 290, Burnt, 1.5f, up: .1f, down: .6f);
            Boom(at.x, at.y - 90, 400, .55f, Over, 16);
            Boom(at.x - 60, at.y - 150, 230, .5f, Over + 1, 11, .06f);
            for (int i = 0; i < 9; i++)
                FlameAt(at + new Vector2(-330 + 82 * i + Random.Range(-16f, 16f), 4 + 26 * Mathf.Sin(i * 2.4f)), Random.Range(120f, 190f), .05f + .02f * Mathf.Abs(i - 4), .75f);
            Shock(at, Fire, 3);
            Shed(at.x, at.y - 60, 20, 380, 820, Embers, Form.Spark, 1.3f);
            Sfx.Play("explode", .7f);
            GameRoot.I.Kick(5, 14);
        }

        /// <summary>The great arrow is in.</summary>
        void Pierced(Vector2 at, Vector2 floor)
        {
            Mark(Bow, at.x, at.y, 230, .42f, Before + 2);
            Glow(floor, Light(Bow), 1.7f, 620, .5f, 130);
            Raise(PaperShape.Wave, floor.x, floor.y + 4, 280, SkyInk, .42f, MaskClimbScreen.CutOrder + 1, 7, more: new Vector4(.24f, 0), up: 0, down: 0, flat: Low);
            Shed(at.x, at.y, 10, 420, 520, Feathers, Form.Feather, 1.2f);
            Sfx.Play("crit", .8f);
            Sfx.Play("explode", 1.15f);
            GameRoot.I.Kick(13, 3);
        }

        // The wall stands before the one in front: slabs of the road for one, two and three joined, spikes for his round block.
        readonly List<(CutPiece piece, Vector2 off)> wall = new List<(CutPiece, Vector2)>();
        float wallAt, jolt, give;
        int wallOf;

        /// <summary>Where it is written what the wall held: over it, to its left; attacked from all sides over the three.</summary>
        public Vector2 WallHeart => Around ? Heart + new Vector2(System.Math.Sin(wallTurn) < -.5 ? -320 : 0, -330) : new Vector2(wallAt - 136, RoadStage.Floor - 284);

        void StepWall(float dt)
        {
            if (Around) { StepWallRound(dt); return; }
            bool stands = fight.Wall > 0 && fight.Front != null;
            float line = fight.Front != null ? (float)(fight.Front.X + fight.Front.Wide) : wallAt;
            if (StandPan(stands, line, dt)) return;
            if (stands && wall.Count > 0 && fight.WallSize > wallOf) Sink(.06f);
            if (stands && wall.Count == 0)
            {
                wallAt = line;
                wallOf = fight.WallSize;
                void Stand(bool pointed, float x, float lane, float size, float count, float wait)
                {
                    var p = Raise(PaperShape.Rocks, line + x, RoadStage.Y(lane) + 4, size, Stones, 1, Behind + 2 + wall.Count, count, wait: wait, more: new Vector4(pointed ? 1 : 0, 0), up: .05f);
                    p.Held = true;
                    wall.Add((p, new Vector2(x, 0)));
                }
                if (wallOf >= RoadFight.Round)
                {
                    // (It stands behind him: its foot is no lower on the road than his feet, or he would hang before it.)
                    Stand(true, 34, -1.2f, 228, 5, 0);
                    Stand(true, 6, -.7f, 190, 4, .04f);
                    Stand(true, 58, -.4f, 205, 5, .07f);
                    Stand(true, 26, .1f, 150, 5, .10f);
                }
                else
                {
                    // One slab that hides nobody, then a taller one before it, then a rampart.
                    if (wallOf == 3) Stand(false, 40, -1.1f, 218, 5, 0);
                    if (wallOf >= 2) Stand(false, 24, -.6f, wallOf == 3 ? 196 : 184, 4, 0);
                    Stand(false, 36, 0, 146 + 8 * wallOf, 3, wallOf > 1 ? .03f : 0);
                }
            }
            // While none stands its place goes with the one in front: a blow may break on the next one before it is drawn.
            if (wall.Count == 0) { wallAt = line; jolt = give = 0; return; }
            wallAt = Mathf.Lerp(line, wallAt, Mathf.Exp(-dt * 12));
            jolt = Mathf.Max(0, jolt - dt * 6);
            // A blow drives it back for a moment, within two frames and not in one; before the great one comes down it trembles.
            bool trembles = wallOf >= RoadFight.Round && fight.Wall < .5;
            give = Mathf.Lerp(trembles ? 0 : -16 * jolt * Mathf.Cos(jolt * 9), give, Mathf.Exp(-dt * 70));
            float shake = give + (trembles ? Mathf.Sin(time * 70) * 3 : 0);
            foreach (var (p, off) in wall) p.At = new Vector2(wallAt + off.x + shake, p.At.y);
            if (stands) return;
            bool great = wallOf >= RoadFight.Round;
            Sink(great ? .22f : .16f);
            if (!great) return;
            Shed(wallAt + 36, RoadStage.Floor - 90, 12, 160, 260, Rubble, Form.Chip, 1.4f);
            Sfx.Play("shatter", .9f);
        }

        void Sink(float seconds)
        {
            foreach (var (p, _) in wall) p.Drop(seconds);
            sunk.Clear();
            sunk.AddRange(wall);
            sunkAt = time;
            wall.Clear();
        }

        /// <summary>The wall has held all it could: it bursts.</summary>
        public void Crumbled()
        {
            if (Around)
            {
                Crumbs(6 + 2 * wallOf, WallOut + 10, 1.2f);
                Sfx.Play("shatter", .9f);
                return;
            }
            if (pan != null) { Bursts(); return; }
            Shed(wallAt + 36, RoadStage.Floor - 90, 6 + 3 * wallOf, 160, 320, Rubble, Form.Chip, 1.2f);
            Dust(wallAt + 40, RoadStage.Floor + 8, 4 + 2 * wallOf);
            Sfx.Play("shatter", .9f);
        }

        /// <summary>A blow of `by` breaks on the wall; `heavy`: a big one's.</summary>
        public void Stopped(RoadFoe by, bool heavy)
        {
            if (Around) StoppedRound(by, heavy);
            else
            {
                jolt = heavy ? 1 : Mathf.Max(jolt, .35f);
                Mark(Stone, wallAt + (heavy ? 86 : 52) + Random.Range(-8f, 8f), RoadStage.Floor - Random.Range(50f, 120f), heavy ? 96 : 46, heavy ? .3f : .2f, Before);
            }
            if (pan != null || IsPan(fight.WallSize)) Rings(heavy);
            else Sfx.Once("block", heavy ? .75f : Random.Range(1, 1.15f), .08f);
        }

        // --- The heavy blow of a big one: a ring closes round it, and when it is shut the blow falls ---

        sealed class Ring { public RoadFoe Of; public CutPiece Far, Shut; public int Knocks; }
        readonly Dictionary<int, Ring> rings = new Dictionary<int, Ring>();
        // A plain ring with a line round it.
        static readonly Color[] RingInk = Inks(Line, 0xb8432a, 0xf26a3a, 0xffb37a), RingLit = Inks(Line, 0xb8832a, 0xffd24a, 0xfff0a8);
        /// <summary>The last half second is the moment for Stone's shortest wall: the ring turns gold.</summary>
        const float Now = (float)RoadFight.Gold;
        /// <summary>So many knocks climb while a ring closes, faster and faster; he hears it while he looks at his blocks.</summary>
        const int Ladder = 9;

        static float RingWide(RoadFoe f) => f.Of.Of.Boss ? 205 : f.Of.Of.Sneezes ? 178 : f.Of.Of.Gulps > 0 ? Mathf.Clamp(f.Tall * .56f, 88, 140) : Mathf.Clamp((float)f.Of.Of.Tall * .56f, 84, 118);

        /// <summary>A big one draws back.</summary>
        public void Rear(RoadFoe f)
        {
            // (Three breaths: RoadFxSneeze.cs.)
            if (f.Of.Of.Sneezes) Breathes(f);
            else Sfx.Play("boss_charge", f.Of.Of.Boss ? .85f : 1.25f);
            // It stands out from the crowd round it for as long as its ring closes.
            if (rings.TryGetValue(f.Of.Id, out var old)) { old.Far.Drop(.05f); old.Shut.Drop(.05f); }
            CutPiece Made(float half)
            {
                var p = Raise(PaperShape.Ring, f.Heart.x, f.Heart.y, RingWide(f), RingInk, 1, Before + 60, more: new Vector4(0, half), up: .1f, line: 3);
                p.Held = true;
                return p;
            }
            rings[f.Of.Id] = new Ring { Of = f, Shut = Made(4.4f), Far = Made(f.Of.Of.Boss ? 9.5f : 7.5f) };
        }

        void StepRings()
        {
            gone.Clear();
            foreach (var kv in rings)
            {
                var r = kv.Value;
                var u = r.Of.Of;
                // Or it is no longer there at all: on the heroes' page he has turned to somebody else.
                if (u.Down || !u.Big || u.Struck || !fight.Foes.Contains(u)) { gone.Add(kv.Key); continue; }
                float g = (float)u.Gather, left = (float)(u.Wind * (1 - g)), wide = RingWide(r.Of);
                bool now = left <= Now;
                r.Far.At = r.Shut.At = r.Of.Heart;
                r.Shut.Size = wide;
                r.Far.Size = wide * Mathf.Lerp(2.5f, 1, g);
                r.Far.Inks = r.Shut.Inks = now ? RingLit : RingInk;
                if (r.Knocks < Ladder && g >= 1 - Mathf.Pow(1 - r.Knocks / (float)Ladder, 1.25f))
                {
                    Sfx.Play("ring", (u.Of.Boss ? .62f : .8f) * Mathf.Pow(2, r.Knocks * 1.5f / 12));
                    r.Knocks++;
                }
                // A held piece does not burn down.
                r.Far.Age = r.Shut.Age = Mathf.Min(r.Far.Age, .5f);
            }
            foreach (int id in gone)
            {
                rings[id].Far.Drop(.10f);
                rings[id].Shut.Drop(.10f);
                rings.Remove(id);
            }
        }

        /// <summary>It was struck in the middle of it: the ring flies to pieces, no blow falls. `by`: the mask who did it.</summary>
        public void RingBroken(RoadFoe f, int by)
        {
            var at = f.Heart;
            Mark(by, at.x, at.y, 170, .34f, Before + 7);
            Glow(Under(f), Light(by), 1.3f, 420, .4f, 110);
            Shed(at.x, at.y, 10, 260, 520, RingScraps, Form.Chip);
            Sfx.Play("shatter", 1.25f);
            GameRoot.I.Kick(at.x < Heart.x && Around ? -8 : 8, 3);
        }
        static readonly long[] RingScraps = { 0xffd24a, 0xf26a3a, 0xfff0a8 };

        /// <summary>The wall went up at the right moment: what was in the blow goes back into the one who struck, and off he flies.</summary>
        public void Sent(RoadFoe f)
        {
            var at = f.Heart;
            bool boss = f.Of.Of.Boss;
            Mark(Stone, at.x - (Around ? 0 : 20), at.y, boss ? 290 : 200, .36f, Before + 62);
            var floor = Under(f);
            Glow(floor, Light(Stone), 1.6f, 560, .45f, 120);
            Raise(PaperShape.Wave, floor.x, floor.y + 4, 290, RockInk, .42f, MaskClimbScreen.CutOrder + 1, 7, more: new Vector4(.24f, 0), up: 0, down: 0, flat: Low);
            Shed(at.x, at.y, 12, 420, 520, Crumbles, Form.Chip, 1.2f);
            Sfx.Play("crit", .8f);
            Sfx.Play("explode", 1.05f);
            GameRoot.I.Kick(at.x < Heart.x && Around ? -12 : 12, 5);
        }

        PaperLight.Lamp dread;
        static readonly Color Red = Design.Hex(0xff2616);

        // The road under all three of them glows red until the giant's falls.
        void StepDread()
        {
            var b = fight.Boss;
            bool on = b != null && !b.Down && b.Big && !b.Struck && fight.Front != null;
            if (!on) { dread?.Drop(.12f); dread = null; return; }
            dread ??= PaperLight.Hold(Vector2.zero, Red, 0, 560, 120);
            float g = (float)b.Gather;
            dread.At = new Vector2((float)fight.Front.X - 130, RoadStage.Floor);
            dread.Power = (.5f + 1.6f * g) * (.78f + .22f * Mathf.Sin(time * (13 + 12 * g)));
        }

        static readonly long[] Rubble = { 0xcdc1b2, 0xb0a497, 0x9b8e84 };

        /// <summary>It falls: on the wall, or the road breaks up under all of them. The giant's shakes the whole picture.</summary>
        public void Smash(RoadFoe f, float line, bool stopped)
        {
            if (f != null && f.Of.Of.Sneezes && !Around) { Sneezes(f, stopped); return; }
            if (Around) { SmashRound(f, stopped); return; }
            var at = new Vector2(line + 50, RoadStage.Floor);
            if (f == null || !f.Of.Of.Boss)
            {
                Shock(at, Fire, 1);
                Dust(at.x + 40, at.y, 7);
                Shed(at.x, at.y - 10, 7, 60, 520, clods, Form.Chip);
                Sfx.Play("quake", 1.1f);
                GameRoot.I.Kick(stopped ? 5 : -7, 7);
                if (stopped)
                {
                    Shed(wallAt + 40, at.y - 120, 6, 200, 360, Crumbles, Form.Chip);
                    return;
                }
                Lay(PaperShape.Torn, new Vector2(line - 150, RoadStage.Floor + 4), 620, Riven, .7f, 15, up: .06f, down: .4f);
                return;
            }
            Shock(at, Fire, 3);
            Dust(at.x + 110, at.y, 13);
            Dust(at.x + 10, at.y + 6, 9);
            Shed(at.x, at.y - 10, 18, 60, 760, clods, Form.Chip, 1.4f);
            Sfx.Play("quake", .7f);
            Sfx.Play("explode", .8f);
            GameRoot.I.Kick(-10, 15);
            if (stopped)
            {
                // It bursts behind the wall: the wall and the one who holds it stay to be seen.
                Mark(Stone, wallAt + 78, at.y - 104, 160, .38f, Behind + 1);
                Shed(wallAt + 40, at.y - 150, 12, 240, 420, Crumbles, Form.Chip, 1.2f);
                Sfx.Play(pan != null ? "gong" : "block", .65f);
                return;
            }
            // It tears open under all of them, his red light in it.
            Lay(PaperShape.Torn, new Vector2(line - 150, RoadStage.Floor + 4), 760, Riven, 1.1f, 26, up: .07f, down: .5f);
            int n = 0;
            foreach (var h in fight.Heroes)
                Raise(PaperShape.Rocks, (float)h.X + 10, RoadStage.Y(-.2f + .5f * (n % 2)) + 12, 150, earth, .7f, Before + 2 + n, 4, wait: .05f * n++, more: new Vector4(1, 0), up: .07f, down: .3f);
        }

        public void Step(float dt, IEnumerable<RoadHero> heroes)
        {
            time += dt;
            if (bursts > 0)
            {
                float hard = Mathf.Min(3.4f, 1 + .35f * (bursts - 1));
                GameRoot.I.Kick(1.5f * hard, 2.5f * hard);
                bursts = 0;
            }
            StepShots(heroes);
            StepRush();
            StepArms(dt, heroes);
            StepTongues(dt);
            StepStrays(dt);
            StepCandles();
            StepCold();
            // The next lightning begins at the wall again.
            jumps = 0;
            sky = false;
            StepWall(dt);
            StepPan(dt);
            StepFaces(dt);
            StepHares(dt, heroes);
            StepMosquito(dt, heroes);
            StepLlama(dt, heroes);
            StepColds(dt);
            StepCaps(dt, heroes);
            StepDread();
            StepRings();
            StepPicks(dt);
            StepForks(dt, heroes);
            StepPucks();
            StepBoards(dt);
            StepSpill(dt, heroes);
            if (first.Count > 0 && Time.frameCount >= shown)
            {
                foreach (var p in first) p.Kill();
                first.Clear();
                Stow(firstPan);
                firstPan = null;
                foreach (var r in firstFaces) Stow(r);
                firstFaces.Clear();
                if (firstThread) { firstThread = false; threads[0].Stop(); }
                firstYarn = false;
            }
            cuts?.Step(dt);
            StepBits(dt);
        }

        // --- Pieces that fly, fall and settle on the road ---

        /// <summary>What they are pieces of: each has its own shape, drawn once in greys and laid over with its colour. Sparks have no line and are gone
        /// before they lie; leaves and feathers catch the air on their way down.</summary>
        enum Form { Chip, Shard, Leaf, Feather, Spark, Lump }
        sealed class Bit { public SpriteRenderer R; public Vector2 P, V; public float Spin, Angle, Floor, Rest, Size, Seed, Age; public Form Of; public bool Live; }
        /// <summary>So many there are, all made with the stage; one more takes the place of the oldest.</summary>
        const int MostBits = 130;
        readonly List<Bit> bits = new List<Bit>(MostBits);
        int nextBit;
        static readonly long[] Embers = { 0xffd35a, 0xff9a2e, 0xf2701d, 0xe2401e };
        static readonly Sprite[] forms = new Sprite[6];

        /// <summary>How far a spot is outside a shape with straight sides, its corners clockwise.</summary>
        static float Outside(Vector2 p, params float[] xy)
        {
            float most = float.MinValue;
            for (int i = 0; i < xy.Length; i += 2)
            {
                int j = (i + 2) % xy.Length;
                Vector2 a = new Vector2(xy[i], xy[i + 1]), d = (new Vector2(xy[j], xy[j + 1]) - a).normalized;
                most = Mathf.Max(most, (p.x - a.x) * -d.y + (p.y - a.y) * d.x);
            }
            return most;
        }

        /// <summary>The same for a shape that is painted here: its sides are worked out once, not at every px.</summary>
        sealed class Sides
        {
            readonly Vector2[] at, way;
            public Sides(params float[] xy)
            {
                at = new Vector2[xy.Length / 2];
                way = new Vector2[at.Length];
                for (int i = 0; i < at.Length; i++) at[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
                for (int i = 0; i < at.Length; i++) way[i] = (at[(i + 1) % at.Length] - at[i]).normalized;
            }
            public float Outside(Vector2 p)
            {
                float most = float.MinValue;
                for (int i = 0; i < at.Length; i++) most = Mathf.Max(most, (p.x - at[i].x) * -way[i].y + (p.y - at[i].y) * way[i].x);
                return most;
            }
        }
        static readonly Sides ChipSides = new Sides(-27, -8, -14, 19, 14, 24, 25, 2, 4, -20), ShardSides = new Sides(-31, -2, 4, 13, 31, 2, 0, -12), SparkSides = new Sides(-30, 0, 0, 13, 30, 0, 0, -13);

        /// <summary>All six pictures of them, once after every start of the game: the first blow of a fight would stand still for each.</summary>
        internal static void Paint()
        {
            _ = Swept;
            for (int i = 0; i < forms.Length; i++) Of((Form)i);
        }

        // Two px of the picture are one of the stage.
        static Sprite Of(Form f)
        {
            int k = (int)f;
            if (forms[k] != null) return forms[k];
            const long dark = 0x1e1826, shade = 0xb4acc0, lit = 0xffffff;
            return forms[k] = Snip(80, 80, 40, new Vector2(.5f, .5f), p =>
            {
                var c = Color.clear;
                float d, sun = p.x * .64f + p.y * .77f;
                switch (f)
                {
                    case Form.Chip:
                        d = ChipSides.Outside(p);
                        Lay(ref c, dark, d - 8); Lay(ref c, shade, d); Lay(ref c, 0xe2dde6, Mathf.Max(d, -4 - sun)); Lay(ref c, lit, Mathf.Max(d, 11 - sun));
                        return c;
                    case Form.Shard:
                        d = ShardSides.Outside(p);
                        Lay(ref c, dark, d - 7); Lay(ref c, 0xa9bfe0, d); Lay(ref c, lit, Mathf.Max(d, -p.y + p.x * .06f));
                        return c;
                    case Form.Leaf: case Form.Feather:
                        bool leaf = f == Form.Leaf;
                        float far = leaf ? 20 : 34;
                        d = Mathf.Max((p - new Vector2(0, -far)).magnitude, (p - new Vector2(0, far)).magnitude) - Mathf.Sqrt(30 * 30 + far * far);
                        // A feather has a notch or two.
                        if (!leaf) d = Mathf.Max(d, 3.5f - Mathf.Abs(p.x + 7 - Mathf.Abs(p.y)) - (Mathf.Abs(p.y) < 3 ? 9 : 0));
                        Lay(ref c, dark, d - 7); Lay(ref c, shade, d); Lay(ref c, lit, Mathf.Max(d, -p.y)); Lay(ref c, dark, Mathf.Max(d, Mathf.Abs(p.y) - 1.6f));
                        return c;
                    case Form.Spark:
                        d = SparkSides.Outside(p);
                        Lay(ref c, 0xffffff, d);
                        return c;
                    default:
                        d = p.magnitude - 21 - 4 * Mathf.Sin(Mathf.Atan2(p.y, p.x) * 3 + .7f);
                        Lay(ref c, dark, d - 8); Lay(ref c, shade, d); Lay(ref c, lit, Mathf.Max(d, (p - new Vector2(6, 8)).magnitude - 20));
                        return c;
                }
            });
        }

        // `down`: so far under y is the ground of whoever was struck high in the air (attacked from all sides; the road has a line of its own).
        void Shed(float x, float y, int count, float push, float up, long[] colours, Form of, float big = 1, float down = 0)
        {
            // Attacked from all sides away from the three, and down again on the deck round where it came from.
            float aside = Around && x < Heart.x ? -1 : 1;
            for (int i = 0; i < count; i++)
            {
                var b = bits[nextBit++ % bits.Count];
                b.Of = of;
                b.R.sprite = Of(of);
                Fx.BindTexture(b.R);
                b.R.color = Design.Hex(colours[Random.Range(0, colours.Length)]);
                b.R.enabled = true;
                b.P = new Vector2(x + Random.Range(-22f, 22f), y + Random.Range(-26f, 26f));
                b.V = new Vector2((push * Random.Range(.1f, 1.1f) + Random.Range(-130f, 90f)) * aside, -up * Random.Range(.45f, 1.1f));
                b.Spin = of == Form.Spark ? 0 : Random.Range(-560f, 560f);
                b.Angle = Random.Range(0, 360f);
                b.Floor = Around ? y + down + Random.Range(24f, 96f) : RoadStage.Y(Random.Range(-1.2f, 1.4f));
                b.R.sortingOrder = Design.Depth(b.Floor) + 1;
                b.Size = big * Random.Range(.55f, .95f);
                b.Seed = Random.Range(0, 10f);
                b.Rest = b.Age = 0;
                b.Live = true;
            }
        }

        void StepBits(float dt)
        {
            foreach (var b in bits)
            {
                if (!b.Live) continue;
                b.Age += dt;
                float size = b.Size;
                if (b.Rest > 0)
                {
                    // It lies there, and goes smaller, not paler.
                    b.Rest += dt;
                    size *= 1 - Mathf.Clamp01((b.Rest - .32f) / .22f);
                }
                if (b.Of == Form.Spark) size *= 1 - Mathf.Clamp01((b.Age - .18f) / .34f);
                if (size <= .02f) { b.Live = false; b.R.enabled = false; continue; }
                if (b.Rest <= 0)
                {
                    bool light = b.Of == Form.Leaf || b.Of == Form.Feather;
                    b.V.y += 1900 * dt;
                    if (light && b.V.y > 0)
                    {
                        b.V.x *= 1 - Mathf.Min(.9f, 2.2f * dt);
                        b.V.y = Mathf.Min(b.V.y, 420);
                        b.P.x += Mathf.Sin(b.Seed + b.P.y * .05f) * 70 * dt;
                    }
                    b.P += b.V * dt;
                    // A spark points where it goes.
                    b.Angle = b.Of == Form.Spark ? Points(b.V) : b.Angle + b.Spin * dt;
                    if (b.P.y >= b.Floor)
                    {
                        b.P.y = b.Floor;
                        if (b.V.y < 170) { b.Rest = .001f; b.Spin = 0; }
                        else { b.V = new Vector2(b.V.x * .62f, -b.V.y * (light ? .3f : .42f)); b.Spin *= -.5f; }
                    }
                }
                b.R.transform.position = Design.World(b.P.x, b.P.y);
                b.R.transform.localRotation = Quaternion.Euler(0, 0, b.Angle);
                b.R.transform.localScale = new Vector3(size, size * (b.Rest > 0 ? .6f : 1), 1);
            }
        }
    }
}
