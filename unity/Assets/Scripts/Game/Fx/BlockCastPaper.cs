using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    internal sealed partial class BlockEffects
    {
        // Count the run at the hand before the monster's own impact. No extra projectiles, hits,
        // pauses or shake. A second press can start before the first paper has finished folding.
        readonly Stack<Shapes> castPaper = new Stack<Shapes>();
        int press;
        float cueUntil;

        void CastPaper(string id, int count)
        {
            if (!Printed || BlockLooks.NoFx) return;
            var book = BlockBooks.Find(f.Hero.Data.ClassId, id);
            if (book == null || book.Pattern != null) return;
            int ownPress = ++press;
            int level = f.Battle.Spells?.LevelOf(id) ?? 1;
            bool rise = id == "support" || id == "bandage" || id == "shout" || id == "rally";
            bool hold = id == "guard" || id == "iron_skin" || id == "trick";
            bool low = id == "bash" || id == "sand_toss";
            Vector2 Anchor()
            {
                if (rise || hold) return new Vector2(HeroAt, chest);
                if (low) return new Vector2(HeroAt + 70, Ground - 62);
                // The staff sweeps down during a cast. Follow its tip, even on a short repeated press.
                return Ends(out _, out var tip) ? tip : HandNow();
            }

            Shapes sheet = castPaper.Count == 0 ? null : castPaper.Pop();
            if (sheet == null) sheet = Shapes.Create(world,0,0,Fx.OrderFx + 5,"Spell folds");
            else sheet.gameObject.SetActive(true);
            var tint = Design.Hex(book.Dye ?? 0xe9c069);
            var dark = Color.Lerp(tint, Design.Hex(0x291332), .55f);
            var light = Color.Lerp(tint, Design.Hex(0xfff9dc), .53f);
            var glint = Design.Hex(0xffdc77);
            float duration = .21f + .065f * count;
            void Draw(float u)
            {
                if (sheet == null) return;
                // An older fold never follows the next attack across the hero's face.
                if (ownPress != press) { sheet.Alpha = 0; return; }
                var origin = Anchor();
                sheet.SetPosition(origin.x,origin.y);
                sheet.Clear();
                sheet.Alpha = Mathf.Clamp01((1 - u) * 3);
                float close = Mathf.Clamp01((u - .55f) / .45f);
                // A pair answers in two beats. On three the centre thrusts, then both wings open.
                for (int i = 0; i < count; i++)
                {
                    float arm = i - (count - 1) * .5f;
                    float delay = count == 2 ? i * .17f : Mathf.Abs(arm) * .105f;
                    if (u < delay) continue;
                    float fan = 1 - Mathf.Pow(1 - Mathf.Min(1, (u - delay) * 3.3f), 3);
                    float width = (.42f + .58f * fan) * (1 - close * .9f);
                    float angle = rise ? -90 : low ? -9 : hold ? 0 : -14;
                    angle += arm * (count == 2 ? 52 : 37) * (.44f + fan * .56f);
                    if (id == "strike" || id == "rend") angle += -22 + 76 * u;
                    if (id == "wind" || id == "trick") angle += 95 * (u - .55f);
                    if (id == "cut") angle += (i % 2 == 0 ? 1 : -1) * (50 - 81 * u);
                    float a = angle * Mathf.Deg2Rad;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var side = new Vector2(-d.y, d.x);
                    float length = (38 + count * 14) * (.38f + .68f * fan) * (1 - .16f * Mathf.Abs(arm));
                    var basePt = d * (hold ? 70 + 17 * u : rise ? 72 + 33 * u : 4 + 56 * u * u);
                    if (low) basePt.y -= Mathf.Max(0,arm) * 20;
                    if (id == "poison" || id == "sand_toss") basePt.y += 110 * u * (u - .76f);
                    Vector2 At(float x, float y) => basePt + length * (x * d + width * y * side);

                    // Each piece has a shaded back, a lit face and a crease. At high levels the back
                    // opens into a second plane with an inset edge. Only mastery has the gold spine.
                    void Fold(Vector2 start, Vector2 end, float breadth, float pivot = .38f)
                    {
                        Vector2 axis = end - start;
                        var normal = new Vector2(-axis.y,axis.x).normalized * (length * breadth * width);
                        var bend = start + axis * pivot;
                        var l = bend - normal;
                        var r = bend + normal * .78f;
                        sheet.Tri(dark,start.x,start.y,end.x,end.y,r.x,r.y);
                        sheet.Tri(tint,start.x,start.y,l.x,l.y,end.x,end.y);
                        if (level >= 2) sheet.Line(light,1.8f,start.x,start.y,end.x,end.y);
                        if (level >= 3)
                        {
                            var flap = bend + normal * (1 + .59f * fan - close * .75f);
                            sheet.Tri(light,r.x,r.y,end.x,end.y,flap.x,flap.y);
                            sheet.Tri(tint,start.x,start.y,r.x,r.y,flap.x,flap.y);
                        }
                        if (level >= 4) sheet.Line(light,2,l.x,l.y,end.x,end.y);
                        if (level >= 5)
                        {
                            var seam = start + axis * fan;
                            sheet.Line(glint,3,start.x,start.y,seam.x,seam.y);
                            var tip = end + axis * (.18f * fan);
                            var h = normal * .37f;
                            sheet.Tri(glint,tip.x,tip.y,end.x+h.x,end.y+h.y,end.x-h.x,end.y-h.y);
                        }
                    }
                    void Blade(float breadth = .19f) => Fold(At(0,0),At(1,0),breadth);
                    void Chevron(float x, float w)
                    {
                        Fold(At(x,-w),At(x+.39f,0),.095f);
                        Fold(At(x,w),At(x+.39f,0),.095f);
                    }
                    switch (id)
                    {
                        case "fire": // forked flame
                            Fold(At(.02f,.06f),At(.72f,-.27f + .12f*Mathf.Sin(10*u)),.15f);
                            Fold(At(.02f,.06f),At(1.13f,.06f),.2f,.55f);
                            break;
                        case "wind":
                            Fold(At(0,0),At(.63f,-.23f),.12f);
                            Fold(At(.42f,-.23f),At(1.16f,.12f),.15f);
                            break;
                        case "frost":
                            Blade(.13f);
                            Fold(At(.25f,0),At(.66f,-.32f),.08f);
                            Fold(At(.25f,0),At(.66f,.32f),.08f);
                            break;
                        case "support": // petals opening upwards
                            Fold(At(0,0),At(.75f,-.34f),.16f);
                            Fold(At(0,0),At(.75f,.34f),.16f);
                            Blade(.16f);
                            break;
                        case "spark":
                            Fold(At(0,-.2f),At(.56f,.08f),.14f);
                            Fold(At(.56f,.08f),At(.44f,-.18f),.085f);
                            Fold(At(.44f,-.18f),At(1.19f,.19f),.12f);
                            break;
                        case "shadow_hex": // a closing eye
                            float eye = .28f * (1 - close);
                            Fold(At(0,0),At(.5f,-eye),.09f);
                            Fold(At(.5f,-eye),At(1,0),.09f);
                            Fold(At(0,0),At(.5f,eye),.09f);
                            Fold(At(.5f,eye),At(1,0),.09f);
                            Fold(At(.5f,-eye),At(.5f,eye),.085f);
                            break;
                        case "sunburst":
                            for (int j=0;j<6;j++)
                            {
                                float ray = j * Mathf.PI/3 + u;
                                Fold(At(.52f,0),At(.52f+.53f*Mathf.Cos(ray),.42f*Mathf.Sin(ray)),.105f);
                            }
                            break;
                        case "strike": Fold(At(.08f,.18f),At(1.22f,-.12f),.145f,.62f); break;
                        case "guard": Fold(At(.26f,-.48f),At(.26f,.48f),.34f,.5f); break;
                        case "shout": Chevron(.04f,.3f); Chevron(.54f,.42f); break;
                        case "sunder": Fold(At(0,-.2f),At(1,.16f),.2f); Fold(At(.37f,-.35f),At(.42f,.39f),.11f); break;
                        case "bash": Chevron(.2f,.39f); Fold(At(-.2f,0),At(.57f,0),.15f); break;
                        case "rend":
                            for (int j=-1;j<=1;j++) Fold(At(.08f,j*.17f),At(1-.17f*Mathf.Abs(j),j*.25f),.08f);
                            break;
                        case "iron_skin": // scales
                            Fold(At(0,-.26f),At(.58f,-.26f),.18f);
                            Fold(At(0,.26f),At(.58f,.26f),.18f);
                            Fold(At(.2f,0),At(.87f,0),.24f);
                            break;
                        case "rally": Blade(.1f); Fold(At(.27f,-.03f),At(.73f,-.44f),.17f); break;
                        case "poison": Fold(At(0,0),At(.84f,0),.29f,.71f); break;
                        case "cut": Fold(At(0,-.27f),At(1,.29f),.105f); Fold(At(.12f,.29f),At(.88f,-.26f),.105f); break;
                        case "trick": Chevron(.3f,.39f); Fold(At(.69f,0),At(.15f,.03f),.09f); break;
                        case "bandage": Fold(At(0,-.25f),At(.9f,.23f),.185f); Fold(At(.2f,.28f),At(.69f,-.34f),.16f); break;
                        case "knives": Blade(.115f); Fold(At(.23f,-.22f),At(.23f,.22f),.065f); break;
                        case "expose": Chevron(.04f,.37f); Fold(At(.59f,-.27f),At(.59f,.27f),.11f); break;
                        case "hemorrhage": Fold(At(.04f,.26f),At(.88f,-.18f),.18f,.69f); Fold(At(.5f,.14f),At(.94f,.27f),.09f); break;
                        case "assassinate": Blade(.085f); Fold(At(.26f,-.18f),At(.94f,0),.08f); Fold(At(.26f,.18f),At(.94f,0),.08f); break;
                        case "sand_toss":
                            for (int j=0;j<3;j++) Fold(At(j*.34f,.13f-j*.12f),At(.26f+j*.34f,.1f-j*.12f),.098f);
                            break;
                    }
                }
            }
            Draw(0);
            Anim.Float(0,1,duration,Draw,Ease.Linear).OnComplete(() =>
            {
                if (sheet == null) return;
                sheet.gameObject.SetActive(false);
                castPaper.Push(sheet);
            });
        }

        void TechniqueStatus(Foe t, BattleEvent e)
        {
            if (BlockLooks.NoFx) return;
            var at = new Vector2(t.X - FoeWidth(t) * .12f, t.Aim);
            switch (e.Status)
            {
                case "bleed": BleedRibbons(t, e, at); break;
                case "poison": DartPoison(t); break;
                case "marked": MarkSign(t, e); break;
                case "expose": ExposeFlare(t); break;
                case "shock":
                    Zap(at + new Vector2(-24,17), at + new Vector2(18,-22), .6f, .18f, Fx.OrderFx + 3);
                    break;
            }
        }

        // At most one short cue by the caster, even when a combo changes the whole line at once.
        void ShowTechnique(BattleEvent e)
        {
            if (BlockLooks.NoFx || cueUntil > f.Real) return;
            cueUntil = (float)f.Real + .55f;
            var book = BlockBooks.Find(f.Hero.Data.ClassId,e.MoveId);
            if (book == null) return;
            FloatAt(HeroAt + 150, chest - 116, e.Move, Design.Hex(book.Dye ?? 0xffdc77), 23, book.Name, jitterX:0);
        }
    }
}
