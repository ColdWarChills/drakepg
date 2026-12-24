using System;
using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Drakepg
{
    /// <summary>
    /// The two places of the town (2026-12-24, his "a town, where we recruit, upgrade, equip, inspect things"): the smith's stall on
    /// the right, with the one weapon he has now on a round card before it, and the inn on the left, a violet tent with whoever
    /// waits there or rests. Each stands up out of the city when he has fought enough for it, as a page of a pop-up book, and calls until
    /// he has looked at it once. Under each stands its name and the one thing to know of it: what it costs, or his level. A press
    /// leads to the heroes' screen (RoadHeroes).
    /// </summary>
    internal sealed class RoadTownPlaces
    {
        const int Stall = 14, Tent = 11, HouseOrder = 18000;
        static readonly Vector2 StallFeet = new Vector2(1052, 320), TentFeet = new Vector2(178, 324), SmithFeet = new Vector2(966, 352), WeaponAt = new Vector2(1160, 352);
        const float StallSize = 1.72f, TentSize = 1.98f, ManHigh = 104, WeaponSize = .72f, NameTop = 366, NameHigh = 51, HopTime = .34f;
        /// <summary>How big somebody is who stands at the inn.</summary>
        public const float Far = .66f;

        /// <summary>Something that stands here and comes up out of the ground.</summary>
        sealed class Thing
        {
            public SpriteRenderer R, Shade;
            public Vector2 Feet;
            public float Size, Wait = -1, Up = 1, Hop = -9;
            public Action Lands;
            /// <summary>It is not there yet.</summary>
            public bool Rises => Wait >= 0;
        }

        /// <summary>Somebody's or something's name, on a small card under it, and under the name what has to be known of it.</summary>
        sealed class Tag
        {
            public VisualElement Seen, Sheet;
            public Label Says;
            public bool Over;
            public float Lift, Drawn = -1, Shine, Up = 1;
            /// <summary>Seconds he still says that he keeps up, and what stands there after it.</summary>
            public float Rose;
            public string Line;
            public Color Ink;
        }

        sealed class Guest
        {
            public RoadHero Hero;
            public Tag Name;
            public float Wait = -1, Up = 1;
        }

        readonly Transform world;
        readonly VisualElement layer;
        readonly RoadGains gains;
        readonly RoadTownStage stage;
        readonly Func<bool> ready;
        readonly Action smith;
        readonly Action<int> look;
        readonly List<Thing> things = new List<Thing>();
        readonly List<Guest> guests = new List<Guest>();
        Thing stall, tent, man, weapon;
        Tag weaponName;
        VisualElement stallHit;
        Sprite cut;
        bool overStall;
        float time, call = 1.6f;

        /// <summary>Whose weapon lies at the smith's (-1: he works on the next one).</summary>
        public int Offer { get; private set; } = -1;
        /// <summary>A place still comes up.</summary>
        public bool Rising { get { foreach (var t in things) if (t.Rises) return true; foreach (var g in guests) if (g.Wait >= 0) return true; return false; } }

        /// <summary>`rises`: the place that opens with this day (1 the smith's, 2 the inn, 0 none), `wait` seconds from now. `make`: a hero to stand somewhere.</summary>
        public RoadTownPlaces(Transform world, VisualElement layer, RoadGains gains, RoadTownStage stage, int rises, float wait, Func<int, RoadHero> make, Func<bool> ready, Action smith,
            Action<int> look)
        {
            this.world = world;
            this.layer = layer;
            this.gains = gains;
            this.stage = stage;
            this.ready = ready;
            this.smith = smith;
            this.look = look;
            if (gains.Smith) MakeSmith(rises == 1 ? wait : -1);
            if (gains.Inn) MakeInn(rises == 2 ? wait : -1, make);
            Say();
        }

        /// <summary>What stands under the names, as it is now.</summary>
        public void Say()
        {
            if (weaponName != null)
            {
                // A lantern beside a shop could be anything: it says whose weapon it is.
                int cost = Offer < 0 ? 0 : RoadGains.ArmPrice(Offer);
                if (Offer < 0) Put(weaponName, "All yours", false, true);
                else Put(weaponName, $"For {ClimbBook.MaskNames[Offer]}, {(cost == 0 ? "free" : cost + " paper")}", gains.Paper >= cost, false);
            }
            foreach (var g in guests) Put(g.Name, RoadShelf.Line(gains, g.Hero.Of.Kind, out bool calls), calls, gains.Owns(g.Hero.Of.Kind));
        }

        static void Put(Tag t, string text, bool calls, bool his)
        {
            t.Line = text;
            t.Ink = calls ? RoadCut.Calls : his ? RoadCut.Ink : RoadCut.Faint;
            t.Rose = 0;
            Tell(t);
        }
        static void Tell(Tag t)
        {
            t.Says.text = t.Line;
            t.Says.style.color = t.Ink;
        }

        /// <summary>He rests here and has a level more for nothing, as strong as the weakest of the three: he hops and says so.</summary>
        public void Keeps(int kind)
        {
            var g = guests.Find(one => one.Hero.Of.Kind == kind);
            if (g == null) return;
            g.Hero.Wink();
            g.Name.Shine = 1;
            g.Name.Says.text = "Keeps up";
            g.Name.Says.style.color = RoadCut.Green;
            g.Name.Rose = RoseTime;
        }
        const float RoseTime = 3, RoseSays = 1.5f;

        Thing Put(string name, Sprite sprite, Vector2 feet, float size, int order, float wait, Action lands = null)
        {
            var t = new Thing { Feet = feet, Size = size, Wait = wait, Up = wait >= 0 ? 0 : 1, Lands = lands };
            var go = new GameObject(name);
            go.transform.SetParent(world, false);
            t.R = go.AddComponent<SpriteRenderer>();
            t.R.sprite = sprite;
            t.R.sharedMaterial = Fx.AlphaMaterial;
            if (sprite != null) Fx.BindTexture(t.R);
            t.R.sortingOrder = order;
            things.Add(t);
            return t;
        }

        // --- The smith's ---

        void MakeSmith(float wait)
        {
            stallHit = Ui.Rect(layer, 960, 140, 285, 226, Color.clear);
            stallHit.name = "road-smith";
            Feels(stallHit, on => overStall = on, smith, SmithUp);
            stall = Put("stall", TownHouse.Of(Stall, true), StallFeet, StallSize, HouseOrder, wait, () => Stood(StallFeet, .85f, 0xffb070));
            var folk = Art.Get("ui_town_folk_smith");
            man = Put("smith", folk, SmithFeet, folk != null ? ManHigh / Art.Size(folk).y : 1, HouseOrder + 10, wait < 0 ? wait : wait + .20f, () => Stood(SmithFeet, 1.15f, 0));
            Offer = gains.Offer;
            if (Offer < 0)
            {
                weaponName = Name(WeaponAt.x, 116, "Weapons", 20.5f, RoadCut.Ink, "road-smith-name", smith, SmithUp);
                return;
            }
            string key = RoadTold.WeaponArt(Offer, 1);
            var art = Art.Get(key);
            float wide = art != null ? art.rect.width / art.rect.height : .4f, tall = Mathf.Min(146, 148 / wide);
            var tex = RoadBody.Cut(key, tall);
            if (tex != null)
            {
                cut = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, RoadBody.CutAir / (tall + 2 * RoadBody.CutAir)),
                    tex.height / (tall + 2 * RoadBody.CutAir) * Design.PixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero, false);
                cut.hideFlags = HideFlags.DontSave;
            }
            weapon = Put("weapon", cut != null ? cut : art, WeaponAt, tex != null || art == null ? 1 : tall / Art.Size(art).y, HouseOrder + 20, wait < 0 ? wait : wait + .42f, () => { Stood(WeaponAt, 1.3f, 0xffd98a); Sfx.Play("rare", 1.05f); });
            weaponName = Name(WeaponAt.x, 176, RoadTold.Weapon(Offer, 1), 20.5f, RoadCut.Ink, "road-smith-name", smith, SmithUp);
            if (wait >= 0) weaponName.Up = 0;
            stage.Discs[RoadTownStage.Smith].At = WeaponAt;
        }

        bool SmithUp() => !stall.Rises && (weapon == null || !weapon.Rises);

        /// <summary>The town is left.</summary>
        public void Drop()
        {
            if (cut != null) Object.Destroy(cut);
        }

        // --- The inn ---

        void MakeInn(float wait, Func<int, RoadHero> make)
        {
            var hit = Ui.Rect(layer, 104, 196, 148, 130, Color.clear);
            hit.name = "road-inn";
            // The tent itself: to whoever could be taken in.
            Feels(hit, _ => { }, () =>
            {
                var g = guests.Find(one => !gains.Owns(one.Hero.Of.Kind)) ?? (guests.Count > 0 ? guests[0] : null);
                if (g != null && ready()) look(g.Hero.Of.Kind);
            }, () => !tent.Rises && guests.TrueForAll(g => g.Wait < 0));
            tent = Put("tent", TownHouse.Of(Tent, true), TentFeet, TentSize, HouseOrder, wait, () => Stood(TentFeet, .85f, 0xc58cff));
            int n = 0;
            foreach (int kind in gains.Rest) if (gains.There(kind)) n++;
            for (int i = 0; i < n; i++) guests.Add(new Guest { Wait = wait < 0 ? wait : wait + .24f + .16f * i });
            int at = 0;
            foreach (int kind in gains.Rest)
                if (gains.There(kind)) Settle(at++, make(kind));
            if (wait >= 0) foreach (var g in guests) { g.Up = 0; g.Name.Up = 0; g.Hero.Risen = 0; }
        }

        /// <summary>Where the one at this place of the inn stands: of three the middle one a little farther back.</summary>
        public Vector2 PlaceAt(int at) => guests.Count < 3 ? new Vector2(at == 0 ? 97 : 262, 350) : new Vector2(72 + 105 * at, at == 1 ? 339 : 350);

        public RoadHero At(int kind) => guests.Find(g => g.Hero.Of.Kind == kind)?.Hero;

        /// <summary>He stands at this place of the inn.</summary>
        void Settle(int at, RoadHero hero)
        {
            var g = guests[at];
            var feet = PlaceAt(at);
            g.Hero = hero;
            hero.Of.X = feet.x;
            hero.Stands = feet.y;
            hero.Big = Far;
            hero.Hop = 0;
            hero.Layer = HouseOrder + 1000 + (guests.Count == 3 && at == 1 ? 0 : 10 + at);
            int kind = hero.Of.Kind;
            g.Name = Name(feet.x, 98, ClimbBook.MaskNames[kind], 23, RoadCut.Of(kind), "road-hero-" + kind, () => { if (ready()) look(kind); }, () => g.Wait < 0, 205, true);
        }

        // --- Names ---

        /// <summary>`up`: it stands there, a press on it counts.</summary>
        void Feels(VisualElement e, Action<bool> on, Action down, Func<bool> up)
        {
            e.pickingMode = PickingMode.Position;
            e.RegisterCallback<PointerEnterEvent>(_ => { on(true); Sfx.Once("tap", 1.2f, .05f); });
            e.RegisterCallback<PointerLeaveEvent>(_ => on(false));
            e.RegisterCallback<PointerDownEvent>(p =>
            {
                if (p.button != 0) return;
                p.StopPropagation();
                if (up()) down();
            });
        }

        /// <summary>`from`: the height from which whoever stands over it feels the pointer too (0: only the card).</summary>
        Tag Name(float x, float w, string text, float size, Color ink, string id, Action down, Func<bool> up, float from = NameTop, bool title = false)
        {
            var t = new Tag();
            var hit = Ui.Rect(layer, x - w * .5f - 3, from, w + 6, NameTop + NameHigh + 4 - from, Color.clear);
            hit.name = id;
            Feels(hit, on => t.Over = on, down, up);
            t.Seen = Ui.Rect(layer, x - w * .5f, NameTop, w, NameHigh + 5, Color.clear);
            t.Seen.usageHints = UsageHints.DynamicTransform;
            t.Seen.style.transformOrigin = new TransformOrigin(w * .5f, 0);
            t.Sheet = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(t.Sheet, 0, 0);
            Ui.Size(t.Sheet, w, NameHigh + 5);
            t.Sheet.generateVisualContent += ctx => RoadCut.Sheet(ctx, RoadCut.Box(0, 0, w, NameHigh, 5), 3, Mathf.Max(.6f * t.Lift, t.Shine));
            t.Seen.Add(t.Sheet);
            RoadCut.Word(t.Seen, w * .5f, 17.5f - (title ? .5f : 0), text, size, ink, .5f, title, !title);
            t.Says = RoadCut.Word(t.Seen, w * .5f, 37.5f, "", 15.5f, RoadCut.Ink, .5f, false, true);
            return t;
        }

        void StepName(Tag t, float dt, bool lit)
        {
            t.Lift = Mathf.MoveTowards(t.Lift, lit ? 1 : 0, dt * 8);
            t.Shine = Mathf.Max(0, t.Shine - dt * 1.6f);
            if (t.Rose > 0)
            {
                // First why, then the level he has, still green.
                float was = t.Rose;
                t.Rose -= dt;
                if (t.Rose <= 0) Tell(t); else if (was > RoseSays && t.Rose <= RoseSays) t.Says.text = t.Line;
            }
            float u = MaskClimbScreen.Smooth(0, 1, t.Up);
            t.Seen.style.opacity = u;
            t.Seen.style.translate = new Translate(0, -3 * t.Lift - 10 * (1 - u));
            float ink = Mathf.Max(.6f * t.Lift, t.Shine);
            if (Mathf.Abs(ink - t.Drawn) > .02f) { t.Drawn = ink; t.Sheet.MarkDirtyRepaint(); }
        }

        // --- Moving ---

        static void Stood(Vector2 feet, float tone, long light)
        {
            Sfx.Play("paper_land", tone);
            if (light != 0) PaperLight.Flash(feet, Design.Hex(light), 1, 360, .7f, 90);
        }

        /// <summary>Everybody who can be looked at gives a hop, one after the other from the left.</summary>
        public void Wink(float wait = 0)
        {
            for (int i = 0; i < guests.Count; i++) guests[i].Hero.Wink(wait + .07f * i);
            if (weapon != null) weapon.Hop = -wait - .42f;
            else if (man != null) man.Hop = -wait - .42f;
        }

        /// <summary>One frame. `live`: the pointer means something here.</summary>
        public void Step(float dt, bool live)
        {
            time += dt;
            // A place he has never looked at calls: a hop, and its card shines.
            if (live && !Rising && (call -= dt) <= 0)
            {
                call = 2.4f;
                if (gains.Calls(1)) { if (weapon != null) weapon.Hop = 0; if (weaponName != null) weaponName.Shine = 1; }
                if (gains.Calls(2)) for (int i = 0; i < guests.Count; i++) { guests[i].Hero.Wink(.12f * i); guests[i].Name.Shine = 1; }
            }
            foreach (var t in things)
            {
                if (t.Rises && (t.Wait -= dt) < 0) { t.Lands?.Invoke(); t.Lands = null; }
                if (!t.Rises) t.Up = Mathf.MoveTowards(t.Up, 1, dt * 3.4f);
            }
            float squash = 0;
            foreach (var t in things)
            {
                if (t.R == null) continue;
                bool on = t.Up > 0;
                if (t.R.enabled != on) t.R.enabled = on;
                if (!on) continue;
                float hop = 0;
                if (t.Hop > -5)
                {
                    t.Hop += dt;
                    if (t.Hop > HopTime) t.Hop = -9;
                    else if (t.Hop > 0) hop = 17 * Mathf.Sin(Mathf.PI * t.Hop / HopTime);
                }
                // Up like a page of a pop-up book, a little too far and back.
                float up = Back(t.Up), size = t.Size, turn = 0, y = t.Feet.y - hop;
                if (t == man && Offer < 0 && gains.Smith)
                {
                    // He works on the next one: a stroke, and up again.
                    float beat = Mathf.Repeat(time, 1.1f) / 1.1f, down = MaskClimbScreen.Smooth(.62f, .74f, beat) * (1 - MaskClimbScreen.Smooth(.80f, 1, beat));
                    turn = 5 - 15 * down;
                    squash = down;
                }
                if (t == weapon) { y -= 9 + 3.2f * Mathf.Sin(time * 2.1f); if (overStall || weaponName != null && weaponName.Over) size *= 1.05f; }
                t.R.transform.position = Design.World(t.Feet.x, y);
                t.R.transform.localScale = new Vector3(size * (1 + .04f * squash), size * up * (1 - .05f * squash), 1);
                t.R.transform.localRotation = Quaternion.Euler(0, 0, turn);
                squash = 0;
                if (t == weapon) MaskClimbScreen.CardOn(t.R, t.Feet.x, t.Feet.y, 3, 5);
            }
            if (weaponName != null)
            {
                if (weapon != null && !weapon.Rises) weaponName.Up = Mathf.MoveTowards(weaponName.Up, 1, dt * 4);
                StepName(weaponName, dt, live && (overStall || weaponName.Over));
            }
            stage.Places[0] = new Vector4(177, 342, tent != null ? Mathf.Clamp01(tent.Up * 1.3f) : 0, 0);
            stage.Places[1] = new Vector4(1094, 342, stall != null ? Mathf.Clamp01(stall.Up * 1.3f) : 0, 0);
            var disc = stage.Discs[RoadTownStage.Smith];
            disc.Size = weapon == null ? 0 : WeaponSize * Mathf.Clamp01(weapon.Up * 1.4f);
            for (int i = 0; i < guests.Count; i++)
            {
                var g = guests[i];
                if (g.Wait >= 0 && (g.Wait -= dt) < 0) Stood(PlaceAt(i), 1.1f + .12f * i, i == guests.Count - 1 ? 0xc58cff : 0);
                if (g.Wait < 0 && g.Up < 1) { g.Up = Mathf.MoveTowards(g.Up, 1, dt * 3.4f); g.Hero.Risen = Back(g.Up); if (g.Up >= 1) Sfx.Once("rare", 1.05f, .5f); }
                if (g.Wait < 0) g.Name.Up = Mathf.MoveTowards(g.Name.Up, 1, dt * 4);
                g.Hero.Step(dt, live && g.Name.Over);
                StepName(g.Name, dt, live && g.Name.Over);
                var d = stage.Discs[RoadTownStage.Inn + i];
                d.At = PlaceAt(i);
                d.Size = Far * Mathf.Clamp01(g.Up * 1.4f);
            }
        }

        static float Back(float u)
        {
            const float s = 1.6f;
            u -= 1;
            return Mathf.Max(.001f, u * u * ((s + 1) * u + s) + 1);
        }
    }
}
