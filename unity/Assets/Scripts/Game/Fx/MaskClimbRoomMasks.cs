using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    // The masks in the city. The three he wears stand on plinths on the square, each with its name, exactly where the fight's
    // row starts; under the pointer one lifts, a gold ring round it and "Change" on its strip, and a click opens the masks panel
    // for that place. Every other mask he owns hangs on the sign of its own lit house.
    // A mask that changes places flies there with a trail of its colour; the rules' state changes at the click, the
    // flight only follows it.
    public sealed partial class MaskClimbRoom
    {
        sealed class Mask
        {
            public int Kind;
            public Transform Root;
            public SpriteRenderer Rim, Face;
            public Vector2 At, From;
            public float Size, SizeFrom, Fly = 1, FlyTime = .5f, Shown, Pop, PopSpeed, Phase, Lift, TrailLeft;
        }

        // A mask on its house's sign, in design px.
        const float HungSide = 33;
        // When the row comes into the picture.
        const float RowDue = .12f;
        readonly Mask[] figs = new Mask[Kinds];
        // The row, as the fight draws it: the floor under its middle, its three places and the masks' size.
        Vector2 rowFeet;
        float wornSide;
        Vector2[] wornAt;
        readonly ClimbPlate[] rowNames = new ClimbPlate[3];
        readonly Label[] rowWords = new Label[3];
        readonly VisualElement[] rowRings = new VisualElement[3];
        readonly float[] ringShown = new float[3];
        // The place of the row under the pointer (-1 none).
        int rowAt = -1;
        static Sprite dot;
        readonly List<(SpriteRenderer r, float age)> trail = new List<(SpriteRenderer, float)>();
        readonly System.Random chance = new System.Random(20261221);

        float Rand(float a, float b) => a + (float)chance.NextDouble() * (b - a);

        void MakeMasks()
        {
            for (int i = 0; i < 3; i++) MakePlace(i);
            for (int k = 0; k < Kinds; k++)
            {
                var m = figs[k] = new Mask { Kind = k, Phase = k * 1.37f };
                m.Root = new GameObject("room mask " + Names[k]).transform;
                m.Root.SetParent(World, false);
                m.Rim = Part(m.Root, Fx.FillMaterial);
                m.Face = Part(m.Root, Fx.AlphaMaterial);
                m.At = Home(k);
                m.Size = SideOf(k);
            }
        }

        static SpriteRenderer Part(Transform parent, Material material)
        {
            var go = new GameObject("mask part");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = material;
            r.color = Color.clear;
            return r;
        }

        /// <summary>One place of the row: its plinth in the light of the square, the mask's name, the ring, the click.</summary>
        void MakePlace(int slot)
        {
            float side = wornSide;
            var at = wornAt[slot];
            var feet = new Vector2(at.x, rowFeet.y + 29);
            Stretch(Fx.Image(stage, Fx.Tex.Soft, feet.x, feet.y - 2, 0x000000, .5f, 1, false, -31700), 104, 26);
            var art = Art.Get("ui_town_plinth");
            if (art != null)
            {
                var plinth = Fx.Image(stage, Fx.Tex.Soft, feet.x, feet.y, 0xffffff, 1, 1, false, TownOrder(feet.y));
                plinth.sprite = art;
                Fx.BindTexture(plinth);
                float wide = Art.Size(art).x, high = Art.Size(art).y;
                Stretch(plinth, 80, 80 * high / wide);
                plinth.transform.position = Design.World(feet.x, feet.y - 40 * high / wide);
                plinth.color = new Color(.86f, .72f, .55f);
                Stretch(Fx.Image(stage, Fx.Tex.Soft, feet.x, feet.y - 30, 0x2a1408, .3f, 1, false, TownOrder(feet.y) + 1), 66, 17);
            }
            // Gold with a dark edge, so it reads on the light square.
            float r = side * .70f;
            var ring = rowRings[slot] = Ui.Rect(Root, at.x - r - 6, at.y - r - 6, 2 * r + 12, 2 * r + 12, Color.clear);
            ring.style.opacity = 0;
            ring.generateVisualContent += ctx =>
            {
                foreach (var (line, wide) in new[] { (new Color(.20f, .09f, .02f, .55f), 8f), (Design.Hex(0xffc94d), 4f) })
                {
                    ctx.painter2D.strokeColor = line;
                    ctx.painter2D.lineWidth = wide;
                    ctx.painter2D.BeginPath();
                    ctx.painter2D.Arc(new Vector2(r + 6, r + 6), r, 0, 360);
                    ctx.painter2D.ClosePath();
                    ctx.painter2D.Stroke();
                }
            };
            rowNames[slot] = new ClimbPlate(Root, at.x, feet.y + 4, 21);
            Centre(rowNames[slot], () => at.x);
            rowWords[slot] = rowNames[slot].Word("", 13.5f, ClimbSkin.Words);
            var hit = Ui.Rect(Root, at.x - side * .62f, at.y - side * .62f, side * 1.24f, feet.y + 24 - (at.y - side * .62f), Color.clear);
            hit.name = "room-worn-" + slot;
            void Over(int now) { rowAt = now; RefreshRow(); if (fusing == Fusion.Second) FuseWords(); }
            hit.RegisterCallback<PointerEnterEvent>(_ => Over(slot));
            hit.RegisterCallback<PointerLeaveEvent>(_ => { if (rowAt == slot) Over(-1); });
            Tooltip.Attach(hit, () => RowTold(slot));
            Click(hit, () => PressRow(slot), true);
        }

        void RefreshRow()
        {
            for (int i = 0; i < 3; i++)
            {
                int k = slots[i];
                bool two = Joined && k == pair.A, over = rowAt == i;
                rowWords[i].text = k < 0 ? fusing == Fusion.Third ? "Choose" : "" : two ? over && fusing == Fusion.Third ? "Take apart" : ClimbBook.FusedName(pair.A, pair.B)
                    : over && fusing == Fusion.Off ? "Change" : Names[k];
                // The pair's longer name hangs a little lower, clear of its neighbours'.
                rowNames[i].style.top = rowFeet.y + 33 + (two ? 24 : 0);
                rowNames[i].style.display = rowWords[i].text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        // One that rides along on another is where that one is.
        Vector2 Home(int kind) => SlotOf(kind == pair.B && kind >= 0 ? pair.A : kind) is int s && s >= 0 ? wornAt[s] : town ? OnScreen(TownHouse.SignAt(kind)) - new Vector2(0, 2 * houses[kind].Hover) : new Vector2(640, 260);
        float SideOf(int kind) => SlotOf(kind) >= 0 || kind == pair.B ? wornSide : HungSide;

        /// <summary>Send every mask whose home moved on its way from where it is now.</summary>
        void Retarget()
        {
            foreach (var m in figs)
            {
                var way = Home(m.Kind) - m.At;
                if (way.sqrMagnitude < 400) continue;
                m.From = m.At;
                m.SizeFrom = m.Size;
                m.Fly = m.TrailLeft = 0;
                m.FlyTime = Mathf.Lerp(.32f, .55f, Mathf.InverseLerp(40, 700, way.magnitude));
            }
        }

        void StepMasks(float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                // Gold round the place he points at, and round the one the open panel is about.
                bool still = Joined && slots[i] == pair.A;
                ringShown[i] = fusing != Fusion.Off ? Mathf.MoveTowards(ringShown[i], FuseRing(i), dt * 7)
                    : Mathf.MoveTowards(ringShown[i], !still && rowAt == i && (panel == null || panelPlace >= 0) || panel != null && panelPlace == i ? 1 : 0, dt * 7);
                rowRings[i].style.opacity = ringShown[i] * (panelPlace == i && fusing == Fusion.Off ? .85f + .15f * Mathf.Sin(clock * 4) : 1);
                rowNames[i].style.opacity = Mathf.Clamp01((clock - RowDue - .3f) / .3f);
            }
            foreach (var m in figs) StepMask(m, dt);
            StepTrail(dt);
        }

        void StepMask(Mask m, float dt)
        {
            int k = m.Kind, slot = SlotOf(k);
            bool rides = Joined && k == pair.B, chosen = fusing == Fusion.Second && k == pair.A;
            var pic = Joined && k == pair.A ? FusedFace.Of(pair.A, pair.B) : null;
            if (pic == null) pic = MaskClimbScreen.MaskPicture(k);
            if (pic != null && m.Face.sprite != pic)
            {
                m.Rim.sprite = m.Face.sprite = pic;
                Fx.BindTexture(m.Rim);
                Fx.BindTexture(m.Face);
            }
            bool on = slot >= 0, flying = m.Fly < 1;
            if (flying)
            {
                m.Fly = Mathf.Min(1, m.Fly + dt / m.FlyTime);
                float u = m.Fly, e = u < .5f ? 2 * u * u : 1 - Mathf.Pow(-2 * u + 2, 2) * .5f;
                var to = Home(k);
                var mid = (m.From + to) * .5f + new Vector2(0, -Mathf.Min(170, 60 + .25f * (to - m.From).magnitude));
                var prev = m.At;
                m.At = Vector2.Lerp(Vector2.Lerp(m.From, mid, e), Vector2.Lerp(mid, to, e), e);
                m.Size = Mathf.Lerp(m.SizeFrom, SideOf(k), e) * (1 + .18f * Mathf.Sin(u * Mathf.PI));
                Trail(m, prev, m.At);
                if (m.Fly >= 1)
                {
                    m.Pop = 0;
                    m.PopSpeed = on ? 3.2f : 2.2f;
                    Sparks(m.At, 7, 30, 110, Tints[k]);
                    Sfx.Play(on ? "equip" : "paper_land", .9f);
                }
            }
            else
            {
                m.At = Home(k);
                m.Size = SideOf(k);
            }
            m.PopSpeed += (-m.Pop * 260 - m.PopSpeed * 14) * dt;
            m.Pop += m.PopSpeed * dt;
            m.Lift = Mathf.MoveTowards(m.Lift, chosen ? 2.6f : on && rowAt == slot && !(Joined && k == pair.A && fusing == Fusion.Off) ? 1 : 0, dt * 12);
            var at = m.At + new Vector2(0, on && !flying ? Mathf.Sin(clock * 2.3f + m.Phase) * 5 - 7 * m.Lift : 0);
            m.Root.position = Design.World(at.x, at.y);
            m.Root.localRotation = Quaternion.Euler(0, 0, flying ? Mathf.Sin(m.Fly * Mathf.PI) * -14 * Mathf.Sign(Home(k).x - m.From.x)
                : Mathf.Sin(clock * 1.7f + m.Phase) * (on ? 3 : 1.2f));
            float size = m.Size * (1 + m.Pop + .05f * m.Lift) / Design.PixelsPerUnit;
            m.Face.transform.localScale = m.Rim.transform.localScale = new Vector3(size, size, 1);
            // In the light of the square its card is thick: a dark edge under it.
            m.Rim.transform.localPosition = new Vector3(0, -.024f * size, 0);
            bool his = P.Owns(k) && (on || LitNow(k)), up = on ? clock >= RowDue : town && clock >= HouseDue(k) + .34f;
            m.Shown = rides ? 0 : Mathf.MoveTowards(m.Shown, his && up ? 1 : 0, dt * 4);
            m.Rim.color = new Color(.36f, .26f, .22f, m.Shown);
            m.Face.color = new Color(1, 1, 1, m.Shown);
            int order = flying ? Design.Depth(720) + 200 : on ? Design.Depth(rowFeet.y + 6) + 60 + (2 - slot) * 3 : town ? Design.Depth(TownHouse.Spots[k].Feet.y) + 10 : 0;
            m.Rim.sortingOrder = order;
            m.Face.sortingOrder = order + 1;
        }

        // --- The trail a flying mask leaves: dabs of its colour that dry away ---

        void Trail(Mask m, Vector2 from, Vector2 to)
        {
            var d = to - from;
            m.TrailLeft -= d.magnitude;
            if (m.TrailLeft > 0) return;
            m.TrailLeft = 14;
            int free = trail.FindIndex(t => !t.r.enabled);
            if (free < 0 && trail.Count >= 48) return;
            SpriteRenderer r;
            if (free >= 0) { r = trail[free].r; trail.RemoveAt(free); }
            else
            {
                r = new GameObject("mask trail").AddComponent<SpriteRenderer>();
                r.transform.SetParent(World, false);
                r.sprite = dot;
                r.sortingOrder = Design.Depth(720) + 150;
            }
            r.enabled = true;
            float w = Rand(13, 19);
            r.transform.position = Design.World(to.x + Rand(-4, 4), to.y + Rand(-4, 4));
            r.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg);
            r.transform.localScale = new Vector3(w * 1.9f / 64f, w / 64f, 1);
            r.color = Color.Lerp(Design.Hex(Tints[m.Kind]), Design.Hex(Darks[m.Kind]), .35f);
            trail.Add((r, 0));
        }

        void StepTrail(float dt)
        {
            for (int i = 0; i < trail.Count; i++)
            {
                var (r, age) = trail[i];
                if (!r.enabled) continue;
                age += dt;
                trail[i] = (r, age);
                if (age > .7f) { r.enabled = false; continue; }
                var c = r.color;
                c.a = .8f * (1 - age / .7f);
                r.color = c;
                r.transform.localScale *= 1 - .45f * dt;
            }
        }
    }
}
