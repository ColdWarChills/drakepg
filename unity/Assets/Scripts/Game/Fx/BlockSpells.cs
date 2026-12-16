using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The mage's book gifts on the block stage (the rules: BlockFight.Spells.cs). Fire's burst: a burning body bursts into
    /// cut-paper pieces and a flower of flame tongues, and a flame dart flies from it to each foe the blast hits, landing
    /// as that foe's "Burst" number shows; a body the darts kill bursts in its turn, a beat later, so a chain runs down the
    /// line. Wind's carry: a gust takes the front's fresh Burn or Chill to each foe it reaches. Frost's Frostbite: frost
    /// runs along the ground from the dead body to the foe it chills. Shatter: ice shards off a crit on a Chilled foe.
    /// The rules settle all of it in one step; the delays here are the screen's alone, and a foe's bar and marks wait
    /// for what is on its way to it (Foe.Held, Foe.Pending).
    /// </summary>
    internal sealed partial class BlockEffects
    {
        /// <summary>A burning body's burst: the foes its embers go to.</summary>
        sealed class Blast
        {
            public readonly List<Ember> Embers = new List<Ember>();
            public int Link;
        }

        sealed class Ember
        {
            public Foe To;
            public double Damage, Hold;
            /// <summary>Held on the fight's own bar (it was the front when the blast was shown).</summary>
            public bool Front;
            /// <summary>It catches fire when the ember lands (Ignite: "burn" waits in its Pending until then).</summary>
            public bool Ignite;
            public int Link;
            /// <summary>How many embers of this batch reached it before this one (their numbers stack up, the first says "Burst").</summary>
            public int Nth;
            public Action Land;
        }

        static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        static readonly Color ShatterInk = Design.Hex(0xc4ecff);
        static readonly long[] Char = { 0x3b2a22, 0xff7a2a, 0xefe7d2 };

        readonly HashSet<BattleEvent> spellTaken = new HashSet<BattleEvent>();
        readonly HashSet<string> masteredShown = new HashSet<string>();

        // A status the foe already shows stays on while a gust or frost brings it again (no blink off and on).
        static bool Showing(Foe t, string id) => Has(t.MarkIds, id) || Has(t.SyncedIds, id);

        static bool Has(string ids, string id) => !string.IsNullOrEmpty(ids) && Array.IndexOf(ids.Split(','), id) >= 0;
        readonly List<Foe> bursting = new List<Foe>();
        readonly Dictionary<Foe, int> emberCount = new Dictionary<Foe, int>();
        // The stage's own clock for the gifts (game seconds, as Anim runs): when the last of a batch's chain is due.
        float spellClock, spellEndAt;
        int gusts;
        double shatterSound = -9;

        // A body swells this long before it bursts; its darts fly at most EmberFlight: one link of a chain.
        const float BurstSwell = .05f, EmberFlight = .13f, LinkGap = BurstSwell + EmberFlight + .01f;
        /// <summary>A burst's pieces are gone this long after it pops.</summary>
        const float BurstSeconds = .62f;

        float DueOf(Foe t) => Mathf.Max(0, t.SpellAt - spellClock);
        float SpellLeft => Mathf.Max(0, spellEndAt - spellClock);

        void StepSpells(float dt)
        {
            spellClock += dt;
            TakeSpellHold();
            // A body that bursts keeps its flames moving with it until it does.
            for (int i = bursting.Count - 1; i >= 0; i--)
            {
                var t = bursting[i];
                if (t.Burst == null || t.Fig == null || t.Fallen) { bursting.RemoveAt(i); continue; }
                if (!t.Down) continue;
                t.Looks.Step();
                t.Looks.Follow("enemy", t.X, Ground, t.Fig);
            }
        }

        // One that stood behind steps up with embers still on their way to it: their damage moves to the fight's own bar
        // (the screen's bar reads only that), once the old front's own blows have landed.
        void TakeSpellHold()
        {
            var t = foe;
            if (t == null || t.SpellHeld <= 0) return;
            if (held > 0 && HeldFor != null && HeldFor != t.Battle) return;
            held += t.SpellHeld;
            HeldFor = t.Battle;
            t.Held = Math.Max(0, t.Held - t.SpellHeld);
            t.SpellHeld = 0;
            t.SpellAcross = true;
        }

        Foe AtPlace(int place, Foe front) => place == 0 ? front : place > 0 && place < lineUp.Count ? lineUp[place] : null;

        // ------------------------------------------------------------------ Fire: the burst

        /// <summary>
        /// events[i] is a "burstFire": the body at its place bursts when its death is shown (AfterImpact, Finish). Its
        /// "burst" ticks and "ignite" statuses (up to the next body's) become its embers, each target's damage held on
        /// its bar and its new Burn kept off its looks until the ember lands.
        /// </summary>
        void PlanBlast(List<BattleEvent> events, int i, Foe src, Foe front, float last)
        {
            // its link in a chain: one more than the blast whose ember kills it
            int link = 0;
            foreach (var b in bursting)
                if (b.Burst != null && b.Burst.Embers.Exists(x => x.To == src)) link = Math.Max(link, b.Burst.Link + 1);
            var blast = new Blast { Link = link };
            // when it bursts: the ember that kills it lands first (a link of a chain), else the blow that killed it
            float due = Mathf.Max(last, DueOf(src));
            for (int j = i + 1; j < events.Count; j++)
            {
                var e = events[j];
                if (e.Kind == "burstFire" || e.Kind == "frostbite" || e.Kind == "fell" || e.Kind == "next" || e.Kind == "won") break;
                bool tick = e.Kind == "tick" && e.MoveId == "burst" && e.Target == "enemy";
                bool ignite = e.Kind == "status" && e.MoveId == "ignite" && e.Target == "enemy";
                if (!tick && !ignite) continue;
                var to = AtPlace(e.Place, front);
                if (to == null || to == src) continue;
                spellTaken.Add(e);
                var m = blast.Embers.Find(x => x.To == to);
                if (m == null)
                {
                    emberCount.TryGetValue(to, out int nth);
                    emberCount[to] = nth + 1;
                    blast.Embers.Add(m = new Ember { To = to, Link = blast.Link, Nth = nth });
                }
                if (tick) m.Damage += Math.Max(0, e.Damage);
                else
                {
                    m.Ignite = true;
                    if (!Showing(to, "burn") && !to.Pending.Contains("burn")) to.Pending.Add("burn");
                }
            }
            float landAt = spellClock + due + LinkGap;
            foreach (var m in blast.Embers)
            {
                var to = m.To;
                if (m.Damage > 0)
                {
                    m.Hold = m.Damage;
                    if (to == front && !to.Down)
                    {
                        m.Front = true;
                        held += m.Hold;
                        HeldFor = to.Battle;
                    }
                    else
                    {
                        to.Held += m.Hold;
                        to.SpellHeld += m.Hold;
                    }
                }
                to.SpellAt = Mathf.Max(to.SpellAt, landAt);
                var mm = m;
                m.Land = to.Blows.Launch(() => EmberLands(mm), () => EmberLost(mm));
            }
            src.Burst = blast;
            if (!bursting.Contains(src)) bursting.Add(src);
            spellEndAt = Mathf.Max(spellEndAt, landAt);
            holdLine = Mathf.Max(holdLine, due + LinkGap + .55f);
        }

        /// <summary>A burning body's death: a short orange swell, then it bursts (Pop).</summary>
        void BurstApart(Foe t)
        {
            var blast = t.Burst;
            t.Burst = null;
            bursting.Remove(t);
            if (blast == null) { ChainDeath(t); return; }
            var fig = t.Fig;
            var from = new Vector2(t.X, t.Aim);
            if (fig == null || t.Fallen)
            {
                Loose(blast, from);
                return;
            }
            t.Fallen = true;
            Flash(fig, 30, 0xff7a24);
            if (fig.Bend != null) fig.Bend.Tremble = 4;
            Anim.After(BurstSwell, () => Pop(t, blast));
        }

        void Pop(Foe t, Blast blast)
        {
            var fig = t.Fig;
            float x = t.X, y = t.Aim;
            float size = fig != null ? Mathf.Max(FoeWidth(t), fig.TopY) : 160;
            float k = Mathf.Clamp(size / 240, .6f, 1.15f);
            if (fig != null)
            {
                DropStuck(t);
                t.Looks.Clear("enemy");
                if (t.Stock != null)
                {
                    kept.Remove(t.Stock.transform);
                    t.Stock.gameObject.SetActive(false);
                    Object.Destroy(t.Stock.gameObject);
                    t.Stock = null;
                }
                if (!BurstPieces(t)) Gone(fig);
            }
            FlameFlower(x, y, k, blast.Link);
            Fx.Shockwave(world, x, Ground, 0xff8a3a, 2.1f * k, .28f);
            Fx.Dust(world, x, Ground, 5, Design.Depth(Ground) + 1);
            Scraps(x, y, new[] { t.Def.Look.Color, Char[0], Char[1], Char[2] }, 9, -90, 110, 430);
            BurstSmoke(x, y, k);
            Sfx.Play("blast");
            GameRoot.I.Shake(.1f, blast.Link == 0 ? 5 : 3.5f);
            if (blast.Link == 0) Fx.HitStop(26 * Anim.Speed);
            Loose(blast, new Vector2(x, y - 6));
        }

        /// <summary>The body's own print torn into four wedges from its middle, each with a burning rim, flung out and falling.</summary>
        bool BurstPieces(Foe t)
        {
            var fig = t.Fig;
            var body = fig.Body;
            if (body == null || body.sprite == null || CutMat() == null) return false;
            var sprite = body.sprite;
            var bt = body.transform;
            var origin = bt.position;
            var rotation = bt.rotation;
            var scale = bt.lossyScale;
            var bounds = sprite.bounds;
            if (fig.Monster != null)
            {
                Vector2 print = fig.Monster.PrintSize;
                bounds = new Bounds(Vector3.up * (print.y / 2), print);
            }
            var centre = bounds.center + Vector3.up * bounds.size.y * .04f;
            float reach = Mathf.Max(bounds.size.x, bounds.size.y) * 1.3f;
            var block = new MaterialPropertyBlock();
            block.SetVector(BoxId, new Vector4(centre.x, centre.y, reach, reach));
            block.SetFloat(SeedId, Random.Range(0, 100f));
            block.SetFloat(RimWidthId, Mathf.Min(bounds.size.x, bounds.size.y) * .05f);
            block.SetFloat(ModeId, 3);
            block.SetColor(RimColorId, Design.Hex(0xff8a2e));
            var impact = bt.TransformPoint(centre);
            float floor = Design.World(0, Ground).y;
            float size = FoeWidth(t);
            float turn0 = Random.Range(-14f, 14f);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90 + 45 + turn0) * Mathf.Deg2Rad;
                var axis = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                block.SetVector(LineId, new Vector4(0, 0, axis.x, axis.y));
                var chip = PicturePiece(t, sprite, origin, block);
                chip.sortingOrder = Fx.OrderFx - 1;
                var light = chip.color;
                // the way its wedge points, on the screen (world y up)
                var away = (Vector2)bt.TransformVector(axis).normalized;
                float travel = Mathf.Clamp(size * Random.Range(.5f, .72f), 70, 190) / Design.PixelsPerUnit;
                float lift = (away.y > 0 ? 1.1f : .45f) * travel;
                float spin = (away.x > 0 ? -1 : 1) * Random.Range(160f, 300f);
                Play(chip, BurstSeconds, u =>
                {
                    float v = 1 - (1 - u) * (1 - u);
                    var q = Quaternion.Euler(0, 0, spin * v);
                    // thrown out and up, then down onto the ground, where it folds flat like paper and is gone
                    float flat = u < .62f ? 1 : Mathf.Max(0, 1 - (u - .62f) / .38f);
                    flat = flat * flat * (3 - 2 * flat);
                    var offset = (Vector3)(away * travel * v);
                    offset.y += lift * u * 2.4f - lift * 4.6f * u * u;
                    var pivot = impact + offset;
                    pivot.y = Mathf.Max(floor + .04f, pivot.y);
                    var r = chip.transform;
                    r.rotation = q * rotation;
                    r.localScale = new Vector3(scale.x, scale.y * Mathf.Max(.04f, flat), scale.z) * (1 - .15f * u);
                    r.position = pivot - r.TransformVector(centre);
                    var p = r.position;
                    p.y = floor + (p.y - floor) * Mathf.Lerp(1, flat, .9f);
                    r.position = p;
                    // charring as it flies
                    var c = Color.Lerp(light, new Color(.42f, .3f, .26f, 1), u * u * .7f);
                    c.a = flat < .2f ? flat / .2f : 1;
                    chip.color = c;
                });
            }
            Gone(fig);
            return true;
        }

        /// <summary>The burst's fire: a white star, a cut-paper flower (cream, orange, yellow) and flame tongues thrown out round it, mostly upward.</summary>
        void FlameFlower(float x, float y, float k, int link)
        {
            Core(x, y, .34f * k, 0xfff0a8);
            var layers = new[] { Take("petals", 0xfff3dc, 1, Fx.OrderFx + 1), Take("petals", 0xff5f1f, 1, Fx.OrderFx + 2), Take("petals", 0xffb52e, 1, Fx.OrderFx + 3) };
            float[] sz = { 1.12f, .96f, .6f }, tn = { 14, 26, -34 };
            float spin0 = Random.Range(0, 45f);
            for (int i = 0; i < 3; i++)
            {
                var r = layers[i];
                float s = sz[i] * k, turn = tn[i];
                Play(r, .3f, u =>
                {
                    float sc = u < .12f ? Mathf.Lerp(.55f, 1.1f, u / .12f) : u < .34f ? 1.1f : 1.1f * (1 - (u - .34f) / .66f);
                    Place(r, x, y - 14 * u, spin0 + turn * u, s * sc, s * sc);
                });
            }
            int n = 7;
            for (int i = 0; i < n; i++)
            {
                // outward angle (y down: -90 is up), fanned over the top and the sides
                float ang = -90 + (i - (n - 1) / 2f) * 38 + Random.Range(-7f, 7f);
                float rad = ang * Mathf.Deg2Rad, cx = Mathf.Cos(rad), cy = Mathf.Sin(rad);
                float tall = k * Random.Range(.62f, .9f) * (Mathf.Abs(i - (n - 1) / 2f) < 1.6f ? 1.15f : .85f);
                float deg = ang + 90, delay = Random.Range(0, .03f);
                var rim = Take("flame_rim", 0xfff3dc, 1, Fx.OrderFx);
                var fl = Take("flame", 0xffffff, 1, Fx.OrderFx + 1);
                Action<float> at = u =>
                {
                    // up fast from the middle, then the tongue thins and runs out along its way
                    float grow = u < .18f ? 1 - (1 - u / .18f) * (1 - u / .18f) : 1;
                    float thin = u < .45f ? 1 : 1 - (u - .45f) / .55f;
                    float push = 22 * k + 70 * k * u;
                    float px = x + cx * push, py = y + cy * push;
                    Place(fl, px, py, deg, tall * .62f * thin, tall * grow * (1 - .35f * u));
                    Place(rim, px, py, deg, tall * .62f * thin, tall * grow * (1 - .35f * u));
                };
                Play(fl, .34f, at, delay);
                Play(rim, .34f, u => { }, delay);
            }
            Fx.BlockBurst(world, x, y, "dot", 12, new Fx.Emit
            {
                Speed = Fx.Val.Rand(260, 620), Angle = Fx.Val.Rand(-200, 20), GravityY = 700,
                Scale = Fx.Val.Life(.32f, 0), Lifespan = Fx.Val.Rand(280, 520), Tints = new[] { 0xffb347L, 0xff6a1fL, 0xfff0a0L }, Order = Fx.OrderFx + 2,
            });
        }

        // Flat smoke puffs rising off where it stood.
        void BurstSmoke(float x, float y, float k)
        {
            for (int i = 0; i < 3; i++)
            {
                var p = Take("puff", i % 2 == 0 ? 0x5d5048 : 0x8a7a6e, .9f, Fx.OrderFx - 2);
                float px = x + Random.Range(-30, 30f) * k, py = y + Random.Range(-10, 16f), rise = Random.Range(60, 100f), s = Random.Range(.55f, .8f) * k;
                float drift = Random.Range(-16, 22f), spin = Random.Range(-40, 40f);
                Play(p, .9f, u =>
                {
                    float e2 = 1 - (1 - u) * (1 - u);
                    Place(p, px + drift * e2, py - rise * e2, spin * u, s * (.6f + .6f * e2), s * (.6f + .6f * e2));
                    Alpha(p, u < .5f ? .9f : .9f * (1 - (u - .5f) / .5f));
                }, .07f + i * .05f);
            }
        }

        /// <summary>The embers leave the burst: a flame dart to each foe it hits (one off the screen or spared: none, landed in step).</summary>
        void Loose(Blast blast, Vector2 from)
        {
            foreach (var m in blast.Embers)
            {
                if (m.Land == null) continue;
                var to = m.To;
                bool seen = m.Damage > 0 && to.Fig != null && !to.Fallen && HudX(to.X) < Design.Width - 40 && HudX(to.X) > -40;
                if (!seen)
                {
                    Anim.After(EmberFlight * .7f, m.Land);
                    continue;
                }
                var aim = new Vector2(to.X - FoeWidth(to) * .1f, to.Aim);
                float dist = (aim - from).magnitude;
                float flight = Mathf.Clamp(.07f + dist / 3800, .08f, EmberFlight);
                var dart = Take("bolt", 0xffffff, 1, Fx.OrderFx + 3);
                var rib = TakeRibbon();
                rib.Look(0xff6a1f, 0xffbf3a, 0xfff3dc, -.45f, .45f, .22f, true, Fx.OrderFx + 2);
                var trail = new List<Vector2>();
                float sc = .72f;
                Fly(from, to, new Vector2(-FoeWidth(to) * .1f, Random.Range(-14f, 8f)), flight, 26 + dist * .1f, (p, heading, u) =>
                {
                    float flick = 1 + .08f * Mathf.Sin(u * 50);
                    Place(dart, p.x, p.y, heading, sc * flick * Mathf.Lerp(.6f, 1, Mathf.Min(1, u * 4)), sc / flick);
                    trail.Add(p);
                    while (trail.Count > 2 && (trail[trail.Count - 1] - trail[1]).magnitude > 90) trail.RemoveAt(0);
                    rib.Set(trail, v => 8 * sc * v);
                }, () =>
                {
                    Give(dart);
                    GiveRibbon(rib);
                    m.Land();
                });
            }
        }

        // An ember lands: its number ("Burst"), a small flame on the foe, its bar lets go and, Ignite, it catches fire.
        void EmberLands(Ember m)
        {
            var t = m.To;
            EmberUnhold(m);
            if (t.Fig != null && !t.Fallen && m.Damage > 0)
            {
                float x = t.X - FoeWidth(t) * .1f, y = t.Aim;
                Core(x, y, .16f, 0xfff0a8);
                var r = Take("petals", 0xff7a2a, 1, Fx.OrderFx + 2);
                var r2 = Take("petals", 0xffc04a, 1, Fx.OrderFx + 3);
                float spin = Random.Range(0, 45f);
                Play(r, .2f, u => { float s = .58f * (u < .2f ? Mathf.Lerp(.5f, 1, u / .2f) : 1 - (u - .2f) / .8f); Place(r, x, y, spin + 20 * u, s, s); });
                Play(r2, .2f, u => { float s = .34f * (u < .2f ? Mathf.Lerp(.5f, 1, u / .2f) : 1 - (u - .2f) / .8f); Place(r2, x, y, spin - 25 * u, s, s); });
                t.Paper?.Hit(x, y, .22f, "fire");
                t.Tilt = -7;
                t.Recoil = 1;
                // a foe the chain reaches again: its numbers stack up over the first, which alone says "Burst"
                string said = m.Damage.ToString("0");
                float ny = y - 30 * Mathf.Min(m.Nth, 3), jx = m.Nth == 0 ? 0 : (m.Nth % 2 == 0 ? -1 : 1) * 16;
                float nx = PastEdge(t.X, ref ny, ref jx, ref said);
                FloatAt(nx, ny - 42, said, Design.Hex(0xffc35e), m.Nth == 0 ? 27 : 23, m.Nth == 0 ? "Burst" : null, 207, jx);
            }
            else if (m.Damage > 0 && t.Fig != null)
            {
                string said = m.Damage.ToString("0");
                float ny = t.Aim, jx = 0;
                float nx = PastEdge(t.X, ref ny, ref jx, ref said);
                FloatAt(nx, ny - 42, said, Design.Hex(0xffc35e), 25, "Burst", 207, jx);
            }
            Catch(m);
        }

        void EmberLost(Ember m)
        {
            EmberUnhold(m);
            Catch(m);
        }

        void EmberUnhold(Ember m)
        {
            if (m.Hold <= 0) return;
            double h = m.Hold;
            m.Hold = 0;
            var t = m.To;
            if (m.Front || t.SpellAcross) Unhold(h);
            else
            {
                t.Held = Math.Max(0, t.Held - h);
                t.SpellHeld = Math.Max(0, t.SpellHeld - h);
            }
        }

        // Ignite: the ember sets it alight (its Burn shows now): flame tongues spring up on it, the status's mark.
        void Catch(Ember m)
        {
            if (!m.Ignite) return;
            m.Ignite = false;
            var t = m.To;
            Reveal(t, "burn");
            if (t.Fig == null || t.Fallen || t.Down) return;
            Fx.StatusMark(world, t.X, t.Top - 10, 0xff7629, false);
            float w = FoeWidth(t);
            for (int i = 0; i < 3; i++)
            {
                float px = t.X + (i - 1) * w * .22f + Random.Range(-8f, 8f), tall = Random.Range(.4f, .55f) * (i == 1 ? 1.2f : 1);
                float py = Ground - t.Fig.TopY * Random.Range(.15f, .4f), lean = (i - 1) * 12 + Random.Range(-6f, 6f);
                var rim = Take("flame_rim", 0xfff3dc, 1, Fx.OrderFx);
                var fl = Take("flame", 0xffffff, 1, Fx.OrderFx + 1);
                var tg = t;
                float dx = px - t.X;
                Play(fl, .42f, u =>
                {
                    float grow = u < .25f ? 1 - (1 - u / .25f) * (1 - u / .25f) : 1 - (u - .25f) / .75f * .9f;
                    float xx = tg.X + dx;
                    Place(fl, xx, py - 20 * u, lean, tall * .8f, tall * grow);
                    Place(rim, xx, py - 20 * u, lean, tall * .8f, tall * grow);
                }, i * .04f);
                Play(rim, .42f, u => { }, i * .04f);
            }
        }

        // A status held back for its arrival shows now: on its marks and, the front's, on its looks.
        void Reveal(Foe t, string status)
        {
            if (!t.Pending.Remove(status)) return;
            t.MarkIds = null;
            if (t == foe && !t.Down) Sync("enemy");
        }

        // ------------------------------------------------------------------ Wind: the carry

        /// <summary>A "spread" status on one behind: a gust in the status's colour takes it there from the front.</summary>
        void Gust(BattleEvent e, Foe from, Foe to, float last)
        {
            string status = e.Status;
            if (!Showing(to, status) && !to.Pending.Contains(status)) to.Pending.Add(status);
            int k = gusts++;
            float start = last + .04f + k * .05f;
            var ev = e;
            var fromAt = new Vector2(from.X, from.Aim);
            Anim.After(start, () =>
            {
                if (from.Fig != null && !from.Fallen) fromAt = new Vector2(from.X - FoeWidth(from) * .05f, from.Aim);
                GustRun(fromAt, to, ev, k);
            });
            spellEndAt = Mathf.Max(spellEndAt, spellClock + start + .2f);
        }

        void GustRun(Vector2 from, Foe to, BattleEvent e, int k)
        {
            bool burn = e.Status == "burn";
            if (to.Fig == null || to.Fallen || to.Down) { Reveal(to, e.Status); return; }
            float travel = Mathf.Clamp(.12f + Mathf.Abs(to.X - from.x) / 4000, .15f, .2f);
            var rib = TakeRibbon();
            if (burn) rib.Look(0xff8a3a, 0xffd27a, 0xfff3dc, -.4f, .4f, .26f, true, Fx.OrderFx + 1);
            else rib.Look(0x7fc4f2, 0xe4f6ff, 0xf4fbff, -.4f, .4f, .26f, true, Fx.OrderFx + 1);
            var head = burn ? Take("flame", 0xffffff, 1, Fx.OrderFx + 3) : Take("shard", 0xffffff, 1, Fx.OrderFx + 3);
            var headRim = burn ? Take("flame_rim", 0xfff3dc, 1, Fx.OrderFx + 2) : null;
            if (k == 0) Sfx.Play("gust");
            var pts = new List<Vector2>();
            float swirl = Random.Range(0, 6.28f);
            Anim.Float(0, 1, travel, u =>
            {
                var aim = to.Fig != null ? new Vector2(to.X - FoeWidth(to) * .1f, to.Aim) : from;
                // a low swoop over the line, a curl at its head
                Vector2 Way(float s) => Vector2.Lerp(from, aim, s) + new Vector2(0, -(46 + .06f * Mathf.Abs(aim.x - from.x)) * 4 * s * (1 - s));
                pts.Clear();
                float tail = Mathf.Max(0, u - .45f);
                for (int i = 0; i <= 10; i++) pts.Add(Way(Mathf.Lerp(tail, u, i / 10f)));
                rib.Set(pts, v => (5 + 9 * Mathf.Sin(v * Mathf.PI * .9f)) * (u < .85f ? 1 : (1 - u) / .15f + .2f));
                var p = Way(u);
                var d = Way(Mathf.Min(1, u + .02f)) - Way(Mathf.Max(0, u - .02f));
                float heading = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                if (burn)
                {
                    // a small flame riding the gust, its tip blown back
                    float s = .34f;
                    Place(head, p.x, p.y, heading - 90 + 20 * Mathf.Sin(swirl + u * 20), s * .8f, s);
                    Place(headRim, p.x, p.y, heading - 90 + 20 * Mathf.Sin(swirl + u * 20), s * .8f, s);
                }
                else Place(head, p.x, p.y, heading + 360 * u, .8f, .8f);
            }, Ease.QuadOut).OnComplete(() =>
            {
                GiveRibbon(rib);
                Give(head);
                Give(headRim);
                Carried(to, e, k == 0, burn ? 0xff7629 : 0x8fd0ff);
            });
        }

        // A carried status lands: a puff in its colour, its mark, and from now its looks and marks show.
        void Carried(Foe t, BattleEvent e, bool sound, long tint)
        {
            Reveal(t, e.Status);
            if (t.Fig == null || t.Fallen || t.Down) return;
            Fx.StatusPuff(world, t.X, t.Aim, tint);
            Fx.StatusMark(world, t.X, t.Top - 10, Db.Status(e.Status)?.Tint ?? tint, false);
            if (sound) Sfx.Play("debuff");
        }

        // ------------------------------------------------------------------ Frost: Frostbite

        /// <summary>events[i] is a "frostbite": once the body is down, frost runs along the ground to the foe it chills.</summary>
        void PlanFrostbite(List<BattleEvent> events, int i, Foe src, Foe front, float last)
        {
            var e = events[i];
            var to = AtPlace(e.Left, front);
            if (to == null) return;
            BattleEvent chill = null;
            for (int j = i + 1; j < events.Count && chill == null; j++)
            {
                var n = events[j];
                if (n.Kind == "burstFire" || n.Kind == "frostbite" || n.Kind == "fell" || n.Kind == "next" || n.Kind == "won") break;
                if (n.Kind == "status" && n.MoveId == "frostbite" && n.Place == e.Left) chill = n;
            }
            if (chill == null) return;
            spellTaken.Add(chill);
            if (!Showing(to, "chill") && !to.Pending.Contains("chill")) to.Pending.Add("chill");
            float start = Mathf.Max(last, DueOf(src)) + .08f;
            float sx = src.X;
            Anim.After(start, () =>
            {
                if (src.Fig != null) sx = src.X;
                FrostRun(sx, to, chill);
            });
            spellEndAt = Mathf.Max(spellEndAt, spellClock + start + .35f);
        }

        void FrostRun(float x0, Foe to, BattleEvent chill)
        {
            if (to.Fig == null || to.Fallen || to.Down) { Reveal(to, "chill"); return; }
            float span = Mathf.Abs(to.X - x0);
            float run = Mathf.Clamp(span / 1500, .2f, .3f);
            int n = Mathf.Clamp(Mathf.RoundToInt(span / 38), 4, 12);
            Sfx.Play("freeze");
            // Inside a pile there is no visible road between the feet. Lift the ice into the foreground
            // and curl it out to the side, so even two foes at the same X show a transfer and a landing.
            if (span < 120)
            {
                FrostLeap(x0, to, chill);
                return;
            }
            // a pale streak of frost along the ground, its head running from the body to the foe
            var rib = TakeRibbon();
            rib.Look(0xa9dcfb, 0xeaf8ff, 0xf4fbff, -.3f, .3f, .3f, true, Design.Depth(Ground) - 1);
            var pts = new List<Vector2>();
            Anim.Float(0, 1, run + .35f, u =>
            {
                float toX = to.Fig != null ? to.X : x0 + span;
                float head = Mathf.Min(1, u * (run + .35f) / run), tail = Mathf.Max(0, (u - .45f) / .55f);
                pts.Clear();
                for (int i = 0; i <= 8; i++)
                {
                    float s = Mathf.Lerp(tail, head, i / 8f);
                    pts.Add(new Vector2(Mathf.Lerp(x0, toX, s), Ground + 4));
                }
                rib.Set(pts, v => 5 * Mathf.Sin(Mathf.PI * Mathf.Lerp(.15f, 1, v)) * (1 - tail * .6f));
            }, Ease.Linear).OnComplete(() => GiveRibbon(rib));
            for (int i = 0; i < n; i++)
            {
                float s = (i + 1f) / (n + 1);
                var r = Take("spike", 0xffffff, 1, Design.Depth(Ground) + 2);
                float tall = Mathf.Lerp(.45f, .8f, s) * Random.Range(.85f, 1.15f), wide = Random.Range(.6f, .8f);
                float lean = Random.Range(-14f, 14f), dy = i % 2 == 0 ? 4 : -2;
                float px = 0;
                bool placed = false;
                Play(r, .5f, u =>
                {
                    if (!placed)
                    {
                        // where the frost has got to when this one comes up (the foe may have moved meanwhile)
                        px = Mathf.Lerp(x0, to.Fig != null ? to.X : x0 + span, s);
                        placed = true;
                    }
                    float up = u < .14f ? 1.12f * (1 - (1 - u / .14f) * (1 - u / .14f)) : u < .24f ? Mathf.Lerp(1.12f, 1, (u - .14f) / .1f)
                        : u < .7f ? 1 : 1 - (u - .7f) / .3f;
                    Place(r, px, Ground + dy, lean, wide, tall * up);
                }, run * s);
            }
            Anim.After(run, () =>
            {
                if (to.Fig != null && !to.Fallen && !to.Down) SpikeRing(to);
                Carried(to, chill, true, 0x9fd6fb);
            });
        }

        void FrostLeap(float x0, Foe to, BattleEvent chill)
        {
            var strip = TakeRibbon();
            strip.Look(0x489fd2, 0xa9dffc, 0xf5fcff, -.34f, .34f, .3f, true, Fx.OrderFx + 1);
            var ice = Take("shard", 0xffffff, 1, Fx.OrderFx + 2);
            var points = new List<Vector2>(11);
            float side = to.X >= x0 ? 1 : -1;
            float height = Mathf.Clamp(Ground - to.Aim, 88, 146);
            float x1 = to.X;
            Vector2 Point(float t) => new Vector2(
                Mathf.Lerp(x0, x1, t) - side * 48 * Mathf.Sin(2 * Mathf.PI * t),
                Ground - 9 - height * 4 * t * (1 - t));
            Anim.Float(0, 1, .32f, u =>
            {
                if (to.Fig != null) x1 = to.X;
                points.Clear();
                for (int j = 0; j <= 10; j++) points.Add(Point(Mathf.Lerp(Mathf.Max(0, u - .34f), u, j / 10f)));
                strip.Set(points, v => 12 * Mathf.Sin(v * Mathf.PI * .83f));
                var p = Point(u);
                Place(ice, p.x, p.y, side * 360 * u, 1.15f, 1.15f);
            }, Ease.Linear).OnComplete(() =>
            {
                GiveRibbon(strip);
                Give(ice);
                if (to.Fig != null && !to.Fallen && !to.Down) SpikeRing(to);
                Carried(to, chill, true, 0x9fd6fb);
            });
        }

        // Where the frost lands: a small ring of ice spikes round its feet (the Frost run of 3's, smaller and quicker).
        void SpikeRing(Foe t)
        {
            float cx = t.X, rx = Mathf.Max(60, FoeWidth(t) * .45f), ry = 14;
            var ring = Take("ring", 0xcfeeff, .95f, Design.Depth(Ground) - 2);
            Play(ring, .45f, u =>
            {
                float g = 1 - (1 - u) * (1 - u), w = rx * 2 / 120 * Mathf.Lerp(.45f, 1.1f, g);
                Place(ring, cx, Ground, 0, w, w * ry / rx);
                Alpha(ring, u < .5f ? .95f : .95f * (1 - (u - .5f) / .5f));
            });
            const int n = 7;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n + .3f, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                float px = cx + c * rx, py = Ground + sn * ry, tall = Random.Range(.55f, .85f) * (sn > 0 ? 1.1f : .9f), wide = Random.Range(.7f, .9f);
                var r = Take("spike", 0xffffff, 1, Design.Depth(Ground) + (sn > 0 ? 3 : -2));
                float lean = c * 16 + Random.Range(-6, 6f);
                Play(r, .6f, u =>
                {
                    float up = u < .12f ? 1.12f * (1 - (1 - u / .12f) * (1 - u / .12f)) : u < .2f ? Mathf.Lerp(1.12f, 1, (u - .12f) / .08f)
                        : u < .72f ? 1 : 1 - (u - .72f) / .28f;
                    Place(r, px, py, lean, wide, tall * up);
                }, i * .012f);
            }
            Sfx.Play("glint");
        }

        // ------------------------------------------------------------------ Frost: Shatter

        /// <summary>A crit on a Chilled foe (BattleEvent.Shatter): a crystal, ice shards thrown off sideways and down, a glassy crack.</summary>
        void ShatterBurst(float x, float y, bool back)
        {
            float k = back ? .7f : 1;
            Core(x, y, .36f * k, 0xe4f6ff);
            // the crack: pale rays snapping out of the hit, white-rimmed like the ice
            int rays = back ? 5 : 7;
            float turn = Random.Range(0, 360f);
            for (int i = 0; i < rays; i++)
            {
                float deg = turn + i * 360f / rays + Random.Range(-12f, 12f), len = Random.Range(.8f, 1.25f) * k;
                var rim = Take("ray_rim", 0xf4fbff, 1, Fx.OrderFx + 2);
                var ray = Take("ray", 0x8fd0ff, 1, Fx.OrderFx + 3);
                Action<float> at = u =>
                {
                    float grow = u < .3f ? 1 - (1 - u / .3f) * (1 - u / .3f) : 1, thin = u < .5f ? 1 : 1 - (u - .5f) / .5f;
                    Place(ray, x, y, deg, len * grow, thin);
                    Place(rim, x, y, deg, len * grow, thin);
                };
                Play(ray, .22f, at);
                Play(rim, .22f, u => { });
            }
            if (Printed) Sheet("Crystal", x, y, 165 * k, .3f, Fx.OrderFx + 1, Random.Range(0, 360f), 0xcfeeff);
            int n = back ? 6 : 10;
            for (int i = 0; i < n; i++)
            {
                // sideways and down, off the number's way
                float ang = Mathf.Lerp(-35, 215, (i + Random.Range(.1f, .9f)) / n);
                float rad = ang * Mathf.Deg2Rad, speed = Random.Range(300f, 560f) * k;
                float vx = Mathf.Cos(rad) * speed, vy = Mathf.Sin(rad) * speed - 120, spin = Random.Range(-500f, 500f), s = Random.Range(.6f, .95f) * k;
                var r = Take("shard", 0xffffff, 1, Fx.OrderFx + 2);
                Play(r, .46f, u =>
                {
                    float t = u * .46f;
                    Place(r, x + vx * t, y + vy * t + 1100 * t * t, ang + spin * t, s * (1 - .3f * u), s * (1 - .3f * u));
                    Alpha(r, u < .7f ? 1 : 1 - (u - .7f) / .3f);
                });
            }
            if (!back)
            {
                GameRoot.I.Shake(.09f, 4);
                Fx.HitStop(24 * Anim.Speed);
            }
            if (Time.timeAsDouble - shatterSound > .07)
            {
                shatterSound = Time.timeAsDouble;
                Sfx.Play("shatter");
            }
        }
    }
}
