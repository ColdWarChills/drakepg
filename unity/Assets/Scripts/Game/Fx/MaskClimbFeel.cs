using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // The look pass of 2026-12-19, feel: a white flash on every hit, the camera knocked along the blow, cut
    // paper that bounces on the ledge, the stamps in the open top centre, and the row's joined groups and sparkles.
    // Drawing only.
    public sealed partial class MaskClimbScreen
    {
        // No hit stop, ever (his words 2026-12-19: "No freezing like that ever"): a hit never holds or slows the fight.
        // The flash, the knock and the camera carry it.

        /// <summary>Real time for flashes, the fight's own pace for everything that moves.</summary>
        void Feel(float dt,float rate)
        {
            foreach (var a in actors.Values)
                if (a.Flashing && (a.Flash -= dt) <= 0) EndFlash(a);
            StepBits(dt*rate);
        }

        // --- The white flash: the whole figure one solid white for a couple of frames ---

        static void FlashWhite(Actor a,float seconds)
        {
            if (a == null || a.Fig == null) return;
            if (!a.Flashing)
            {
                a.Flashing = true;
                a.Kept.Clear();
                foreach (var r in a.Fig.Renderers)
                {
                    if (r == null || r.name == "shadow") { a.Kept.Add(null); continue; }
                    a.Kept.Add(r.sharedMaterial);
                    // A paper monster keeps its tears and burn holes through the flash.
                    r.sharedMaterial = Paper.FillFor(r.sharedMaterial) ?? Fx.FillMaterial;
                    // In the paper places it turns to the card's own pale back, not to a hole of light.
                    r.color = PaperLook ? new Color(1,1,1,r.color.a) : new Color(1,.95f,.85f,r.color.a);
                }
            }
            a.Flash = Mathf.Max(a.Flash,seconds);
        }

        static void EndFlash(Actor a)
        {
            if (!a.Flashing) return;
            a.Flashing = false;
            a.Flash = 0;
            var rs = a.Fig.Renderers;
            for (int i = 0; i < rs.Count && i < a.Kept.Count; i++)
                if (rs[i] != null && a.Kept[i] != null) rs[i].sharedMaterial = a.Kept[i];
            a.Fig.SetTint(a.Tint.a > 0 ? a.Tint : Color.white);
        }

        // --- Cut paper and grit that fall, bounce on the ledge and settle ---

        sealed class Bit
        {
            public SpriteRenderer R;
            public Vector2 P, V;
            public float Spin, Angle, Floor, Squash, Rest, Size, Seed;
            public bool Paper, Live;
        }
        readonly List<Bit> bits = new List<Bit>();
        Transform bitRoot;
        int nextBit;
        const int MaxBits = 96;
        static readonly string[] Scraps = { "scrap0", "scrap1", "scrap2" };
        static readonly long[] PaperShreds = { 0xefe7d2, 0xd9ceb3, 0xb8a888, 0x6e6250 };

        /// <summary>
        /// `count` pieces thrown from (x, y): `push` px/s along x (the blow's way), `lift` px/s up. Paper flutters as
        /// it falls and lies flat; grit bounces harder and stops sooner.
        /// </summary>
        void Shed(float x,float y,int count,float push,float lift,long[] colors = null,bool paper = true,float floor = float.NaN,Sprite cut = null,float size = 0)
        {
            // Pushed out along the blow's way (side: to the right); they settle on the floor under the hit.
            if (float.IsNaN(floor)) floor = hitFloor;
            if (bitRoot == null)
            {
                bitRoot = new GameObject("Climb debris").transform;
                bitRoot.SetParent(World,false);
                bitRoot.position = Design.World(0,0);
            }
            colors ??= PaperShreds;
            for (int i = 0; i < count; i++)
            {
                Bit b;
                if (bits.Count < MaxBits)
                {
                    var go = new GameObject("bit");
                    go.transform.SetParent(bitRoot,false);
                    b = new Bit { R = go.AddComponent<SpriteRenderer>() };
                    b.R.sharedMaterial = Fx.AlphaMaterial;
                    bits.Add(b);
                }
                else b = bits[nextBit++ % MaxBits];
                b.Paper = paper;
                b.R.sortingOrder = view.BitOrder(floor);
                b.R.sprite = cut != null ? cut : paper || place != null ? Fx.BlockArt(Scraps[Random.Range(0,3)]) : Fx.Get(Fx.Tex.Rock);
                Fx.BindTexture(b.R);
                b.R.color = InLight(Design.Hex(colors[Random.Range(0,colors.Length)]),new Vector2(x,floor));
                b.R.enabled = true;
                b.P = new Vector2(x+Random.Range(-16f,16f),y+Random.Range(-22f,22f));
                float along = push*Random.Range(.25f,1.15f), jitter = Random.Range(-90f,90f), up = -lift*Random.Range(.45f,1.1f);
                b.V = new Vector2(hitOut.x*along+jitter,hitOut.y*along+up);
                b.Spin = Random.Range(-760f,760f);
                b.Angle = Random.Range(0,360f);
                b.Floor = floor-Random.Range(0f,30f);
                b.Size = cut != null ? size*Random.Range(.7f,1.2f) : paper ? Random.Range(.5f,.95f) : Random.Range(.35f,.7f);
                b.Seed = Random.Range(0,10f);
                b.Squash = b.Rest = 0;
                b.Live = true;
            }
        }

        void StepBits(float dt)
        {
            if (dt <= 0) return;
            const float gravity = 1900;
            foreach (var b in bits)
            {
                if (!b.Live) continue;
                if (b.Rest > 0)
                {
                    b.Rest += dt;
                    float fade = Mathf.Clamp01((b.Rest-.8f)/.45f);
                    var c = b.R.color;
                    c.a = 1-fade;
                    b.R.color = c;
                    if (fade >= 1) { b.Live = false; b.R.enabled = false; continue; }
                }
                else
                {
                    b.V.y += gravity*dt;
                    if (b.Paper && b.V.y > 0)
                    {
                        // Paper catches the air on the way down: slower, swaying.
                        b.V.x *= 1-2.2f*dt;
                        b.V.y = Mathf.Min(b.V.y,520);
                        b.P.x += Mathf.Sin(b.Seed+b.P.y*.05f)*70*dt;
                    }
                    b.P += b.V*dt;
                    b.Angle += b.Spin*dt;
                    if (b.P.y >= b.Floor)
                    {
                        b.P.y = b.Floor;
                        if (b.V.y < (b.Paper ? 160 : 110)) { b.Rest = .001f; b.V = Vector2.zero; b.Spin = 0; }
                        else
                        {
                            b.V.y = -b.V.y*(b.Paper ? .3f : .42f);
                            b.V.x *= .62f;
                            b.Spin *= -.5f;
                        }
                        b.Squash = 1;
                    }
                }
                b.Squash = Mathf.Max(0,b.Squash-dt*7);
                float flat = b.Rest > 0 && b.Paper ? .45f : 1;
                b.R.transform.localPosition = new Vector3(b.P.x/Design.PixelsPerUnit,-b.P.y/Design.PixelsPerUnit,0);
                b.R.transform.localRotation = Quaternion.Euler(0,0,b.Rest > 0 ? Mathf.Round(b.Angle/180)*180 : -b.Angle);
                b.R.transform.localScale = new Vector3(b.Size*(1+.5f*b.Squash),b.Size*(1-.5f*b.Squash)*flat,1);
            }
        }

        // --- Stamps: short bold words that slam into the open top centre and clear fast ---

        ClimbStrip stampBand;
        Label stamp, stampShade, stampSub, stampSizer;
        float stampPx = 66, stampSubPx = 18, stampMid;
        float stampAge = 9, stampHold;
        // A depth's new rule is up: nothing else takes its place until it has been read.
        bool stampRule;
        bool RuleUp => stampRule && stampAge < stampHold;
        // The floor has a rule of its own, and a mask's new level is being said first.
        bool floorOwed;
        Color stampColour;

        void MakeStamps()
        {
            // A strip of dark card, as wide as its words (StampCard).
            stampBand = new ClimbStrip(Root) { Slant = 16, usageHints = UsageHints.DynamicTransform };
            stampSizer = Ui.Text(Root,0,0,"",100,Color.clear,true);
            stampSizer.style.visibility = Visibility.Hidden;
            Fonts.Heavy(stampSizer);
            stampShade = StampLabel(Design.Hex(0x000000,.62f));
            stamp = StampLabel(Brass);
            stampSub = Ui.Text(Root,0,240,"",18,Cream,true,0,0,0,false,TextAnchor.MiddleCenter);
            Ui.Size(stampSub,1280,26);
            Fonts.Heavy(stampSub);
            stampSub.style.letterSpacing = 3;
            stampSub.style.unityTextOutlineWidth = .25f;
            stampSub.style.unityTextOutlineColor = Ink;
            foreach (var e in new VisualElement[] { stampBand, stamp, stampShade, stampSub }) Show(e,false);
        }

        /// <summary>How wide words are drawn, by a hidden label that is always 100 px high (a style set now is only read next
        /// frame, and the strip has to fit at once).</summary>
        float StampWide(string words,float px,float spacing)
        {
            if (string.IsNullOrEmpty(words)) return 0;
            float w = stampSizer.MeasureTextSize(words,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x;
            if (!(w > 1)) w = words.Length*58;
            return w*px*.01f+spacing*words.Length;
        }

        /// <summary>The strip under the stamp that is up: as wide as its longer line, the second line on the same card.</summary>
        void StampCard()
        {
            bool two = stampSub.text.Length > 0;
            float line = two ? stampSubPx*1.5f : 0, tall = stampPx*1.16f+6+line, top = stampMid-stampPx*.58f-3;
            float wide = Mathf.Max(StampWide(stamp.text,stampPx,4),StampWide(stampSub.text,stampSubPx,3))+(stampLow ? 64 : 92);
            stampBand.Slant = stampLow ? 11 : 16;
            Ui.Place(stampBand,640-wide*.5f,top);
            Ui.Size(stampBand,wide,tall);
            // It slams down with the word, round the word's own middle.
            stampBand.style.transformOrigin = new TransformOrigin(Length.Percent(50),new Length(stampMid-top));
            stampSub.style.top = stampMid+stampPx*.58f+line*.5f-14;
        }

        Label StampLabel(Color color)
        {
            var l = Ui.Text(Root,0,150,"",66,color,true,0,0,0,false,TextAnchor.MiddleCenter);
            Ui.Size(l,1280,88);
            Fonts.Heavy(l);
            l.style.letterSpacing = 4;
            l.style.unityTextOutlineWidth = .34f;
            l.style.unityTextOutlineColor = Design.Hex(0x1a0d05);
            l.usageHints = UsageHints.DynamicTransform;
            return l;
        }

        /// <summary>Whether the stamp up now sits low, under the hero (the wave and twist words in the all-around view).</summary>
        bool stampLow;
        /// <summary>Drivers: seconds the stamp has been up.</summary>
        public float StampAge => stampAge;
        public bool LowStampUp => stampLow && !(view is FieldView) && stampAge < stampHold+.18f;

        /// <summary>A stamp. `low` (the wave and twist words): in the all-around view, smaller, in the open band under the
        /// hero and above the row, never over him and the masks; elsewhere it is a normal stamp. From above every stamp
        /// lies in the lit cut in the middle of the road, where nobody walks.</summary>
        void Stamp(string text,Color color,float size = 66,string sub = null,float hold = .5f,bool low = false)
        {
            if (RuleUp) return;
            stampRule = false;
            stamp.text = stampShade.text = text;
            stampColour = color;
            PaperStampColour();
            bool field = view is FieldView;
            stampLow = field || (low && view is RingView);
            float mainH = field ? 72 : stampLow ? 52 : 88, top = 150, subTop = 240, subSize = 18;
            // In the paper places a mask's own face stands up as high as that: the word goes over it.
            if (!PaperLook && view is RingView)
            {
                // Under the boss's bar, while one is up.
                bool boss = false;
                foreach (var e in Run.Pack) if (e.Boss) boss = true;
                top = boss ? 80 : 58;
                subTop = top+90;
            }
            if (stampLow)
            {
                // Just under his feet: the band from there to the row is open.
                float cy = field ? HudY(((FieldView)view).Plan.Words)-14 : Mathf.Clamp(HudY(view.Hero.y)+30,300,470);
                top = cy-mainH*.5f;
                subTop = cy+mainH*.5f-6;
                subSize = 15;
                size *= field && !low ? .66f : .55f;
            }
            foreach (var l in new VisualElement[] { stamp,stampShade }) { l.style.top = top; l.style.height = mainH; }
            stampSub.style.top = subTop;
            stampSub.style.fontSize = subSize;
            stamp.style.fontSize = stampShade.style.fontSize = size;
            // The low words are one clean ink word: no offset shade under them, a thin edge (2026-12-21).
            stamp.style.unityTextOutlineWidth = stampLow ? .16f : .34f;
            stampSub.text = sub ?? "";
            stampPx = size;
            stampSubPx = subSize;
            stampMid = top+mainH*.5f;
            if (!PaperLook) StampCard();
            stampAge = 0;
            stampHold = hold;
        }

        /// <summary>A second line under the stamp that is up (a chain's hit count), popping it again.</summary>
        void StampLine(string sub)
        {
            // A late count never brings back a stamp that has already gone.
            if (stampAge >= stampHold || RuleUp) return;
            stampSub.text = sub;
            if (!PaperLook) StampCard();
            stampHold = Mathf.Max(stampHold,stampAge+.35f);
        }

        void StepStamp(float dt)
        {
            stampAge += dt;
            bool on = stampAge < stampHold+.18f;
            Show(stamp,on);
            Show(stampShade,on && !stampLow && PaperLook);
            Show(stampBand,on && !PaperLook);
            Show(stampSub,on && stampSub.text.Length > 0);
            if (!on)
            {
                if (floorOwed && Run.State == Phase.Fighting) WaveStamp();
                return;
            }
            float t = stampAge;
            float s = t < .07f ? Mathf.Lerp(1.9f,.93f,t/.07f) : t < .14f ? Mathf.Lerp(.93f,1,(t-.07f)/.07f) : 1;
            float a = t < stampHold ? 1 : 1-(t-stampHold)/.18f;
            float rise = t > stampHold ? -(t-stampHold)*60 : 0;
            // On its card it lands from closer by: a dark card twice its size would hide the fight for a blink.
            if (!PaperLook) s = t < .07f ? Mathf.Lerp(1.3f,.96f,t/.07f) : t < .14f ? Mathf.Lerp(.96f,1,(t-.07f)/.07f) : 1;
            var scale = new Scale(new Vector3(s,s,1));
            stamp.style.scale = stampShade.style.scale = scale;
            stamp.style.translate = new Translate(0,rise);
            stampShade.style.translate = new Translate(5,6+rise);
            stamp.style.opacity = stampShade.style.opacity = stampSub.style.opacity = a;
            stampBand.style.scale = scale;
            stampBand.style.opacity = a;
            stampBand.style.translate = new Translate(0,rise);
            if (!PaperLook) stampSub.style.translate = new Translate(0,rise);
        }

        void WaveStamp()
        {
            if (Run.State != Phase.Fighting && Run.State != Phase.Waiting) return;
            // A mask that rose by itself as the floor ended (MaskClimb.Growth.cs, RaiseUsed): its name, its level and what is new.
            if (Run.Raised.Count > 0)
            {
                int up = Run.Raised[0];
                Run.Raised.Clear();
                Stamp($"{Names[up].ToUpperInvariant()}  LEVEL {Run.Levels[up]}",Design.Hex(0xffd35a),72,ClimbBook.LevelWords[up,Run.Levels[up]-1],2.6f,true);
                stampRule = true;
                Sfx.Play("victory");
                // The floor's own name waits behind it (until 2026-12-23 "Slow hands" was never said after a level).
                floorOwed = Run.Wave == 1 && Run.CurrentTwist != ClimbTwist.None;
                return;
            }
            floorOwed = false;
            Foe boss = null, elite = null;
            foreach (var e in Run.Pack) { if (e.Boss) boss = e; if (e.Elite) elite = e; }
            var twist = Run.CurrentTwist;
            // The stamp's knock: lower for a boss, a mid boss and a twist (Fx/SfxClimb.cs: never twice at once).
            Sfx.Once("stamp",boss != null ? .78f : elite != null ? .86f : Run.Wave == 1 && twist != ClimbTwist.None ? .92f : 1);
            // All of them low in the all-around view: under the hero, above the row, never over him and the masks.
            if (boss != null) Stamp("BOSS",Design.Hex(0xff8a5c),88,Run.Tier > 0 ? Monster(boss.Source).Name.ToUpperInvariant() : $"WAVE {Run.Wave} / {Waves}",.8f,true);
            else if (elite != null) Stamp("MID BOSS",Design.Hex(0xff8a5c),80,Monster(elite.Source).Name.ToUpperInvariant(),.8f,true);
            // A deeper round opens on the rule it brings to the row.
            else if (Run.Wave == 1 && Run.Floor == 1 && Run.InRun && Run.Depth > 1)
            {
                Stamp("DEPTH "+Run.Depth,Brass,68,ClimbBook.DepthWords(Run.Depth)+(Run.Toll < 0 ? "" : "   ·   "+ClimbBook.CurseWords((ClimbCurse)Run.Toll)),2.4f,true);
                stampRule = true;
            }
            // So do the bell's curse and the printer's card, taken along from the town.
            else if (Run.Wave == 1 && Run.Floor == 1 && Run.Toll >= 0)
            {
                Stamp("THE BELL",Design.Hex(0xff8a5c),68,ClimbBook.CurseWords((ClimbCurse)Run.Toll),2.4f,true);
                stampRule = true;
            }
            else if (Run.Floor == 1 && Run.Printed >= 0 && Run.Wave == (Run.Toll >= 0 || Run.Depth > 1 ? 2 : 1))
            {
                Stamp(RowCards.Names[Run.Printed].ToUpperInvariant(),Brass,68,RowCards.Words((RowCard)Run.Printed,1),1.9f,true);
                stampRule = true;
            }
            // A floor with a twist opens on its name, with the door's own few words underneath, held long enough to read.
            else if (Run.Wave == 1 && twist != ClimbTwist.None) Stamp(ClimbBook.TwistName(twist).ToUpperInvariant(),Brass,68,DoorWords(twist),1.9f,true);
            // A climb with a road more than the one before opens on that: the one thing in it that is new.
            else if (Run.Wave == 1 && Run.Floor == 1 && Run.Roads > 1 && Run.Setup != null)
            {
                Stamp(ClimbBook.RoadWords(Run.Roads).ToUpperInvariant(),Brass,72,$"CLIMB {Run.Tier}  ·  {Place(Run.Floor).ToUpperInvariant()}",1.3f,true);
                stampRule = true;
            }
            else Stamp($"WAVE {Run.Wave} / {Waves}",Brass,64,
                Run.Wave == 1 ? $"FLOOR {Run.Floor}  ·  {Place(Run.Floor).ToUpperInvariant()}" : null,.62f,true);
        }

        void EndStamp()
        {
            if (Run.State == Phase.Lost) Stamp("DEFEATED",Design.Hex(0xff8f7a),76,null,.9f);
            // A run is climbs, a climb is floors, a floor is waves: no other words for them (2026-12-23, "one ladder, six names").
            else Stamp(Run.State == Phase.Won ? "CLIMB CLEAR" : "FLOOR CLEAR",Design.Hex(0xffd35a),86,null,.95f);
            // The climb won: its stinger (Fx/ClimbMusic.cs) plays instead of the synth fanfare, unless the music is off.
            if (Run.State == Phase.Won && ClimbMusic.Audible) return;
            Sfx.Play(Run.State == Phase.Lost ? "thud" : "victory");
        }

        // --- The row: joined groups as one glowing chunk, a bounce when a group grows, sparkles when it is ready ---

        bool rowBeating;
        // How far a block that can't turn the charge steps back (still plainly a block to click).
        const float StepBack = .82f;

        // The blocks sleep while nobody is in the light (MaskClimb.Asleep): dark, and a click only shakes one. As the first monster
        // steps in they light up from left to right.
        float rowDark = -1, wokeFor = 9;
        bool slept;
        float RowShade => 1-.62f*Mathf.Clamp01(rowDark);
        int shaken = -1;
        float shakeFor;
        // The word a click on a sleeping block gets, the first four times.
        int farAt, farTold;
        float farFor;
        void StillAsleep(int slot)
        {
            int first = 0;
            while (first+Run.Span(first) <= slot) first += Run.Span(first);
            shaken = first;
            shakeFor = .22f;
            Sfx.Once("tap",.7f,.12f);
            if (Knows(ClimbLesson.Far)) return;
            if (farFor <= 0 && ++farTold >= 4) Learn(ClimbLesson.Far);
            farAt = first;
            farFor = 1.4f;
        }

        void StepSleep(float dt)
        {
            bool asleep = Run.Asleep;
            if (rowDark < 0) { rowDark = asleep ? 1 : 0; slept = asleep; }
            if (slept && !asleep && Run.State == Phase.Fighting)
            {
                wokeFor = 0;
                shownCount = -1;
                if (Run.Row.Count > 0) Sfx.Once("pluck",1.1f,.3f);
            }
            else if (!slept && asleep) shownCount = -1;
            slept = asleep;
            rowDark = Mathf.MoveTowards(rowDark,asleep ? 1 : 0,dt*(asleep ? 5 : 9));
            float was = wokeFor;
            wokeFor += dt;
            for (int i = 0; i < Run.Row.Count; i++) if (was <= i*.028f && wokeFor > i*.028f) bounce[i] = 1;
            if (shakeFor <= 0) return;
            shakeFor -= dt;
            if (shaken < 0 || shaken >= Run.Row.Count || shakeFor <= 0) { shaken = -1; shownCount = -1; return; }
            float x = 5*Mathf.Sin(shakeFor*58)*Mathf.Clamp01(shakeFor/.22f);
            for (int i = shaken; i < shaken+Run.Span(shaken) && i < Run.Row.Count; i++) tiles[i].style.translate = new Translate(offsetX[i]+lean[i]+x,liftY[i]);
        }

        void StepRow(float dt,bool gold)
        {
            rowClock += dt;
            StepSleep(dt);
            var foe = Run.Charger;
            // Only a group big enough can turn a charge: the others step back a little while one comes. Only a little: a click
            // on one still casts (low or early, MaskClimbScreen.Play), so they must not look locked (2026-12-21: at .4 they
            // were read as locked). With no group big enough in the row nothing steps back. The row's one real "can't" is
            // the ice over a frozen block, and the Next card of a broken mask keeps the strong fade.
            // A charger still walking in to its mark can be hit with anything: the singles stay lit.
            // While others fight in front of it, a single still hits the nearest: only a charger that is the nearest dims them.
            bool charge = foe?.Rushing == true && !foe.Aimed && Run.Break <= 0 && foe.Enter <= 0 && foe == Run.Attacker && !Unmarked(ClimbLesson.Charge);
            bool dim = false;
            if (charge)
                for (int i = 0; i < Run.Row.Count && !dim; i += Run.Span(i))
                    dim = Run.Span(i) >= Run.SmashSize && Run.Row[i].Ice <= 0;
            int f = 0;
            for (int i = 0; i < Run.Row.Count; i += Run.Span(i))
            {
                int n = Run.Span(i), kind = Run.Row[i].Kind;
                bool answers = n >= Run.SmashSize && Run.Row[i].Ice <= 0;
                for (int j = i; j < i+n; j++) tiles[j].style.opacity = (dim && !answers && !Run.Row[i].Big ? StepBack : 1)*RowShade;
                if (n < 2) continue;
                var fuse = fuses[f];
                var halo = halos[f];
                f++;
                float x0 = 139+Pitch*i+offsetX[i]-6, x1 = 139+Pitch*(i+n-1)+offsetX[i+n-1]+87+6;
                float lift = Mathf.Min(liftY[i],0);
                fuse.style.left = x0;
                fuse.style.width = x1-x0;
                fuse.style.top = 19+lift;
                halo.style.left = x0-6;
                halo.style.width = x1-x0+12;
                halo.style.top = 13+lift;
                // Pulsing only for the leader at its crest; a group that turns a charge holds the charge's colour still.
                bool turns = shownCharge > 0 && answers && n >= shownNeed;
                float pulse = gold && !turns ? .5f+.5f*Mathf.Sin(rowClock*17) : 0;
                Color tint = Design.Hex(Tints[kind]);
                Color edge = turns ? ChargeColor(shownCharge,false) : gold ? Color.Lerp(Brass,Color.white,pulse) :
                    Color.Lerp(tint,Color.white,.15f);
                // On paper the group is one cut piece already: no glow behind it.
                Show(fuse,false);
                Show(halo,false);
                if (gold && rowClock >= twinkleAt)
                {
                    twinkleAt = rowClock+.06f;
                    bool top = Random.value < .5f;
                    Star(Random.Range(x0,x1),top ? 21+lift : 143+lift,Random.Range(-30f,30f),top ? -40 : 40,Random.Range(14f,24f),.32f);
                }
            }
            for (; f < Slots; f++) { Show(fuses[f],false); Show(halos[f],false); }
            // The leader at its crest: the lifted groups beat (a charge's groups only carry its colour, MaskClimbCharge.cs).
            if (gold || rowBeating)
            {
                float beat = 1+.06f*Mathf.Abs(Mathf.Sin(maskClock*12));
                for (int i = 0; i < Slots; i++)
                    if (bounce[i] <= 0) cards[i].style.scale = new Scale(Vector3.one*(gold && i < Run.Row.Count && liftY[i] <= -8 ? beat : 1));
                rowBeating = gold;
            }
            for (int i = 0; i < Slots; i++)
            {
                if (bounce[i] <= 0) continue;
                bounce[i] = Mathf.Max(0,bounce[i]-dt*5.5f);
                cards[i].style.scale = new Scale(Vector3.one*(1+.1f*Mathf.Sin(bounce[i]*Mathf.PI)));
                if (faces[i] != null) faces[i].style.scale = new Scale(Vector3.one*(1+.14f*Mathf.Sin(bounce[i]*Mathf.PI)));
            }
            foreach (var s in stars) s.Step(dt);
        }

        void Star(float x,float y,float vx,float vy,float size,float life)
        {
            ClimbStar free = stars[0];
            foreach (var s in stars) if (s.Age >= s.Life) { free = s; break; }
            free.Start(x,y,vx,vy,size,life);
        }

        /// <summary>A white star burst where a group was played; bigger groups throw more and bigger stars.</summary>
        void Flare(float x,float y,int size)
        {
            int count = 3+size*3;
            for (int i = 0; i < count; i++)
            {
                float a = (i+Random.value*.5f)/count*Mathf.PI*2, speed = Random.Range(160f,260f+80*size);
                Star(x,y,Mathf.Cos(a)*speed,Mathf.Sin(a)*speed*.7f,Random.Range(16f,22f+6*size),.34f+.04f*size);
            }
            Star(x,y,0,0,46+18*size,.22f);
        }
    }

    /// <summary>A four-pointed white star in the row's sparkle layer: it pops, twinkles and fades.</summary>
    internal sealed class ClimbStar : VisualElement
    {
        /// <summary>The paper look: white stars vanish on cream, so they are drawn in amber and brown ink.</summary>
        public static bool Paper;
        bool drawnPaper;
        public float Age = 9, Life = 1;
        float x, y, vx, vy, size;

        public ClimbStar(VisualElement parent)
        {
            pickingMode = PickingMode.Ignore;
            usageHints = UsageHints.DynamicTransform;
            Ui.Place(this,0,0);
            Ui.Size(this,40,40);
            style.display = DisplayStyle.None;
            parent.Add(this);
            generateVisualContent += Draw;
        }

        public void Start(float x0,float y0,float vx0,float vy0,float side,float life)
        {
            x = x0; y = y0; vx = vx0; vy = vy0; size = side; Life = life; Age = 0;
            style.display = DisplayStyle.Flex;
            if (drawnPaper != Paper) { drawnPaper = Paper; MarkDirtyRepaint(); }
        }

        public void Step(float dt)
        {
            if (Age >= Life) return;
            Age += dt;
            if (Age >= Life) { style.display = DisplayStyle.None; return; }
            x += vx*dt;
            y += vy*dt;
            vx *= 1-4*dt;
            vy *= 1-4*dt;
            float u = Age/Life, pop = u < .2f ? u/.2f : 1-(u-.2f)/.8f;
            float k = size/40*pop;
            style.translate = new Translate(x-20,y-20);
            style.scale = new Scale(new Vector3(k,k,1));
            style.rotate = new Rotate(new Angle(Age*160));
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            void Star4(float r,float w,Color c)
            {
                p.fillColor = c;
                p.BeginPath();
                p.MoveTo(new Vector2(20,20-r));
                p.LineTo(new Vector2(20+w,20-w));
                p.LineTo(new Vector2(20+r,20));
                p.LineTo(new Vector2(20+w,20+w));
                p.LineTo(new Vector2(20,20+r));
                p.LineTo(new Vector2(20-w,20+w));
                p.LineTo(new Vector2(20-r,20));
                p.LineTo(new Vector2(20-w,20-w));
                p.ClosePath();
                p.Fill();
            }
            if (drawnPaper)
            {
                Star4(20,5,new Color(.85f,.55f,.08f,.7f));
                Star4(15,2.6f,new Color(.42f,.22f,.05f,1));
                return;
            }
            Star4(20,5,new Color(1,.92f,.6f,.55f));
            Star4(16,3,Color.white);
        }
    }
}
