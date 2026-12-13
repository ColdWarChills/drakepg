using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// How an ordinary monster of a stop goes down (job 6), picked by BlockLooks.Kill: 3 (the default) folded flat by the
    /// paper sheet made with it (BlockPaper.FoldOut, about 0.86 s, 1.13 s for a stop's last), 1 cut in two along the blow
    /// (its own picture in two halves with the paper's pale cut edge, the top sliding off and falling), or 2 knocked up
    /// and off the top right, spinning. (Tried and dropped: torn into a grid of its own picture's scraps; they read as
    /// square confetti, not as the monster, and lay on the ground where the next one walks in.) Each starts once the
    /// killing batch's last blow has landed. Whether a monster folds is settled when it is made (BlockEffects.MakeFoe), so
    /// turning the switch mid-fight changes the next monster. The end fight's last blow keeps its own finish
    /// (BlockFinish.LastBlow, the old fold).
    /// </summary>
    internal sealed partial class BlockEffects
    {
        static Material cutMat;
        static readonly int MainTexId = Shader.PropertyToID("_MainTex"), ModeId = Shader.PropertyToID("_Mode"), LineId = Shader.PropertyToID("_Line"),
            BoxId = Shader.PropertyToID("_Box"), JagId = Shader.PropertyToID("_Jag"), SeedId = Shader.PropertyToID("_Seed"),
            RimWidthId = Shader.PropertyToID("_RimWidth"), BackId = Shader.PropertyToID("_Back");

        static Material CutMat()
        {
            if (cutMat == null)
            {
                var sh = Resources.Load<Shader>("Fx/BlockCut");
                if (sh != null) cutMat = new Material(sh) { name = "Block cut" };
            }
            return cutMat;
        }

        /// <summary>The new fall of an ordinary monster (`quick`: a chain's, not a stop's last); false when it can't be drawn (no picture), for the old one.</summary>
        bool Fall2(Foe t, bool quick = true)
        {
            var fig = t.Fig;
            var body = fig != null ? fig.Body : null;
            if (body == null || body.sprite == null) return false;
            if (FoldOut(t, quick)) return true;
            if (CutMat() == null) return false;
            DropStuck(t);
            t.Looks.Clear("enemy");
            Sfx.Play("crit");
            switch (BlockLooks.Kill)
            {
                case 2: KnockOff(t); break;
                default: CutInTwo(t); break;
            }
            return true;
        }

        // A piece of the monster's picture on the cut shader, where its body is drawn now, in the room's light.
        SpriteRenderer PicturePiece(Foe t, Sprite sprite, Vector3 at, MaterialPropertyBlock block)
        {
            var body = t.Fig.Body;
            var r = Take(sprite, 0xffffff, 1, Design.Depth(Ground) + 6, CutMat());
            var light = t.Fig.Light;
            light.a = 1;
            r.color = light;
            r.transform.position = at;
            r.transform.rotation = body.transform.rotation;
            r.transform.localScale = body.transform.lossyScale;
            block.SetTexture(MainTexId, sprite.texture);
            r.SetPropertyBlock(block);
            return r;
        }

        void Gone(Figure fig)
        {
            if (fig == null) return;
            fig.gameObject.SetActive(false);
            Anim.After(1.6f, () => { if (fig != null) Object.Destroy(fig.gameObject); });
        }

        // (1) Cut in two along the blow: down and forward through its middle.
        void CutInTwo(Foe t)
        {
            var fig = t.Fig;
            var body = fig.Body;
            var bt = body.transform;
            var sprite = body.sprite;
            var dir = new Vector2(1, .7f).normalized;
            var wNormal = new Vector3(dir.y, dir.x, 0);
            var mid = bt.TransformPoint(sprite.bounds.center) + Vector3.up * sprite.bounds.size.y * Mathf.Abs(bt.lossyScale.y) * .06f;
            var objPoint = bt.InverseTransformPoint(mid);
            var objNormal = bt.InverseTransformVector(wNormal).normalized;
            float h = sprite.bounds.size.y;
            var halves = new SpriteRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                var block = new MaterialPropertyBlock();
                block.SetFloat(ModeId, 0);
                block.SetVector(LineId, new Vector4(objPoint.x, objPoint.y, objNormal.x * side, objNormal.y * side));
                block.SetFloat(JagId, h * .012f);
                block.SetFloat(SeedId, Random.Range(0, 100f));
                block.SetFloat(RimWidthId, h * .022f);
                block.SetFloat(BackId, 0);
                halves[i] = PicturePiece(t, sprite, bt.position, block);
            }
            Gone(fig);
            var m = Design.FromWorld(mid);
            // A white line along the cut for a blink, and scraps off it.
            var line = Take("slit", 0xffffff, 1, Fx.OrderFx + 2);
            float cutDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, across = FoeWidth(t) * 1.5f / 80;
            Play(line, .14f, u => Place(line, m.x + 10 * u, m.y + 5 * u, cutDeg, across * (1 + .2f * u), 2.2f * (1 - u)));
            Scraps(m.x, m.y, BitsOf(t), 10, cutDeg - 20, 60, 360);
            Fx.Dust(world, t.X, Ground, 6, Design.Depth(Ground) + 1);
            var p0 = bt.position;
            var rot0 = bt.rotation;
            float drop = (Ground - m.y) * .78f;
            // The top slides off along the cut and drops; the bottom slumps back; then both fold down flat onto the
            // ground like paper (no see-through fade: a fading half looked like a ghost over the room). Short: gone
            // before the next monster walks close (about 0.45 s after the blow).
            var scale0 = bt.lossyScale;
            float groundW = Design.World(0, Ground).y;
            Anim.Float(0, 1, .46f, u =>
            {
                float flat = u < .58f ? 1 : Mathf.Max(0, 1 - (u - .58f) / .42f);
                flat = flat * flat * (3 - 2 * flat);
                for (int i = 0; i < 2; i++)
                {
                    var r = halves[i];
                    if (r == null) continue;
                    float slide, fall, turn;
                    if (i == 0)
                    {
                        float a = Mathf.Min(1, u / .3f);
                        slide = 42 * (1 - (1 - a) * (1 - a));
                        float b = Mathf.Clamp01((u - .08f) / .5f);
                        fall = drop * b * b;
                        turn = 24 * b;
                    }
                    else
                    {
                        // the bottom slumps and tips back, away from the lane the next one walks in on
                        float b = Mathf.Clamp01((u - .08f) / .5f);
                        slide = -12 * b;
                        fall = 6 * b;
                        turn = -12 * b * b;
                    }
                    var q = Quaternion.Euler(0, 0, -turn);
                    var off = new Vector3(dir.x * slide, -dir.y * slide - fall, 0) / Design.PixelsPerUnit;
                    var pos = mid + q * (p0 - mid) + off;
                    pos.y = groundW + (pos.y - groundW) * flat;
                    r.transform.position = pos;
                    r.transform.rotation = q * rot0;
                    r.transform.localScale = new Vector3(scale0.x, scale0.y * Mathf.Max(.02f, flat), 1);
                    var c = r.color;
                    c.a = flat < .15f ? flat / .15f : 1;
                    r.color = c;
                }
            }, Ease.Linear).OnComplete(() =>
            {
                Give(halves[0]);
                Give(halves[1]);
            });
            Anim.After(.3f, () => { Sfx.Play("thud"); Fx.Dust(world, m.x + 20, Ground, 5, Design.Depth(Ground) + 1); });
        }

        // (2) Knocked up and off the top right, spinning; a star where it leaves.
        void KnockOff(Foe t)
        {
            var fig = t.Fig;
            var shadow = fig.transform.Find("art/shadow");
            if (shadow != null) shadow.gameObject.SetActive(false);
            float x0 = t.X, h = fig.TopY;
            Scraps(x0 - FoeWidth(t) * .2f, t.Aim, BitsOf(t), 8, 0, 50, 380);
            Fx.Dust(world, x0, Ground, 8, Design.Depth(Ground) + 1);
            var s0 = fig.transform.localScale;
            bool pinged = false;
            Anim.Float(0, 1, .55f, u =>
            {
                if (fig == null) return;
                float cx = x0 + 540 * u, cy = Ground - h / 2 - 1000 * u + 380 * u * u;
                float ang = 980 * u * u;
                var q = Quaternion.Euler(0, 0, -ang);
                // turned round its middle, not its feet
                var feet = Design.World(cx, cy) + q * (Design.World(0, h / 2) - Design.World(0, 0));
                fig.transform.position = new Vector3(feet.x, feet.y, fig.transform.position.z);
                fig.transform.localRotation = q;
                fig.transform.localScale = s0 * (1 - .25f * u);
                if (!pinged && (cy < 40 || cx > 1240))
                {
                    pinged = true;
                    var st = Take("star4", 0xffffff, 1, Fx.OrderFx + 4);
                    float px = Mathf.Min(cx, 1230), py = Mathf.Max(cy, 60);
                    Play(st, .2f, v => Place(st, px, py, 90 * v, 1.6f * Mathf.Sin(v * Mathf.PI), 1.6f * Mathf.Sin(v * Mathf.PI)));
                    Sfx.Play("glint");
                }
            }, Ease.Linear).OnComplete(() => Gone(fig));
        }
    }
}
