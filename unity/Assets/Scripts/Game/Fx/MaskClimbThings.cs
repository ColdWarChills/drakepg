using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // What a cast leaves on the road (2026-12-23, his "setup skills, where I place something"; rules MaskClimb.Things.cs), cut
    // from the same paper as every blow (MaskClimbCuts.cs). The mask throws a small ball of its own paper down the road, and
    // where it lands the thing stands up: a burning hole with flames round it, a hedge of thorns across the road, a storm cloud
    // over it, a sheet of ice in it. It shows by itself how long it still stands: the flames sink, the hedge is trodden down and
    // leans away from those who push, the cloud thins, the ice melts to its middle. A shot that flies through one takes a small
    // comet of its colour along. While he points at a piece that would leave one, its outline lies on the road with its name.
    // With nobody in the light the shots hang at the light's end like birds over a wire and dive at the first one's step.
    // Drawing only.
    public sealed partial class MaskClimbScreen
    {
        // Thick card with the figures' pale border: a cloud before rain, and ice.
        static readonly long[] CloudCard = { 0xffeeb4, 0x343c5c, 0x566288, 0x93a2c6 }, IceCard = { 0xf4fbff, 0x4a9fdc, 0x8fd0f4, 0xd6f1fe }, SpikeCard = { 0xf4fbff, 0x2b78bd, 0x79c2f0, 0xd3effd },
            BriarCard = { 0xf3efd0, 0x1f5a2b, 0x9be06a };
        const float CloudHigh = 236;

        sealed class ThingLook
        {
            public Thing Of;
            public readonly List<CutPiece> Parts = new List<CutPiece>();
            public readonly List<float> Sizes = new List<float>();
            public CutPiece Floor;
            public float FloorSize, Clock, Struck, Lean;
            public Vector2 Mid;
            public PaperLight.Lamp Lamp;
            public float LampPower;
        }
        readonly Dictionary<Thing, ThingLook> lying = new Dictionary<Thing, ThingLook>();
        readonly List<Thing> liftedOff = new List<Thing>();
        // The cloud a bolt of this frame comes out of (null: out of the sky).
        Vector2? strikesFrom;

        static int ViewRoad(int road) => road == 1 ? -1 : road == 2 ? 2 : 1;
        Vector2 OnThingRoad(int road, float x, float across) => view.Floor(x, new Spot { Road = ViewRoad(road), Across = across });

        void StepThings(float dt)
        {
            strikesFrom = null;
            if (cuts == null || !(view is FieldView)) return;
            foreach (var t in Run.Things)
            {
                if (!t.Stands) continue;
                // (A new floor clears the paper: whatever still stands is cut again.)
                if (lying.TryGetValue(t, out var had) && had.Parts.Count > 0 && had.Parts[0].Alive) { Tend(had, dt); continue; }
                lying[t] = had = Lay(t);
                Tend(had, 0);
            }
            foreach (var p in lying) if (!Run.Things.Contains(p.Key)) liftedOff.Add(p.Key);
            foreach (var t in liftedOff) { LiftOff(lying[t]); lying.Remove(t); }
            liftedOff.Clear();
        }

        ThingLook Lay(Thing t)
        {
            var l = new ThingLook { Of = t, Mid = OnThingRoad(t.Road, t.X, 0) };
            float near = view.Near(l.Mid.y);
            void Stand(PaperShape shape, float x, float across, float size, Color[] inks, int count, float thick, float up, float glow = 0, float high = 0)
            {
                var at = OnThingRoad(t.Road, x, across);
                size *= near;
                var p = Raise(shape, at.x, at.y - high * near, size, inks, 1, high > 0 ? Fx.OrderFx - 6 : Design.Depth(at.y) + 3, count, thick: thick, up: up, glow: glow);
                p.Held = true;
                l.Parts.Add(p);
                l.Sizes.Add(size);
            }
            switch (t.Kind)
            {
                case Fire:
                    l.Floor = CutIn(PaperShape.Burn, l.Mid, l.FloorSize = 72 * near, Fire, 1, up: .16f, thick: 5);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (i + .5f) / 7 * Mathf.PI * 2;
                        Stand(PaperShape.Flame, t.X + Mathf.Cos(a) * 72, Mathf.Sin(a) * 58, 96 + 30 * ((i * 5 + 2) % 7) / 6f, Ream(Fire), 9, 2.6f, .16f, .25f);
                    }
                    break;
                case Thorn:
                    l.Floor = CutIn(PaperShape.Tear, l.Mid, l.FloorSize = 170 * near, Thorn, 1, 9, FloorTurn(OnThingRoad(t.Road, t.X, 60) - OnThingRoad(t.Road, t.X, -60)), up: .1f, sheets: 2);
                    for (int i = -2; i <= 2; i++) Stand(PaperShape.Briar, t.X + (i & 1) * 18 - 9, i * 36, 136 + 14 * ((i + 5) % 3), Card(BriarCard), 5, 2.8f, .13f);
                    break;
                case Storm:
                    Stand(PaperShape.Cloud, t.X, 0, 158, Card(CloudCard), 6, 3, .22f, high: CloudHigh);
                    break;
                default:
                    l.Floor = Raise(PaperShape.Burst, l.Mid.x, l.Mid.y, l.FloorSize = 104 * near, Card(IceCard), 1, CutOrder, 13, 20, more: new Vector4(0, .83f), flat: PaperLight.Squash, thick: 2.4f, up: .2f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (i + .2f) / 6 * Mathf.PI * 2;
                        Stand(PaperShape.Crystals, t.X + Mathf.Cos(a) * 92, Mathf.Sin(a) * 74, 50 + 20 * ((i * 5) % 4) / 3f, Card(SpikeCard), 3, 2.4f, .14f);
                    }
                    break;
            }
            if (l.Floor != null) l.Floor.Held = true;
            l.LampPower = t.Kind == Fire ? .62f : t.Kind == Thorn ? .2f : .3f;
            l.Lamp = PaperLight.Hold(l.Mid, Light(t.Kind), l.LampPower, t.Kind == Fire ? 270 : 200, 90);
            PaperLight.Flash(l.Mid, Light(t.Kind), 1, 300, .45f, 80);
            PaperLight.Ripple(l.Mid, .8f, 300, 52, .55f, 14);
            Shed(l.Mid.x, l.Mid.y - 20, 6, 260, 420, BitsOf(t.Kind));
            Sfx.Once(t.Kind == Fire ? "burn" : t.Kind == Thorn ? "rip" : t.Kind == Storm ? "quake" : "freeze", t.Kind == Storm ? 1.35f : .85f, .1f);
            return l;
        }

        void Tend(ThingLook l, float dt)
        {
            var t = l.Of;
            l.Clock += dt;
            l.Struck = Mathf.MoveTowards(l.Struck, 0, dt * 4);
            // Its last seconds, and a flare as it is made new.
            float last = Mathf.SmoothStep(0, 1, t.Left / 2.2f), fresh = Mathf.Exp(-Mathf.Max(0, t.Age) * 6), c = l.Clock;
            float side = t.Road == 2 ? 0 : t.Road == 1 ? -1 : 1;
            l.Lean = Mathf.MoveTowards(l.Lean, t.Pushing == 0 ? 0 : Mathf.Min(1, .35f + t.Pushing * .08f), dt * 3);
            for (int i = 0; i < l.Parts.Count; i++)
            {
                var p = l.Parts[i];
                float full = l.Sizes[i];
                switch (t.Kind)
                {
                    case Fire:
                        p.Size = full * (.3f + .7f * last) * (1 + .32f * fresh + .22f * l.Struck + .07f * Mathf.Sin(c * 3.1f + i * 1.7f));
                        break;
                    case Thorn:
                        // Trodden down as its time runs out, leaning away from those who push.
                        p.Size = full * (.5f + .5f * Mathf.Clamp01(t.Left / Mathf.Max(1, t.Full) * 1.25f)) * (1 + .22f * fresh);
                        p.Turn = side * 15 * l.Lean + Mathf.Sin(c * 23 + i * 2.3f) * 2.6f * l.Lean + Mathf.Sin(c * 1.3f + i) * 1.2f;
                        break;
                    case Storm:
                        p.Size = full * (.45f + .55f * last) * (1 + .16f * fresh + .1f * l.Struck);
                        p.At = l.Mid + new Vector2(Mathf.Sin(c * .7f) * 9, -CloudHigh * view.Near(l.Mid.y) + Mathf.Sin(c * 1.15f) * 6);
                        p.Glow = new Color(1, .88f, .4f, .25f + 1.1f * l.Struck);
                        break;
                    default:
                        p.Size = full * (.25f + .75f * last) * (1 + .25f * fresh);
                        break;
                }
            }
            if (l.Floor != null) l.Floor.Size = l.FloorSize * (t.Kind == Thorn ? 1 : .45f + .55f * last) * (1 + .1f * fresh);
            l.Lamp.Power = l.LampPower * last * (1 + .9f * fresh + .8f * l.Struck + (t.Kind == Fire ? .12f * Mathf.Sin(c * 9) * Mathf.Sin(c * 5.3f) : 0));
        }

        void LiftOff(ThingLook l)
        {
            foreach (var p in l.Parts) p.Drop(l.Of.Kind == Thorn ? .16f : .3f);
            l.Floor?.Drop(.4f);
            l.Lamp.Drop(.4f);
            if (l.Of.Kind != Thorn || Run.State != Phase.Fighting) return;
            // The hedge gives: its twigs fly.
            Shed(l.Mid.x, l.Mid.y - 40, 9, 420, 560, BitsOf(Thorn));
            PaperLight.Ripple(l.Mid, .7f, 240, 46, .45f, 10);
            Sfx.Once("rip", .7f, .2f);
        }

        /// <summary>What the rules say about them (Effect.Leave to Effect.Gone).</summary>
        void ReactThing(Effect effect, Foe e, int kind)
        {
            if (cuts == null || !(view is FieldView)) return;
            switch (effect)
            {
                case Effect.Leave:
                    Learn(LeavesLesson(kind));
                    foreach (var t in Run.Things) if (t.Kind == kind && (t.Age < 0 || t.Age < .05f && t.Caught == 0)) { Lob(t); break; }
                    break;
                case Effect.Caught:
                    ThingLook at = null;
                    foreach (var p in lying) if (p.Key.Kind == kind && (e == null || p.Key.Road < 0 || p.Key.Road == Run.RoadOf(e))) at = p.Value;
                    if (at == null) break;
                    at.Struck = 1;
                    if (kind == Storm) { strikesFrom = at.Parts[0].At + new Vector2(0, 26); break; }
                    if (e == null || !actors.ContainsKey(e)) break;
                    var feet = FeetOf(e);
                    if (kind == Fire) { FlameAt(feet + new Vector2(0, 3), e.Small ? 58 : 96, 0, .5f); Sfx.Once("burn", 1.25f, .22f); }
                    else if (kind == Frost) { CrystalsAt(feet + new Vector2(0, 4), e.Small ? 40 : 62, 3, 0, .6f); Sfx.Once("freeze", 1.35f, .3f); }
                    else Sfx.Once("rip", 1.4f, .22f);
                    break;
                case Effect.Through:
                    foreach (var p in lying) if (p.Key.Kind == kind) p.Value.Struck = Mathf.Max(p.Value.Struck, .6f);
                    break;
            }
        }

        // A ball of the mask's own paper from the mask to the spot, there as the thing begins to stand.
        void Lob(Thing t)
        {
            var from = MuzzleOf(t.Kind);
            var to = OnThingRoad(t.Road, t.X, 0) - new Vector2(0, t.Kind == Storm ? CloudHigh * .8f : 8);
            float took = Mathf.Max(.12f, -t.Age), high = 120;
            var p = Raise(PaperShape.Burst, from.x, from.y, 30, Ream(t.Kind), took, Fx.OrderFx + 5, 9, thick: 2.4f, more: new Vector4(0, .66f), up: .04f, down: .03f, glow: .9f);
            p.Move = (q, dt) =>
            {
                float u = Mathf.Clamp01(q.Age / took);
                q.At = Vector2.Lerp(from, to, u) - new Vector2(0, 4 * u * (1 - u) * high);
                q.Turn = u * 420;
            };
        }

        // --- A shot takes along what it flies through ---

        void Carry(Shot s, ShotLook look)
        {
            look.Carried = s.Passed;
            int kind = s.Passed.Kind;
            float k = .82f + .18f * s.Size;
            var p = Raise(PaperShape.Comet, -9999, -9999, 13 * k, Ream(kind), 1, Fx.OrderFx + 2, 9, thick: 2.2f * k, glow: .7f, up: .05f);
            p.Held = true;
            look.Parts.Add(new ShotPart { P = p, Off = new Vector2(-14, 0) * k });
            if (look.Lamp != null) { look.Lamp.Colour = Light(kind); look.Lamp.Power += .15f; }
        }

        // --- With nobody in the light: shots hang at its end ---

        int hanging;

        /// <summary>Where this shot waits, side by side with the others, and the floor under it.</summary>
        Vector2 HangSpot(Shot s, ShotLook look, out float floor)
        {
            int i = 0;
            if (look != null) { if (look.Hang < 0) look.Hang = hanging++; i = look.Hang; }
            var at = OnThingRoad(s.Road, HangAt - 30 * (i / 5 % 4), (i * 2 % 5 - 2) * 32);
            floor = at.y;
            if (s.Hung > 0 && look != null && look.TrackKind >= 0) { EndTrack(look); look.TrackKind = -1; look.ShedEvery = 0; }
            return at - new Vector2(0, view.High + 8 + (i % 2) * 16 + 7 * Mathf.Sin(hopClock * 3.1f + i * 1.9f));
        }

        // --- The outline on the road while he points at the piece ---

        readonly ClimbPlate[] thingPlates = new ClimbPlate[2];
        readonly Label[] thingWords = new Label[2];

        void AimThing(int i, int kind, int road)
        {
            float half = Mathf.Max(kind == Thorn ? 74 : 34, ThingHalf(kind)), x = ThingAt(kind);
            if (TwoRoads && road < 0) road = 0;
            Vector2 mid = Hud(OnThingRoad(road, x, 0)), a = Hud(OnThingRoad(road, x + half, 0)) - mid, b = Hud(OnThingRoad(road, x, kind == Thorn ? 86 : 66)) - mid;
            var tint = AimTint(kind);
            aim.Rings.Add(new AimMark.Ring { At = mid, Rx = Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(b.x)), Ry = Mathf.Max(Mathf.Abs(a.y), Mathf.Abs(b.y)), Color = tint, Width = 3.6f, Broken = true });
            if (thingPlates[i] == null)
            {
                thingPlates[i] = new ClimbPlate(ghostLayer, 0, 0, 24, 5);
                thingWords[i] = thingPlates[i].Word("", 16, ClimbSkin.Words);
            }
            Show(thingPlates[i], true);
            thingPlates[i].style.opacity = aimShown;
            thingWords[i].text = ClimbBook.ThingNames[kind];
            thingPlates[i].style.left = mid.x;
            thingPlates[i].style.top = mid.y + (kind == Storm ? -CloudHigh * .55f : kind == Frost ? 20 : 26);
        }

        bool TwoRoads => Run.TwoSided;

        void HideThings(int from)
        {
            for (int i = from; i < thingPlates.Length; i++) if (thingPlates[i] != null && thingPlates[i].style.display != DisplayStyle.None) Show(thingPlates[i], false);
        }

        // From the mask to the light's end, where what he throws now will wait.
        void HangPath(CastPreview pv)
        {
            var at = MuzzleOf(pv.Kind);
            var under = OnThingRoad(pv.Road, HangAt, 0);
            aim.Path.Add(Hud(at));
            Bend(at, under - new Vector2(0, view.High + 8), pv.Kind);
            var c = Hud(under);
            aim.Rings.Add(new AimMark.Ring { At = c, Rx = 26, Ry = 9, Color = AimTint(pv.Kind), Width = 3, Broken = true });
        }

        // --- The first time each is there to be left ---

        static ClimbLesson LeavesLesson(int kind) => kind == Fire ? ClimbLesson.LeavesFire : kind == Thorn ? ClimbLesson.LeavesHedge :
            kind == Storm ? ClimbLesson.LeavesCloud : ClimbLesson.LeavesIce;

        /// <summary>The first piece of the row that leaves something he has not left yet (-1: none).</summary>
        int LeavesNew()
        {
            for (int i = 0; i < Run.Row.Count; i += Run.Span(i))
            {
                var tile = Run.Row[i];
                if (!tile.Big && tile.Ice <= 0 && !Run.Broken(tile.Kind) && Run.Leaves(tile.Kind, Run.Span(i)) && !Knows(LeavesLesson(tile.Kind))) return i;
            }
            return -1;
        }
    }
}
