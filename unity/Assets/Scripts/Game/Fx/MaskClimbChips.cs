using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Glyph = Drakepg.ClimbGlyphs.Glyph;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // A fight that reads at a glance (2026-12-21). A monster's statuses are small round paper chips beside its health bar,
    // one ink glyph each (flame, skull, snowflake, ice, thorn sprig, charge) with a count where there is one; only the
    // timing calls (NOW!, SMASH) stay words. The aim ring and the crest sight are brush strokes in ink, not hairlines. The
    // hero turns to the monster he hits and leans into each cast. A single on armour glances off the plates. Drawing only.
    public sealed partial class MaskClimbScreen
    {
        const float ChipSize = 26, ChipGap = 3;
        // Six: charge, ice or snow, flame, skull, thorns and the armour's joined pair can all show at once.
        const int ChipCap = 6;

        sealed class Chips
        {
            public VisualElement Row;
            public readonly VisualElement[] Chip = new VisualElement[ChipCap], Rim = new VisualElement[ChipCap], Mark = new VisualElement[ChipCap];
            public readonly Label[] Count = new Label[ChipCap];
            public int Shown, ChargeAt = -1;
            public bool Left;
        }

        /// <summary>A pool of chips under the monster's bar, made with the monster and hidden until a status shows.</summary>
        static Chips MakeChips(VisualElement bar)
        {
            var c = new Chips();
            var row = c.Row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.position = Position.Absolute;
            row.style.left = 98;
            row.style.top = 6-ChipSize*.5f;
            row.style.display = DisplayStyle.None;
            bar.Add(row);
            for (int i = 0; i < ChipCap; i++)
            {
                var chip = c.Chip[i] = Image(row,ClimbGlyphs.Disc,i*(ChipSize+ChipGap),0,ChipSize);
                chip.usageHints = UsageHints.DynamicTransform;
                c.Rim[i] = Image(chip,ClimbGlyphs.Rim,0,0,ChipSize);
                c.Mark[i] = Image(chip,ClimbGlyphs.Of(Glyph.Flame),3,3,ChipSize-6);
                // The count (thorns 4, curses 2): big dark figures on the chip's cream face, the glyph moved up and left
                // to make room (2026-12-21).
                var n = c.Count[i] = Ui.Text(chip,ChipSize-7,ChipSize-8,"",16,Tone0Ink,true,.5f,.5f);
                Fonts.Heavy(n);
                n.style.unityTextOutlineWidth = .2f;
                n.pickingMode = PickingMode.Ignore;
                chip.style.display = DisplayStyle.None;
            }
            return c;
        }

        static readonly Color Tone0Ink = Design.Hex(0x2b1a0c);

        static VisualElement Image(VisualElement parent,Texture2D tex,float x,float y,float size,float height = -1)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            e.style.left = x;
            e.style.top = y;
            e.style.width = size;
            e.style.height = height > 0 ? height : size;
            e.style.backgroundImage = new StyleBackground(tex);
            parent.Add(e);
            return e;
        }

        // The status's colour: on paper a deep ink of it (light colours vanish on cream), on the dark stage a light one.
        static Color GlyphTint(Glyph g,bool paper,bool hot) => Design.Hex(g switch
        {
            Glyph.Flame => paper ? 0xc8461a : 0xff8a3a,
            Glyph.Skull => paper ? 0x5e3aa8 : 0xc6b0ff,
            Glyph.Snow => paper ? 0x2f78b8 : 0xbfe8ff,
            Glyph.Ice => paper ? 0x1c5aa0 : 0x9fe8ff,
            Glyph.Thorn => paper ? 0x2f7a2a : 0x8ade5e,
            Glyph.Pair => paper ? 0x146f60 : 0x8fe3c8,
            Glyph.Bolt => paper ? 0xa87400 : 0xffd84a,
            _ => hot ? (paper ? 0xd07a00 : 0xffd35a) : (paper ? 0xa8461a : 0xf79641)
        });

        /// <summary>The words over the bar (only NOW! and SMASH now) and the chips beside it; rebuilt only when what they
        /// say changes.</summary>
        void StatusWords(Foe e,Actor a,bool charge)
        {
            bool paper = PaperLook;
            int thorns = Mathf.Min(e.Thorns,ThornCap), curses = Mathf.Min(e.Curses,9);
            // The bosses' moves (MaskClimbBoss.cs): the Thornheart backing off or charging wants a triple; the Stormcoil
            // with its heavy standing is hasted; the Frostbinder casting at the row.
            var boss = BossChip(e);
            if (boss == 1 && e.Rushing) charge = !e.Aimed;
            int key = (charge ? (e.InReach ? 1 : 2) : e.AtCrest ? 3 : 0) | (e.Burn > 0 ? 8 : 0) | (e.Cursed ? 16 : 0) |
                (e.Chill > 0 ? 32 : 0) | (e.Stun > 0 ? 64 : 0) | (thorns << 7) | (curses << 11) | (paper ? 1 << 15 : 0) |
                (e.Armored ? 1 << 16 : 0) | (boss << 17);
            var c = a.Chip;
            if (a.StatusKey != key)
            {
                a.StatusKey = key;
                a.Status.text = key%8 == 1 ? "NOW!" : key%8 == 3 ? "SMASH" : "";
                int n = 0;
                c.ChargeAt = -1;
                void Put(Glyph g,int count,bool hot)
                {
                    if (n >= ChipCap) return;
                    c.Mark[n].style.backgroundImage = new StyleBackground(ClimbGlyphs.Of(g));
                    c.Mark[n].style.unityBackgroundImageTintColor = GlyphTint(g,paper,hot);
                    c.Chip[n].style.unityBackgroundImageTintColor = paper ? PaperCream : Design.Hex(0x10232b,.92f);
                    c.Rim[n].style.unityBackgroundImageTintColor = paper ? Tone.Ink : Design.Hex(0xffefd0,.85f);
                    // The frozen mark fills the chip; the others sit inside it; with a count, the glyph is smaller, up and
                    // left, and the count fills the bottom right.
                    bool counted = count > 0;
                    float inset = g == Glyph.Ice ? 1.5f : 3f;
                    float size = counted ? ChipSize*.56f : ChipSize-2*inset;
                    c.Mark[n].style.left = c.Mark[n].style.top = counted ? 2.5f : inset;
                    c.Mark[n].style.width = c.Mark[n].style.height = size;
                    c.Count[n].text = counted ? count.ToString() : "";
                    // Dark on light: the climb's ink on the cream chip; on the dark stage cream on its dark chip.
                    c.Count[n].style.color = paper ? Tone.Ink : Cream;
                    c.Count[n].style.unityTextOutlineColor = paper ? PaperCream : Ink;
                    c.Chip[n].style.display = DisplayStyle.Flex;
                    c.Chip[n].style.scale = new Scale(Vector3.one);
                    n++;
                }
                // The Thornheart's charge: three joined blocks, beating gold in reach (only a triple turns it).
                if (boss == 1) { c.ChargeAt = n; Put(Glyph.Triple,0,e.InReach); }
                else if (charge) { c.ChargeAt = n; Put(Glyph.Charge,0,e.InReach); }
                if (boss == 2) { c.ChargeAt = n; Put(Glyph.Bolt,0,true); }
                if (boss == 3) { c.ChargeAt = n; Put(Glyph.Snow,0,false); }
                // Armour: two blocks joined as one, so "a single will not do" is on screen with no words.
                if (e.Armored) Put(Glyph.Pair,0,false);
                if (e.Stun > 0) Put(Glyph.Ice,0,false);
                else if (e.Chill > 0) Put(Glyph.Snow,0,false);
                if (e.Burn > 0) Put(Glyph.Flame,0,false);
                if (e.Cursed) Put(Glyph.Skull,curses > 1 ? curses : 0,false);
                if (thorns > 0) Put(Glyph.Thorn,thorns,false);
                for (int i = n; i < ChipCap; i++) c.Chip[i].style.display = DisplayStyle.None;
                c.Shown = n;
                c.Row.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (c.Shown == 0) return;
            // Beside the bar on the right; on the left near the screen's right edge.
            bool left = a.MeterX+98+c.Shown*(ChipSize+ChipGap) > 1268;
            if (left != c.Left)
            {
                c.Left = left;
                c.Row.style.left = left ? -4-c.Shown*(ChipSize+ChipGap) : 98;
            }
            // A charge in reach: its chip beats in gold.
            if (c.ChargeAt >= 0)
            {
                bool beating = e.InReach || (e.Boss && (Run.Cue > 0 || (e.Pulling && Run.Move == BossMove.Charge)));
                float beat = beating ? 1+.18f*Mathf.Abs(Mathf.Sin(maskClock*12)) : 1;
                c.Chip[c.ChargeAt].style.scale = new Scale(new Vector3(beat,beat,1));
            }
        }

        // --- Brush rings: the aim on a mask, the sight on a monster in the air ---

        sealed class BrushRing
        {
            public Transform Root;
            public SpriteRenderer Thin, Bold;
        }

        BrushRing aimBrush, sightBrush;

        BrushRing MakeBrush(string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(World,false);
            var b = new BrushRing { Root = root };
            b.Thin = BrushPart(root,ClimbGlyphs.RingThin);
            b.Bold = BrushPart(root,ClimbGlyphs.RingBold);
            root.gameObject.SetActive(false);
            return b;
        }

        static SpriteRenderer BrushPart(Transform root,Sprite sprite)
        {
            var go = new GameObject("brush");
            go.transform.SetParent(root,false);
            go.transform.localRotation = Quaternion.Euler(0,0,Random.Range(0,360f));
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sharedMaterial = Fx.AlphaMaterial;
            Fx.BindTexture(r);
            r.color = Color.clear;
            return r;
        }

        /// <summary>Place a ring: centre and diameter in stage px; `heavy` 0 a light stroke, 1 the heavy one.</summary>
        static void PlaceBrush(BrushRing b,Vector2 at,float diameter,Color ink,float alpha,float heavy,int order,float spin)
        {
            if (!b.Root.gameObject.activeSelf) b.Root.gameObject.SetActive(true);
            b.Root.position = Design.World(at.x,at.y);
            // The ring's picture is 256 texels at 100 a unit; its stroke circle is .8 of the picture.
            float k = diameter/(.8f*b.Thin.sprite.bounds.size.x*Design.PixelsPerUnit);
            b.Root.localScale = new Vector3(k,k,1);
            b.Root.localRotation = Quaternion.Euler(0,0,spin);
            b.Thin.color = new Color(ink.r,ink.g,ink.b,alpha*(1-heavy));
            b.Bold.color = new Color(ink.r,ink.g,ink.b,alpha*heavy);
            b.Thin.sortingOrder = order;
            b.Bold.sortingOrder = order+1;
        }

        // --- Who aims at what: a thin curved ink-red stroke from the winding monster to the ring on its mask ---

        /// <summary>A brush-thin curve on the HUD from A (the monster) to B (the ring's rim), bowed up through C; thin at
        /// the monster, a little heavier at the ring. Made once; redrawn only while it shows.</summary>
        sealed class AimStroke : VisualElement
        {
            public Vector2 A, B, C;
            public Color Ink;
            public float Weight = 1;

            public AimStroke()
            {
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = style.top = 0;
                style.width = 1280;
                style.height = 720;
                generateVisualContent += Draw;
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                p.lineCap = LineCap.Round;
                p.lineJoin = LineJoin.Round;
                const int N = 14;
                Vector2 At(float t) => (1-t)*(1-t)*A+2*(1-t)*t*C+t*t*B;
                var from = At(0);
                for (int i = 1; i <= N; i++)
                {
                    float t = i/(float)N;
                    var to = At(t);
                    // Pressed on toward the ring, light where it leaves the monster, a slight wobble like a hand.
                    p.lineWidth = Weight*Mathf.Lerp(1.3f,3.4f,t*t)*(1+.12f*Mathf.Sin(t*17));
                    var c = Ink;
                    c.a *= Mathf.Lerp(.45f,1,t);
                    p.strokeColor = c;
                    p.BeginPath();
                    p.MoveTo(from);
                    p.LineTo(to);
                    p.Stroke();
                    from = to;
                }
            }
        }

        AimStroke aimStroke;

        AimStroke MakeAimStroke()
        {
            var s = new AimStroke();
            bars.Add(s);
            s.style.display = DisplayStyle.None;
            return s;
        }

        /// <summary>The stroke from a winding monster to the ring on the mask it goes for; gone while it charges (the lane
        /// shows that) and when the swing lands or is stopped (the ring goes then too).</summary>
        void AimStrokeStep(Foe e,FrontMask m,float diameter,Color ink,float alpha)
        {
            if (aimStroke == null) return;
            Actor a = null;
            bool on = e != null && m != null && !e.Rushing && e.SwingProgress > 0 && e.Visible && actors.TryGetValue(e,out a);
            if (!on)
            {
                if (aimStroke.style.display != DisplayStyle.None) aimStroke.style.display = DisplayStyle.None;
                return;
            }
            var f = a.Fig;
            var feet = FeetOf(e);
            var chest = new Vector2(feet.x,feet.y-f.TopY*.58f-e.Height);
            var ring = m.At;
            var way = chest-ring;
            if (way.sqrMagnitude < 1) { aimStroke.style.display = DisplayStyle.None; return; }
            way.Normalize();
            float half = f.DrawnWidth*Mathf.Abs(f.transform.localScale.x)*.28f;
            var from = Hud(chest-way*half);
            var to = Hud(ring+way*diameter*.5f);
            var mid = (from+to)*.5f;
            var along = to-from;
            var bow = new Vector2(-along.y,along.x)*.22f;
            if (bow.y > 0) bow = -bow;
            aimStroke.A = from;
            aimStroke.B = to;
            aimStroke.C = mid+bow;
            aimStroke.Ink = new Color(ink.r,ink.g,ink.b,alpha);
            aimStroke.Weight = Mathf.Lerp(.85f,1.25f,aimU);
            if (aimStroke.style.display != DisplayStyle.Flex) aimStroke.style.display = DisplayStyle.Flex;
            aimStroke.MarkDirtyRepaint();
        }

        static void HideBrush(BrushRing b)
        {
            if (b != null && b.Root.gameObject.activeSelf) b.Root.gameObject.SetActive(false);
        }

        /// <summary>The aim: a brush ring closing on the mask a monster goes for, heavier and darker as the hit comes.</summary>
        void AimRing()
        {
            var e = Run.Attacker;
            bool on = e != null && Run.State == Phase.Fighting && !e.Aimed && e.Target >= 0 && !Run.Broken(e.Target) &&
                (e.Rushing || e.SwingProgress > 0) && masks[e.Target] != null;
            aimed = on ? e.Target : -1;
            if (!on) { aimU = 0; HideBrush(aimBrush); AimStrokeStep(null,null,0,default,0); return; }
            aimU = Mathf.Clamp01(e.Rushing ? e.Stride : e.SwingProgress/Windup);
            var m = masks[aimed];
            float d = MaskSide*Mathf.Lerp(2.1f,1.22f,aimU*aimU);
            float late = Mathf.Clamp01((aimU-.75f)/.25f);
            float beat = .5f+.5f*Mathf.Sin(maskClock*26);
            var ink = PaperLook ? Design.Hex(0xa8241a) : AimRed;
            int slot = SlotOf(aimed);
            PlaceBrush(aimBrush,m.At,d*(1+.04f*late*beat),ink,.75f+.25f*aimU,Mathf.SmoothStep(.1f,.7f,aimU),
                view.MaskOrder(Mathf.Max(0,slot))+9,-maskClock*40);
            AimStrokeStep(e,m,d,ink,.55f+.4f*aimU);
        }

        // --- The hero: he turns to what he hits and leans into each cast ---

        int heroTurn;
        Spring heroLift;
        /// <summary>The lead monster as the cast was played, before the rules resolved it (set in Play).</summary>
        Foe castAt;

        /// <summary>A cast: face the monster it goes for (the other views; the side view always faces right) and thrust
        /// toward it, a little for a single, more for a pair, most for a triple; back in about a quarter second.</summary>
        void HeroCast(int size)
        {
            if (hero == null) return;
            // The monster the shot went for, even when it just killed it; else the lead now; else the nearest.
            Foe target = castAt != null && castAt.Visible ? castAt : Run.Attacker;
            castAt = null;
            if (target == null || !target.Visible)
            {
                float best = float.MaxValue;
                foreach (var e in Run.Pack) if (e.Visible && e.Hp > 0 && e.X < best) { best = e.X; target = e; }
            }
            var home = view.Hero;
            var to = target != null ? FloorOf(target)-new Vector2(0,60) : home+view.Out(Front,default)*100;
            var way = to-(home-new Vector2(0,110));
            way = way.sqrMagnitude > 1 ? way.normalized : Vector2.right;
            if (!SideView && target != null)
            {
                float dx = FloorOf(target).x-home.x;
                int want = dx > 30 ? 1 : dx < -30 ? -1 : hero.Facing;
                if (want != hero.Facing) TurnHero(want);
            }
            int k = Mathf.Clamp(size,1,3);
            float push = k == 1 ? 330 : k == 2 ? 520 : 760;
            lean.Speed += way.x*push;
            heroLift.Speed += way.y*push*.45f+(k-1)*40;
            hero.Bend?.Pose(k == 1 ? 5 : k == 2 ? 8 : 12,k == 1 ? .05f : k == 2 ? .1f : .16f,.06f);
        }

        /// <summary>A paper cut-out's turn: its width folds through nothing to the other side, never a wait.</summary>
        void TurnHero(int to)
        {
            int id = ++heroTurn;
            var t = hero.transform;
            float sx = Mathf.Abs(t.localScale.x);
            hero.Facing = to;
            Anim.Float(0,1,.09f,u =>
            {
                if (hero == null || id != heroTurn) return;
                var s = t.localScale;
                t.localScale = new Vector3(sx*-to*Mathf.Cos(u*Mathf.PI),s.y,1);
            },Ease.Linear).OnComplete(() =>
            {
                if (hero == null || id != heroTurn) return;
                hero.SetFacing(to);
            });
        }

        /// <summary>A switched view starts him facing right, as it always did.</summary>
        void ResetHeroTurn()
        {
            if (hero == null) return;
            heroTurn++;
            hero.SetFacing(1);
            lean = default;
            heroLift = default;
        }

        /// <summary>For the driver: where the hero's feet are, the way he faces and his width's sign now.</summary>
        public string HeroNow => hero == null ? "" :
            $"{hero.Feet.x:0},{hero.Feet.y:0} face {hero.Facing} sx {hero.transform.localScale.x:0.00} lean {(hero.Bend != null ? hero.Bend.Lean : -1):0}";

        /// <summary>For the driver: which side of the hero the leader stands on (-1 left, 1 right, 0 none).</summary>
        public int AttackerSide
        {
            get
            {
                var e = Run.Attacker;
                if (e == null || !e.Visible || view == null) return 0;
                return FloorOf(e).x < view.Hero.x ? -1 : 1;
            }
        }

        // --- A single on armour: the shot glances off ---

        /// <summary>The shot's own body flies off the plate, up and back the way it came, spinning, and fades.</summary>
        void Ricochet(Vector2 at,int kind,bool soul)
        {
            var root = new GameObject("glance").transform;
            root.SetParent(World,false);
            long tint = soul ? 0xb89cff : ShotTint(kind);
            Glow(root,Fx.Tex.Streak,-40,0,tint,.75f,110,16,Fx.OrderFx+1);
            if (soul || kind == Dead)
            {
                Piece(root,"crescent",0x7d45f0,0,0,.8f,1.1f,3);
                Piece(root,"crescent_core",0xd8c4ff,0,0,.8f,1.1f,4);
            }
            else if (kind == Bow) Piece(root,"ranger_arrow",0xffffff,0,0,.95f,.95f,4);
            else if (kind == Fire)
            {
                Piece(root,"lens",0xb8201c,-12,0,1.3f,1.9f,3);
                Piece(root,"lens",0xffd45a,-4,0,.8f,1f,4);
            }
            else NewShotPiece(root,kind);
            float scale = soul ? .55f : .8f;
            root.localScale = new Vector3(scale,scale,1);
            // Back along the way it came, turned up off the plate.
            var back = -hitOut;
            var a = Turn2(back,55);
            var b = Turn2(back,-55);
            var dir = a.y < b.y ? a : b;
            float speed = soul ? 520 : 780, spin = (dir.x >= 0 ? -1 : 1)*(soul ? 700 : 1100);
            float start = Mathf.Atan2(-dir.y,dir.x)*Mathf.Rad2Deg;
            Anim.Float(0,1,.36f,u =>
            {
                if (root == null) return;
                float t = .36f*u;
                var p = at+dir*speed*t+new Vector2(0,900*t*t);
                root.position = Design.World(p.x,p.y);
                root.localRotation = Quaternion.Euler(0,0,start+spin*t);
                float s = scale*(1-.35f*u);
                root.localScale = new Vector3(s,s,1);
                float fade = u < .55f ? 1 : 1-(u-.55f)/.45f;
                foreach (var r in root.GetComponentsInChildren<SpriteRenderer>())
                {
                    var c = r.color;
                    c.a = Mathf.Min(c.a,fade);
                    r.color = c;
                }
            },Ease.Linear).OnComplete(() => { if (root != null) Object.Destroy(root.gameObject); });
            // A white clink where it struck.
            var star = Piece(World,"star4",0xffffff,0,0,.4f,.4f,9);
            star.position = Design.World(at.x,at.y);
            var sr = star.GetComponent<SpriteRenderer>();
            if (PaperLook) sr.color = Design.Hex(0xfffbea);
            Anim.Float(0,1,.2f,u =>
            {
                if (star == null) return;
                float k0 = Mathf.Lerp(.5f,1.5f,1-(1-u)*(1-u));
                star.localScale = new Vector3(k0,k0,1);
                star.localRotation = Quaternion.Euler(0,0,30*u);
                var c = sr.color;
                c.a = 1-u*u;
                sr.color = c;
            },Ease.Linear).OnComplete(() => { if (star != null) Object.Destroy(star.gameObject); });
        }

        static Vector2 Turn2(Vector2 v,float degrees)
        {
            float r = degrees*Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(c*v.x-s*v.y,s*v.x+c*v.y);
        }

        // --- Made before the fight ---

        /// <summary>The glyphs and brush rings made, and drawn once all but unseen, so their first use mid-fight costs
        /// nothing.</summary>
        void WarmChips()
        {
            ClimbGlyphs.Make();
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.position = Position.Absolute;
            row.style.opacity = .01f;
            bars.Add(row);
            Image(row,ClimbGlyphs.Disc,4,4,ChipSize);
            Image(row,ClimbGlyphs.Rim,4,4,ChipSize);
            foreach (Glyph g in System.Enum.GetValues(typeof(Glyph))) Image(row,ClimbGlyphs.Of(g),4,4,ChipSize);
            var warm = MakeBrush("brush warm-up");
            PlaceBrush(warm,view.Centre,80,Color.white,.004f,.5f,Fx.OrderFx,0);
            Anim.After(.3f,() =>
            {
                row.RemoveFromHierarchy();
                if (warm.Root != null) Object.Destroy(warm.Root.gameObject);
            });
        }
    }
}
