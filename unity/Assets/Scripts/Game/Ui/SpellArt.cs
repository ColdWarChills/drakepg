using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Drakepg
{
    // One cut-paper emblem from the reward card to the moving tile. Draw directly at the display size.
    internal static class SpellArt
    {
        static readonly Color Ink = Design.Hex(0x282030), Gold = Design.Hex(0xf5c463), Cream = Design.Hex(0xfff1c2);

        static VisualElement Canvas(VisualElement parent, float x, float y, float w, float h)
        {
            var e = Ui.Place(new VisualElement { pickingMode = PickingMode.Ignore }, x, y);
            Ui.Size(e,w,h);
            e.AddToClassList(FeltPass.Keep);
            parent.Add(e);
            return e;
        }

        public static VisualElement Volume(VisualElement parent, float x, float y, float h, BlockMove book, int level)
        {
            float w = h * BookCovers.Aspect;
            var cover = Canvas(parent,x,y,w,h);
            cover.name = "book " + book.Id;
            cover.pickingMode = PickingMode.Position;
            bool special = book.Pattern != null;
            bool master = !special && level == SpellProgress.MaxLevel;
            Color dye = Design.Hex(book.Dye ?? 0xd3a1ff);
            Color cloth = Color.Lerp(Ink, dye, special ? .3f : .45f);
            Color shade = Color.Lerp(Ink, cloth, .42f);
            cover.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                float k = w / 100;
                void Box(float a,float b,float width,float height,float r,Color fill)
                {
                    Felt.RoundRect(p,a*k,b*k,width*k,height*k,r*k);
                    p.fillColor = fill;
                    p.Fill();
                }
                Box(4,6,96,129,8,Design.Hex(0x211522,.34f));
                Box(1,2,97,131,7,Ink);
                Box(5,10,90,120,4,Gold);
                Box(7,11,86,117,3,Cream);
                Box(11,124,80,1,0,Design.Hex(0xcd9f6b));
                Box(0,0,99,123,6,Ink);
                Box(2,2,95,118,5,shade);
                Box(11,3,85,115,3,cloth);
                Box(5,4,2,112,1,Color.Lerp(cloth,Cream,.25f));
                Box(12,4,1.3f,112,0,shade);
                Box(16,7,76,106,2,master ? Gold : Color.Lerp(cloth,Gold,.64f));
                Box(18,9,72,102,1,cloth);
                for (int i=0;i<3;i++) Box(2,16+i*42,9,4,1,Gold);
                if (w >= 45)
                {
                    for (int i=0;i<4;i++)
                    {
                        float a = i%2 == 0 ? 17 : 91, b = i<2 ? 8 : 112;
                        float dx = i%2 == 0 ? 13 : -13, dy = i<2 ? 13 : -13;
                        p.BeginPath();
                        p.MoveTo(new Vector2(a*k,b*k));
                        p.LineTo(new Vector2((a+dx)*k,b*k));
                        p.LineTo(new Vector2(a*k,(b+dy)*k));
                        p.ClosePath();
                        p.fillColor = Gold;
                        p.Fill();
                    }
                }
                float cy = level > 0 && !special ? 52 : 60;
                Box(20,cy-34,68,68,34,master ? Cream : Gold);
                Box(22,cy-32,64,64,32,shade);
                Box(24,cy-30,60,60,30,dye);
                if (!special && w >= 64 && level > 0)
                    for (int i=0;i<SpellProgress.MaxLevel;i++)
                        Box(30+i*10,12,6,5,2,i < level ? Cream : shade);
            };
            float size = w * (w < 40 ? .75f : .61f);
            Emblem(cover,.54f*w-size/2,(level > 0 && !special ? .52f : .60f)*w-size/2,size,book);
            if (!special && level > 0 && w >= 43)
            {
                float font = Mathf.Clamp(w*.175f,11,23);
                float band = Mathf.Min(w*.94f,font*3.35f);
                var seal = Ui.Rect(cover,.54f*w-band/2,.987f*w-font*.68f,band,font*1.36f,
                    master ? Gold : shade, 4, 1.3f, Gold);
                Fonts.Bold(Ui.Text(seal,band/2-1,font*.68f-1,"Lv "+level,font,master ? Ink : Cream,true,.5f,.5f));
            }
            return cover;
        }

        public static VisualElement Emblem(VisualElement parent, float x, float y, float size, BlockMove book)
        {
            var e = Canvas(parent,x,y,size,size);
            e.generateVisualContent += ctx => Draw(ctx.painter2D,book.Id,size/100);
            return e;
        }

        public static void Shot(VisualElement parent, float x, float y, float size, int slot)
        {
            var e = Canvas(parent,x,y,size,size);
            e.generateVisualContent += ctx => Draw(ctx.painter2D,"bow" + slot,size/100);
        }

        static void Draw(Painter2D p, string id, float k)
        {
            Color fire = Design.Hex(0xe44621), aqua = Design.Hex(0x207c92), leaf = Design.Hex(0x3c8b49);
            Color ice = Design.Hex(0x65d5ff), red = Design.Hex(0xb72d41), violet = Design.Hex(0x684494);
            void Shape(Color fill, float line, params float[] xy)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(xy[0]*k,xy[1]*k));
                for (int i=2;i<xy.Length;i+=2) p.LineTo(new Vector2(xy[i]*k,xy[i+1]*k));
                p.ClosePath();
                p.fillColor = fill;
                p.Fill();
                if (line <= 0) return;
                p.lineWidth = line*k;
                p.strokeColor = Ink;
                p.lineJoin = LineJoin.Round;
                p.Stroke();
            }
            void Disk(float x,float y,float r,Color color)
            {
                Felt.RoundRect(p,(x-r)*k,(y-r)*k,2*r*k,2*r*k,r*k);
                p.fillColor = color;
                p.Fill();
            }
            void Star(float x,float y,float r,Color tint)
            {
                Shape(tint,0,x-r,y,x-r*.25f,y-r*.25f,x,y-r,x+r*.25f,y-r*.25f,
                    x+r,y,x+r*.25f,y+r*.25f,x,y+r,x-r*.25f,y+r*.25f);
            }
            void Blade(float x,float y,float dx,float dy,Color tint)
            {
                float a=-dy*.14f, b=dx*.14f;
                Shape(tint,5,x,y,x+dx*.32f+a,y+dy*.32f+b,x+dx,y+dy,x+dx*.32f-a,y+dy*.32f-b);
                Shape(Ink,0,x,y,x+dx,y+dy,x+dx*.32f-a,y+dy*.32f-b);
            }
            void Drop(float x,float y,float r,Color color)
            {
                Shape(color,5,x,y-r*1.5f,x+r*.83f,y-r*.05f,x+r*.8f,y+r*.5f,x+r*.45f,y+r*.86f,
                    x,y+r,x-r*.5f,y+r*.85f,x-r*.8f,y+r*.5f,x-r*.85f,y,x-r*.44f,y-r*.47f);
                Shape(Cream,0,x-r*.06f,y-r*.7f,x-r*.6f,y+r*.15f,x-r*.26f,y+r*.42f);
            }
            void Shield(Color color)
            {
                Shape(color,6,50,8,88,22,82,61,72,77,50,94,26,75,17,55,12,22);
                Shape(Cream,0,50,17,50,83,27,55,22,29);
                Shape(Ink,0,30,39,45,36,50,22,55,36,70,39,55,44,50,68,45,44);
            }
            switch(id)
            {
                case "bow1":
                    Disk(46,53,43,Ink); Disk(46,53,37,Cream);
                    Disk(46,53,28,red); Disk(46,53,19,Cream); Disk(46,53,11,red);
                    Shape(Gold,5,43,55,64,26,63,12,86,3,83,17,96,17,82,36,72,35);
                    break;
                case "bow2":
                    Shape(leaf,5,6,69,26,49,32,55,63,24,46,22,95,5,78,54,76,37,44,68,51,74,31,94,29,76,9,87,19,68);
                    Shape(Gold,0,29,67,85,14,71,35);
                    break;
                case "bow3":
                    Blade(45,90,-34,-54,aqua);
                    Blade(56,90,34,-54,aqua);
                    Blade(50,92,0,-87,Gold);
                    break;
                case "fire": case "firestorm":
                    Shape(fire,6,17,67,15,37,32,47,45,22,42,5,67,24,71,44,84,34,87,62,74,84,52,93,30,84);
                    Shape(Gold,0,33,63,45,69,55,37,71,64,62,83,44,85);
                    Star(53,72,15,Cream);
                    if (id=="firestorm") { Star(17,21,14,Ink); Star(83,18,11,Ink); }
                    break;
                case "wind": case "tidal_wave":
                    Shape(aqua,5,5,51,21,41,48,38,61,19,80,19,92,32,87,47,72,51,65,41,76,39,74,32,65,34,53,52,25,57);
                    Shape(Cream,5,10,68,42,61,78,56,94,57,79,64,68,77,47,85,54,70,28,74);
                    if (id=="tidal_wave") Drop(32,26,15,ice);
                    break;
                case "frost": case "icestorm":
                    for(int i=0;i<6;i++) Blade(50,50,44*Mathf.Cos(i*Mathf.PI/3+.52f),44*Mathf.Sin(i*Mathf.PI/3+.52f),Cream);
                    Shape(ice,5,50,23,68,50,50,77,32,50);
                    Star(50,50,14,Cream);
                    if (id=="icestorm") Star(79,20,14,Ink);
                    break;
                case "support": case "bandage":
                    if (id=="bandage") Shape(Cream,5,8,65,65,8,92,35,35,92);
                    else Shape(Cream,5,6,52,16,30,34,27,50,40,67,27,84,30,94,52,50,93);
                    Shape(id=="support"?red:leaf,4,42,29,58,29,58,44,73,44,73,59,58,59,58,74,42,74,42,59,27,59,27,44,42,44);
                    break;
                case "spark": case "thunderstorm":
                    Shape(Gold,6,52,6,84,6,58,40,85,40,25,94,40,58,14,58);
                    Shape(Cream,0,57,12,69,12,41,45,26,52);
                    Star(18,22,13,Ink); Star(82,73,11,Ink);
                    if (id=="thunderstorm") Star(60,77,12,Cream);
                    break;
                case "shadow_hex": case "trick": case "shadowstep":
                    Shape(violet,6,5,49,26,30,50,24,75,30,95,49,76,70,50,77,27,70);
                    Disk(50,50,21,Ink); Star(50,50,18,Cream);
                    if (id=="shadow_hex") { Star(50,12,11,Ink); Star(50,88,11,Ink); }
                    else Shape(Ink,0,11,84,80,9,91,16,22,92);
                    if (id=="shadowstep") Star(23,20,15,Gold);
                    break;
                case "sunburst":
                    for(int i=0;i<8;i++) Blade(50,50,45*Mathf.Cos(i*Mathf.PI/4),45*Mathf.Sin(i*Mathf.PI/4),fire);
                    Disk(50,50,24,Ink); Disk(50,50,18,Gold); Star(50,50,16,Cream);
                    break;
                case "guard": Shield(aqua); break;
                case "iron_skin":
                    Shape(Ink,3,7,42,19,19,38,11,50,24,62,11,81,19,93,42,77,52,74,86,26,86,23,52);
                    Shape(Cream,0,15,39,25,24,41,32,48,56,23,44);
                    Shape(Gold,0,85,39,75,24,59,32,52,56,77,44);
                    Shape(Gold,0,32,53,50,64,68,53,65,77,35,77);
                    break;
                case "bash": Shield(violet); Shape(Ink,2,51,42,76,42,76,30,98,51,76,70,76,58,51,58); break;
                case "rally": case "shout":
                    Shape(Gold,6,26,90,14,84,28,14,39,17);
                    Shape(id=="rally"?leaf:red,5,33,13,60,21,89,13,76,37,86,59,58,66,26,56);
                    Star(52,39,18,Cream);
                    if(id=="shout") Shape(Ink,1,42,71,87,68,55,91);
                    break;
                case "strike": case "assassinate": case "breaker": case "ambush":
                    Blade(27,71,62,-62,id=="assassinate" ? violet : Cream);
                    Shape(Gold,5,4,86,22,66,11,52,19,44,56,80,47,88,33,77,14,96);
                    if(id=="assassinate" || id=="ambush") Drop(74,70,15,id=="ambush"?leaf:red);
                    else Star(25,24,17,Ink);
                    if (id=="breaker") Star(80,76,17,fire);
                    break;
                case "sunder": case "warbreaker": case "earthshaker":
                    Shield(id=="sunder"?fire:Gold);
                    Shape(Ink,3,60,3,32,51,50,53,34,97,70,44,51,45);
                    if (id!="sunder") Star(75,58,19,id=="earthshaker"?aqua:Cream);
                    break;
                case "rend": case "cut":
                    Blade(11,80,64,-68,red);
                    Blade(33,91,58,-59,Cream);
                    if (id=="rend") Blade(58,94,37,-37,red);
                    else Blade(20,15,60,65,Cream);
                    break;
                case "knives":
                    Blade(49,87,-36,-60,Cream); Blade(50,87,3,-80,Cream); Blade(51,87,39,-56,ice);
                    Disk(50,79,9,Ink); Disk(50,79,5,Gold);
                    break;
                case "poison": case "hemorrhage":
                    Drop(46,57,33,id=="poison"?leaf:red);
                    if(id=="poison") { Disk(79,22,10,Ink); Disk(79,22,6,Cream); Disk(17,29,5,Ink); }
                    else Blade(19,81,73,-46,Cream);
                    break;
                case "expose": case "death_mark":
                    Disk(50,50,37,Ink); Disk(50,50,29,Cream); Disk(50,50,21,Ink); Disk(50,50,13,red);
                    for (int i=0;i<4;i++) Blade(50+22*Mathf.Cos(i*Mathf.PI/2),50+22*Mathf.Sin(i*Mathf.PI/2),
                        23*Mathf.Cos(i*Mathf.PI/2),23*Mathf.Sin(i*Mathf.PI/2),id=="expose"?Gold:red);
                    break;
                case "sand_toss":
                    Shape(Gold,6,7,67,35,46,87,37,54,54,91,59,47,65,68,84,34,77);
                    Disk(39,26,9,Ink); Disk(68,16,6,Ink); Disk(19,47,5,Ink);
                    break;
                case "meteor":
                    Shape(fire,5,8,53,79,8,70,29,94,21,48,92);
                    Disk(35,63,29,Ink); Disk(35,63,23,fire); Star(35,63,19,Gold);
                    break;
            }
        }
    }
}
