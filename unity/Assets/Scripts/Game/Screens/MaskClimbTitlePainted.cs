using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The title in the painted look (2026-12-22): the tower's gate at dusk full on the screen, the name and a plain list of
    // choices down the left, the three masks worn last hanging in the lantern light before the door, the one that leads in
    // front; the row playing itself small at the foot.
    public sealed partial class MaskClimbTitle
    {
        static bool Painted => !ClimbSkin.Paper && Art.Has("bg_climb_gate");
        const float Left = 92;

        sealed class Hung
        {
            public SpriteRenderer Face, Glow, Shade;
            public Vector2 At;
            public float Side, Phase, Foot;
            public int Kind;
        }

        readonly List<Hung> hung = new List<Hung>();
        SpriteRenderer lantern;
        VisualElement menu;
        Transform gate;

        void MakeGate(Transform stage)
        {
            gate = stage;
            var art = Art.Get("bg_climb_gate");
            place.sprite = art;
            place.sortingLayerID = SortingLayer.NameToID("Default");
            float s = Design.Width / Art.Size(art).x * 1.02f;
            place.transform.localScale = new Vector3(s, s, 1);
            lantern = Fx.Image(stage, Fx.Tex.Soft, 760, 560, 0xffb56a, .1f, 1, true, -31950);
            Wide(lantern, 1000, 460);
            Fx.Ambient(stage, new[] { "embers" }, -30000);
        }

        static void Wide(SpriteRenderer r, float w, float h)
        {
            var size = r.sprite.bounds.size * Design.PixelsPerUnit;
            r.transform.localScale = new Vector3(w / size.x, h / size.y, 1);
        }

        void MakePainted()
        {
            new ClimbVignette(Root, .7f);
            // A shade down the left for the words, soft to nothing before the door.
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(shade, 0, 0);
            Ui.Size(shade, 1280, 720);
            shade.generateVisualContent += ctx =>
            {
                Color dark = new Color(.015f, .02f, .035f, .8f), none = new Color(.015f, .02f, .035f, 0);
                ClimbSkin.Quad(ctx, new Rect(0, 0, 330, 720), dark, new Color(dark.r, dark.g, dark.b, .56f), new Color(dark.r, dark.g, dark.b, .56f), dark);
                ClimbSkin.Quad(ctx, new Rect(330, 0, 330, 720), new Color(dark.r, dark.g, dark.b, .56f), none, none, new Color(dark.r, dark.g, dark.b, .56f));
            };
            Root.Add(shade);
            // Wide capitals over a thin gold line that thins out to the right.
            name = Ui.Text(Root, Left - 3, 160, GameName.ToUpperInvariant(), 86, ink.Ink, false, 0, .5f);
            Fonts.Title(name);
            name.style.letterSpacing = 9;
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(line, 3, 112);
            Ui.Size(line, 560, 3);
            line.generateVisualContent += ctx =>
            {
                Color gold = ink.Accent, gone = new Color(gold.r, gold.g, gold.b, 0);
                ClimbSkin.Quad(ctx, new Rect(0, 0, 560, 2.5f), gold, gone, gone, gold);
            };
            name.Add(line);
            name.style.unityTextOutlineColor = new Color(0, 0, 0, .55f);
            name.style.unityTextOutlineWidth = .04f;
            name.style.opacity = 0;
            row = new ClimbRowDemo(Root, 742, 596);
            row.style.opacity = 0;
            menu = Ui.Rect(Root, 0, 0, 1280, 720, Color.clear);
            menu.pickingMode = PickingMode.Ignore;
            goesOn = ClimbStore.RunGoesOn;
            float y = 316;
            if (goesOn)
            {
                Entry(y, "Climb on", ClimbOn, "title-climb-on", 40);
                Ui.Text(menu, Left + 2, y + 32, "Next: " + ClimbStore.BossName(ClimbStore.RunTier), 17, ClimbSkin.Quiet, true, 0, .5f).name = "title-next";
                y += 82;
            }
            Entry(y, goesOn ? "Masks" : "Play", Play, "title-play", goesOn ? 30 : 40);
            Entry(y += goesOn ? 54 : 66, "Settings", Settings, "title-settings", 30);
            Entry(y + 54, "Quit", Application.Quit, "title-quit", 30);
            TestLink();
            Hang();
        }

        /// <summary>One line of the list: words; under the pointer they turn gold, step in, and a gold bar stands before them.</summary>
        void Entry(float y, string text, Action act, string id, float size)
        {
            var hit = Ui.Rect(menu, Left - 30, y - size * .75f, 330, size * 1.5f, Color.clear);
            hit.name = id;
            hit.pickingMode = PickingMode.Position;
            var bar = Ui.Rect(hit, 6, size * .25f, 4, size, ink.Accent);
            bar.style.opacity = 0;
            var word = Ui.Text(hit, 30, size * .75f, text, size, ink.Ink, false, 0, .5f);
            Fonts.Title(word);
            word.style.unityTextOutlineColor = new Color(0, 0, 0, .5f);
            word.style.unityTextOutlineWidth = .05f;
            float at = 0;
            void Hot(bool on)
            {
                float from = at, to = on ? 1 : 0;
                word.style.color = on ? ink.Accent : ink.Ink;
                Anim.Float(0, 1, .12f, u =>
                {
                    at = Mathf.Lerp(from, to, u);
                    bar.style.opacity = at;
                    word.style.left = 30 + 12 * at;
                });
                if (on) Sfx.Once("tap", 1.2f, .05f);
            }
            hit.RegisterCallback<PointerEnterEvent>(_ => Hot(true));
            hit.RegisterCallback<PointerLeaveEvent>(_ => Hot(false));
            hit.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                e.StopPropagation();
                Sfx.Play("click");
                act();
            });
        }

        /// <summary>The masks worn last, in the light before the door: the leader (or the first) in front and biggest.</summary>
        void Hang()
        {
            var last = ClimbStore.LastSetup;
            var worn = new List<int>();
            if (last.Worn != null) foreach (int k in last.Worn) if (k >= 0 && k < Kinds && !worn.Contains(k)) worn.Add(k);
            for (int k = 0; worn.Count < 3 && k < Kinds; k++) if (!worn.Contains(k)) worn.Add(k);
            if (last.Lead >= 0 && worn.Remove(last.Lead)) worn.Insert(0, last.Lead);
            var at = new[] { new Vector2(668, 404), new Vector2(520, 330), new Vector2(826, 328) };
            var side = new[] { 218f, 150f, 150f };
            var foot = new[] { 575f, 505f, 505f };
            for (int i = 0; i < 3; i++)
            {
                var h = new Hung { Kind = worn[i], At = at[i], Side = side[i], Phase = i * 1.9f, Foot = foot[i] };
                int order = Design.Depth(h.Foot);
                h.Shade = Fx.Image(gate, Fx.Tex.Soft, h.At.x, h.Foot, 0x000000, 0, 1, false, order - 20);
                Wide(h.Shade, h.Side * 1.1f, h.Side * .24f);
                h.Glow = Fx.Image(gate, Fx.Tex.Soft, h.At.x, h.At.y, ClimbMask.Tints[h.Kind], 0, 1, true, order - 10);
                Wide(h.Glow, h.Side * 1.9f, h.Side * 1.9f);
                var go = new GameObject("title mask");
                go.transform.SetParent(gate, false);
                h.Face = go.AddComponent<SpriteRenderer>();
                h.Face.sharedMaterial = Fx.AlphaMaterial;
                h.Face.sortingOrder = order;
                h.Face.color = Color.clear;
                hung.Add(h);
            }
        }

        void StepPainted(float shown)
        {
            name.style.opacity = shown;
            name.style.left = Left - 5 - 14 * (1 - shown);
            menu.style.opacity = Mathf.Clamp01((clock - .7f) / .5f);
            lantern.color = new Color(1, .71f, .42f, .1f + .016f * Mathf.Sin(clock * 1.9f) + .012f * Mathf.Sin(clock * 4.3f + 1.1f));
            for (int i = 0; i < hung.Count; i++)
            {
                var h = hung[i];
                float a = Mathf.Clamp01((clock - .5f - .18f * i) / .6f);
                var pic = MaskClimbScreen.MaskPicture(h.Kind);
                if (pic != null && h.Face.sprite != pic)
                {
                    h.Face.sprite = pic;
                    Fx.BindTexture(h.Face);
                }
                float bob = 9 * Mathf.Sin(clock * 1.15f + h.Phase);
                h.Face.transform.position = Design.World(h.At.x, h.At.y + bob + 16 * (1 - a));
                h.Face.transform.localRotation = Quaternion.Euler(0, 0, 2.2f * Mathf.Sin(clock * .8f + h.Phase));
                float k = h.Side / Design.PixelsPerUnit;
                h.Face.transform.localScale = new Vector3(k, k, 1);
                h.Face.color = new Color(1, 1, 1, a);
                var g = h.Glow.color;
                g.a = a * (.2f + .04f * Mathf.Sin(clock * 1.7f + h.Phase));
                h.Glow.color = g;
                h.Shade.color = new Color(0, 0, 0, a * (.55f - .006f * bob));
            }
        }
    }
}
