using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// The block moves' looks, picked by the move's id (never its name), built only from effects that exist. A move with
    /// no entry gets the plain hit (an element's burst, else a cut). `Lead` delays the first impact (a bolt in flight),
    /// `Gap` spreads a move's hits one after another; `Hit` draws an impact (true: the plain burst is skipped);
    /// `Status` adds a move's own sign when a status it applies lands.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        sealed class MoveLook
        {
            /// <summary>What it plays, in words (the report's table).</summary>
            public string Plays;
            public float Lead, Gap = .08f;
            /// <summary>The look flies its own bolt: a caster's plain bolt is not added.</summary>
            public bool OwnFlight;
            public Action<BlockEffects, Foe, BattleEvent, bool> Start;
            public Func<BlockEffects, Foe, BattleEvent, bool, double, bool> Hit;
            public Action<BlockEffects, Foe, BattleEvent> Status;
            // --- the deep looks (BlockHits.cs) ---
            /// <summary>The look draws the whole impact itself (no plain sparks, flash or glow added) and its own freeze and shake.</summary>
            public bool Owns;
            /// <summary>The first impact's delay by the run's size (over Lead).</summary>
            public Func<int, float> LeadOf;
            /// <summary>The hero's own blow for the run (over the plain gesture).</summary>
            public Action<BlockEffects, Foe, int> Hero;
            /// <summary>Seconds a flyer takes: `Fly` launches one per hit that long before its impact and lands it on arrival.</summary>
            public float Flight;
            public Action<BlockEffects, Foe, BattleEvent, Blow, Action> Fly;
            /// <summary>The impact (with Owns).</summary>
            public Action<BlockEffects, Foe, BattleEvent, Blow> Land;
        }

        /// <summary>A storm Special of an element (Firestorm, Icestorm): a cast circle, three bolts from above, a fan.</summary>
        static MoveLook Storm(string element, long circle, long fan) => new MoveLook
        {
            Plays = $"a cast circle, three {element} bolts from above, a fan",
            Lead = .2f, OwnFlight = true,
            Start = (fx, t, e, big) =>
            {
                Fx.CastCircle(fx.world, t.X, Ground, circle, 600);
                for (int i = -1; i <= 1; i++)
                {
                    int k = i;
                    var tx = t.X;
                    var aim = t.Aim;
                    Anim.After((k + 1) * .075f, () =>
                    {
                        var at = new Vector2(tx + k * 65, aim + 36);
                        _ = Fx.Projectile(fx.world, at + new Vector2(-155, -245), at, Fx.Colors(element), 195, element);
                        Anim.After(.195f, () => Fx.ElementBurst(fx.world, at.x, at.y, element, .85f));
                    });
                }
                fx.Fan(t.X, t.Aim, fan, 16);
                Sfx.Play("explode");
            },
            Hit = (fx, t, e, big, bonus) => true,
        };

        /// <summary>The table: move id to its look.</summary>
        static readonly Dictionary<string, MoveLook> Looks = new Dictionary<string, MoveLook>
        {
            // --- the starting kinds that need one ---
            ["guard"] = new MoveLook { Plays = "a blue aura round the hero", Start = (fx, t, e, big) => { Fx.Aura(fx.world, fx.HeroX, Ground, 0x85e2ff); Sfx.Play("charge"); } },
            ["shout"] = new MoveLook { Plays = "a gold aura round the hero", Start = (fx, t, e, big) => { Fx.Aura(fx.world, fx.HeroX, Ground, 0xffb445); Sfx.Play("charge"); } },
            // --- the three starting Specials (their looks of before, moved here) ---
            ["breaker"] = new MoveLook
            {
                Plays = "a ground ring, a bolt from above, a fan of stars",
                Start = (fx, t, e, big) =>
                {
                    Fx.Shockwave(fx.world, t.X, Ground, 0xffb03e, 3.8f, .32f);
                    Fx.Lightning(fx.world, new Vector2(t.X - 58, 206), new Vector2(t.X, Ground), 0xffd469, 2);
                    fx.Fan(t.X, t.Aim, 0xffdc83, 18);
                    Sfx.Play("explode");
                },
            },
            ["firestorm"] = Storm("fire", 0xff842f, 0xffcd6b),
            // Firestorm's ice twin (the Mage's Special while Frost is his first block): the same cast in ice.
            ["icestorm"] = Storm("ice", 0x7fd6ff, 0xd6f1ff),
            ["ambush"] = new MoveLook
            {
                Plays = "three crossing cuts, a fan",
                Start = (fx, t, e, big) =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        int k = i;
                        var tx = t.X;
                        var aim = t.Aim;
                        Anim.After(k * .09f, () => Fx.Slash(fx.world, tx + (k - 1) * 47, aim + k * 14, k == 1 ? -1 : 1,
                            k == 1 ? 0xb9ff6c : 0xd5a3ff, .5f * (k - 1), true));
                    }
                    fx.Fan(t.X, t.Aim, 0xb4e86a, 14);
                    Sfx.Play("explode");
                },
                Hit = (fx, t, e, big, bonus) => true,
            },
            // --- the warrior's finds ---
            ["sunder"] = new MoveLook
            {
                Plays = "one heavy downward cut, a ground ring; the Expose mark flares as it lands",
                Hit = (fx, t, e, big, bonus) =>
                {
                    Fx.Slash(fx.world, t.X - 6, t.Aim - 10, 1, 0xffe3b0, 1.25f, true);
                    Fx.Impact(fx.world, t.X, t.Aim + 30, 0xffc46a, big ? 1.6f : 1.3f);
                    Fx.Shockwave(fx.world, t.X, Ground, 0xffc46a, 2.4f, .3f);
                    GameRoot.I.Shake(.12f, big ? 6 : 4);
                    return true;
                },
                Status = (fx, t, e) => { if (e.Status == "expose") fx.BigSign(t, "expose", 0xff9a4d, false); },
            },
            ["bash"] = new MoveLook
            {
                Plays = "a blunt impact, a ground ring, knocked back further; a push-back staggers it",
                Hit = (fx, t, e, big, bonus) =>
                {
                    Fx.Impact(fx.world, t.X - 10, t.Aim, 0xffe0a0, big ? 1.8f : 1.4f);
                    Fx.Shockwave(fx.world, t.X, Ground, 0xd9c7a0, big ? 3.2f : 2.4f, .28f);
                    Fx.Dust(fx.world, t.X, Ground, 6);
                    // Knocked back further than any other blow (up to about 100 px).
                    t.Knock = big ? 1.45f : 1.25f;
                    GameRoot.I.Shake(.12f, 5);
                    Sfx.Play("quake");
                    return true;
                },
            },
            ["warbreaker"] = new MoveLook
            {
                Plays = "two crossing heavy cuts, a hit-stop, a ring, a shake; a white flare when its wounded bonus applies",
                Hit = (fx, t, e, big, bonus) =>
                {
                    Fx.Slash(fx.world, t.X, t.Aim - 6, 1, 0xffd27a, .9f, true);
                    var tx = t.X;
                    var aim = t.Aim;
                    Anim.After(.06f, () => Fx.Slash(fx.world, tx, aim + 6, -1, 0xffd27a, -.9f, true));
                    // through the line: the ones behind get the cuts and a smaller ring; the freeze, shake and flare are the front's
                    if (t != fx.foe)
                    {
                        Fx.Shockwave(fx.world, t.X, Ground, 0xffb03e, 2.6f, .25f);
                        fx.Fan(t.X, t.Aim, 0xffdc83, 6);
                        return true;
                    }
                    Fx.HitStop(90 * Anim.Speed);
                    Fx.Shockwave(fx.world, t.X, Ground, 0xffb03e, 4.2f, .3f);
                    GameRoot.I.Shake(.2f, 8);
                    if (bonus > 0)
                    {
                        // The bonus at half HP or less: a brighter flare, so he learns when to fire it.
                        Fx.CritFlare(fx.world, t.X, t.Aim, 0xffffff);
                        Fx.Glint(fx.world, t.X, t.Aim - 20, 0xffffff, 3);
                        GameRoot.I.Flash(.16f, new Color(1, .95f, .8f, .3f));
                        Ui.FloatText(t.X, t.Top - 30, "Wounded: +35%", Design.Hex(0xfff0b0), 25, jitterX: 0);
                    }
                    fx.Fan(t.X, t.Aim, 0xffdc83, 14);
                    Sfx.Play("explode");
                    return true;
                },
            },
            // --- the mage's finds ---
            ["frost"] = new MoveLook
            {
                Plays = "an ice shard flies, an ice burst; a Chilled monster breathes and winds up at half pace",
                Lead = .2f, Gap = .1f, OwnFlight = true,
                Start = (fx, t, e, big) =>
                {
                    int n = Math.Max(1, e.Left == 3 ? 2 : 1);
                    for (int i = 0; i < n; i++)
                    {
                        var to = new Vector2(t.X - 10, t.Aim + i * 18);
                        var from = fx.Hand + new Vector2(0, -i * 22);
                        Anim.After(i * .1f, () => _ = Fx.Projectile(fx.world, from, to, Fx.Colors("ice"), 200, "ice"));
                    }
                },
                Hit = (fx, t, e, big, bonus) =>
                {
                    Fx.ElementBurst(fx.world, t.X, t.Aim, "ice", big ? 1 : .7f);
                    Sfx.Play("freeze");
                    return true;
                },
            },
            ["spark"] = new MoveLook
            {
                Plays = "one quick lightning strike per hit of the run, one after another",
                Gap = .11f, OwnFlight = true,
                Hit = (fx, t, e, big, bonus) =>
                {
                    var from = new Vector2(t.X - 120 + Random.Range(-30, 30), 150 + Random.Range(-20, 20));
                    Fx.Lightning(fx.world, fx.Hand, new Vector2(t.X + Random.Range(-25, 25), t.Aim + Random.Range(-30, 30)), 0xffe97a, 1.2f);
                    Fx.Lightning(fx.world, from, new Vector2(t.X, t.Aim), 0xfff3b0, .8f);
                    Fx.ElementBurst(fx.world, t.X, t.Aim, "energy", .55f);
                    Sfx.Play("zap");
                    return true;
                },
            },
            ["meteor"] = new MoveLook
            {
                Plays = "a cast circle, one big burning rock falling from the upper left, an explosion, a shake",
                Lead = .55f, OwnFlight = true,
                Start = (fx, t, e, big) =>
                {
                    Fx.CastCircle(fx.world, t.X, Ground, 0xff6a2a, 800);
                    Sfx.Play("fireball");
                    fx.Meteor(new Vector2(t.X - 470, -80), new Vector2(t.X, t.Aim + 20), .55f);
                },
                Hit = (fx, t, e, big, bonus) =>
                {
                    Fx.Explosion(fx.world, t.X, t.Aim + 20, Fx.Colors("fire"));
                    Fx.ElementBurst(fx.world, t.X, t.Aim, "fire", 1.2f);
                    Fx.Shockwave(fx.world, t.X, Ground, 0xff7a2a, 4.4f, .3f);
                    Fx.Dust(fx.world, t.X, Ground, 10);
                    Fx.HitStop(70 * Anim.Speed);
                    GameRoot.I.Shake(.28f, 10);
                    Sfx.Play("explode");
                    return true;
                },
            },
            // --- the rogue's finds ---
            ["bandage"] = new MoveLook
            {
                Plays = "green sparkles and pluses on the hero; the Regen mark",
                Start = (fx, t, e, big) =>
                {
                    Fx.CastCircle(fx.world, fx.HeroX, Ground, 0x7dff9a, 500);
                    Fx.HealSparkles(fx.world, fx.HeroX, Ground, 0x7dff9a);
                    Fx.HealPluses(fx.world, fx.HeroX, Ground, 0x91f58a);
                },
            },
            ["knives"] = new MoveLook
            {
                Plays = "one thin fast streak per hit, fanned from his hand to the monster, one after another",
                Lead = .07f, Gap = .065f, OwnFlight = true,
                Hit = (fx, t, e, big, bonus) =>
                {
                    Fx.Stab(fx.world, t.X - 10, t.Aim + Random.Range(-35, 35), 1, 0xe8f2ff);
                    return true;
                },
                Start = (fx, t, e, big) =>
                {
                    // One streak a hit: the rules give the count in the hits that follow; aimed here from the run's size.
                    int n = e.Left == 3 ? 5 : e.Left == 2 ? 3 : 2;
                    for (int i = 0; i < n; i++)
                    {
                        float spread = (i - (n - 1) / 2f) * 26;
                        var from = fx.Hand + new Vector2(0, spread * .3f);
                        var to = new Vector2(t.X - 20, t.Aim + spread);
                        Anim.After(i * .065f, () => fx.Streak(from, to, 0xe8f2ff, .07f));
                    }
                    Sfx.Play("whoosh");
                },
            },
            ["expose"] = new MoveLook
            {
                Plays = "one quick stab; the Expose mark flares as it lands",
                Hit = (fx, t, e, big, bonus) =>
                {
                    Fx.Stab(fx.world, t.X - 6, t.Aim - 8, 1, 0xffd9a8);
                    return true;
                },
                Status = (fx, t, e) => { if (e.Status == "expose") fx.BigSign(t, "expose", 0xff9a4d, false); },
            },
            ["death_mark"] = new MoveLook
            {
                Plays = "a dark cut, then the Marked sign large over the monster shrinking to its place, the omen sound",
                Hit = (fx, t, e, big, bonus) =>
                {
                    Fx.Slash(fx.world, t.X, t.Aim, -1, 0x5b2a7a, -.4f, true);
                    Fx.Slash(fx.world, t.X + 8, t.Aim + 10, -1, 0x2a1438, -.6f, false);
                    Fx.Impact(fx.world, t.X, t.Aim, 0x7a3aa0, 1.3f);
                    return true;
                },
                Status = (fx, t, e) =>
                {
                    if (e.Status != "marked") return;
                    Sfx.Play("omen");
                    fx.BigSign(t, "marked", 0xff4d4d, true);
                },
            },
        };

        float HeroX => home + heroShift;

        /// <summary>The move ids with a look of their own and what each plays (for the report).</summary>
        public static IEnumerable<(string id, string plays)> Table()
        {
            foreach (var kv in Looks) yield return (kv.Key, kv.Value.Plays);
        }

        // A burning rock: a soft fire glow with a hot core, embers off its tail, falling along a slight arc.
        void Meteor(Vector2 from, Vector2 to, float seconds)
        {
            // Sized for the screen: a burning rock about a monster's head across, in a wide fire glow.
            var glow = Fx.Image(world, Fx.Tex.Soft, from.x, from.y, 0xff7a2a, .9f, 7f, true);
            var core = Fx.Image(world, Fx.Tex.Soft, from.x, from.y, 0xffe9a0, 1, 3.4f, true);
            var rock = Fx.Image(world, Fx.Tex.Rock, from.x, from.y, 0x5a3424, 1, 3.2f);
            float lastEmber = 0;
            Anim.Float(0, 1, seconds, u =>
            {
                var p = Vector2.Lerp(from, to, u) + new Vector2(0, -60 * Mathf.Sin(u * Mathf.PI));
                foreach (var r in new[] { glow, core, rock })
                    if (r != null) r.transform.position = Design.World(p.x, p.y, r.transform.position.z);
                if (rock != null) rock.transform.localRotation = Quaternion.Euler(0, 0, -400 * u);
                if (u - lastEmber > .05f)
                {
                    lastEmber = u;
                    Fx.Burst(world, p.x, p.y, Fx.Tex.Soft, 5, new Fx.Emit
                    {
                        Speed = Fx.Val.Rand(20, 90),
                        Scale = Fx.Val.Life(2.4f, 0),
                        Alpha = Fx.Val.Life(.9f, 0),
                        Lifespan = 320,
                        Colors = new long[] { 0xff7a2a, 0xffb347, 0xffe27a },
                        Add = true,
                    });
                }
            }, Ease.QuadIn).OnComplete(() =>
            {
                foreach (var r in new[] { glow, core, rock })
                    if (r != null) Object.Destroy(r.gameObject);
            });
        }

        // A thin soft streak flying from `from` to `to` in `seconds` (a thrown knife).
        void Streak(Vector2 from, Vector2 to, long color, float seconds)
        {
            var s = Fx.Image(world, Fx.Tex.Streak, from.x, from.y, color, 1, 1);
            if (s == null) return;
            var dir = to - from;
            float angle = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            s.transform.localRotation = Quaternion.Euler(0, 0, angle);
            var baseScale = s.transform.localScale;
            Anim.Float(0, 1, seconds, u =>
            {
                if (s == null) return;
                var p = Vector2.Lerp(from, to, u);
                s.transform.position = Design.World(p.x, p.y, s.transform.position.z);
                s.transform.localScale = new Vector3(baseScale.x * 2.6f, baseScale.y * .7f, 1);
            }, Ease.Linear).OnComplete(() => { if (s != null) Object.Destroy(s.gameObject); });
        }

        /// <summary>
        /// A status's sign shown large over the monster's head, then shrinking up into its chip on the monster's sheet
        /// (top right): the status's own icon, in UI.
        /// </summary>
        void BigSign(Foe t, string status, long color, bool large)
        {
            string icon = "status_" + status;
            if (ui == null || !Felt.HasIcon(icon)) return;
            float size = large ? 150 : 96;
            var box = new VisualElement { pickingMode = PickingMode.Ignore, name = "big sign" };
            Ui.Place(box, t.X - size / 2, t.Top - size - 10);
            Ui.Size(box, size, size);
            ui.Add(box);
            var halo = Ui.Rect(box, 0, 0, size, size, Design.Hex(color, .3f), size / 2);
            halo.pickingMode = PickingMode.Ignore;
            Felt.Icon(box, size * .14f, size * .14f, size * .72f, icon);
            UiMotion.Pop(box, .3f, .22f);
            float x0 = t.X - size / 2, y0 = t.Top - size - 10;
            Anim.Float(0, 1, .5f, u =>
            {
                if (box.panel == null) return;
                // to the monster's status chips under its sheet (right edge, y 161)
                Ui.Place(box, Mathf.Lerp(x0, 1220 - size / 2, u), Mathf.Lerp(y0, 161 - size / 2, u));
                box.style.scale = new Scale(Vector3.one * Mathf.Lerp(1, .2f, u));
                box.style.opacity = 1 - u * u;
            }, Ease.CubicIn, delay: large ? .55f : .35f).OnComplete(box.RemoveFromHierarchy);
        }
    }
}
