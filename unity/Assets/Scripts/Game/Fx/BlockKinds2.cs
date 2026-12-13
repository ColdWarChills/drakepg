using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The second batch of the kinds' own looks (the first is BlockKinds.cs): Shadow Hex, Tidal Wave, Trick, Bandage,
    /// Expose. Their pieces are drawn in BlockArtKinds2.cs. Down the line every blow follows BlockEffects' rules: a blow on
    /// one behind flies on from the one in front (Blow.From), and sounds, freezes and shakes are the front's.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        float kindClock;

        void StepKinds2(float dt)
        {
            kindClock += dt;
            StepEvade(dt);
            StepRegen(dt);
            StepIron(dt);
            StepAssassin();
            StepSpecials(dt);
        }

        /// <summary>Whether he has the status now; null while that can't be read (a monster walking in, no battle): hold.</summary>
        bool? HeroHas(string id)
        {
            if (f == null || f.Battle == null || f.Walking) return null;
            foreach (var st in f.Battle.Statuses("player")) if (st.Def.Id == id) return true;
            return false;
        }

        // The kinds here that draw their own heal on him (the plain heal's sparkles and sheet are left out).
        static bool OwnHeal(string id) => id == "tidal_wave" || id == "bandage";

        // How long after the click the heal reaches him (its number shows then).
        float HealDelay(string id)
        {
            if (id != "tidal_wave" || tideHeal <= 0) return 0;
            float d = tideHeal;
            tideHeal = 0;
            return d;
        }

        // ------------------------------------------------------------------ Shadow Hex

        static readonly float[] HexGather = { .13f, .15f, .19f };
        const float HexFlight = .2f;
        static readonly long[] Rot = { 0x3b2350, 0x5a3d78, 0x1c1028 };

        // A dark seal grows at the staff's head, spinning, with scraps of shadow drawn in; then it is thrown.
        void HexHero(Foe t, int n)
        {
            int s = Sz(n);
            float g = HexGather[s];
            int id = BlockLooks.Weight
                ? Throw(g, .13f + .08f * s, .6f + .05f * s, .3f + .06f * s, 1 + s, 12 + 18 * s, 4 + 6 * s, 5 + 4 * s, .03f + .03f * s)
                : Blow2("cast", g, .05f, .08f, -9 - 3 * s);
            var rim = Take("hex_rim", 0xf3ecff, 1, Fx.OrderFx + 1);
            var hex = Take("hex", 0xffffff, 1, Fx.OrderFx + 2);
            float size = .42f + .1f * s;
            var bits = new List<(SpriteRenderer r, float a, float d)>();
            for (int i = 0; i < 4 + 2 * s; i++)
                bits.Add((Take("scrap" + i % 3, Rot[i % 3], 1, Fx.OrderFx + 1), Random.Range(0, 360f), Random.Range(40, 70f)));
            Vector2 at = Ends(out _, out var tip0) ? tip0 : Hand;
            Anim.Float(0, 1, g, u =>
            {
                if (Ends(out _, out var tip) && (tip - HandNow()).sqrMagnitude < 160 * 160) at = tip;
                float sc = size * Mathf.Lerp(.2f, 1, u);
                Place(rim, at.x, at.y, -400 * u, sc, sc);
                Place(hex, at.x, at.y, -400 * u, sc, sc);
                foreach (var (r, a, d) in bits)
                {
                    float dd = d * (1 - u), aa = (a - 220 * u) * Mathf.Deg2Rad;
                    Place(r, at.x + Mathf.Cos(aa) * dd, at.y + Mathf.Sin(aa) * dd * .7f, a + 300 * u, .55f, .55f);
                }
            }, Ease.QuadIn).OnComplete(() =>
            {
                Give(rim);
                Give(hex);
                foreach (var b in bits) Give(b.r);
            });
        }

        // The seal flies spinning on a short arc, a dark tail behind it; on to the ones behind from the one in front.
        void HexFly(Foe t, BattleEvent e, Blow b, Action land)
        {
            int s = b.S;
            var from = b.From ?? (Ends(out _, out var tip) ? tip : Hand);
            var rim = Take("hex_rim", 0xf3ecff, 1, Fx.OrderFx + 3);
            var hex = Take("hex", 0xffffff, 1, Fx.OrderFx + 4);
            var rib = TakeRibbon();
            rib.Look(0x5a3d78, 0xb79ce0, 0xf3ecff, -.3f, .3f, .25f, true, Fx.OrderFx + 2);
            var trail = new List<Vector2>();
            float sc = (.5f + .1f * s) * (b.From != null ? .8f : 1);
            if (b.From == null) Sfx.Play("swish");
            Fly(from, t, new Vector2(-FoeWidth(t) * .14f, -Mathf.Min(30, t.Fig.TopY * .1f)), FlightOf(b, HexFlight), b.From != null ? 6 : 24 + 6 * s, (p, h, u) =>
            {
                float spin = -900 * u;
                Place(rim, p.x, p.y, spin, sc, sc);
                Place(hex, p.x, p.y, spin, sc, sc);
                trail.Add(p);
                while (trail.Count > 2 && (trail[trail.Count - 1] - trail[1]).magnitude > 100) trail.RemoveAt(0);
                rib.Set(trail, v => 7 * sc * v);
            }, () =>
            {
                Give(rim);
                Give(hex);
                GiveRibbon(rib);
                lastAt = last;
                lastHeading = 0;
                land();
            });
        }

        // It slaps flat on to the body and stays there while it rots, a dark drip running down from it; shadow puffs off it.
        void HexLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float fl = FlashOf[s], k = b.Place > 0 ? .8f : 1;
            var at = lastAt;
            t.Paper?.Hit(at.x + 10, at.y, .25f + .25f * s, e.Element);
            Core(at.x, at.y, .36f * fl * k, 0xe9dcff);
            // a dark ring out from where it struck
            var ring = Take("ring", 0x5a3d78, 1, Fx.OrderFx + 1);
            Play(ring, .22f, u =>
            {
                float sc = (.35f + .7f * u) * fl * k;
                Place(ring, at.x, at.y, 0, sc, sc * .9f);
                Alpha(ring, 1 - u);
            });
            Sparks(at.x, at.y, 3 + 2 * s, -20, 60, 0xd9c8f5, 700);
            Scraps(at.x + 6, at.y, new[] { 0x3b2350L, 0xb79ce0L, t.Def.Look.Color }, 3 + 3 * s, -10, 50, 280 + 100 * s);
            // shadow puffs, rising slowly
            for (int i = 0; i < 2 + s; i++)
            {
                var p = Take("puff", i % 2 == 0 ? 0x3b2350 : 0x5a3d78, .85f, Fx.OrderFx - 1);
                float px = at.x + Random.Range(-20, 24f), py = at.y + Random.Range(-10, 10f), rise = Random.Range(40, 80f), sz = Random.Range(.4f, .6f) * (1 + .25f * s) * k;
                float drift = Random.Range(-10, 20f);
                Play(p, .9f, u =>
                {
                    float e2 = 1 - (1 - u) * (1 - u);
                    Place(p, px + drift * e2, py - rise * e2, 30 * u, sz * (.6f + .6f * e2), sz * (.6f + .6f * e2));
                    Alpha(p, u < .5f ? .85f : .85f * (1 - (u - .5f) / .5f));
                }, .04f + i * .05f);
            }
            StickHex(t, at, s, k);
            if (Printed && e.Damage > 0) Buckle(t, .25f + s * .15f, .2f);
            Takes(t, b, 0xe9dcff);
            if (b.Place == 0) Sfx.Play("void");
        }

        // The seal stuck flat where it struck, popping down to its size, and a drip of rot under it, while Shadow Rot holds.
        void StickHex(Foe t, Vector2 at, int s, float k)
        {
            float size = (.42f + .06f * s) * k, ang = Random.Range(-14, 14f);
            var seal = new Stuck
            {
                R = Take("hex", 0xffffff, 1, Fx.OrderFx - 2), Under = Take("hex_rim", 0xf3ecff, 1, Fx.OrderFx - 3),
                Angle = ang, Until = "shadow_rot", Grace = .5f, Sx = size * 1.6f, Sy = size * 1.6f,
            };
            Stick(t, seal, at.x + Random.Range(-4, 4f), at.y + Random.Range(-4, 4f));
            Anim.Float(1.6f, 1, .12f, v => { seal.Sx = seal.Sy = size * v; }, Ease.QuadOut);
            var drip = new Stuck
            {
                R = Take("drip", 0x4a2d66, 1, Fx.OrderFx - 4), Under = Take("drip_rim", 0x1c1028, 1, Fx.OrderFx - 5),
                Until = "shadow_rot", Grace = .5f, Drip = 1.1f + .3f * s, DripTo = 1 + .25f * s, Sx = .9f * k, Sy = .9f * k,
                Next = .7f + Random.Range(0, .6f), Tints = new[] { 0x4a2d66L, 0x2a1838L },
            };
            Stick(t, drip, at.x + Random.Range(-3, 3f), at.y + 12 * k);
            // at most two seals (and their drips) on one monster
            Cap(t, "shadow_rot", 4);
        }

        // ------------------------------------------------------------------ Tidal Wave

        const float TideGather = .24f, TideRoll = .22f, TidePass = .16f, TideBack = .34f;
        /// <summary>When the wash comes back to him (seconds from the click): the heal shows then.</summary>
        float tideHeal;

        // He lifts the staff: water wells up at his feet into a crest, which rolls down the whole line, reaching each
        // monster as its hit lands and smaller at each; past the last it sinks, and a wash slides back to him.
        void TideHero(Foe t, int n)
        {
            if (BlockLooks.Weight) BodyFor("tidal_wave", true, n, true, null);
            else Gesture(true);
            // who it reaches: the front and every one behind that the rules hit
            var foes = new List<Foe>();
            for (int p = 0; p < lineUp.Count && p < countAt.Length; p++)
                if (p == 0 || countAt[p] > 0) foes.Add(lineUp[p]);
                else break;
            if (foes.Count == 0 && t != null) foes.Add(t);
            float lead = TideGather + TideRoll, end = lead + (foes.Count - 1) * LineTravel;
            float x0 = FeetX + 70;
            float XOf(int p) => foes[p].X - FoeWidth(foes[p]) * .25f;
            float SizeOf(int p) => Mathf.Pow(.82f, p);
            var rim = Take("wave_rim", 0xffffff, 1, Fx.OrderFx + 1);
            var wave = Take("wave", 0xffffff, 1, Fx.OrderFx + 2);
            float life = end + TidePass;
            // welling up at his feet
            Fx.BlockBurst(world, x0, Ground - 4, "dot", 8, new Fx.Emit
            {
                X = Fx.Val.Rand(-30, 30), Speed = Fx.Val.Rand(80, 200), Angle = Fx.Val.Rand(-120, -60), GravityY = 700,
                Scale = Fx.Val.Life(.28f, .1f), Lifespan = Fx.Val.Rand(300, 480), Tints = Sea, Order = Fx.OrderFx + 1,
            });
            Sfx.Play("splash");
            Anim.Float(0, life, life, clock =>
            {
                float x, size, rise = 1, alpha = 1;
                if (clock < TideGather)
                {
                    // rising out of the ground where he stands
                    float u = clock / TideGather;
                    x = x0;
                    size = .55f;
                    rise = 1 - (1 - u) * (1 - u);
                }
                else if (clock < lead)
                {
                    float u = (clock - TideGather) / TideRoll;
                    x = Mathf.Lerp(x0, XOf(0), u * u * (3 - 2 * u) * .3f + u * .7f);
                    size = Mathf.Lerp(.55f, 1, u);
                }
                else if (clock < end)
                {
                    float q = (clock - lead) / LineTravel;
                    int p = Mathf.Min(foes.Count - 2, (int)q);
                    float u = q - p;
                    x = Mathf.Lerp(XOf(p), XOf(p + 1), u);
                    size = Mathf.Lerp(SizeOf(p), SizeOf(p + 1), u);
                }
                else
                {
                    // past the last: on a little and sinking into the ground
                    float u = (clock - end) / TidePass;
                    x = XOf(foes.Count - 1) + 90 * u;
                    size = SizeOf(foes.Count - 1);
                    rise = 1 - u * u;
                    alpha = 1 - u * u;
                }
                float sc = 1.15f * size;
                float bob = 1 + .05f * Mathf.Sin(clock * 30);
                Place(rim, x, Ground + 6, 0, sc * bob, sc * rise);
                Place(wave, x, Ground + 6, 0, sc * bob, sc * rise);
                Alpha(rim, alpha);
                Alpha(wave, alpha);
            }, Ease.Linear).OnComplete(() =>
            {
                Give(rim);
                Give(wave);
                Wash(XOf(foes.Count - 1));
            });
            tideHeal = life + TideBack;
            // its Regen shows once the wash has brought it
            regenHold = kindClock + tideHeal;
        }

        static readonly long[] Sea = { 0x2a6cb8, 0x5aa8e6, 0xbfe8fb, 0xffffff };

        // A low tongue of water slides back along the ground to him; he is washed over and healed.
        void Wash(float from)
        {
            var r = Take("wash", 0xffffff, 1, Design.Depth(Ground) + 3);
            float to = FeetX + 30;
            Play(r, TideBack, u =>
            {
                float e = 1 - (1 - u) * (1 - u);
                float x = Mathf.Lerp(from, to, e);
                Place(r, x, Ground + 4, 0, 1.3f * (1 - .25f * u), 1.7f * (1 - .4f * u));
                Alpha(r, u < .8f ? 1 : 1 - (u - .8f) / .2f);
            });
            Anim.After(TideBack * .9f, () =>
            {
                float hx = FeetX + 10;
                Core(hx, chest, .45f, 0xdff4ff);
                Fx.BlockBurst(world, hx, Ground - 6, "dot", 14, new Fx.Emit
                {
                    X = Fx.Val.Rand(-50, 50), SpeedY = Fx.Val.Rand(-260, -140), SpeedX = Fx.Val.Rand(-30, 30), GravityY = 500,
                    Scale = Fx.Val.Life(.3f, .08f), Lifespan = Fx.Val.Rand(380, 600), Tints = Sea, Order = hero.Order + 2,
                });
                var ring = Take("ring", 0x9ddcf7, 1, Design.Depth(Ground) + 2);
                Play(ring, .35f, u =>
                {
                    float sc = .6f + 1.1f * u;
                    Place(ring, hx, Ground, 0, sc * 1.4f, sc * .35f);
                    Alpha(ring, 1 - u);
                });
            });
        }

        // The crest breaks over it: a spray thrown up and on, a foam ring at its feet, a shove back; smaller behind.
        void TideLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float k = b.K > 0 ? .6f : Mathf.Pow(.82f, b.Place);
            float x = t.X - FoeWidth(t) * .15f, y = t.Aim + 10;
            t.Paper?.Hit(x + 10, y, .3f * k, "water");
            Core(x, y, .5f * k, 0xdff4ff);
            Fx.BlockBurst(world, x, Ground - t.Fig.TopY * .5f, "dot", (int)(14 * k) + 3, new Fx.Emit
            {
                Speed = Fx.Val.Rand(260, 560 * k + 80), Angle = Fx.Val.Rand(-110, -20), GravityY = 1300,
                Scale = Fx.Val.Life(.34f * k + .06f, .1f), Lifespan = Fx.Val.Rand(420, 650), Tints = Sea, Order = Fx.OrderFx + 2,
            });
            if (b.K == 0)
            {
                var ring = Take("ring", 0xf4fbff, 1, Design.Depth(Ground) + 2);
                float w = Mathf.Max(1, FoeWidth(t) / 110);
                Play(ring, .4f, u =>
                {
                    float sc = (.5f + .9f * u) * w * k;
                    Place(ring, t.X, Ground, 0, sc * 1.4f, sc * .3f);
                    Alpha(ring, 1 - u);
                });
                Push(t, 18 * k, true);
                t.Tilt = 6 * k;
            }
            Scraps(x, y, BitsOf(t), 2 + (int)(3 * k), -30, 50, 300);
            Takes(t, b, 0xdff4ff);
            if (b.Place == 0 && b.K == 0) Sfx.Play("splash");
        }

        // ------------------------------------------------------------------ Trick

        const float TrickFeint = .12f, TrickStrike = .05f;

        // A feint: he dips in as if to strike and pulls back (a fleeting copy of the dip left there); then the real jab
        // from there, and the hop back out of reach. The pose of the jab is kept for the afterimage Evasive leaves.
        void TrickHero(Foe t, int n)
        {
            evadeHold = kindClock + TrickFeint + .16f;
            if (!BlockLooks.Weight || doll == null)
            {
                Gesture(n == 3);
                return;
            }
            int id = BodyStart();
            bodyX.Set(.06f, 18, .11f, 4);
            bodyLean.Set(.06f, 7, .11f, -1);
            Sfx.Play("swish");
            // each step only while nothing else has taken his body over meanwhile
            Anim.After(TrickFeint * .9f, () => { if (id == gesture) Ghost(.45f, .22f); });
            int jab = -1;
            Anim.After(TrickFeint, () =>
            {
                if (id != gesture) return;
                BodyFor("trick", false, n, n == 3, null);
                jab = gesture;
            });
            Anim.After(TrickFeint + .1f, () =>
            {
                if (jab != gesture) return;
                trickSnap = CopySnap(doll?.Snapshot());
                if (trickSnap == null || hero.Body == null) return;
                var b = hero.Body.transform;
                trickPos = b.position;
                trickRot = b.rotation;
                trickScale = b.lossyScale;
                trickAt = kindClock;
            });
        }

        // The jab lands: a quick thin stab, a lilac glint, a few scraps.
        void TrickLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .22f, y = t.Aim + Random.Range(-10, 6f);
            Fx.Stab(world, x, y, 1, 0xf3ecff);
            Core(x, y, .32f + .06f * s, 0xf3ecff);
            Sparks(x, y, 3 + s, 0, 40, 0xcbb0ee, 600);
            Scraps(x + 6, y, BitsOf(t), 2 + 2 * s, -10, 40, 280);
            Takes(t, b, 0xf3ecff);
            if (b.Place == 0) Sfx.Play("slash");
        }

        // --- Evasive: a pale paper copy of him left behind, there and not there, while it lasts (any source) ---

        Sprite trickSnap;
        Vector3 trickPos, trickScale;
        Quaternion trickRot;
        float trickAt = -9, evadeHold;
        GameObject evade;
        SpriteRenderer evadeR;
        Texture2D evadeTex;
        Sprite snapSprite;
        float evadeAge, evadeOff;
        Vector3 evadeAt;
        static readonly Color Lilac = new Color(.8f, .72f, 1f);

        // An afterimage of our own (the doll's snapshots are a ring of four that later blows write over).
        Sprite CopySnap(Sprite src)
        {
            if (src == null) return null;
            // a copy standing now keeps its picture (it shares the one texture)
            if (evadeR != null && snapSprite != null && evadeR.sprite == snapSprite) return null;
            var tx = src.texture;
            if (doll != null && hero.Body != null && src == hero.Body.sprite) return null;
            if (evadeTex == null || evadeTex.width != tx.width || evadeTex.height != tx.height || evadeTex.format != tx.format || evadeTex.mipmapCount != tx.mipmapCount)
            {
                if (evadeTex != null) Object.Destroy(evadeTex);
                evadeTex = new Texture2D(tx.width, tx.height, tx.format, tx.mipmapCount, true)
                    { filterMode = tx.filterMode, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave, name = "paper hero trick" };
                evadeTex.Apply(false, true);
            }
            Graphics.CopyTexture(tx, evadeTex);
            // one sprite on the one texture at a time: the last one goes (a copy still showing is about to be replaced)
            if (snapSprite != null) Object.Destroy(snapSprite);
            var r = src.rect;
            snapSprite = Sprite.Create(evadeTex, r, new Vector2(src.pivot.x / r.width, src.pivot.y / r.height), src.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            return snapSprite;
        }

        void StepEvade(float dt)
        {
            var has = HeroHas("evasive");
            if (evade == null)
            {
                if (has == true && !f.Over && kindClock >= evadeHold) MakeEvade();
                return;
            }
            evadeAge += dt;
            float pop = Mathf.Min(1, evadeAge / .15f);
            // breathing in and out of sight, a quick flicker now and then
            float a = .5f + .1f * Mathf.Sin(evadeAge * 4.5f);
            float fl = Mathf.Repeat(evadeAge, 1.4f);
            if (fl > 1.2f) a *= .45f + .55f * Mathf.Abs(Mathf.Cos((fl - 1.2f) * 31));
            var light = hero.Light;
            evadeR.color = new Color(light.r * Lilac.r, light.g * Lilac.g, light.b * Lilac.b, a * pop);
            // once he is home the copy stands clear of him: ahead if there is room before the front monster, else behind
            if (Mathf.Abs(bodyX.Now) < 4 && hero.Body != null)
            {
                const float Clear = 110;
                float hx = Design.FromWorld(hero.Body.transform.position).x;
                var at = Design.FromWorld(evadeAt);
                float ahead = hx + Clear, room = foe != null && !foe.Fallen ? foe.X - FoeWidth(foe) * .5f - 45 : 9999;
                // on him, or a monster stepped up on it
                if (Mathf.Abs(at.x - hx) < Clear - 1 || at.x > room + 1)
                {
                    float want = ahead <= room ? ahead : hx - Clear;
                    evadeAt = Design.World(Mathf.MoveTowards(at.x, want, 380 * dt), at.y, evadeAt.z);
                }
            }
            evade.transform.position = evadeAt + new Vector3(Mathf.Sin(evadeAge * 2.1f) * 2.5f / Design.PixelsPerUnit, 0, 0);
            evadeR.sortingOrder = hero.Order - 1;
            if (has == false || f.Over)
            {
                evadeOff += dt;
                if (evadeOff > .1f) TearEvade();
            }
            else evadeOff = 0;
        }

        void MakeEvade()
        {
            if (hero.Body == null) return;
            Sprite snap;
            Vector3 pos, scale;
            Quaternion rot;
            if (trickSnap != null && kindClock - trickAt < 1.5f)
            {
                snap = trickSnap;
                pos = trickPos;
                rot = trickRot;
                scale = trickScale;
            }
            else
            {
                snap = doll != null ? CopySnap(doll.Snapshot()) : null;
                if (snap == null) snap = hero.Body.sprite;
                var b = hero.Body.transform;
                pos = b.position + new Vector3(-36f / Design.PixelsPerUnit, 0, 0);
                rot = b.rotation;
                scale = b.lossyScale;
            }
            trickSnap = null;
            evade = new GameObject("evasive afterimage");
            evade.transform.SetParent(world, false);
            evadeR = evade.AddComponent<SpriteRenderer>();
            evadeR.sprite = snap;
            evadeR.sharedMaterial = hero.Body.sharedMaterial;
            Fx.BindTexture(evadeR);
            evadeR.sortingOrder = hero.Order - 1;
            evade.transform.SetPositionAndRotation(pos, rot);
            evade.transform.localScale = scale;
            evadeAt = pos;
            evadeAge = 0;
            evadeOff = 0;
        }

        // Evasive over: the copy tears away sideways and is gone, a few lilac scraps falling.
        void TearEvade()
        {
            var go = evade;
            var r = evadeR;
            evade = null;
            evadeR = null;
            if (go == null) return;
            var c = r.color;
            var s0 = go.transform.localScale;
            var at = Design.FromWorld(go.transform.position);
            Scraps(at.x, at.y - hero.TopY * .5f, new[] { 0xcbb0eeL, 0xf3ecffL, 0x9a86c8L }, 6, 180, 60, 220);
            Anim.Float(0, 1, .25f, u =>
            {
                if (go == null) return;
                go.transform.localScale = new Vector3(s0.x * (1 - .8f * u), s0.y * (1 + .05f * u), s0.z);
                r.color = new Color(c.r, c.g, c.b, c.a * (1 - u));
            }, Ease.QuadIn).OnComplete(() => { if (go != null) Object.Destroy(go); });
        }

        // ------------------------------------------------------------------ Bandage

        static readonly int[] WrapsOf = { 4, 5, 6 };

        // He gathers in; strips of cloth spiral up round him from his feet to his chest, drawing in tight, and are gone.
        void BandageHero(Foe t, int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight && doll != null) Cast(.3f, .1f, .06f, .25f, .62f, .32f, 0, 0, 4, -2, .04f);
            else Gesture(n == 3);
            Sfx.Play("crinkle");
            float x0 = FeetX + 8;
            int count = WrapsOf[s];
            // up his middle from the hips to the chest, each turn a little narrower than his body there, tipped this way and
            // that like a spiral; they pop on bottom to top, hold, and fade
            float low = Ground - hero.TopY * .37f, top = Ground - hero.TopY * .72f;
            for (int i = 0; i < count; i++)
            {
                var r = Take("wrap", 0xffffff, 1, hero.Order + 2);
                float u0 = count == 1 ? 0 : (float)i / (count - 1);
                float y = Mathf.Lerp(low, top, u0), deg = (i % 2 == 0 ? -7 : 6) + Random.Range(-2, 2f);
                float wide = Mathf.Lerp(.78f, .92f, u0) * (1 + .06f * s);
                int side = i % 2 == 0 ? -1 : 1;
                float delay = .06f + i * (.07f - .01f * s);
                float life = .75f + .1f * s;
                Play(r, life, u =>
                {
                    float pop = Mathf.Min(1, u / .16f), e = 1 - (1 - pop) * (1 - pop) * (1 - pop);
                    // drawn round from one side: narrow and off to that side, then across him
                    float x = (doll != null && PlateAt(0, out var m, out _, out _) ? m.x : x0) + side * 18 * (1 - e);
                    Place(r, x, y + 4 * (1 - e), deg, wide * (.25f + .75f * e), .9f * (.6f + .4f * e));
                    Alpha(r, u < .75f ? 1 : 1 - (u - .75f) / .25f);
                }, delay);
            }
            Anim.After(.3f + .05f * s, () => Core(x0, chest, .32f + .08f * s, 0xeaffd8));
        }

        // --- Regen: a soft green pulse round him while it lasts (any source) ---

        bool regenOn;
        float regenNext, regenHold;

        void StepRegen(float dt)
        {
            var has = HeroHas("regen");
            if (has == null) return;
            if (has == true && !f.Over && kindClock >= regenHold)
            {
                if (!regenOn) { regenOn = true; regenNext = .35f; }
                regenNext -= dt;
                if (regenNext <= 0)
                {
                    regenNext = 1.2f;
                    RegenPulse();
                }
            }
            else regenOn = false;
        }

        // A pale green ring out from his feet and two small pluses rising by him, slowly.
        void RegenPulse()
        {
            float hx = FeetX + 8;
            var ring = Take("ring", 0x8ee08a, 1, Design.Depth(Ground) + 2);
            Play(ring, .8f, u =>
            {
                float e = 1 - (1 - u) * (1 - u);
                float sc = .8f + .9f * e;
                Place(ring, hx, Ground, 0, sc * 1.5f, sc * .32f);
                Alpha(ring, .75f * (1 - u));
            });
            for (int i = 0; i < 2; i++)
            {
                var p = Take("plus", 0xffffff, 1, hero.Order + 2);
                float px = hx + (i == 0 ? -40 : 46) + Random.Range(-6, 6f), py = chest + Random.Range(-10, 20f);
                float sz = Random.Range(.55f, .7f);
                Play(p, .9f, u =>
                {
                    float pop = u < .2f ? u / .2f : 1;
                    Place(p, px, py - 46 * u, 0, sz * pop, sz * pop);
                    Alpha(p, u < .6f ? 1 : 1 - (u - .6f) / .4f);
                }, .1f + .25f * i);
            }
        }

        // ------------------------------------------------------------------ Expose

        const float ExposeStrike = .05f;

        // A marking jab: in on a hop, the point held in a moment.
        void ExposeHero(int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) Swing(.28f, 0, .04f, .14f + .04f * s, .64f, .32f, 1 + s, 20 + 8 * s, 5 + 2 * s, 8 + 2 * s, .05f + .01f * s);
            else Blow2("attack", .05f, .04f, .08f, 18 + 6 * s);
        }

        // The point goes in and tears the seam open: it stays, open, while the monster is Exposed (like Sunder's crack).
        void ExposeLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .18f, y = t.Aim - Mathf.Min(30, t.Fig.TopY * .12f);
            t.Paper?.Hit(x, y, .25f + .2f * s, e.Element);
            Fx.Stab(world, x - 4, y, 1, 0xffe3d0);
            Core(x, y, .36f * FlashOf[s], 0xffe3d0);
            Sparks(x, y, 3 + 2 * s, 0, 40, 0xffc46a, 800);
            Scraps(x, y, BitsOf(t), 3 + 3 * s, -20, 45, 300 + 100 * s);
            Cap(t, "expose", 3);
            float sx = .9f + .15f * s, sy = .85f + .15f * s;
            var seam = new Stuck { R = Take("seam", 0xffffff, 1, Fx.OrderFx - 3), Under = Take("seam_rim", 0xfff0dc, 1, Fx.OrderFx - 4),
                Angle = -38 + Random.Range(-8, 8f), Until = "expose", Grace = .5f, Sx = sx, Sy = .1f };
            Stick(t, seam, x + 6, y);
            // torn open: from a closed line to the open slit
            Anim.Float(.1f, sy, .12f, v => seam.Sy = v, Ease.BackOut);
            Takes(t, b, 0xffe3d0);
            if (b.Place == 0) Sfx.Play("rip");
        }

        // ------------------------------------------------------------------ Rend

        static readonly float[] RendWind = { .1f, .12f, .15f };
        const float RendStrike = .055f;
        Vector2 ripAt;

        // A low wind-up (the sword down where a chop would end), then ripped up through it to the raised pose: the attack
        // played backwards, the body lifted on the finish.
        void RendHero(int n)
        {
            int s = Sz(n);
            float w = RendWind[s];
            if (!BlockLooks.Weight || doll == null)
            {
                Blow2("attack", w, RendStrike, .08f, 28 + 8 * s);
                return;
            }
            Rip(w, RendStrike, .12f + .04f * s, .32f + .04f * s, 1 + s, 14 + 8 * s, 8 + 4 * s, 8 + 3 * s, .04f + .02f * s);
        }

        /// <summary>The attack backwards: into its low follow-through in `wind` s, up to the raised pose in `strike` s (the
        /// card going in `travel` px and lifting `lift` px, leaning back `tilt` degrees), held `hold` s, home in `back` s.</summary>
        int Rip(float wind, float strike, float hold, float back, int ghosts, float travel, float lift, float tilt, float squash)
        {
            int id = BodyStart();
            if (doll == null) return id;
            float impact = doll.ImpactOf("attack"), len = doll.Length("attack");
            float low = Mathf.Lerp(impact, len, .3f), high = Mathf.Min(.3f, impact * .8f);
            doll.Go("attack", low, wind);
            bodyLean.Set(wind, tilt * .4f);
            bodySq.Set(wind, squash);
            bodyHop.Set(wind, 0);
            At(id, wind, () =>
            {
                doll.Span(high, strike, 2);
                bodyX.Set(strike, travel);
                bodyHop.Set(strike, lift);
                bodyLean.Set(strike, -tilt);
                bodySq.Set(strike, -squash);
            });
            Ghosts(id, wind, strike, ghosts);
            At(id, wind + strike, () =>
            {
                bodyHop.Set(hold, lift * .7f);
                bodyLean.Set(hold, -tilt * .8f);
                bodySq.Set(hold * .5f, 0);
            });
            At(id, wind + strike + hold, () =>
            {
                doll.Go("attack", len, back);
                bodyX.Set(back * .5f, 0);
                bodyHop.Set(back * .5f, 0);
                bodyLean.Set(back * .6f, 0);
                bodySq.Set(back * .3f, 0);
            });
            return id;
        }

        // The rip: a jagged red tear growing up through it, red scraps torn up and out.
        void RendLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .12f, y = t.Aim + 34;
            ripAt = new Vector2(x + 4, t.Aim - 4);
            t.Paper?.Hit(x, y - 30, .3f + .25f * s, e.Element);
            Core(x, y - 40, .3f * FlashOf[s], 0xffe0dc);
            Tear(x, y, .85f + .2f * s, -8);
            Scraps(x, y - 50, new[] { 0xc8323cL, 0x8a1e28L, t.Def.Look.Color }, 5 + 4 * s, -90, 35, 420 + 120 * s);
            Sparks(x, y - 70, 2 + 2 * s, -90, 25, 0xffd0c8, 800);
            Takes(t, b, 0xffe0dc);
            if (b.Place == 0) Sfx.Play(s == 2 ? "rip" : "slash");
        }

        /// <summary>A jagged tear growing up from its foot (x, y) in a tenth of a second, held, then closing.</summary>
        void Tear(float x, float y, float size, float deg)
        {
            var rim = Take("tear_rim", 0xfff6e2, 1, Fx.OrderFx + 1);
            var main = Take("tear", 0xffffff, 1, Fx.OrderFx + 2);
            foreach (var r in new[] { rim, main })
            {
                var rr = r;
                Play(rr, .55f, u =>
                {
                    float grow = Mathf.Min(1, u / .16f), shut = u < .6f ? 1 : 1 - (u - .6f) / .4f;
                    Place(rr, x, y, deg, size * (.4f + .6f * shut), size * grow * (1 + .08f * (1 - shut)));
                    Alpha(rr, shut);
                });
            }
        }

        // ------------------------------------------------------------------ Hemorrhage

        const float HemWind = .06f, HemStrike = .035f;

        // Low and quick: a crouch, the blade drawn flat across.
        void HemHero(int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) Swing(.3f, HemWind, HemStrike, .08f + .03f * s, .66f, .26f, 1 + s, 24 + 8 * s, 0, 12 + 3 * s, .12f + .03f * s);
            else Blow2("attack", HemWind, HemStrike, .07f, 20 + 6 * s);
        }

        // A thin red cut drawn fast and low across it; small red scraps thrown on along it.
        void HemLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .15f, y = Mathf.Min(t.Aim + 26, Ground - 70);
            ripAt = new Vector2(x + 4, y - 4);
            t.Paper?.Hit(x, y, .2f + .2f * s, e.Element);
            Cut(x + FoeWidth(t) * .14f, y, .75f + .2f * s, -7);
            Scraps(x + 14, y, new[] { 0xc8323cL, 0x8a1e28L, t.Def.Look.Color }, 3 + 3 * s, -8, 25, 360 + 100 * s);
            Takes(t, b, 0xffe0dc);
            if (b.Place == 0) Sfx.Play("slash");
        }

        /// <summary>A thin red slash drawn through (x, y) left to right in a few hundredths of a second, then thinning out.</summary>
        void Cut(float x, float y, float size, float deg, long color = 0xd83a44)
        {
            var rim = Take("slit_rim", 0xfff6e2, 1, Fx.OrderFx + 1);
            var main = Take("slit", color, 1, Fx.OrderFx + 2);
            foreach (var r in new[] { rim, main })
            {
                var rr = r;
                Play(rr, .32f, u =>
                {
                    float draw = Mathf.Min(1, u / .14f), thin = u < .35f ? 1 : 1 - (u - .35f) / .65f;
                    float back = 26 * size * (1 - draw), rad = deg * Mathf.Deg2Rad;
                    Place(rr, x - back * Mathf.Cos(rad), y - back * Mathf.Sin(rad), deg, size * 1.3f * draw, size * (rr == rim ? 1.2f : 1.4f) * thin);
                });
            }
        }

        // ------------------------------------------------------------------ Assassinate

        const float AssGone = .12f, AssHang = .11f, AssDrop = .11f, AssHold = .14f, AssAway = .12f;
        int assId = -1;
        float assBack;
        readonly List<Renderer> assHid = new List<Renderer>();
        static readonly long[] Smoke = { 0x4a3d5c, 0x6e5f80, 0x2c2436 };

        // Gone in a puff of smoke, down on it from above out of a second puff, gone again, and back home out of a third.
        void AssHero(Foe t, int n)
        {
            int s = Sz(n);
            int id = BodyStart();
            assId = id;
            float total = AssGone + AssHang + AssDrop + AssHold + AssAway;
            assBack = kindClock + total + .1f;
            float hx = home + heroShift;
            float tx = t.X - FoeWidth(t) * .42f, dx = tx - hx, high = 100 + 15 * s;
            SmokePuff(hx + 6, chest + 10, 1.1f);
            HideHero(true);
            Sfx.Play("swish");
            At(id, AssGone, () =>
            {
                bodyX.Set(.01f, dx);
                // there at once, then a beat up there, blade raised, rising a little, so the drop reads
                bodyHop.Set(.01f, high, AssHang, high + 14);
                bodyLean.Set(.01f, 14);
                doll?.Go("attack", 0, .01f);
                HideHero(false);
                SmokePuff(tx, Ground - high - 150, .8f);
                if (doll != null) doll.Span(doll.ImpactOf("attack") * .35f, AssHang, 1);
                At(id, AssHang, () =>
                {
                    if (doll != null) doll.Span(doll.ImpactOf("attack"), AssDrop, 2, true);
                    bodyHop.Set(AssDrop, 10);
                    bodyLean.Set(AssDrop, 22);
                });
            });
            At(id, AssGone + AssHang + AssDrop + AssHold, () =>
            {
                SmokePuff(tx, chest + 10, .9f);
                HideHero(true);
            });
            At(id, total, () =>
            {
                bodyX.Set(.01f, 0);
                bodyHop.Set(.01f, 0);
                bodyLean.Set(.01f, 0);
                if (doll != null) doll.Go("attack", doll.Length("attack"), .06f);
                HideHero(false);
                SmokePuff(hx + 6, chest + 20, .8f);
            });
        }

        // Never left hidden or up in the air: a blow on him (a new gesture) or the time running out brings him back.
        void StepAssassin()
        {
            if (assHid.Count == 0) return;
            if (assId != gesture || kindClock > assBack || f == null || f.Over)
            {
                HideHero(false);
                if (assId == gesture) BodyRest(.1f);
            }
        }

        void HideHero(bool hide)
        {
            if (hide)
            {
                if (assHid.Count > 0) return;
                foreach (var r in hero.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { assHid.Add(r); r.enabled = false; }
            }
            else
            {
                foreach (var r in assHid) if (r != null) r.enabled = true;
                assHid.Clear();
            }
        }

        // A flat puff of dark smoke breaking up, with a few dark scraps.
        void SmokePuff(float x, float y, float size)
        {
            for (int i = 0; i < 3; i++)
            {
                var p = Take("puff", Smoke[i], 1, hero.Order + 3 - i);
                float ox = Random.Range(-16, 16f) * size, oy = Random.Range(-14, 10f) * size, sz = size * Random.Range(.8f, 1.15f), spin = Random.Range(-30, 30f);
                Play(p, .45f, u =>
                {
                    float e = 1 - (1 - u) * (1 - u);
                    Place(p, x + ox * (1 + e), y + oy * (1 + e) - 18 * e, spin * u, sz * (.6f + .7f * e), sz * (.6f + .6f * e));
                    Alpha(p, u < .4f ? 1 : 1 - (u - .4f) / .6f);
                }, .03f * i);
            }
            Scraps(x, y, new[] { Smoke[0], Smoke[2] }, 4, -90, 120, 260);
        }

        // Down through it: a steep dark slash, scraps driven down.
        void AssLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .2f, y = t.Aim - 6;
            t.Paper?.Hit(x, y, .25f + .2f * s, e.Element);
            Core(x, y, .36f * FlashOf[s], 0xf0e6ff);
            Cut(x, y, 1.1f + .2f * s, 68, 0x2c2040);
            Scraps(x, y, new[] { 0x3a2a4cL, 0x6e5f80L, t.Def.Look.Color }, 3 + 3 * s, 75, 30, 360 + 100 * s);
            Takes(t, b, 0xf0e6ff);
            if (b.Place == 0) Sfx.Play(s == 2 ? "crit" : "slash");
        }

        // Marked lands: Death Mark's sign over it (the Marked mark on it stays while it lasts).
        void MarkSign(Foe t, BattleEvent e)
        {
            if (e.Status != "marked" || t.Fig == null || t.Fallen) return;
            BigSign(t, "marked", 0xff4d4d, false);
        }

        // --- Bleed's ribbons: one for each turn left, hanging from the wound; one drops at each tick ---

        void BleedRibbons(Foe t, BattleEvent e, Vector2 at)
        {
            if (e.Status != "bleed" || t.Fig == null || t.Fallen) return;
            int want = Mathf.Clamp(e.Turns, 1, 3), have = 0;
            foreach (var k in t.Stuck) if (k.Ribbon) have++;
            float low = Ground - 30;
            for (int i = have; i < want; i++)
            {
                float x = at.x + (i - 1) * 16 + Random.Range(-3, 3f), y = Mathf.Min(at.y + 10 + (i - 1) * 6 + Random.Range(-4, 4f), low - 40);
                float len = Mathf.Min(Random.Range(1.05f, 1.35f), (Ground - 8 - y) / 92f);
                var rb = new Stuck
                {
                    R = Take("ribbon", 0xffffff, 1, Fx.OrderFx - 2), Under = Take("ribbon_rim", 0xfff0dc, 1, Fx.OrderFx - 3),
                    Angle = Random.Range(-8, 8f), Until = "bleed", Grace = .6f, Ribbon = true, Sx = .8f, Sy = .1f,
                    Flutter = Random.Range(4, 7f), FlutterRate = Random.Range(2.2f, 3.4f),
                };
                Stick(t, rb, x, y);
                float d = i * .05f;
                Anim.Float(.1f, len, .18f, v => rb.Sy = v, Ease.BackOut, d);
            }
        }

        // A tick: the oldest ribbon lets go and drops (the last one stays while it still bleeds).
        void ShedRibbon(Foe t)
        {
            int n = 0;
            foreach (var k in t.Stuck) if (k.Ribbon) n++;
            if (n <= 1) return;
            var rb = t.Stuck.Find(k => k.Ribbon);
            t.Stuck.Remove(rb);
            var r = rb.R;
            var u0 = rb.Under;
            if (r == null) return;
            var p = Design.FromWorld(r.transform.position);
            float deg = rb.Angle, sy = rb.Sy, spin = Random.Range(-160, 160f), vx = Random.Range(-30, 50f);
            float fall = Mathf.Max(40, Ground - p.y - 10);
            Play(r, .6f, u =>
            {
                float y = p.y + Mathf.Min(fall, 900 * u * u * .36f);
                foreach (var q in new[] { r, u0 }) if (q != null) Place(q, p.x + vx * u, y, deg + spin * u, .8f, sy * (1 - .2f * u));
                Alpha(r, u < .7f ? 1 : 1 - (u - .7f) / .3f);
                if (u0 != null) Alpha(u0, u < .7f ? 1 : 1 - (u - .7f) / .3f);
            });
            Anim.After(.62f, () => Give(u0));
        }

        // ------------------------------------------------------------------ Iron Skin

        const float IronStrike = .05f;
        // the plates: chest, upper arm, forearm (the near arm), each pinned to its piece of him
        static readonly string[] PlatePiece = { "chest", "arm_near_upper", "arm_near_lower" };
        // two points down each piece's picture (texels, y up): its top and its foot, the plate's middle between them
        static readonly Vector2[] PlateTop = { new Vector2(115, 180), new Vector2(72, 200), new Vector2(41, 160) },
            PlateFoot = { new Vector2(115, 50), new Vector2(72, 40), new Vector2(41, 40) };
        static readonly float[] PlateSize = { .92f, 1.1f, 1.05f };
        SpriteRenderer[] plates;
        readonly float[] plateFold = new float[3];
        float ironHold, ironUntil, plateKick;

        // A short jab; the plates fold over him once it is in.
        void IronHero(int n)
        {
            int s = Sz(n);
            if (BlockLooks.Weight) Swing(.28f, 0, IronStrike, .12f + .03f * s, .64f, .3f, 1 + s, 16 + 6 * s, 4 + 2 * s, 7 + 2 * s, .05f);
            else Blow2("attack", .05f, IronStrike, .08f, 16 + 6 * s);
            ironHold = kindClock + IronStrike + .12f;
        }

        void IronLand(Foe t, BattleEvent e, Blow b)
        {
            int s = b.S;
            float x = t.X - FoeWidth(t) * .2f, y = t.Aim;
            t.Paper?.Hit(x, y, .2f + .15f * s, e.Element);
            Core(x, y, .4f * FlashOf[s], 0xeef2f6);
            Sparks(x, y, 2 + s, 0, 40, 0xdfe6ee, 700);
            Takes(t, b, 0xeef2f6);
            if (b.Place == 0) Sfx.Play("hit");
        }

        void StepIron(float dt)
        {
            var has = HeroHas("iron_skin");
            if (has == true) ironUntil = kindClock + .4f;
            bool want = has == true && !f.Over && kindClock >= ironHold;
            if (want && plates == null) FoldPlates();
            else if (plates != null && (has == false || f != null && f.Over)) DropPlates();
            plateKick = Mathf.Max(0, plateKick - dt * 6);
            if (plates != null) PlacePlates();
        }

        // Blows on him clang off the plates while they are up (a moment's grace past the status, for a blow in the same beat).
        bool PlatesUp => plates != null || kindClock < ironUntil;

        void FoldPlates()
        {
            plates = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                plates[i] = Take(i == 0 ? "plate_chest" : "plate_arm", 0xffffff, 1, hero.Order + (i == 0 ? 1 : 2));
                plateFold[i] = 0;
                Anim.Float(0, 1, .2f, v => plateFold[k] = v, Ease.BackOut, .09f * i);
                Anim.After(.09f * i, () => { if (plates != null) Sfx.Play("click"); });
            }
            PlacePlates();
        }

        bool PlateAt(int i, out Vector2 mid, out float deg, out float len)
        {
            mid = default;
            deg = 0;
            len = 0;
            if (doll == null || hero.Body == null || !hero.Body.enabled) return false;
            if (!doll.PiecePoint(hero.Body.transform, PlatePiece[i], PlateTop[i], out var a)) return false;
            if (!doll.PiecePoint(hero.Body.transform, PlatePiece[i], PlateFoot[i], out var b)) return false;
            var v = b - a;
            mid = (a + b) * .5f;
            len = v.magnitude;
            deg = Mathf.Atan2(-v.x, v.y) * Mathf.Rad2Deg;
            return true;
        }

        void PlacePlates()
        {
            for (int i = 0; i < 3; i++)
            {
                var r = plates[i];
                if (r == null) continue;
                if (!PlateAt(i, out var m, out var deg, out var len)) { Alpha(r, 0); continue; }
                float art = i == 0 ? 68 : 52, sc = len * PlateSize[i] / art * (i == 0 ? 1.6f : 1);
                float kick = i == 0 ? plateKick : plateKick * .5f;
                Place(r, m.x - 6 * kick, m.y, deg + 6 * kick, sc * plateFold[i], sc * Mathf.Min(1, .4f + plateFold[i]));
                Alpha(r, 1);
            }
        }

        void DropPlates()
        {
            var ps = plates;
            plates = null;
            for (int i = 0; i < ps.Length; i++)
            {
                var r = ps[i];
                if (r == null) continue;
                var p = Design.FromWorld(r.transform.position);
                float deg = -r.transform.localEulerAngles.z, sx = r.transform.localScale.x, sy = r.transform.localScale.y;
                float spin = Random.Range(-120, 120f), vx = Random.Range(-40, 20f), fall = Mathf.Max(30, Ground - p.y - 6);
                // one after another, each held where it was until it lets go (Play gives it back at the end)
                float wait = .06f * i, all = .55f + wait;
                Play(r, all, w =>
                {
                    float u = Mathf.Max(0, (w * all - wait) / .55f);
                    Place(r, p.x + vx * u, p.y + Mathf.Min(fall, 700 * u * u * .55f), deg + spin * u, sx * (1 - .3f * u), sy);
                    Alpha(r, u < .6f ? 1 : 1 - (u - .6f) / .4f);
                });
            }
        }

        // A blow on him rings off the chest plate: white sparks thrown back, a small star, the plate knocked.
        void PlateClang()
        {
            Vector2 at = new Vector2(home + heroShift + 10, chest);
            if (plates != null && PlateAt(0, out var m, out _, out _)) at = m + new Vector2(12, -6);
            plateKick = 1;
            Sparks(at.x, at.y, 6, -20, 70, 0xf4f7fa, 900);
            var st = Take("star4", 0xffffff, 1, hero.Order + 4);
            Play(st, .14f, u =>
            {
                float sz = u < .3f ? Mathf.Lerp(.3f, 1f, u / .3f) : Mathf.Lerp(1f, .2f, (u - .3f) / .7f);
                Place(st, at.x, at.y, 20 * u, sz, sz);
            });
            Sfx.Play("block");
        }

        // ------------------------------------------------------------------ the table entries

        static void Kinds2()
        {
            Specials();
            Looks["rend"] = new MoveLook
            {
                Plays = "a low wind-up and the sword ripped upward (a red arc, a red crescent rising, red scraps); while it Bleeds red paper ribbons hang from the wound, one for each turn left, one dropping off at each tick",
                Owns = true,
                LeadOf = n => RendWind[Sz(n)] + RendStrike,
                Hero = (fx, t, n) => fx.RendHero(n),
                Land = (fx, t, e, b) => fx.RendLand(t, e, b),
                Status = (fx, t, e) => fx.BleedRibbons(t, e, fx.ripAt),
            };
            Looks["expose"] = new MoveLook
            {
                Plays = "a marking jab tears an open seam in the monster (a dark slit, its orange stitches cut), which stays while it is Exposed; the seam flares as Expose lands",
                Owns = true,
                LeadOf = n => ExposeStrike,
                Hero = (fx, t, n) => fx.ExposeHero(n),
                Land = (fx, t, e, b) => fx.ExposeLand(t, e, b),
                Status = (fx, t, e) => { if (e.Status == "expose") fx.ExposeFlare(t); },
            };
            Looks["hemorrhage"] = new MoveLook
            {
                Plays = "a crouch and a quick flat cut: a thin red slash drawn fast and low across the monster; while it Bleeds the same red paper ribbons as Rend hang from the cut, one per turn left, one dropping at each tick",
                Owns = true,
                LeadOf = n => HemWind + HemStrike,
                Hero = (fx, t, n) => fx.HemHero(n),
                Land = (fx, t, e, b) => fx.HemLand(t, e, b),
                Status = (fx, t, e) => fx.BleedRibbons(t, e, fx.ripAt),
            };
            Looks["assassinate"] = new MoveLook
            {
                Plays = "he is gone in a puff of dark smoke and drops on the monster from above out of a second puff (a steep dark slash), then is gone again and back home out of a third; Death Mark's sign when Marked lands",
                Owns = true,
                LeadOf = n => AssGone + AssHang + AssDrop,
                Hero = (fx, t, n) => fx.AssHero(t, n),
                Land = (fx, t, e, b) => fx.AssLand(t, e, b),
                Status = (fx, t, e) => fx.MarkSign(t, e),
            };
            Looks["iron_skin"] = new MoveLook
            {
                Plays = "a short jab; then grey paper plates fold over his chest, upper arm and forearm one by one and stay while Iron Skin lasts, moving with him; a blow on him clangs off the chest plate (white sparks, the plate knocked); when it ends they drop off",
                Owns = true,
                LeadOf = n => IronStrike,
                Hero = (fx, t, n) => fx.IronHero(n),
                Land = (fx, t, e, b) => fx.IronLand(t, e, b),
            };
            Looks["bandage"] = new MoveLook
            {
                Plays = "turns of a bandage wrap round his middle one after another from the hips up to the chest; while Regen lasts a pale green ring pulses out from his feet with two small pluses rising",
                Hero = (fx, t, n) => fx.BandageHero(t, n),
            };
            Looks["trick"] = new MoveLook
            {
                Plays = "a feint (he dips in and pulls back, a fleeting copy of the dip left there), then a quick jab and a hop back; while Evasive lasts a pale lilac paper copy of him stays where he struck, breathing in and out of sight, and tears away when it ends",
                Owns = true,
                LeadOf = n => TrickFeint + TrickStrike,
                Hero = (fx, t, n) => fx.TrickHero(t, n),
                Land = (fx, t, e, b) => fx.TrickLand(t, e, b),
            };
            Looks["tidal_wave"] = new MoveLook
            {
                Plays = "water wells up at his feet into a paper wave that rolls down the whole line, breaking over each monster as it is hit and smaller at each; past the last it sinks, and a wash slides back along the ground to heal him",
                Owns = true,
                LeadOf = n => TideGather + TideRoll,
                Hero = (fx, t, n) => fx.TideHero(t, n),
                Land = (fx, t, e, b) => fx.TideLand(t, e, b),
            };
            Looks["shadow_hex"] = new MoveLook
            {
                Plays = "a dark paper seal grows spinning at the staff's head and is thrown; it slaps flat on the monster with a dark ring and shadow puffs and stays there, a drip of rot running from it, while Shadow Rot lasts; a run of 2 or 3 sends smaller seals on down the line",
                Owns = true, OwnFlight = true,
                LeadOf = n => HexGather[Sz(n)] + HexFlight,
                Flight = HexFlight,
                Hero = (fx, t, n) => fx.HexHero(t, n),
                Fly = (fx, t, e, b, land) => fx.HexFly(t, e, b, land),
                Land = (fx, t, e, b) => fx.HexLand(t, e, b),
            };
        }
    }
}
