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
            { "Raise the fallen", "Piercing souls", "Burning souls", "Drain life" }
        };
        static readonly string[,] Descriptions = {
            { "Arrows pass through enemies.", "Fire a second arrow with every bow attack.",
              "Add a third arrow to each volley.", "Every arrow flies through the entire pack." },
            { "Fire burns enemies over time.", "Burning enemies explode when they die.",
              "Explosions set nearby enemies on fire.", "Explosions deal more than twice the damage." },
            { "Cursed foes rise for three attacks. Up to two allies.", "Your allies shoot through three enemies.",
              "Allies set enemies on fire with every hit.", "Recover 7 health each time you raise an ally." }
        };
        static readonly Color Ink = Design.Hex(0x10232b), Cream = Design.Hex(0xffefd0),
            Brass = Design.Hex(0xf6c776), Muted = Design.Hex(0xbdd2cb);
        readonly VisualElement[] tiles = new VisualElement[Slots];
        readonly ClimbMask[] masks = new ClimbMask[Slots], badge = new ClimbMask[Slots], extra = new ClimbMask[Slots];
        readonly Label[] lengths = new Label[Slots];
        const int Pitch=93;
        const float Settle=.092f;
        readonly float[] fromX=new float[Slots], offsetX=new float[Slots], liftY=new float[Slots];
        int joinRight=-1, giftKind;
        float giftOrigin, slideDuration, arriving;
        Label help, hpText, left, guardText, announce, windText, clock, wave;
        VisualElement hp, draw, focus, guard, wind, zone, fill, overlay;
        ClimbMask next, worn;
        bool paused;
        float messageTime, linger, impactSlow;
        int hover = -1;
        string message, hoverHint;
        int shownHP=-1, shownKills=-1, shownSecond=-1, shownWave=-1;
        int shownCount=-1, shownHover=-1, shownBreak=-1;
        bool shownGold, shownOpening, hasGroup, hasSingle;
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

        void Header()
        {
            var health = Panel(Root, 24, 22, 303, 80);
            Ui.Text(health,19,21,"HEALTH",16,Cream,true,0,.5f);
            hpText = Ui.Text(health,284,21,"",19,Cream,true,1,.5f);
            Ui.Rect(health,18,37,266,16,Design.Hex(0x492f36),4);
            hp = Ui.Rect(health,18,37,266,16,Design.Hex(0xea6860),4);
            focus = Ui.Rect(health,18,61,266,6,Design.Hex(0x69dbdf),3);
            var head = Panel(Root,438,12,404,84);
            wave = Ui.Text(head,202,18,"",17,Brass,true,.5f,.5f);
            Title(head,202,50,Places[Run.Floor-1],32,Cream);
            for (int j = 0; j < Last; j++) Ui.Rect(head,97+54*j,75,48,3, j < Run.Floor ? Brass : Design.Hex(0x3f5154),1);
            var score = Panel(Root,961,22,195,66);
            left = Ui.Text(score,97,20,"",20,Cream,true,.5f,.5f);
            clock = Ui.Text(score,97,46,"",16,Muted,true,.5f,.5f);
            new UiButton(Root,1207,55,"Pause",Pause,94,50,18);
            wind = Panel(Root,430,121,420,60);
            windText = Ui.Text(wind,210,18,"",19,Cream,true,.5f,.5f,390,align:TextAnchor.MiddleCenter);
            Ui.Rect(wind,16,37,388,10,Design.Hex(0x5b4741),4);
            zone = Ui.Rect(wind,16,37,0,10,Brass,4);
            fill = Ui.Rect(wind,16,37,0,10,Cream,4);
            announce = Ui.Text(Root,640,211,"",30,Cream,true,.5f,.5f,302,true,TextAnchor.MiddleCenter);
            announce.style.backgroundColor = Design.Hex(0x10212a,.91f);
            announce.style.paddingBottom = announce.style.paddingTop = 4;
            Ui.Round(announce,9);
            announce.style.unityTextOutlineWidth = .27f;
            announce.style.unityTextOutlineColor = Ink;
        }

        void Hand()
        {
            var tray = Ui.Rect(Root,0,535,1280,185,Design.Hex(0x10212a,.97f));
            Ui.Rect(tray,0,0,1280,3,Brass);
            help = Ui.Text(tray,640,23,"",21,Cream,true,.5f,.5f,1190,align:TextAnchor.MiddleCenter);
            Ui.Text(tray,74,63,"NEXT",16,Muted,true,.5f,.5f);
            next = new ClimbMask(tray,74,104,57,0);
            // Draw all the empty wells first, below the moving cards.
            for (int i=0;i<Slots;i++)
                Ui.Rect(tray,138+Pitch*i,46,87,87,Design.Hex(0x20343c),9,1,Design.Hex(0x3a4b4d));
            for (int i = 0; i < Slots; i++)
            {
                int slot = i;
                var tile = tiles[i] = Ui.Rect(tray,139+Pitch*i,47,87,87,Ink,9,2,Muted);
                tile.name="climb-mask-"+i;
                masks[i] = new ClimbMask(tile,41,40,74,0);
                badge[i] = new ClimbMask(tile,69,66,34,0);
                extra[i] = new ClimbMask(tile,22,66,34,0);
                lengths[i] = Ui.Text(tile,73,11,"",16,Cream,true,.5f,.5f,stroke:true);
                tile.RegisterCallback<PointerEnterEvent>(_ => hover = slot);
                tile.RegisterCallback<PointerLeaveEvent>(_ => { if (hover == slot) hover = -1; });
                Click(tile, () => Play(slot));
            }
            draw = Ui.Rect(tray,138,140,0,3,Brass,2);
            for (int i = 0; i < 3; i++)
            {
                int x = 169+226*i;
                new ClimbMask(tray,x,163,29,i);
                var name = Ui.Text(tray,x+21,163,$"{Names[i]}   Lv {Run.Levels[i]}",17,Design.Hex(Tints[i]),true,0,.5f);
                int type = i;
                Tooltip.Attach(name,Names[type],Descriptions[type,0] + (Run.Levels[type] == 1 ? "" : "\n" + Descriptions[type,Run.Levels[type]-1]));
            }
            Ui.Text(tray,952,163,"Hold right mouse to slow",17,Muted,true,1,.5f);
            guard = Ui.Rect(tray,1009,49,236,82,Design.Hex(0x36444b),10,2,Brass);
            guardText = Title(guard,118,28,"Defend",27,Cream);
            guardText.style.width = 224;
            guardText.style.unityTextAlign = TextAnchor.MiddleCenter;
            Ui.Text(guard,118,58,"Click or press Space",16,Cream,true,.5f,.5f);
            Click(guard,DefendNow);
            Ui.Text(tray,1127,161,"Block late to throw farther",17,Brass,true,.5f,.5f);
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
            int target = joined ? Run.Row[start-1].Kind : 0;
            bool early = size>1 && Rising;
            bool tooFar = size>1 && Run.Attacker?.Rushing==true && !Run.Attacker.InReach && !Run.Attacker.Aimed;
            if (!Run.Play(slot)) return;
            CloseRow(start,size,joined,kind);
            shownCount = -1;
            Cast(kind,size);
            if (early || tooFar)
            {
                announce.text = tooFar ? "EARLY   ·   Out of reach" : "EARLY   ·   Low shot";
                announce.style.color = Cream;
                shout = .82f;
            }
            if (joined)
            {
                message = Names[target]+" now carries "+Names[kind]+" power";
                messageTime = 2;
            }
            else messageTime = 0;
            Sync(0);
        }

        public void DefendNow()
        {
            if (!InputEnabled || paused || overlay != null || !Run.Defend()) return;
            Sfx.Play("swish");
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
            if (shownHP!=Run.Health)
            {
                shownHP=Run.Health;
                hpText.text = shownHP + " / 100";
                hp.style.width = 266*shownHP/100f;
            }
            focus.style.width = 266*Run.Focus/MaxFocus;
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
            next.Kind = Run.Next;
            if(shownWave!=Run.Wave)
            {
                shownWave=Run.Wave;
                wave.text = $"FLOOR  {Run.Floor} / {Last}      ·      WAVE  {shownWave} / {Waves}";
            }
            var foe = Run.Attacker;
            bool gap = Run.Break > 0;
            bool landing = foe?.LandingStrike == true;
            bool flight = foe?.Airborne == true && !foe.Aimed && !landing;
            bool gold = foe?.AtCrest == true || foe?.InReach == true;
            float fraction = flight ? foe.Flight : gap ? 1-Run.Break/(2*Run.DrawPeriod) : (foe?.SwingProgress ?? 0) / Windup;
            float startZone = flight ? foe.CrestStart : 1-GuardTime/Windup;
            bool ready = Run.GuardWindow;
            bool lifting = Run.LiftBeforeStrike;
            // A charge has a marker under the enemy. Keep the player's eyes there.
            Show(wind,gap || flight || (fraction>0 && foe?.Aimed != true && foe?.Rushing != true));
            Show(zone,!gap && !lifting);
            zone.style.left = 16+388*startZone;
            zone.style.width = 388*(1-startZone*(flight?2:1));
            zone.style.backgroundColor = flight ? Brass : Design.Hex(0xf79641);
            fill.style.left = flight ? 13 + 388*fraction : 16;
            fill.style.top = flight ? 32 : 37;
            fill.style.height = flight ? 20 : 10;
            fill.style.width = flight ? 7 : 388*Mathf.Clamp01(fraction);
            guardText.text = gap ? "Resting" : Run.Guard > 0 ? "Braced" : Run.Rest > 0 ? $"Ready in {Run.Rest:0.0}" : "Defend";
            guard.style.backgroundColor = Run.Guard > 0 ? Design.Hex(0x27776b) : ready ? Design.Hex(0xaf4f2c) : Design.Hex(0x34434c);
            guard.style.opacity = gap ? .5f : 1;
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
            messageTime -= dt;
            if (gap)
            {
                int tenths=Mathf.Max(1,Mathf.FloorToInt(Run.Break*10+.5f));
                if (shownBreak!=tenths)
                {
                    shownBreak=tenths;
                    windText.text=$"Wave {Run.Wave+1} in {tenths*.1f:0.0} s";
                }
            }
            else
            {
                shownBreak=-1;
                windText.text = lifting ? "Lift interrupts the swing" :
                    flight ? !hasGroup ? "No pair yet" : gold ? "SMASH  ·  Click a lit group" : Rising ? "Wait for gold" : "Too late" :
                    Run.Guard > 0 ? "Braced" : Run.Rest>0 ? "Defend is recovering" : ready ? "Defend now!" : "Block in the gold zone";
            }
            windText.style.color = gold ? Brass : Cream;
            help.style.color = gold ? Brass : Cream;
            if (ready && foe?.Rushing!=true)
                help.text = landing ? "Press Space now to block the landing strike." :
                    Run.Lifting ? "Press Space. The hit will land before your shot." :
                    "Press Space to block. A later block throws the enemy farther.";
            else if (landing) help.text = Run.Guard>0 ? "Braced" : "Defend is recovering";
            else help.text = Prompt(hasSingle,hasGroup,hoverHint);
        }

        void RefreshRow(bool opening, bool gold)
        {
            shownCount=Run.Row.Count;
            shownOpening=opening;
            shownHover=hover;
            shownGold=gold;
            hasGroup=hasSingle=false;
            hoverHint=null;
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
                if (n > 1) hasGroup = true;
                else hasSingle = true;
                bool smash = gold && n > 1;
                bool hot = hover >= first && hover < first+n;
                bool bridge = Run.Bridges(first,n);
                if (hot)
                    hoverHint = bridge ? $"Play {Names[t.Kind]} to join and empower {Names[Run.Row[first-1].Kind]}" :
                        Names[t.Kind]+"   ×"+n+"     "+Descriptions[t.Kind,0];
                masks[i].Kind=t.Kind;
                liftY[i]=smash ? -8 : hot || (opening && i==2) ? -5 : 0;
                tile.style.translate=new Translate(offsetX[i],liftY[i]);
                tile.style.backgroundColor = Color.Lerp(Design.Hex(Darks[t.Kind]),smash ? Brass : Cream,smash ? .42f : hot ? .19f : 0);
                bool accent = smash || (opening && i == 2);
                Ui.Border(tile, accent || hot ? 4 : 2, accent ? Brass : hot || t.Gift!=0 ? Cream : Design.Hex(Tints[t.Kind]));
                lengths[i].text = first == i && n > 1 ? "×"+n : "";
                int marks = 0;
                for(int m = 0; m<3; m++) if (Has(t.Gift,m)) (marks++ == 0 ? badge[i] : extra[i]).Kind = m;
                Show(badge[i],marks>0);
                Show(extra[i],marks>1);
            }
        }

        string Prompt(bool single, bool group, string hoverHint)
        {
            if (Run.State == Phase.Waiting)
                return Run.Floor==1 ? "Click the red Fire mask to launch the leader and join the three Rangers" :
                    "Click a mask to start. Ranger launches low, Necromancer launches high.";
            if (Run.Break > 0) return "Save a pair. Hits near the peak throw enemies farther.";
            var foe = Run.Attacker;
            if (foe == null) return "";
            if (foe.Aimed || foe.Impact>0) return "A collision carries the mask’s power through the pack";
            if (foe.Rushing)
            {
                if (foe.InReach && group) return "Click a lit group to throw it back. Gold hits harder!";
                if (Run.Guard>0) return "Braced";
                if (foe.InReach) return Run.Rest>0 ? "Defend is recovering" : "Press Space to block the charge";
                return group ? "Play a pair or triple when the diamond enters the strip. Aim for the gold end." :
                    "No pair yet. Press Space when the diamond enters the strip.";
            }
            if (!group && (foe.Airborne || Run.Lifting)) return "Join matching masks to set up a smash";
            if (Rising) return "Watch the leader rise. Wait for the masks to turn gold.";
            if (foe.AtCrest) return "Click a glowing pair or triple now!";
            if (foe.Airborne) return "Missed the peak. Low shots pass underneath.";
            if (foe.CanLift && single && group) return "Launch with a single, then hit a pair or triple at the peak";
            if (messageTime>0) return message;
            if (hoverHint!=null) return hoverHint;
            if (foe.LiftRest>0) return $"Launch ready in {foe.LiftRest:0.0} s    ·    Direct hits still work";
            return "Play a mask between matching neighbours to pass on its power";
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
            float rate = impactSlow > 0 ? .28f : teach ? .55f : teachRush ? .66f : 1;
            impactSlow = Mathf.Max(0,impactSlow-dt);
            Run.Advance(Mathf.Min(dt,.12f)*rate,Mouse.current?.rightButton.isPressed == true);
            float step = Run.Time - before;
            bool ended = Run.State != Phase.Fighting && Run.State != Phase.Waiting;
            Anim.TimeScale = ended ? 1 : rate*(Run.Slowing ? .25f : 1);
            Paint(Run.State == Phase.Fighting ? step : dt);
            Sync(dt);
            if (ended && (linger += dt) >= .78f) Result();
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
                Ui.Text(overlay,640,193,"Choose one upgrade for this climb. Recover up to 30 health.",21,Muted,false,.5f,.5f);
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
