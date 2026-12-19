using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Drakepg.Rules;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;

namespace Drakepg
{
    public sealed partial class MaskClimbScreen : GameScreen
    {
        public MaskClimb Run { get; }
        static readonly string[] Places = { "Thornwood", "The crossing", "The fen", "The Thornheart" };
        static readonly string[,] Upgrades = {
            { "Pierce the line", "Double shot", "Triple shot", "Through the pack" },
            { "Set foes alight", "Death burst", "Wildfire", "Inferno" },
            { "Reap souls", "Piercing souls", "Burning souls", "Drain life" }
        };
        static readonly string[,] Descriptions = {
            { "Arrows pass through enemies.", "Fire a second arrow with every bow attack.",
              "Add a third arrow to each volley.", "Every arrow flies through the entire pack." },
            { "Fire burns enemies over time.", "Burning enemies explode when they die.",
              "Explosions set nearby enemies on fire.", "Explosions deal more than twice the damage." },
            { "A cursed foe's soul goes to the mask: three more shots. Two souls at most.", "Soul shots pass through three enemies.",
              "Soul shots set enemies on fire.", "Each soul you take mends your weakest mask by 7." }
        };
        static readonly Color Ink = Design.Hex(0x10232b), Cream = Design.Hex(0xffefd0),
            Brass = Design.Hex(0xf6c776), Muted = Design.Hex(0xbdd2cb);
        readonly VisualElement[] tiles = new VisualElement[Slots];
        readonly ClimbMask[] badge = new ClimbMask[Slots], extra = new ClimbMask[Slots];
        readonly ClimbCard[] cards = new ClimbCard[Slots];
        readonly ClimbBox[] fuses = new ClimbBox[Slots], halos = new ClimbBox[Slots];
        readonly ClimbStar[] stars = new ClimbStar[18];
        readonly float[] bounce = new float[Slots];
        readonly int[] bestGroup = new int[3];
        readonly Label[] lengths = new Label[Slots];
        const int Pitch=93;
        const float Settle=.092f;
        readonly float[] fromX=new float[Slots], offsetX=new float[Slots], liftY=new float[Slots];
        int joinRight=-1, giftKind;
        float giftOrigin, slideDuration, arriving;
        Label left, guardText, clock, wave, spaceLabel;
        VisualElement draw, focus, guard, wind, zone, fill, overlay, slowCue, sparkles;
        // Boxes that pulse every frame are drawn as shapes (ClimbBox), never baked.
        ClimbBox guardBox, spaceKey;
        ClimbCard nextCard;
        bool paused, cleared;
        float linger, impactSlow, guardFlash, slowCueTime, rowClock, twinkleAt;
        int hover = -1;
        int shownKills=-1, shownSecond=-1, shownWave=-1;
        int shownCount=-1, shownHover=-1;
        bool shownGold, shownOpening;
        float slideTime;
        int priorRate;
        public MaskClimbScreen(MaskClimb run = null) { Run = run ?? new MaskClimb(Environment.TickCount); }

        public override void Enter()
        {
            priorRate=Application.targetFrameRate;
            if (priorRate==60 && QualitySettings.vSyncCount==0)
            {
                int refresh=Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
                // Two opportunities for input per refresh on a slower display. Bound GPU work.
                Application.targetFrameRate=Mathf.Clamp(refresh<100 ? 2*refresh : refresh,120,240);
            }
            Root.AddToClassList(FeltPass.Keep);
            // Right mouse is reserved for slow motion, including when held over a button.
            Root.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) e.StopPropagation(); }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerUpEvent>(e => { if (e.button != 0) e.StopPropagation(); }, TrickleDown.TrickleDown);
            MakeStage();
            Header();
            Hand();
            Sync(0);
        }

        static VisualElement Panel(VisualElement parent, float x, float y, float w, float h)
            => Ui.Rect(parent,x,y,w,h,Design.Hex(0x10212a,.95f),10,1.5f,Design.Hex(0xbea266));
        static Label Title(VisualElement parent, float x, float y, string name, float size, Color ink)
        {
            var l = Ui.Text(parent,x,y,name,size,ink,false,.5f,.5f);
            Fonts.Title(l);
            return l;
        }

        static void Click(VisualElement target, Action action)
        {
            target.pickingMode = PickingMode.Position;
            target.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button == 0) { e.StopPropagation(); action(); }
            });
        }

        const float FocusWidth = 220;

        void Header()
        {
            // Health is on each mask now; the corner keeps only the slow-time meter.
            var slow = Ui.Rect(Root,20,16,300,30,Design.Hex(0x080b12,.66f),9);
            Ui.Text(slow,14,15,"SLOW",13,Muted,true,0,.5f);
            Ui.Rect(slow,66,12,FocusWidth,6,Design.Hex(0x1d3236),3);
            focus = Ui.Rect(slow,66,12,FocusWidth,6,Design.Hex(0x69dbdf),3);
            // Floor, wave, kills and time stay small at the top right. The top centre is kept for the stamps.
            wave = Ui.Text(Root,1196,22,"",15,Brass,true,1,.5f,stroke:true);
            left = Ui.Text(Root,1196,43,"",15,Cream,true,1,.5f,stroke:true);
            clock = Ui.Text(Root,1196,62,"",14,Muted,true,1,.5f,stroke:true);
            new UiButton(Root,1238,40,"II",Pause,50,46,18);
            // The swing meter rides on the attacker, under its health bar (Sync places it).
            wind = Ui.Rect(bars,0,0,94,9,Design.Hex(0x0a0d14,.92f),4);
            zone = Ui.Rect(wind,1,1,0,7,Brass,3);
            fill = Ui.Rect(wind,1,1,0,7,Cream,3);
            wind.usageHints = UsageHints.DynamicTransform;
            MakeStamps();
        }

        void Hand()
        {
            var tray = Ui.Rect(Root,0,540,1280,180,Design.Hex(0x0a0d14,.98f));
            Ui.Rect(tray,0,0,1280,2,Design.Hex(0x7a6440));
            Ui.Text(tray,74,26,"NEXT",13,Muted,true,.5f,.5f);
            nextCard = new ClimbCard(tray,46,42,56,74,0);
            Ui.Border(Ui.Rect(tray,44,40,60,78,Color.clear,7),2,Design.Hex(0x39424f));
            // Draw all the empty wells first, below the moving cards. Joined groups glow between wells and cards.
            for (int i=0;i<Slots;i++)
                Ui.Rect(tray,138+Pitch*i,24,87,116,Design.Hex(0x141a24),9,1,Design.Hex(0x252d39));
            for (int i=0;i<Slots;i++)
            {
                halos[i] = new ClimbBox(tray,0,14,10,136,16);
                fuses[i] = new ClimbBox(tray,0,18,10,128,13);
                Show(halos[i],false);
                Show(fuses[i],false);
            }
            for (int i = 0; i < Slots; i++)
            {
                int slot = i;
                var tile = tiles[i] = Ui.Rect(tray,139+Pitch*i,25,87,114,Ink,9,2,Muted);
                tile.name="climb-mask-"+i;
                tile.style.overflow = Overflow.Hidden;
                cards[i] = new ClimbCard(tile,0,0,83,110,0);
                cards[i].usageHints = UsageHints.DynamicTransform;
                badge[i] = new ClimbMask(tile,64,90,32,0);
                extra[i] = new ClimbMask(tile,19,90,32,0);
                lengths[i] = Ui.Text(tile,68,14,"",19,Cream,true,.5f,.5f,stroke:true);
                Fonts.Heavy(lengths[i]);
                tile.RegisterCallback<PointerEnterEvent>(_ => hover = slot);
                tile.RegisterCallback<PointerLeaveEvent>(_ => { if (hover == slot) hover = -1; });
                Click(tile, () => Play(slot));
            }
            sparkles = Ui.Rect(tray,0,0,1280,180,Color.clear);
            for (int i=0;i<stars.Length;i++) stars[i]=new ClimbStar(sparkles);
            draw = Ui.Rect(tray,138,148,0,3,Brass,2);
            guard = Ui.Rect(tray,1009,24,236,116,Color.clear);
            guardBox = new ClimbBox(guard,0,0,236,116,12);
            guardBox.Set(Design.Hex(0x2a323c),Brass,2);
            guardText = Title(guard,118,44,"Defend",30,Cream);
            guardText.style.width = 224;
            guardText.style.unityTextAlign = TextAnchor.MiddleCenter;
            spaceKey = new ClimbBox(guard,76,74,84,28,6);
            spaceKey.Set(Design.Hex(0x0e1219),Design.Hex(0xbdb39a),2);
            spaceLabel = Ui.Text(spaceKey,42,14,"SPACE",14,Cream,true,.5f,.5f);
            Fonts.Heavy(spaceLabel);
            Click(guard,DefendNow);
            // Slow motion: a small mouse sign at the start of the first floor, then gone.
            slowCue = Ui.Rect(tray,1086,148,140,26,Color.clear);
            var mouse = Ui.Rect(slowCue,0,2,16,22,Design.Hex(0x1c222c),8,2,Muted);
            Ui.Rect(mouse,7,1,6,8,Brass,3);
            Ui.Text(slowCue,24,13,"HOLD  ·  SLOW",13,Muted,true,0,.5f);
            Show(slowCue,Run.Floor==1);
        }

        bool Rising => Run.Lifting || (Run.Attacker?.Airborne == true && !Run.Attacker.Aimed &&
            Run.Attacker.Flight < Run.Attacker.CrestStart);

        public void Play(int slot)
        {
            if (!InputEnabled || paused || overlay != null || slot < 0 || slot >= Run.Row.Count) return;
            int start = 0;
            while (start+Run.Span(start) <= slot) start += Run.Span(start);
            int kind = Run.Row[start].Kind;
            int size = Run.Span(start);
            bool joined = Run.Bridges(start,size);
            bool early = size>1 && Rising;
            bool tooFar = size>1 && Run.Attacker?.Rushing==true && !Run.Attacker.InReach && !Run.Attacker.Aimed;
            float flareX = 139+Pitch*(start+.5f*(size-1))+43+.5f*(offsetX[start]+offsetX[start+size-1]);
            if (!Run.Play(slot)) return;
            CloseRow(start,size,joined,kind);
            shownCount = -1;
            Cast(kind,size);
            Flare(flareX,82,size);
            if (early || tooFar) Stamp("EARLY",Cream,46,tooFar ? "OUT OF REACH" : "LOW SHOT",.42f);
            Sync(0);
        }

        public void DefendNow()
        {
            if (!InputEnabled || paused || overlay != null || !Run.Defend()) return;
            guardFlash = 1;
            Sfx.Play("swish",1.12f);
        }

        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        void CloseRow(int start,int count,bool joined,int kind)
        {
            if (joinRight>=0) JoinMarks(1,0);
            joinRight=joined ? start : -1;
            giftKind=kind;
            giftOrigin=Pitch*(start+.5f*(count-1))+43+.5f*(offsetX[start]+offsetX[start+count-1]);
            arriving=0;
            // Retarget from the current positions, including any previous move still in flight.
            for (int i=0;i<Run.Row.Count;i++)
                fromX[i]=i<start ? offsetX[i] : offsetX[i+count]+Pitch*count;
            for (int i=Run.Row.Count;i<Slots;i++) fromX[i]=offsetX[i]=0;
            slideDuration=.099f+count*.019f;
            // Only a hand reaching the right edge needs to hurry to make room for a draw.
            int last=Run.Row.Count-1;
            if(last>=0 && fromX[last]>(Slots-2-last)*Pitch)
                slideDuration=Mathf.Max(.001f,Mathf.Min(slideDuration,(1-Run.DrawProgress)*Run.DrawPeriod));
            slideTime=slideDuration+Settle;
            hover=-1;
        }

        /// <summary>A mask broke: its blocks fall out of the row and the rest slide together.</summary>
        void CrumbleRow(int kind)
        {
            if (shownCount<0) return;
            if (joinRight>=0) { JoinMarks(1,0); joinRight=-1; }
            int kept=0;
            for (int i=0;i<shownCount;i++)
            {
                if (cards[i].Kind!=kind)
                {
                    fromX[kept]=offsetX[i]+Pitch*(i-kept);
                    kept++;
                    continue;
                }
                var tray=tiles[i].parent;
                var ghost=Ui.Rect(tray,139+Pitch*i+offsetX[i],25+liftY[i],87,114,Design.Hex(Darks[kind]),9,2,Design.Hex(0x5f5850));
                ghost.pickingMode=PickingMode.Ignore;
                new ClimbCard(ghost,0,0,83,110,kind);
                float spin=(i%2==0 ? 1 : -1)*(14+6*(i%3));
                Anim.Float(0,1,.42f,u =>
                {
                    ghost.style.translate=new Translate(spin*.6f*u,60*u*u);
                    ghost.style.rotate=new Rotate(spin*u);
                    ghost.style.opacity=1-u*u;
                },Ease.Linear).OnComplete(() => ghost.RemoveFromHierarchy());
            }
            for (int i=kept;i<Slots;i++) fromX[i]=offsetX[i]=0;
            arriving=0;
            slideDuration=.16f;
            slideTime=slideDuration+Settle;
            // Redraw the row from the rules' new order on the next Sync.
            shownCount=-1;
            hover=-1;
        }

        void MoveRow(float dt)
        {
            slideTime=Mathf.Max(0,slideTime-dt);
            arriving=Mathf.Max(0,arriving-dt);
            float u=slideTime>Settle ? Mathf.Clamp01(1-(slideTime-Settle)/slideDuration) : 1;
            float remaining=1-Mathf.Lerp(u,Mathf.SmoothStep(0,1,u),.6f);
            float bump=slideTime>0 && slideTime<Settle ? Mathf.Sin(Mathf.PI*slideTime/Settle) : 0;
            for(int i=0;i<Run.Row.Count;i++)
            {
                bool moving=fromX[i]>0;
                float x=fromX[i]*remaining-(moving ? bump*3 : 0);
                offsetX[i]=x;
                float hop=moving ? 22*u*(1-u) : 0;
                float entry=i==Run.Row.Count-1 ? 6*arriving/.1f : 0;
                tiles[i].style.translate=new Translate(x,liftY[i]-hop+entry);
            }
            if (joinRight>=0)
            {
                JoinMarks(u,bump);
                if (slideTime==0) joinRight=-1;
            }
        }

        void JoinMarks(float u,float bump)
        {
            // Two copies of the spent mask become the power badges on the joining cards.
            for(int i=joinRight-1;i<=joinRight;i++)
            {
                bool first=badge[i].Kind==giftKind;
                var mark=first ? badge[i] : extra[i];
                float dx=giftOrigin-Pitch*i-offsetX[i]-(first ? 71 : 24);
                mark.style.translate=new Translate(-17+dx*(1-u),-17-(18-53*u)*(1-u));
                mark.style.scale=new Scale(Vector3.one*(1+.29f*(1-u)+bump*.17f));
            }
        }

        void Sync(float dt)
        {
            focus.style.width = FocusWidth*Run.Focus/MaxFocus;
            draw.style.width = (Slots*Pitch-6)*Run.DrawProgress;
            if (shownKills!=Run.Kills)
            {
                shownKills=Run.Kills;
                left.text = $"{shownKills} / {Run.Total} defeated";
            }
            if (shownSecond!=(int)Run.Time)
            {
                shownSecond=(int)Run.Time;
                clock.text = $"{shownSecond/60}:{shownSecond%60:00}";
            }
            nextCard.Kind = Run.Next;
            // A broken mask's block is drawn and dropped: its Next card fades.
            nextCard.style.opacity = Run.Broken(Run.Next) ? .28f : 1;
            if(shownWave!=Run.Wave)
            {
                shownWave=Run.Wave;
                wave.text = $"FLOOR {Run.Floor}/{Last}  ·  WAVE {shownWave}/{Waves}";
                WaveStamp();
            }
            var foe = Run.Attacker;
            bool gap = Run.Break > 0;
            bool landing = foe?.LandingStrike == true;
            bool flight = foe?.Airborne == true && !foe.Aimed && !landing;
            bool gold = foe?.AtCrest == true || foe?.InReach == true;
            float fraction = flight ? foe.Flight : (foe?.SwingProgress ?? 0) / Windup;
            float startZone = flight ? foe.CrestStart : 1-GuardTime/Windup;
            bool ready = Run.GuardWindow;
            bool lifting = Run.LiftBeforeStrike;
            // The swing meter sits under the attacker's health bar: where the eyes already are.
            Actor marked = null;
            bool meter = !gap && foe != null && (flight || (fraction>0 && !foe.Aimed && !foe.Rushing)) &&
                actors.TryGetValue(foe,out marked);
            Show(wind,meter);
            if (meter)
            {
                wind.style.translate = new Translate(marked.MeterX,marked.MeterY+15);
                Show(zone,!lifting);
                zone.style.left = 1+92*startZone;
                zone.style.width = 92*(1-startZone*(flight?2:1));
                zone.style.backgroundColor = flight ? Brass : Design.Hex(0xf79641);
                fill.style.left = flight ? 92*fraction-1 : 1;
                fill.style.top = flight ? -3 : 1;
                fill.style.height = flight ? 13 : 7;
                fill.style.width = flight ? 4 : 92*Mathf.Clamp01(fraction);
            }
            guardText.text = gap ? "Resting" : foe?.Rushing == true ? "Can't block" : Run.Guard > 0 ? "Braced" : Run.Rest > 0 ? $"Ready in {Run.Rest:0.0}" : "Defend";
            // A warm pulse while a block would land, a bright flash on the press.
            guardFlash = Mathf.Max(0,guardFlash-dt*4.5f);
            float pulse = ready && foe?.Rushing!=true ? .5f+.5f*Mathf.Sin(Run.Time*18) : 0;
            Color baseColor = Run.Guard > 0 ? Design.Hex(0x27776b) : ready ? Design.Hex(0xb5532c) : Design.Hex(0x2a323c);
            guardBox.Set(Color.Lerp(baseColor,Design.Hex(0xfff0c8),guardFlash*.85f),ready ? Color.Lerp(Brass,Color.white,pulse) : Brass,ready ? 3+2*pulse : 2);
            guard.style.scale = new Scale(Vector3.one*(1+.05f*guardFlash+.025f*pulse));
            guard.style.opacity = gap || foe?.Rushing == true ? .5f : 1;
            spaceKey.Set(ready || guardFlash>0 ? Color.Lerp(Design.Hex(0x0e1219),Brass,Mathf.Max(pulse,guardFlash)) : Design.Hex(0x0e1219),Design.Hex(0xbdb39a),2);
            spaceLabel.style.color = ready || guardFlash>.3f ? Ink : Cream;
            bool opening = Run.State == Phase.Waiting && Run.Floor == 1;
            if (shownCount>=0 && shownCount<Run.Row.Count)
            {
                // A draw during a long slide follows the moving tail, even for the same mask.
                fromX[shownCount]=shownCount>0 && slideTime>0 ? fromX[shownCount-1] : 0;
                arriving=.1f;
            }
            if (shownCount!=Run.Row.Count || shownOpening!=opening || shownGold!=gold || shownHover!=hover)
                RefreshRow(opening,gold);
            if (slideTime>0 || arriving>0) MoveRow(dt);
            StepRow(dt,gold);
            slowCueTime += dt;
            if (slowCue.style.display == DisplayStyle.Flex)
            {
                slowCue.style.opacity = Mathf.Clamp01((7-slowCueTime)*.8f);
                if (slowCueTime>7) Show(slowCue,false);
            }
        }

        void RefreshRow(bool opening, bool gold)
        {
            shownCount=Run.Row.Count;
            shownOpening=opening;
            shownHover=hover;
            shownGold=gold;
            // A group that grew (a draw joined it, or a gap closed) bounces once.
            Span<int> best = stackalloc int[3];
            for (int i=0;i<Run.Row.Count;i+=Run.Span(i)) best[Run.Row[i].Kind]=Math.Max(best[Run.Row[i].Kind],Run.Span(i));
            for (int i=0; i<Slots; i++)
            {
                bool on = i < Run.Row.Count;
                Show(tiles[i],on);
                if (!on) continue;
                var t = Run.Row[i];
                var tile = tiles[i];
                int first = 0;
                while (first + Run.Span(first) <= i) first += Run.Span(first);
                int n = Run.Span(first);
                if (n>1 && n==best[t.Kind] && n>bestGroup[t.Kind]) bounce[i]=1;
                bool smash = gold && n > 1;
                bool hot = hover >= first && hover < first+n;
                cards[i].Kind=t.Kind;
                liftY[i]=smash ? -8 : hot || (opening && i==2) ? -5 : 0;
                tile.style.translate=new Translate(offsetX[i],liftY[i]);
                tile.style.backgroundColor = Design.Hex(Darks[t.Kind]);
                bool accent = smash || (opening && i == 2);
                Ui.Border(tile, accent || hot ? 4 : 2, accent ? Brass : hot || t.Gift!=0 ? Cream : n>1 ? Design.Hex(Tints[t.Kind]) : Design.Hex(0x3a4452));
                lengths[i].text = first == i && n > 1 ? "×"+n : "";
                int marks = 0;
                for(int m = 0; m<3; m++) if (Has(t.Gift,m)) (marks++ == 0 ? badge[i] : extra[i]).Kind = m;
                Show(badge[i],marks>0);
                Show(extra[i],marks>1);
            }
            for (int k=0;k<3;k++) bestGroup[k]=best[k];
        }

        public override void Tick(float dt)
        {
            if (!InputEnabled) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Pause();
            if (paused || overlay != null) return;
#if UNITY_EDITOR || DRAKEPG_SELFTEST
            ClimbBenchmark.BeginTick();
#endif
            if (keys != null && keys.spaceKey.wasPressedThisFrame) DefendNow();
            float before = Run.Time;
            bool teach = Run.Floor == 1 && Run.Wave == 1 && Run.Attacker?.Airborne == true && !Run.Attacker.Aimed;
            bool teachRush = Run.Floor==1 && Run.Attacker?.Rushing==true && Run.Attacker.Stride>.42f;
            // Hit stop holds the fight still for a few frames (drawing only: the rules just get no time), then the
            // short slow tail of an impact.
            float rate = hitStop > 0 ? 0 : impactSlow > 0 ? .28f : teach ? .55f : teachRush ? .66f : 1;
            if (hitStop > 0) hitStop = Mathf.Max(0,hitStop-dt);
            else
            {
                impactSlow = Mathf.Max(0,impactSlow-dt);
                stopRest = Mathf.Max(0,stopRest-dt);
            }
            Run.Advance(Mathf.Min(dt,.12f)*rate,Mouse.current?.rightButton.isPressed == true);
            float step = Run.Time - before;
            bool ended = Run.State != Phase.Fighting && Run.State != Phase.Waiting;
            Anim.TimeScale = ended ? 1 : rate*(Run.Slowing ? .25f : 1);
            Paint(Run.State == Phase.Fighting ? step : dt);
            Feel(dt,ended ? 1 : rate*(Run.Slowing ? .25f : 1));
            Sync(dt);
            StepStamp(dt);
            if (ended && !cleared) { cleared = true; EndStamp(); }
            if (ended && (linger += dt) >= 1.15f) Result();
#if UNITY_EDITOR || DRAKEPG_SELFTEST
            ClimbBenchmark.EndTick();
#endif
        }

        public void Choose(int kind)
        {
            if (!InputEnabled || paused || overlay == null || !Run.Choose(kind)) return;
            Sfx.Play("swish");
            GameRoot.I.Go(new MaskClimbScreen(Run),.12f);
        }

        void Pause()
        {
            if (!InputEnabled || (!paused && overlay != null)) return;
            paused = !paused;
            Anim.TimeScale = paused ? 0 : 1;
            if (!paused) { overlay.RemoveFromHierarchy(); overlay = null; return; }
            overlay = Ui.Rect(Root,0,0,1280,720,Design.Hex(0x0b1620,.81f),blocksClicks:true);
            Title(overlay,640,190,"Climb paused",44,Cream);
            new UiButton(overlay,640,291,"Resume",Pause,310);
            new UiButton(overlay,640,365,"Restart climb",Restart,310);
            new UiButton(overlay,640,439,"Campaign",Campaign,310);
            new UiButton(overlay,640,513,"Title",TitleScreen,310);
        }

        void Restart() { Anim.TimeScale = 1; GameRoot.I.Go(new MaskClimbScreen()); }
        void Campaign() { Anim.TimeScale = 1; GameRoot.I.PlayMage(); }
        void TitleScreen() { Anim.TimeScale = 1; GameRoot.I.Go(new Drakepg.TitleScreen()); }

        void Result()
        {
            overlay = Ui.Rect(Root,0,0,1280,720,Design.Hex(0x0c1820,.84f),blocksClicks:true);
            if (Run.State == Phase.Choosing)
            {
                Ui.Text(overlay,640,93,$"FLOOR {Run.Floor} CLEARED",21,Brass,true,.5f,.5f);
                Title(overlay,640,148,"Strengthen a mask",49,Cream);
                Ui.Text(overlay,640,193,"Choose one upgrade for this climb. Every mask mends 10; a broken one comes back.",21,Muted,false,.5f,.5f);
                for (int i=0;i<3;i++)
                {
                    int kind = i, lv = Run.Levels[i];
                    var card = Panel(overlay,89+i*375,247,352,341);
                    Ui.Border(card,2,Design.Hex(Tints[i]));
                    card.pickingMode = PickingMode.Position;
                    new ClimbMask(card,176,68,113,i);
                    Ui.Text(card,176,142,$"{Names[i]}    Lv {lv+1}",20,Design.Hex(Tints[i]),true,.5f,.5f);
                    Title(card,176,184,Upgrades[i,lv],31,Cream);
                    Ui.Text(card,176,236,Descriptions[i,lv],20,Cream,false,.5f,.5f,294,align:TextAnchor.MiddleCenter);
                    new UiButton(card,176,299,"Choose",()=>Choose(kind),194,48);
                    card.RegisterCallback<PointerEnterEvent>(_=>card.style.backgroundColor = Design.Hex(0x243b43));
                    card.RegisterCallback<PointerLeaveEvent>(_=>card.style.backgroundColor = Ink);
                    card.RegisterCallback<ClickEvent>(_=>Choose(kind));
                }
                Ui.Text(overlay,640,643,"Next   ·   "+Places[Run.Floor],22,Brass,true,.5f,.5f);
            }
            else
            {
                bool won = Run.State == Phase.Won;
                Ui.Text(overlay,640,158,$"FLOOR {Run.Floor}   /   {Last}",21,Brass,true,.5f,.5f);
                Title(overlay,640,216,won ? "The Spire is clear" : "The climb ends here",52,Cream);
                var blocks = Run.Parries == 1 ? "1 timed block" : $"{Run.Parries} timed blocks";
                Ui.Text(overlay,640,275,$"{Run.Smashes} smashes    ·    {Run.Reversals} reversals    ·    {Run.Joined} joins    ·    {blocks}",23,Cream,false,.5f,.5f);
                for(int i=0;i<3;i++)
                {
                    new ClimbMask(overlay,440+i*200,363,100,i);
                    Ui.Text(overlay,440+i*200,436,$"{Names[i]}   Lv {Run.Levels[i]}",19,Design.Hex(Tints[i]),true,.5f,.5f);
                }
                new UiButton(overlay,640,531,"Climb again",Restart,280,64,25);
                new UiButton(overlay,640,610,"Title",TitleScreen,180,48,20);
            }
        }

        public override void Exit()
        {
            Anim.TimeScale = 1;
            Application.targetFrameRate=priorRate;
        }
    }
}
