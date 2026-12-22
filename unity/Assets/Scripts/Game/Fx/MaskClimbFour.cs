using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // Stone, Shell, Ram and Fang on the stage (2026-12-20), and what every mask is for: a small chip by each mask's health
    // bar (its job's colour, its best group size), Shell's wards as a sea-green shell round the mask they guard, Ram's
    // streak as a number on its mask that fades as the streak runs out, Stone's mend as a green pulse on the mask it
    // mends. Their shots and pair or triple payoffs reuse the climb's cut-paper pieces (all in the baked pack). Drawing only.
    public sealed partial class MaskClimbScreen
    {
        static readonly long[] Rubble = { 0xc9b89a, 0x8a7a66, 0x4a3f33, 0x2a241c };
        static readonly long[] ShellBits = { 0x8fe3c8, 0x2fa58a, 0xe8fff4, 0x0f3a30 };
        static readonly long[] Rust = { 0xff8a5c, 0xc8552e, 0xffd0b0, 0x3a1308 };
        static readonly long[] Steel = { 0xdfe8f5, 0x8fb4e8, 0x4e6f96, 0x1d2f4a };

        /// <summary>The job's colour: Tank steel blue, Physical rust, Magic violet.</summary>
        internal static long JobTint(Job j) => j == Job.Tank ? 0x3f6f96 : j == Job.Physical ? 0xa8502a : 0x6e4cc0;
        // The job chip by a mask's health bar: its height and width (glyph and "xN").
        const float JobChipH = 20, JobChipW = JobChipH+4+2*JobChipH*.42f;

        readonly Transform[] wardShells = new Transform[Kinds];
        readonly SpriteRenderer[][] wardParts = new SpriteRenderer[Kinds][];
        readonly VisualElement[] jobChips = new VisualElement[Kinds];
        Label streakLabel;
        int shownStreak = -1;

        /// <summary>The body of a Stone, Shell, Ram or Fang shot.</summary>
        static void FourShotPiece(Transform root,int kind)
        {
            if (kind == Stone)
            {
                // A tumbling rock: a dark under-shard and a lit one.
                Piece(root,"shard",0x3a3128,-4,-4,2.1f,2.1f,3);
                Piece(root,"shard",0xb7a688,0,0,1.75f,1.75f,4);
            }
            else if (kind == Shell)
            {
                // A sea-green shell plate, like the guard's but small.
                Piece(root,"crescent_rim",0xe8fff4,0,0,.9f,1.4f,3);
                Piece(root,"crescent",0x2fa58a,0,0,.9f,1.4f,4);
                Piece(root,"crescent_core",0xb8f5e0,0,0,.9f,1.4f,5);
            }
            else if (kind == Ram)
            {
                // A horn's curl driving forward.
                Piece(root,"crescent_rim",0x3a1308,0,0,1.2f,1.3f,3);
                Piece(root,"crescent",0xd8602f,0,0,1.2f,1.3f,4);
                Piece(root,"crescent_core",0xffd0b0,0,0,1.2f,1.3f,5);
            }
            else
            {
                // Two fangs, one high, one low.
                Piece(root,"ray_rim",0x1d2f4a,-18,12,.8f,1.6f,3);
                Piece(root,"ray",0xe8f0fa,-18,12,.8f,1.6f,4);
                Piece(root,"ray_rim",0x1d2f4a,-18,-12,.8f,1.6f,3);
                Piece(root,"ray",0xe8f0fa,-18,-12,.8f,1.6f,4);
            }
        }

        void FourPayoff(int kind,float x,float y,bool big)
        {
            if (kind == Stone)
            {
                // Rock falls on it: dust off the ledge and a heavy thump.
                DustAt(x,hitFloor,big ? 6 : 4);
                RingAt(x,hitFloor-8,0x8a7a66,big ? 2.4f : 1.7f,.22f);
                Shed(x,y-40,big ? 12 : 7,300,520,Rubble,true,hitFloor);
                GameRoot.I.Kick(0,big ? 4 : 2.5f);
                Sfx.Play("quake",big ? .95f : 1.1f);
            }
            else if (kind == Shell)
            {
                RingAt(x,y,0x4fd8b4,big ? 2.2f : 1.6f,.8f);
                Bloom(x,y,Fx.Tex.Soft,0x8fe3c8,.6f,big ? 260 : 180,big ? 260 : 180,.3f,1.3f,Fx.OrderFx-2);
                Shed(x,y,big ? 9 : 5,320,480,ShellBits);
                Sfx.Play("block",big ? .9f : 1.05f);
            }
            else if (kind == Ram)
            {
                RushAt(x,y,hitOut.x >= 0 ? 1 : -1,0xffb08a);
                RingAt(x,y,0xff7a45,big ? 2.3f : 1.7f,.8f);
                DustAt(x,hitFloor,big ? 5 : 3);
                Shed(x,y,big ? 10 : 6,520,420,Rust);
                Sfx.Play("thud",big ? .85f : 1);
            }
            else
            {
                // Claw marks across it, twice for a triple.
                ClawAt(x,y,1,0xdfe8f5);
                if (big) Anim.After(.08f,() => { if (World != null) ClawAt(x+14,y+10,1,0x9cc0ee); });
                SparkAt(x,y,false,big,Steel);
                Shed(x,y,big ? 9 : 5,420,460,Steel);
                Sfx.Play("slash",big ? .9f : 1.05f);
            }
        }

        /// <summary>Warded (a ward took a swing), Shove (Ram shoved a monster), Bounce and Crack (armour). False for any
        /// other effect.</summary>
        bool ReactFour(Effect effect,Foe e,int amount,Actor a,float x,float y)
        {
            if (effect == Effect.Bounce)
            {
                // The single glances off the plates: they flash and swell, a spark flies back toward the hero, a high clink.
                // A soul's shot is a small tick (a soul shoots up to twelve times).
                bool soul = amount >= 16;
                if (a != null) a.ArmourPulse = soul ? Mathf.Max(a.ArmourPulse,.5f) : 1;
                var front = new Vector2(x,y)-hitOut*(a != null ? a.Fig.DrawnWidth*Mathf.Abs(a.Fig.transform.localScale.x)*.42f : 50);
                DeflectAt(front.x,front.y,hitOut.x >= 0 ? -1 : 1,0x9ff5dc);
                // The shot itself glances off, back and up the way it came (MaskClimbChips.cs).
                Ricochet(front,amount%16,soul);
                if (!soul)
                {
                    RingAt(front.x,front.y,0x8fe3c8,.9f,.75f);
                    Shed(front.x,front.y,3,300,380,ShellBits,false);
                    KickAlong(1.5f,0);
                }
                Sfx.Play("block",soul ? 1.7f : 1.45f);
                if (!soul) Sfx.Play("glint",1.3f);
                return true;
            }
            if (effect == Effect.Crack)
            {
                // The plates burst off: shell pieces, a sea-green ring, a crunch.
                if (a != null) DropArmour(a);
                RingAt(x,y,0x4fd8b4,1.9f,.9f);
                Shed(x,y,12,460,520,ShellBits);
                Bloom(x,y,Fx.Tex.Soft,0x8fe3c8,.55f,220,220,.25f,1.3f,Fx.OrderFx-2);
                KickAlong(4,-1);
                StampLine("ARMOUR BROKEN");
                Sfx.Play("shatter",.85f);
                Sfx.Play("block",.75f);
                return true;
            }
            if (effect == Effect.Warded)
            {
                // The shell on the mask takes the blow and cracks off.
                var at = MaskAt(amount);
                if (a != null) a.Strike = 1;
                DeflectAt(at.x,at.y,hitOut.x >= 0 ? 1 : -1,0x7ff0d0);
                RingAt(at.x,at.y,0x4fd8b4,1.4f,.9f);
                Shed(at.x,at.y,8,380,420,ShellBits,false);
                var m = amount >= 0 && amount < Kinds ? masks[amount] : null;
                if (m != null) { m.Kick.Speed -= 360; m.Pop.Speed += 2; }
                KickAlong(5,-2);
                Stamp("WARDED",Design.Hex(0x9ff5dc),58,null,.4f);
                Sfx.Play("block",.95f);
                return true;
            }
            if (effect == Effect.Shove)
            {
                // Ram drives it back: speed lines, a rust ring, and from two in a row the streak's count.
                RushAt(x,y,hitOut.x >= 0 ? 1 : -1,0xffb08a);
                RingAt(x,y,0xff7a45,1.2f+.2f*amount,.8f);
                DustAt(x,hitFloor,2+amount);
                Shed(x,y,3+2*amount,520,360,Rust);
                HitBody(a,e,10*amount);
                if (a != null) a.Struck = Ram;
                KickAlong(4+2*amount,-1);
                if (amount >= 2) StampLine($"RAM x{amount}");
                Sfx.Play("thud",1.15f-.06f*amount);
                return true;
            }
            return false;
        }

        /// <summary>Mend (Stone) and Ward (Shell): events on a mask, with no monster.</summary>
        void ReactMask(Effect effect,int amount)
        {
            if (effect == Effect.Mend)
            {
                int kind = amount % 16;
                var m = kind >= 0 && kind < Kinds ? masks[kind] : null;
                if (m == null) return;
                // A green pulse; the bar's own "+N" says how much.
                RingAt(m.At.x,m.At.y,0x86e07c,.9f,.7f);
                Bloom(m.At.x,m.At.y,Fx.Tex.Soft,0x9cf08e,.55f,MaskSide*1.6f,MaskSide*1.5f,.45f,1.2f,Fx.OrderFx-2);
                Shed(m.At.x,m.At.y+30,5,0,380,Rubble,false);
                m.Pop.Speed += 2.4f;
                Sfx.Play("heal",1.1f);
            }
            else if (effect == Effect.Ward)
            {
                var m = amount >= 0 && amount < Kinds ? masks[amount] : null;
                if (m == null) return;
                RingAt(m.At.x,m.At.y,0x4fd8b4,1.1f,.8f);
                m.Pop.Speed += 3;
                Sfx.Play("block",1.3f);
            }
        }

        /// <summary>The Shell ward's two plates, built round an armoured monster when it is made.</summary>
        void MakeArmour(Actor a)
        {
            var root = new GameObject("armour").transform;
            root.SetParent(World,false);
            a.Armour = root;
            // In the paper places it carries two pleated shields of card (PaperArmour).
            if (place != null && cuts != null) { a.ArmourParts = new SpriteRenderer[0]; return; }
            var parts = new System.Collections.Generic.List<SpriteRenderer>();
            foreach (int side in new[] { 1,-1 })
            {
                var half = new GameObject("armour half").transform;
                half.SetParent(root,false);
                half.localRotation = Quaternion.Euler(0,0,side > 0 ? 0 : 180);
                parts.Add(Piece(half,"crescent_rim",0xe8fff4,0,0,1,1,0).GetComponent<SpriteRenderer>());
                parts.Add(Piece(half,"crescent",0x2fa58a,0,0,1,1,0).GetComponent<SpriteRenderer>());
                parts.Add(Piece(half,"crescent_core",0xb8f5e0,0,0,1,1,0).GetComponent<SpriteRenderer>());
            }
            a.ArmourParts = parts.ToArray();
        }

        // A ward's and an armour's card: pale border, dark and light pleats, a band; flashed pale by a blow it turns away.
        static readonly long[] WardCard = { 0xf4fff8, 0x17705c, 0x43bf99, 0xd6fff0 }, WardOuter = { 0xf4fff8, 0x2b8f78, 0x7fe0c2, 0xf4fff8 },
            ShieldLit = { 0xffffff, 0x8fe3c8, 0xe2fff4, 0xffffff };
        readonly CutPiece[] wardFans = new CutPiece[Kinds*2];

        /// <summary>The armour as card: a pleated shield on each side of the body, as tall as it; a bounce slams them outward and
        /// flashes them pale.</summary>
        void PaperArmour(Foe e,Actor a,float x,float feet)
        {
            var f = a.Fig;
            float width = f.DrawnWidth*Mathf.Abs(f.transform.localScale.x), tall = f.TopY, slam = a.ArmourPulse*a.ArmourPulse;
            float half = width*.34f+14*slam+3*Mathf.Sin(a.ArmourPulse*40)*a.ArmourPulse;
            a.Shields ??= new CutPiece[2];
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? 1 : -1;
                var p = a.Shields[i];
                if (p == null || !p.Alive)
                {
                    p = a.Shields[i] = Raise(PaperShape.Fan,x,feet,50,Card(WardCard),1,f.Order+5,9,-90*side,thick: 2.4f,more: new Vector4(1.02f,0),up: .16f);
                    p.Held = true;
                }
                p.At = new Vector2(x+side*half,feet-tall*.46f-e.Height);
                p.Size = tall*.40f*(1+.03f*Mathf.Sin(maskClock*3+e.Id)+.22f*slam);
                p.Inks = Card(slam > .3f ? ShieldLit : WardCard);
                p.More.x = 1.02f+.16f*slam;
                p.Order = f.Order+5;
            }
        }

        /// <summary>A mask's wards as card: a pleated collar open behind it, a second one round the first.</summary>
        void PaperWards(int k,FrontMask m,int slot,int wards)
        {
            for (int i = 0; i < 2; i++)
            {
                var p = wardFans[k*2+i];
                if (wards <= i || Run.Broken(k))
                {
                    if (p != null) { p.Drop(.2f); wardFans[k*2+i] = null; }
                    continue;
                }
                if (p == null || !p.Alive)
                {
                    p = wardFans[k*2+i] = Raise(PaperShape.Fan,m.At.x,m.At.y,80,Card(i == 0 ? WardCard : WardOuter),1,0,i == 0 ? 17 : 19,thick: 2.6f,more: new Vector4(1.95f,0),up: .2f);
                    p.Held = true;
                }
                p.At = m.At+new Vector2(0,MaskSide*.05f);
                p.Size = MaskSide*(i == 0 ? .80f : .97f)*(1+.02f*Mathf.Sin(maskClock*3+m.Phase+i))*Mathf.Max(.01f,m.Shown);
                p.More.x = 1.95f+.05f*Mathf.Sin(maskClock*2.2f+m.Phase);
                p.Order = view.MaskOrder(slot)-2-i;
            }
        }

        /// <summary>The plates follow the body: one each side, as tall as it, breathing a little; a bounce swells them.</summary>
        void StepArmour(Foe e,Actor a,float x,float feet,float dt)
        {
            if (a.Armour == null) return;
            if (!e.Armored) { DropArmour(a); return; }
            var f = a.Fig;
            a.ArmourPulse = Mathf.Max(0,a.ArmourPulse-dt*3);
            if (place != null && cuts != null) { PaperArmour(e,a,x,feet); return; }
            float width = f.DrawnWidth*Mathf.Abs(f.transform.localScale.x), tall = f.TopY;
            float pulse = a.ArmourPulse, breathe = 1+.03f*Mathf.Sin(maskClock*3+e.Id);
            a.Armour.position = Design.World(x,feet-tall*.5f-e.Height);
            // A crescent piece drawn at scale 2.1 covers a 112 mask: scaled to the body's height and width.
            // A bounce slams the plates out and back: they swell, jolt outward and flash pale.
            float slam = pulse*pulse;
            float sy = 2.1f*tall*1.02f/MaskSide*breathe*(1+.2f*slam), sx = .75f*Mathf.Clamp(tall/MaskSide,1,1.5f)*(1+.35f*slam);
            float half = width*.5f+8+18*slam+3*Mathf.Sin(pulse*40)*pulse;
            for (int i = 0; i < 2; i++)
            {
                var h = a.Armour.GetChild(i);
                h.localPosition = new Vector3((i == 0 ? 1 : -1)*half,0,0)/Design.PixelsPerUnit;
                h.localScale = new Vector3(sx,sy,1);
            }
            float alpha = .88f+.12f*pulse;
            float flash = Mathf.Clamp01(pulse*1.4f);
            bool paper = PaperLook;
            for (int i = 0; i < a.ArmourParts.Length; i++)
            {
                var r = a.ArmourParts[i];
                r.sortingOrder = f.Order+5+i%3;
                Color c;
                if (paper)
                {
                    // In ink (2026-12-21): an ink rim, a soft sea-green wash the body shows through, a paler core set a
                    // little off centre so the wash is uneven; a bounce still flashes it pale.
                    c = PlateInk(i%3,i/3,flash);
                    c.a *= .85f+.15f*pulse;
                }
                else
                {
                    c = i%3 == 0 ? Color.Lerp(Design.Hex(0xe8fff4),Color.white,flash)
                        : i%3 == 1 ? Color.Lerp(Design.Hex(0x2fa58a),Design.Hex(0xdffcf2),flash*.85f)
                        : Color.Lerp(Design.Hex(0xb8f5e0),Color.white,flash);
                    c.a = alpha;
                }
                r.color = c;
            }
            // The core of each plate sits a little off its middle on paper (an uneven wash).
            for (int h = 0; h < 2; h++)
            {
                var core = a.ArmourParts[h*3+2].transform;
                core.localPosition = paper ? new Vector3(h == 0 ? -.05f : .04f,h == 0 ? .06f : -.08f,0) : Vector3.zero;
            }
        }

        /// <summary>A Shell plate's colour on paper: part 0 the rim (ink), 1 the wash, 2 the core; `half` 0 or 1 shades the
        /// two plates a touch apart; `flash` toward pale paper.</summary>
        static Color PlateInk(int part,int half,float flash)
        {
            Color c = part == 0 ? Design.Hex(0x173c34,.95f)
                : part == 1 ? Design.Hex(half == 0 ? 0x5f9f8a : 0x6aa892,.62f)
                : Design.Hex(half == 0 ? 0xe3f1e6 : 0xdcece0,.5f);
            var to = Design.Hex(0xfbf6e6,c.a);
            return Color.Lerp(c,to,part == 0 ? flash*.4f : flash*.8f);
        }

        static void DropArmour(Actor a)
        {
            if (a.Armour == null) return;
            Object.Destroy(a.Armour.gameObject);
            a.Armour = null;
            a.ArmourParts = null;
            if (a.Shields == null) return;
            foreach (var p in a.Shields) p?.Drop(.12f);
            a.Shields = null;
        }

        void MakeFour()
        {
            for (int slot = 0; slot < 3; slot++)
            {
                int k = Run.Worn[slot];
                var m = masks[k];
                if (m == null) continue;
                // The shell: two plates closing round the mask, shown while it holds a ward.
                var shell = new GameObject("ward shell").transform;
                shell.SetParent(m.Root,false);
                var parts = new System.Collections.Generic.List<SpriteRenderer>();
                foreach (int side in new[] { 1,-1 })
                {
                    var half = new GameObject("ward half").transform;
                    half.SetParent(shell,false);
                    half.localRotation = Quaternion.Euler(0,0,side > 0 ? 0 : 180);
                    half.localPosition = new Vector3(side*MaskSide*.42f,0,0)/Design.PixelsPerUnit;
                    parts.Add(Piece(half,"crescent_rim",0xe8fff4,0,0,.55f,1.6f,0).GetComponent<SpriteRenderer>());
                    parts.Add(Piece(half,"crescent",0x2fa58a,0,0,.55f,1.6f,0).GetComponent<SpriteRenderer>());
                    parts.Add(Piece(half,"crescent_core",0xb8f5e0,0,0,.55f,1.6f,0).GetComponent<SpriteRenderer>());
                }
                int order = view.MaskOrder(slot)+6;
                for (int i = 0; i < parts.Count; i++) parts[i].sortingOrder = order+i%3;
                // On paper the ward is inked like the armour plates (2026-12-21), not a neon glow.
                if (PaperLook)
                    for (int i = 0; i < parts.Count; i++)
                    {
                        parts[i].color = PlateInk(i%3,i/3,0);
                        if (i%3 == 2) parts[i].transform.localPosition = new Vector3(i/3 == 0 ? -.05f : .04f,i/3 == 0 ? .06f : -.08f,0);
                    }
                shell.gameObject.SetActive(false);
                wardShells[k] = shell;
                wardParts[k] = parts.ToArray();
                // The job and best size chip, left of the health bar.
                // Its job's glyph (shield, blade, spark) and its best size.
                var chip = jobChips[k] = ClimbGlyphs.JobChip(bars,0,0,k,"x"+BestOf[k],JobChipH);
                chip.usageHints = UsageHints.DynamicTransform;
            }
            if (masks[Ram] != null)
            {
                streakLabel = Ui.Text(bars,0,0,"",24,Design.Hex(0xffb08a),true,.5f,.5f,stroke:true);
                Fonts.Heavy(streakLabel);
                streakLabel.usageHints = UsageHints.DynamicTransform;
                streakLabel.pickingMode = PickingMode.Ignore;
            }
        }

        void StepFour(float dt)
        {
            for (int slot = 0; slot < 3; slot++)
            {
                int k = Run.Worn[slot];
                var m = masks[k];
                if (m == null) continue;
                var shell = wardShells[k];
                int wards = Run.Wards[k];
                if (shell != null)
                {
                    if (place != null && cuts != null) PaperWards(k,m,slot,wards);
                    bool on = wards > 0 && !Run.Broken(k) && (place == null || cuts == null);
                    if (shell.gameObject.activeSelf != on) shell.gameObject.SetActive(on);
                    if (on)
                    {
                        // A second ward thickens it; it breathes a little.
                        float k0 = (1+.04f*Mathf.Sin(maskClock*3+m.Phase))*(wards > 1 ? 1.12f : 1);
                        shell.localScale = new Vector3(k0,k0,1);
                        float a = (.85f+.15f*Mathf.Sin(maskClock*4))*m.Shown;
                        var parts = wardParts[k];
                        for (int i = 0; i < parts.Length; i++)
                        {
                            var c = parts[i].color;
                            // Paper keeps each part's own wash strength (ink rim strong, wash and core light).
                            c.a = PaperLook ? PlateInk(i%3,i/3,0).a*a : a;
                            parts[i].color = c;
                        }
                    }
                }
                var chip = jobChips[k];
                if (chip != null)
                {
                    // Under its bar: the masks stand close in a row, with no room beside the bars (2026-12-21).
                    float cx = HudX(m.Home.x)-JobChipW*.5f;
                    chip.style.translate = new Translate(cx,HudY(m.Home.y+MaskSide*.5f+4)+14);
                    chip.style.opacity = m.Shown*(1-.45f*m.Crack);
                }
            }
            if (streakLabel != null)
            {
                var m = masks[Ram];
                int n = Run.Streak;
                if (n != shownStreak) { shownStreak = n; streakLabel.text = n >= 2 ? n+" in a row" : ""; }
                float left = Run.StreakLeft/StreakTime;
                streakLabel.style.opacity = n >= 2 ? Mathf.Clamp01(left*1.6f)*m.Shown : 0;
                float pop = 1+.25f*Mathf.Clamp01((left-.85f)/.15f);
                streakLabel.style.scale = new Scale(new Vector3(pop,pop,1));
                streakLabel.style.translate = new Translate(HudX(m.At.x+MaskSide*.46f),HudY(m.At.y-MaskSide*.42f));
            }
        }
    }
}
