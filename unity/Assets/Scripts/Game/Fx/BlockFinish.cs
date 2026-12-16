using System;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// How monsters go down on the block stage (a chain's short death, a stop's last one, the end fight's last blow), the
    /// hero walking off between stops, and the chest after the end fight.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        static readonly long[] PaperBits = { 0xefe7d2, 0xd9ceb3, 0xc8372d, 0xe0483a };

        // Knocked back off balance by the blow, its idle stopped; a white flash of `flash` ms of game time (0: none).
        static void Stun(Foe t, float flash = 120)
        {
            var bend = t.Fig.Bend;
            if (bend != null)
            {
                bend.Idle = false;
                bend.Hurt = 0;
                bend.Tremble = 0;
                bend.Pose(-22, .25f);
            }
            if (flash > 0) Fx.WhiteFlash(t.Fig, flash);
        }

        /// <summary>
        /// A monster of a chain goes down before the next one is near, by BlockLooks.Kill (BlockKill.Fall2: folded flat, cut
        /// or knocked away). The old looks, or a monster those can't draw: the paper crumples (the fight's creases) and goes
        /// up in a puff; without the paper shaders, a short slump, topple, shatter or fade by its body.
        /// </summary>
        void ChainDeath(Foe t)
        {
            var fig = t.Fig;
            if (fig == null) return;
            t.Fallen = true;
            if (PaperDefeat(t)) return;
            if (!BlockLooks.Old && Fall2(t)) return;
            DropStuck(t);
            Stun(t);
            float x0 = t.X;
            Anim.Float(0, 1, .12f, u => { if (fig != null) fig.SetFeet(x0 + 24 * u, Ground); }, Ease.QuadOut);
            Sfx.Play("crit");
            if (t.Paper != null)
            {
                var paper = t.Paper;
                _ = paper.Fold(Ground, (x, w) =>
                {
                    Sfx.Play("thud");
                    for (int i = 0; i < 3; i++) Fx.Dust(world, x - w / 2 + w * i / 2f, Ground + 4, 3, Design.Depth(Ground) + 1);
                });
                Anim.After(.4f, () => Vanish(fig, paper, .18f));
                return;
            }
            Body(t, .3f, () => Vanish(fig, null, .18f));
        }

        // Without paper: its body's short way down (the story battle's picks, by blood and shape), then `then`.
        void Body(Foe t, float seconds, Action then)
        {
            var fig = t.Fig;
            var kind = t.Def.Look.Blood?.Kind ?? "liquid";
            var tr = fig.transform;
            var s0 = tr.localScale;
            if (kind == "chips")
            {
                Fx.WhiteFlash(fig, 60);
                Anim.After(seconds * .4f, () => { if (fig != null) Fx.WhiteFlash(fig, 60); });
                Fx.Shockwave(world, t.X, Ground, t.Def.Look.Blood?.Color ?? 0xffffff, 3, .3f);
                Sfx.Play("quake");
                Anim.Float(0, 1, seconds, u => { if (tr != null) tr.localScale = new Vector3(s0.x * (1 + .3f * u), s0.y * (1 - .5f * u), 1); }, Ease.QuadIn).OnComplete(then);
            }
            else if (kind == "wisps")
            {
                Sfx.Play("void");
                var p0 = tr.position;
                Anim.Float(0, 1, seconds, u =>
                {
                    if (tr == null) return;
                    tr.position = p0 + Vector3.up * 50 * u / Design.PixelsPerUnit;
                    tr.localScale = new Vector3(s0.x * (1 - .3f * u), s0.y * (1 + .2f * u), 1);
                }, Ease.QuadIn).OnComplete(then);
            }
            else if (t.Def.Look.Shape == "humanoid")
            {
                Sfx.Play("whoosh");
                Anim.Float(0, 1, seconds, u => { if (tr != null) tr.localRotation = Quaternion.Euler(0, 0, 84 * u); }, Ease.CubicIn)
                    .OnComplete(() => { Sfx.Play("thud"); Fx.Dust(world, t.X + 60, Ground, 8); then(); });
            }
            else
                Anim.Float(0, 1, seconds, u => { if (tr != null) tr.localScale = new Vector3(s0.x * (1 + .08f * u), s0.y * (1 - .24f * u), 1); }, Ease.BounceOut)
                    .OnComplete(() => { Sfx.Play("thud"); Fx.Dust(world, t.X, Ground, 8); then(); });
        }

        // The remains go up in a puff (paper bits for a paper monster) and the figure fades and goes.
        void Vanish(Figure fig, Paper paper, float fade)
        {
            if (fig == null) return;
            Vector2 mid;
            float w, h;
            if (paper != null) (mid, w, h) = paper.Packet();
            else
            {
                mid = new Vector2(fig.Feet.x, Ground - fig.TopY * .4f);
                w = fig.DrawnWidth * Mathf.Abs(fig.transform.localScale.y) * .8f;
                h = fig.TopY * .6f;
            }
            Fx.DeathPoof(world, mid.x, mid.y, paper != null ? 0xe9e0c9 : fig.Look.Color);
            Fx.Dissolve(world, mid.x, Ground, Mathf.Max(60, w), Mathf.Max(40, h), paper != null ? PaperBits : new[] { 0xffffffL, fig.Look.Color, fig.Look.Accent });
            Sfx.Play("explode");
            Anim.Float(1, 0, fade, a =>
            {
                if (fig == null) return;
                fig.SetAlpha(a);
                paper?.SetAlpha(a);
            }, Ease.CubicIn).OnComplete(() =>
            {
                // Hidden at once, gone once the crumple's own tween has run out (it still writes the paper's material).
                if (fig == null) return;
                fig.gameObject.SetActive(false);
                Anim.After(1.6f, () => { if (fig != null) Object.Destroy(fig.gameObject); });
            });
        }

        // A stop's last monster, and the end fight's after its slow last blow, fold like a chain's, slower and with a
        // shake. Without the fold (the old looks, another kill style, no stock shader): a stop's last falls like a chain's,
        // the end fight's and the old looks' keep the old fold (the finish of before, prepared as the monster was made),
        // then a puff. Finish's DeathSeconds says how long each of these takes.
        void FullDeath(Foe t, bool endFight = true)
        {
            var fig = t.Fig;
            t.Fallen = true;
            if (!endFight && PaperDefeat(t)) return;
            if (FoldOut(t, quick: false)) return;
            if (!endFight && !BlockLooks.Old && Fall2(t)) return;
            DropStuck(t);
            Stun(t, 60);
            if (t.Paper != null)
            {
                var paper = t.Paper;
                _ = paper.Fold(Ground, (x, w) =>
                {
                    Sfx.Play("thud");
                    GameRoot.I.Shake(.1f, 4);
                    Fx.Dust(world, x, Ground, 12);
                    Fx.PaperScraps(world, x - w / 4, Ground - 24, -1, .5f, Ground, Design.Depth(Ground) - 1);
                    Fx.PaperScraps(world, x + w / 4, Ground - 24, 1, .5f, Ground, Design.Depth(Ground) - 1);
                });
                Anim.After(1.0f, () => Vanish(fig, paper, .3f));
                return;
            }
            Body(t, .45f, () => Anim.After(.3f, () => Vanish(fig, null, .3f)));
        }

        // The end fight's last blow: a hit-stop, slow motion with the camera in close, the cut, a chain of blasts, then
        // the full fold and a puff.
        void LastBlow(Foe t)
        {
            var fig = t.Fig;
            if (fig == null) return;
            float x = t.X, y = t.Aim;
            // The white of the last hit's own flash would last the whole hit-stop and slow motion (its clock is the slowed
            // one): it ends at once, so the monster's own picture shows through the blow; the blasts flash briefly.
            Fx.WhiteFlash(fig, 1);
            Fx.HitStop(170);
            Fx.SlowMo(.3f, 950);
            ViewIn(x - 90, Ground - 160, 1.3f, .14f);
            GameRoot.I.Flash(.18f, new Color(1, 1, 1, .4f));
            Fx.Slash(world, x, y, 1, 0xfff0c0, .3f, true);
            Fx.CritFlare(world, x, y, 0xffda73);
            Fx.Shockwave(world, x, Ground, 0xffd469, 4.5f, .3f);
            // Between the fighters, under the monster's plate and its cast bar (y 214) for the whole rise.
            Ui.FloatText(x - 198, Ground - 218, "FINISH!", Design.Hex(0xffe08a), 46, ceiling: 222, jitterX: 0);
            Sfx.Play("crit");
            Sfx.Play("explode");
            Stun(t, 0);
            var colors = t.Def.Element != null ? Fx.Colors(t.Def.Element) : new[] { 0xffffffL, t.Def.Look.Color, t.Def.Look.Accent };
            int blasts = t.Def.Boss ? 3 : 2;
            if (fig.Bend != null) fig.Bend.Tremble = 3;
            for (int i = 0; i < blasts; i++)
            {
                int k = i;
                Anim.After(.25f + k * .2f, () =>
                {
                    if (fig == null) return;
                    float bx = x + Random.Range(-fig.DrawnWidth * t.Scale / 3, fig.DrawnWidth * t.Scale / 3);
                    float by = Random.Range(t.Top + 30, Ground - 40);
                    Fx.Explosion(world, bx, by, colors);
                    Fx.WhiteFlash(fig, 25);
                    Sfx.Play("explode");
                    GameRoot.I.Shake(.12f, 7);
                });
            }
            Anim.After(.3f + blasts * .2f, () =>
            {
                if (fig == null) return;
                if (fig.Bend != null) fig.Bend.Tremble = 0;
                GameRoot.I.Flash(.3f, new Color(1, 1, 1, .4f));
                Fx.Shockwave(world, x, Ground, colors.Length > 1 ? colors[1] : 0xffffff, 5, .3f);
                GameRoot.I.View(Design.Width / 2, Design.Height / 2, 1, .5f, Ease.CubicInOut);
                Sfx.Play("victory");
                FullDeath(t, true);
            });
        }

        static void ViewIn(float x, float y, float zoom, float seconds)
        {
            float halfW = Design.Width / 2f / zoom, halfH = Design.Height / 2f / zoom;
            GameRoot.I.View(Mathf.Clamp(x, halfW, Design.Width - halfW), Mathf.Clamp(y, halfH, Design.Height - halfH), zoom, seconds, Ease.QuadOut);
        }

        /// <summary>The hero walks off to the right (the road goes on), then `then`.</summary>
        public void Leave(Action then)
        {
            gesture++;
            if (BlockLooks.Weight) BodyRest(.15f);
            BlockStage.Walk(hero, doll, heroShift, Design.Width + 160 - home, .62f, Ease.QuadIn, v => heroShift = v, then);
        }

        /// <summary>
        /// The chest after the end fight: it drops where the boss fell, opens (the lid, gold sparkles, the room chest's
        /// sound, then the rare sound) and the found thing's picture rises out of it, large, in a glow; then `then` (the
        /// card). Nothing new: it opens with a puff of dust and nothing rises.
        /// </summary>
        public void OpenChest(BlockClass c, BlockDrop prize, Action then)
        {
            float x = Target - 10, y = Ground;
            var root = BlockStage.Chest(world, x, y, out var lid, out _);
            // A size up from the rooms' chests: it is the prize of the road.
            root.localScale = Vector3.one * 1.5f;
            Anim.Float(-160, 0, .32f, v => { if (root != null) root.position = Design.World(x, y + v); }, Ease.QuadIn).OnComplete(() =>
            {
                Sfx.Play("thud");
                Fx.Dust(world, x - 40, y + 2, 5, Design.Depth(y) + 1);
                Fx.Dust(world, x + 40, y + 2, 5, Design.Depth(y) + 1);
                GameRoot.I.Shake(.08f, 3);
            });
            Anim.After(.75f, () =>
            {
                if (lid == null) return;
                Sfx.Play("quest");
                var from = lid.localPosition;
                Anim.Float(0, 1, .22f, u =>
                {
                    if (lid == null) return;
                    lid.localPosition = from + new Vector3(0, 18 * u / Design.PixelsPerUnit, 0);
                    lid.localRotation = Quaternion.Euler(0, 0, 25 * u);
                });
                if (prize == null)
                {
                    // Nothing new: a puff of dust, and nothing rises.
                    Fx.Dust(world, x, y - 75, 10);
                    Fx.DeathPoof(world, x, y - 85, 0xcdbfa3);
                    Sfx.Play("crinkle");
                    Anim.After(.8f, then);
                    return;
                }
                // Light from the open chest: one soft glow over its mouth and a few faint motes rising (a dense additive
                // burst at its feet piled up into a hard-edged band).
                Fx.Burst(world, x, y - 88, Fx.Tex.Soft, 9, new Fx.Emit
                {
                    Zone = new Rect(-40, -6, 80, 12),
                    SpeedY = Fx.Val.Rand(-150, -60),
                    SpeedX = Fx.Val.Rand(-25, 25),
                    Scale = Fx.Val.Life(.7f, 0),
                    Alpha = Fx.Val.Life(.45f, 0),
                    Lifespan = 900,
                    Tint = 0xffd34d,
                    Add = true,
                });
                Fx.Burst(world, x, y - 150, Fx.Tex.Star, 6, new Fx.Emit
                {
                    Zone = new Rect(-70, -60, 140, 110),
                    Speed = Fx.Val.Rand(10, 40),
                    Scale = Fx.Val.Life(.8f, 0),
                    Rotate = Fx.Val.Rand(0, 180),
                    Lifespan = 800,
                    Tint = 0xffffff,
                    Add = true,
                });
                var glow = Props.Glow(world, x, y - 95, Design.Hex(0xffd36b, 0), 9, 6, Design.Depth(y) + 1);
                Anim.Float(0, 1, .5f, u => { if (glow != null) glow.color = Design.Hex(0xffd36b, .45f * u); });
                Anim.After(.25f, () => Sfx.Play("rare"));
                Rise(c, prize, x, y - 95);
                Anim.After(1.45f, then);
            });
        }

        // The found thing's picture rising out of the chest, growing large, with a soft glow and glints round it.
        void Rise(BlockClass c, BlockDrop prize, float x, float y)
        {
            if (ui == null) return;
            const float size = 150;
            var holder = new VisualElement { pickingMode = PickingMode.Ignore, name = "chest rise" };
            Ui.Place(holder, x - size / 2, y - size / 2);
            Ui.Size(holder, size, size);
            ui.Add(holder);
            BlockUi.Picture(holder, 0, 0, size, c, prize, 191);
            // A soft glow behind where it comes to rest (in the room, under the picture).
            const float rise = 150;
            var halo = Props.Glow(world, x, y - rise, Design.Hex(0xffe08a, 0), 7, 7, 900);
            Anim.Float(0, 1, .6f, u => { if (halo != null) halo.color = Design.Hex(0xffe08a, .7f * u); });
            Anim.After(1.5f, () => { if (halo != null) Object.Destroy(halo.gameObject); });
            holder.style.opacity = 0;
            Anim.Float(0, 1, .7f, u =>
            {
                if (holder.panel == null) return;
                Ui.Place(holder, x - size / 2, y - size / 2 - rise * u);
                holder.style.scale = new Scale(Vector3.one * Mathf.Lerp(.25f, 1, u));
                holder.style.opacity = Mathf.Min(1, u * 3);
            }, Ease.BackOut);
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                Anim.After(.3f + k * .12f, () => Fx.Glint(world, x + Random.Range(-90, 90), y - rise + Random.Range(-70, 70), 0xffe9a0, 1.4f));
            }
            // It gives way to the card (which shows the same picture).
            Anim.After(1.5f, holder.RemoveFromHierarchy);
        }
    }
}
