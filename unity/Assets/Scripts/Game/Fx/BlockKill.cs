using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    /// <summary>
    /// With the default paper look, a blade cuts the print and a projectile punches through it.
    /// Other blows and the final boss keep the fold. The alternate looks still use Fall2.
    /// </summary>
    internal sealed partial class BlockEffects
    {
        static Material cutMat;
        static readonly int SideId = Shader.PropertyToID("_Side");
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

        /// <summary>The new fall of an ordinary monster; false when it can't be drawn (no picture), for the old one.</summary>
        bool Fall2(Foe t)
        {
            var fig = t.Fig;
            var body = fig != null ? fig.Body : null;
            if (body == null || body.sprite == null) return false;
            if (FoldOut(t, quick: true)) return true;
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

        // A shared stroke belongs to one attack, even if it drops several monsters with the same name.
        sealed class PaperSweep
        {
            public Vector2? Previous;
        }

        sealed class FatalHit
        {
            public BattleEvent Hit;
            public PaperSweep Stroke;
            public bool Cut, Small;
            public Vector2 At;
            public float Angle;
        }

        void MarkDefeat(Foe t, BattleEvent hit, string id, ref PaperSweep stroke)
        {
            bool cut = false;
            float angle = 0;
            switch (id)
            {
                case "wind": cut = true; break;
                case "strike": case "cut": cut = true; angle = StrikeCut; break;
                case "expose": cut = true; angle = -38; break;
                case "rend": cut = true; angle = -82; break;
                case "firestorm": case "icestorm": angle = 90; break;
                case "knives": case "frost": case "fire": break;
                case "swing":
                    if (darts || ranged || hit.DamageType == "pierce") break;
                    if (maul || f.Kit.Weapon.Blunt) return;
                    cut = true;
                    angle = StrikeCut;
                    break;
                default: return; // Crushes and status deaths still fold.
            }
            t.Fatal = new FatalHit
            {
                Hit = hit, Stroke = stroke ??= new PaperSweep(), Cut = cut, Small = f.IsSmall(t.Def),
                At = new Vector2(t.X, t.Aim), Angle = angle
            };
        }

        static void AimDefeat(Foe t, BattleEvent hit, Vector2 at, float angle)
        {
            // An earlier shot can still be landing when the rules have already awarded a later kill.
            if (t.Fatal?.Hit != hit) return;
            t.Fatal.At = at;
            t.Fatal.Angle = angle;
        }

        bool PaperDefeat(Foe t)
        {
            var hit = t.Fatal;
            if (hit == null || t.Fig.Body == null || t.Fig.Body.sprite == null || CutMat() == null) return false;
            DropStuck(t);
            t.Looks.Clear("enemy");
            // The creased sheet lives beside the figure. Retire it before the cut replaces both.
            if (t.Stock != null)
            {
                kept.Remove(t.Stock.transform);
                t.Stock.gameObject.SetActive(false);
                Object.Destroy(t.Stock.gameObject);
                t.Stock = null;
            }
            if (hit.Stroke.Previous is Vector2 start) JoinTears(start, hit.At, hit.Cut);
            else Sfx.Play(hit.Cut ? "slash" : "paper_crush");
            hit.Stroke.Previous = hit.At;
            if (hit.Cut) CutInTwo(t);
            else PunchThrough(t, hit);
            return true;
        }

        // Carry the eye to the next wound along one tapering stroke. No extra hit-stop per body.
        void JoinTears(Vector2 from, Vector2 to, bool cut)
        {
            if (to.x <= from.x) return;
            var ribbon = TakeRibbon();
            ribbon.Look(cut ? 0x9be5d2 : 0xf2bc76, 0xfff3d9, 0xfff8e6, -.35f, .35f, .2f, true, Fx.OrderFx);
            var path = new List<Vector2> { from, Vector2.Lerp(from, to, .4f) + Vector2.up * 3, to };
            Anim.Float(0, 1, LineTravel * 1.6f, u =>
            {
                if (ribbon.Go == null || u >= 1) return;
                path[0] = Vector2.Lerp(from, to, u);
                path[1] = Vector2.Lerp(path[0], to, .4f) + Vector2.up * (3 * (1-u));
                ribbon.Set(path, w => (1 - u) * (1 + 4 * w));
            }, Ease.Linear).OnComplete(() => GiveRibbon(ribbon));
        }

        // (1) Split on the mark left by the blade. Both halves must share the exact same torn edge.
        void CutInTwo(Foe t)
        {
            var fig = t.Fig;
            var body = fig.Body;
            var bt = body.transform;
            var sprite = body.sprite;
            bool small = t.Fatal?.Small == true;
            float rad = (t.Fatal?.Angle ?? StrikeCut) * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            var wNormal = new Vector3(dir.y, dir.x, 0);
            var center = fig.Monster != null ? Vector3.up * (fig.Monster.PrintSize.y / 2) : sprite.bounds.center;
            var mid = t.Fatal != null ? Design.World(t.Fatal.At.x, t.Fatal.At.y, bt.position.z) : bt.TransformPoint(center);
            var objPoint = bt.InverseTransformPoint(mid);
            var objNormal = bt.localToWorldMatrix.transpose.MultiplyVector(wNormal).normalized;
            float h = fig.Monster?.PrintSize.y ?? sprite.bounds.size.y;
            float seed = Random.Range(0, 100f);
            var halves = new SpriteRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                var block = new MaterialPropertyBlock();
                block.SetFloat(ModeId, 0);
                block.SetVector(LineId, new Vector4(objPoint.x, objPoint.y, objNormal.x, objNormal.y));
                block.SetFloat(SideId, side);
                block.SetFloat(JagId, h * .012f);
                block.SetFloat(SeedId, seed);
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
            Scraps(m.x, m.y, BitsOf(t), small ? 3 : 10, cutDeg - 20, 40, 360);
            if (!small) Fx.Dust(world, t.X, Ground, 6, Design.Depth(Ground) + 1);
            var p0 = bt.position;
            var rot0 = bt.rotation;
            float drop = (Ground - m.y) * .78f;
            // The top slides off along the cut and drops; the bottom slumps back; then both fold down flat onto the
            // ground like paper (no see-through fade: a fading half looked like a ghost over the room). Short: gone
            // before the next monster walks close (about 0.45 s after the blow).
            var scale0 = bt.lossyScale;
            float groundW = Design.World(0, Ground).y;
            var tuning = f.Rules.Defeat;
            Anim.Float(0, 1, tuning.Cut * (small ? tuning.SmallTime : 1), u =>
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
                        slide = Mathf.Min(42, FoeWidth(t) * .44f) * (1 - (1 - a) * (1 - a));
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
                    // Lift the freshly cut edge clear of the lower half, even on a level Wind cut.
                    off += wNormal * ((i == 0 ? 1 : -.25f) * h * Mathf.Abs(scale0.y) * .15f * Mathf.Sin(Mathf.PI * Mathf.Min(1, u * 1.8f)));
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
            if (!small) Anim.After(.3f, () => { Sfx.Play("thud"); Fx.Dust(world, m.x + 20, Ground, 5, Design.Depth(Ground) + 1); });
        }

        // A hole and four matching flakes of this creature's own print. All five masks use
        // the same seed and centre. Mirror and sprite pivot stay just as they were on the body.
        void PunchThrough(Foe t, FatalHit hit)
        {
            var cfg = f.Rules.Defeat;
            var body = t.Fig.Body;
            var sprite = body.sprite;
            var bt = body.transform;
            var origin = bt.position;
            var rotation = bt.rotation;
            var scale = bt.lossyScale;
            var bounds = sprite.bounds;
            if (t.Fig.Monster != null)
            {
                Vector2 print = t.Fig.Monster.PrintSize;
                bounds = new Bounds(Vector3.up * (print.y / 2), print);
            }
            float radius = Mathf.Min(bounds.size.x, bounds.size.y) * (hit.Small ? cfg.SmallHole : cfg.Hole);
            float duration = cfg.Tear * (hit.Small ? cfg.SmallTime : 1);
            float distance = (hit.Small ? cfg.SmallThrowPx : cfg.ThrowPx) / Design.PixelsPerUnit;
            float seed = Random.Range(0, 100f);
            float rad = hit.Angle * Mathf.Deg2Rad;
            var direction = new Vector3(Mathf.Cos(rad), -Mathf.Sin(rad), 0);
            var across = new Vector3(-direction.y, direction.x, 0);
            // Advance from the entry point into the print, away from transparent wing tips.
            var centre = Vector3.Lerp(bt.InverseTransformPoint(Design.World(hit.At.x, hit.At.y, origin.z)), bounds.center, .52f);
            var impact = bt.TransformPoint(centre);
            var point = Design.FromWorld(impact);
            var block = new MaterialPropertyBlock();
            block.SetVector(BoxId, new Vector4(centre.x, centre.y, radius, radius));
            block.SetFloat(SeedId, seed);
            block.SetFloat(RimWidthId, radius * .13f);
            block.SetFloat(ModeId, 2);
            var outside = PicturePiece(t, sprite, origin, block);
            float floor = Design.World(0, Ground).y;
            Play(outside, duration, u =>
            {
                // Leave a beat of daylight through the hole. Then the outer paper buckles at the feet.
                float bend = Mathf.SmoothStep(0, 1, (u - .25f) / .75f);
                var pos = origin + direction * (distance * .14f * (1 - (1-u)*(1-u)));
                pos.y = Mathf.Max(floor, pos.y) + Mathf.Sin(u * Mathf.PI) * distance * .055f;
                var r = outside.transform;
                r.position = pos;
                r.rotation = Quaternion.Euler(0, 0, -16 * bend) * rotation;
                r.localScale = new Vector3(scale.x * (1 - .18f * bend), scale.y * (1 - bend), scale.z);
                Alpha(outside, (1 - bend) * 6);
            });
            block.SetFloat(ModeId, 3);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2 + .31f;
                block.SetVector(LineId, new Vector4(0, 0, Mathf.Cos(a), Mathf.Sin(a)));
                var chip = PicturePiece(t, sprite, origin, block);
                chip.sortingOrder = Fx.OrderFx + 1;
                float travel = distance * Random.Range(.80f, 1.18f);
                float fan = (i - 1.5f) * .24f;
                float spin = (i % 2 == 0 ? 1 : -1) * Random.Range(105f, 250f);
                // Turn about the wound, not the sprite's feet. Paper slows in air and flips edge on.
                Play(chip, duration, u =>
                {
                    float v = 1 - (1-u)*(1-u);
                    var q = Quaternion.Euler(0, 0, spin * u);
                    float curl = Mathf.Cos(u * Mathf.PI * 2);
                    float shrink = 1 - u * u;
                    var offset = (direction + across * fan) * (travel * v);
                    offset.y += distance * u * (.42f - .86f * u);
                    var pivot = impact + offset;
                    pivot.y = Mathf.Max(floor, pivot.y);
                    var r = chip.transform;
                    r.rotation = q * rotation;
                    r.localScale = new Vector3(scale.x, scale.y * curl, scale.z) * shrink;
                    r.position = pivot - r.TransformVector(centre);
                    Alpha(chip, shrink * 3);
                });
            }
            Gone(t.Fig);
            Scraps(point.x, point.y, BitsOf(t), hit.Small ? 3 : 9, hit.Angle, 18, distance * Design.PixelsPerUnit / duration * 1.6f);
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
