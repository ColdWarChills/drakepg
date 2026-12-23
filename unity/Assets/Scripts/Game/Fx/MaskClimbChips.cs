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
    // timing calls (NOW!, SMASH) stay words. The aim ring and the crest sight are brush strokes in ink, not hairlines. A
    // single on armour glances off the plates. Drawing only.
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
            public int Shown, ChargeAt = -1, ArrowAt = -1;
            public bool Left;
            // The charge chip's chevrons turned (degrees) to point the way the charge goes.
            public float Turn;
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
                c.ChargeAt = c.ArrowAt = -1;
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
                    // Pooled: a slot that showed a turned charge may show a flame now.
                    c.Mark[n].style.rotate = new Rotate(0);
                    n++;
                }
                // The Thornheart's charge: three joined blocks, beating gold in reach (only a triple turns it).
                // (In the paper places the sign over it says so, StepNeed.)
                if (boss == 1 && place == null) { c.ChargeAt = n; Put(Glyph.Triple,0,e.InReach); }
                // In the paper places its own way lights up on the floor (MaskClimbCharge.cs): no chip says it again.
                else if (charge && place == null) { c.ChargeAt = c.ArrowAt = n; c.Turn = 0; Put(Glyph.Charge,0,e.InReach); }
                if (boss == 2) { c.ChargeAt = n; Put(Glyph.Bolt,0,true); }
                if (boss == 3) { c.ChargeAt = n; Put(Glyph.Snow,0,false); }
                // Armour: two blocks joined as one, so "a single will not do" is on screen with no words.
                if (e.Armored && e.Needs <= 2) Put(Glyph.Pair,0,false);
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
            // The charge chip points the way this charge goes, as its path on the floor does, in every view.
            if (c.ArrowAt >= 0)
            {
                var spot = SpotOf(e);
                var way = Hud(view.Floor(e.X-6,spot))-Hud(view.Floor(e.X+6,spot));
                if (way.sqrMagnitude > 1e-4f)
                {
                    float turn = Mathf.Atan2(way.y,way.x)*Mathf.Rad2Deg;
                    if (Mathf.Abs(Mathf.DeltaAngle(turn,c.Turn)) > 1)
                    {
                        c.Turn = turn;
                        c.Mark[c.ArrowAt].style.rotate = new Rotate(turn);
                    }
                }
            }
            // A charge in reach: its chip beats in gold.
            if (c.ChargeAt >= 0)
            {
                bool beating = e.InReach || (e.Boss && (Run.Cue > 0 || (e.Pulling && Run.Move == BossMove.Charge)));
                float beat = beating ? 1+.18f*Mathf.Abs(Mathf.Sin(maskClock*12)) : 1;
                c.Chip[c.ChargeAt].style.scale = new Scale(new Vector3(beat,beat,1));
            }
        }

        /// <summary>A shield's colour: its card, its sign and the edge of the pieces that break it.</summary>
        static readonly Color ShieldInk = Design.Hex(0x7ff0cb);

        /// <summary>The sign over one that only a joined piece stops, with NOW! beside it while a charge is in reach.</summary>
        void StepNeed(Foe e,Actor a)
        {
            bool paper = PaperLook, word = a.Status.text.Length > 0;
            int charge = ChargeShown(e), need = charge > 0 ? e.Boss ? 3 : 2 : Shrugs(e,2) ? e.Needs : 0;
            a.Marked = need > 0 && !paper && e.Hp > 0 && e.Visible && Run.State == Phase.Fighting;
            if (a.Marked) a.Need ??= new ClimbNeed(a.Meter);
            if (a.Need != null) Show(a.Need,a.Marked);
            Show(a.StatusCard,!paper && (word || a.Marked));
            float sign = a.Marked ? ClimbNeed.WidthOf(need) : 0, said = word ? 52 : 0, wide = sign+said+(word && a.Marked ? 5 : 0)+18, left = 47-wide*.5f;
            if (word || a.Marked)
            {
                Ui.Place(a.StatusCard,left,-33);
                Ui.Size(a.StatusCard,wide,27);
                a.Status.style.left = left+wide-9-said*.5f;
            }
            if (!a.Marked) return;
            var tint = charge > 0 ? ChargeColor(Mathf.Max(2,charge),false) : ShieldInk;
            a.Need.Set(need,Run.Longest,tint,charge > 1 ? Mathf.Abs(Mathf.Sin(maskClock*12)) : .5f+.5f*Mathf.Sin(maskClock*5));
            Ui.Place(a.Need,left+9,-28);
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
                if (!PaperLook)
                {
                    // In the paper places a red thread, pulled from the monster to the ring, with its shade on the floor under it.
                    const int Fine = 28;
                    for (int pass = 0; pass < 3; pass++)
                    {
                        p.strokeColor = pass == 0 ? new Color(.10f,.03f,.05f,.26f*Ink.a) : pass == 1 ? Ink : new Color(1,.62f,.50f,.75f*Ink.a);
                        p.lineWidth = pass == 0 ? 3.2f : pass == 1 ? 2.1f : .7f;
                        var off = pass == 0 ? new Vector2(1.5f,6) : pass == 1 ? Vector2.zero : new Vector2(0,-.5f);
                        p.BeginPath();
                        p.MoveTo(At(0)+off);
                        for (int i = 1; i <= Fine; i++) p.LineTo(At(i/(float)Fine)+off);
                        p.Stroke();
                    }
                    return;
                }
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

        /// <summary>The stroke from the leader to the ring on the mask it goes for, from the moment it leads (2026-12-21: not
        /// only in the wind-up); gone while it charges (the lane shows that).</summary>
        void AimStrokeStep(Foe e,FrontMask m,float diameter,Color ink,float alpha)
        {
            if (aimStroke == null) return;
            Actor a = null;
            bool on = e != null && m != null && !(e.Rushing && e.Winding > 0) && e.Visible && actors.TryGetValue(e,out a);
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
            var colour = new Color(ink.r,ink.g,ink.b,alpha);
            float weight = Mathf.Lerp(.85f,1.25f,aimU);
            // Repainted only when it moved or changed (a standing leader's stroke costs nothing).
            bool moved = (aimStroke.A-from).sqrMagnitude > .25f || (aimStroke.B-to).sqrMagnitude > .25f ||
                Mathf.Abs(aimStroke.Ink.a-colour.a) > .01f || Mathf.Abs(aimStroke.Weight-weight) > .01f ||
                Mathf.Abs(aimStroke.Ink.r-colour.r)+Mathf.Abs(aimStroke.Ink.g-colour.g)+Mathf.Abs(aimStroke.Ink.b-colour.b) > .01f;
            aimStroke.A = from;
            aimStroke.B = to;
            aimStroke.C = mid+bow;
            aimStroke.Ink = colour;
            aimStroke.Weight = weight;
            if (aimStroke.style.display != DisplayStyle.Flex) { aimStroke.style.display = DisplayStyle.Flex; moved = true; }
            if (moved) aimStroke.MarkDirtyRepaint();
        }

        static void HideBrush(BrushRing b)
        {
            if (b != null && b.Root.gameObject.activeSelf) b.Root.gameObject.SetActive(false);
        }

        /// <summary>The aim: a brush ring on the mask whose hit lands next (several may fight at once: the one first to land),
        /// closing in and darker as the hit comes. Its idle size stays inside the row's spacing.</summary>
        void AimRing()
        {
            var e = Run.Striker;
            bool on = e != null && e.Visible && Run.State == Phase.Fighting && !e.Aimed && e.Target >= 0 && !Run.Broken(e.Target) &&
                masks[e.Target] != null;
            aimed = on ? e.Target : -1;
            if (!on) { aimU = 0; HideBrush(aimBrush); DropSight(ref aimSight); AimStrokeStep(null,null,0,default,0); return; }
            aimU = Mathf.Clamp01(e.Rushing ? e.Stride : e.Airborne ? Mathf.Max(0,e.SwingProgress)/Windup : 1-Mathf.Min(Windup,Run.LandsIn(e))/Windup);
            var m = masks[aimed];
            float d = MaskSide*Mathf.Lerp(1.42f,1.2f,aimU*aimU);
            float late = Mathf.Clamp01((aimU-.75f)/.25f);
            float beat = .5f+.5f*Mathf.Sin(maskClock*26);
            var ink = PaperLook ? Design.Hex(0xa8241a) : AimRed;
            int slot = SlotOf(aimed);
            if (place != null && cuts != null)
            {
                // Cut out of red card (2026-12-22): its teeth close on the mask as the blow comes, and bite it as it lands. A
                // charge's own way ends in it: orange in reach, white hot at the perfect catch (gold says best size).
                HideBrush(aimBrush);
                int charge = e.Rushing || e.Pulling ? ChargeShown(e) : 0;
                float round = MaskSide*Mathf.Lerp(.76f,.64f,aimU*aimU), pulse = charge >= 2 ? beat : late*beat;
                SightAt(ref aimSight,m.At,round*(1+.035f*pulse),charge >= 3 ? 0xfff3e2 : charge == 2 ? 0xff7d2e : 0xd6331f,12,
                    Mathf.Lerp(9,17,aimU)+3*pulse,Mathf.Lerp(2.7f,3.6f,aimU)+(charge >= 2 ? .8f : 0),view.MaskOrder(Mathf.Max(0,slot))+9,-maskClock*40);
                AimStrokeStep(e,m,round*2,Design.Hex(0xc92a1c),charge > 0 ? 0 : .7f+.3f*aimU);
                return;
            }
            DropSight(ref aimSight);
            // A charge's own line ends in its own ring round this mask (MaskClimbCharge.cs): the brush gives way to it as it
            // grows, so the mask carries one ring, not two (2026-12-21), and comes back as that mark fades.
            float give = 0;
            if (e.Rushing && actors.TryGetValue(e,out var charger) && charger.Charge is ChargeMark cm &&
                cm.style.display != DisplayStyle.None && cm.HasRing)
                give = cm.Grow*cm.Alpha;
            if (give >= .99f) { HideBrush(aimBrush); AimStrokeStep(e,m,d,ink,0); return; }
            // Half heavy from the start, so the mark reads seconds ahead; full and dark as the swing comes.
            PlaceBrush(aimBrush,m.At,d*(1+.04f*late*beat),ink,(.85f+.15f*aimU)*(1-give),Mathf.Lerp(.5f,1,Mathf.SmoothStep(.1f,.7f,aimU)),
                view.MaskOrder(Mathf.Max(0,slot))+9,-maskClock*40);
            AimStrokeStep(e,m,d,ink,.55f+.4f*aimU);
        }

        /// <summary>The lead monster as the cast was played, before the rules resolved it (set in Play).</summary>
        Foe castAt;

        /// <summary>For the driver (the hero is gone since 2026-12-21): the masks' places now.</summary>
        public string HeroNow
        {
            get
            {
                var sb = new System.Text.StringBuilder();
                foreach (int k in Run.Worn) if (masks[k] != null) sb.Append($"{k}@{masks[k].At.x:0},{masks[k].At.y:0} ");
                return sb.ToString();
            }
        }

        /// <summary>For the driver: which side of the row the monster whose hit lands next stands on (-1 left, 1 right or straight ahead, 0 none).</summary>
        public int AttackerSide
        {
            get
            {
                var e = Run.Striker;
                if (e == null || !e.Visible || view == null) return 0;
                return view.TwoSided ? (Run.RoadOf(e) == 1 ? -1 : 1) : FloorOf(e).x < view.Hero.x ? -1 : 1;
            }
        }

        // --- A single on armour: the shot glances off ---

        /// <summary>The shot's own body flies off the plate, up and back the way it came, spinning, and fades.</summary>
        void Ricochet(Vector2 at,int kind,bool soul)
        {
            if (place != null && cuts != null)
            {
                Vector2 u1 = Turn2(-hitOut,55), u2 = Turn2(-hitOut,-55);
                PaperGlance(at,kind,soul,u1.y < u2.y ? u1 : u2);
                return;
            }
            var root = new GameObject("glance").transform;
            root.SetParent(World,false);
            long tint = soul ? 0xb89cff : ShotTint(kind);
            Glow(root,Fx.Tex.Streak,-40,0,tint,.75f,110,16,Fx.OrderFx+1);
            if (!soul && PaintedShot(root,kind)) { }
            else if (soul || kind == Dead)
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
