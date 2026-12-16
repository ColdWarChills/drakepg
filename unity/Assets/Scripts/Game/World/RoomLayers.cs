using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// A room built from paper parts (`RoomDef.Scene`) instead of one picture. As the hero walks, the parts slide a
    /// little by their depth, as if the view followed him (the ground he stands on stays put, the sky slides most his
    /// way, parts in front of him slide the other way), and some parts move by themselves (spin, sway, drift).
    /// </summary>
    public class RoomLayers
    {
        /// <summary>How far the view seems to follow the hero: the sky slides this share of his distance from the middle.</summary>
        const float Follow = 0.15f;
        /// <summary>How quickly the slide catches up with him (per second).</summary>
        const float Ease = 3f;

        class Part
        {
            public Transform Slide, Turn;
            public SpriteRenderer R;
            public Rules.ScenePart Data;
            public float X, Width, Phase;
        }

        readonly List<Part> parts = new List<Part>();
        float view;
        /// <summary>A room wider than the screen: how far the view can scroll right (0: one screen).</summary>
        float maxView;

        /// <summary>`raise`: design px the whole scene is drawn higher (battles stand their fighters above the room's
        /// walking band, like `Backdrop.Draw`'s raise). `width`: the room's width; a wider room scrolls, and each part's
        /// x is where it stands while the view is centred on it (or as near as the view gets).</summary>
        public static RoomLayers Build(Transform parent, List<Rules.ScenePart> scene, float heroX, float raise = 0, float width = Design.Width)
        {
            var layers = new RoomLayers { view = (heroX - Design.Width / 2) * Follow, maxView = Mathf.Max(0, width - Design.Width) };
            int back = -32000, front = 30000;
            foreach (var data in scene)
            {
                if (!Art.Has(data.Art)) continue;
                var sprite = Art.Get(data.Art);
                var size = Art.Size(sprite);
                var s = data.W is double w ? (float)w / size.x : 1f;
                var sy = data.H is double h ? (float)h / size.y : s;
                var x = data.X is double dx ? (float)dx : Design.Width / 2;
                var y = (float)data.Y - raise;
                // Slide (moved sideways) > Turn (at the foot for sway, the middle otherwise; rotates) > the sprite.
                var slide = new GameObject(data.Art).transform;
                slide.SetParent(parent, false);
                var footPivot = data.Move == "sway" || data.Move == "breathe";
                slide.position = Design.World(x, footPivot ? y : y - size.y * sy / 2, 5);
                var turn = new GameObject("turn").transform;
                turn.SetParent(slide, false);
                var pic = new GameObject("picture").transform;
                pic.SetParent(turn, false);
                pic.localPosition = new Vector3(0, footPivot ? size.y * sy / 2 / Design.PixelsPerUnit : 0, 0);
                pic.localScale = new Vector3(s, sy, 1);
                var r = pic.gameObject.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.flipX = data.Flip;
                if (data.Tint is long tint) r.color = Design.Hex(tint);
                r.sortingOrder = data.Front ? front++ : back++;
                layers.parts.Add(new Part { Slide = slide, Turn = turn, R = r, Data = data, X = x, Width = size.x * s, Phase = x * 0.013f });
            }
            layers.Tick(heroX, 0);
            return layers;
        }

        /// <summary>The view's left edge at which a part looks the way its x says (drifting clouds: the room's start).</summary>
        float Home(Part p) => p.Data.Move == "drift" ? 0 : Mathf.Clamp(p.X - Design.Width / 2, 0, maxView);

        /// <summary>
        /// The parts for the paper theatre test (Stage3D): each one's root, picture, data, and the design x of the view's
        /// middle where it looks the way its x says.
        /// </summary>
        public IEnumerable<(Transform root, SpriteRenderer picture, Rules.ScenePart data, float home)> Parts()
        {
            foreach (var p in parts) yield return (p.Slide, p.R, p.Data, Home(p) + Design.Width / 2);
        }

        /// <summary>`left`: the view's left edge in a wide room (0 in a one-screen room).</summary>
        public void Tick(float heroX, float dt, float left = 0, bool local = false)
        {
            var target = (heroX - left - Design.Width / 2) * Follow;
            view = dt > 0 ? Mathf.Lerp(view, target, 1 - Mathf.Exp(-Ease * dt)) : target;
            var t = Time.time;
            foreach (var p in parts)
            {
                var speed = (float)(p.Data.Speed ?? 0);
                if (p.Data.Move == "drift")
                {
                    p.X += speed * dt;
                    var reach = Design.Width / 2 + p.Width / 2 + 80;
                    if (p.X > Design.Width / 2 + reach) p.X -= 2 * reach;
                    if (p.X < Design.Width / 2 - reach) p.X += 2 * reach;
                }
                else if (p.Data.Move == "spin")
                    p.Turn.localRotation = Quaternion.Euler(0, 0, -speed * t);
                else if (p.Data.Move == "sway")
                    p.Turn.localRotation = Quaternion.Euler(0, 0, speed * (Mathf.Sin(t * 1.3f + p.Phase) * 0.7f + Mathf.Sin(t * 2.1f + p.Phase * 2) * 0.3f));
                else if (p.Data.Move == "breathe")
                {
                    // A slow, even breath: up and a little wider, then settling (about one breath every 4.5 s).
                    var b = speed / 100 * (0.5f + 0.5f * Mathf.Sin(t * 1.4f + p.Phase));
                    p.Turn.localScale = new Vector3(1 + b * 0.4f, 1 + b, 1);
                }
                // Where the view stands when this part looks the way its x says: centred on it in a wide room (drifting
                // clouds: the room's start, they keep to the sky over the view); the view's distance from there slides
                // the part by its depth, like the hero's own small follow.
                var home = Home(p);
                // The paper theatre test (Stage3D) stands the parts at real depths: the camera makes the slide.
                var shift = Stage3D.Active ? 0 : (left - home + view) * (1 - (float)p.Data.Depth);
                var pos = local ? p.Slide.localPosition : p.Slide.position;
                pos.x = (p.X + shift - Design.Width / 2) / Design.PixelsPerUnit;
                if (local) p.Slide.localPosition = pos;
                else p.Slide.position = pos;
            }
        }
    }
}
