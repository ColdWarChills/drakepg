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
        // Four places per climb, one per floor; the last is the climb's boss.
        static readonly string[][] Places = {
            new[] { "Thornwood", "The crossing", "The fen", "The Thornheart" },
            new[] { "Reedmarsh", "The drowned causeway", "Thunder fen", "The Stormcoil" },
            new[] { "Rimefall", "The white pass", "Glass hollow", "The Frostbinder" }
        };
        string Place(int floor) => Places[Mathf.Clamp(Run.Tier,1,3)-1][Mathf.Clamp(floor,1,Last)-1];
        static readonly Color Ink = Design.Hex(0x10232b), Cream = Design.Hex(0xffefd0),
            Brass = Design.Hex(0xf6c776), Muted = Design.Hex(0xbdd2cb);
        readonly VisualElement[] tiles = new VisualElement[Slots];
        readonly ClimbMask[] badge = new ClimbMask[Slots], extra = new ClimbMask[Slots];
        readonly ClimbCard[] cards = new ClimbCard[Slots];
        readonly ClimbBox[] fuses = new ClimbBox[Slots], halos = new ClimbBox[Slots];
        readonly ClimbStar[] stars = new ClimbStar[18];
        readonly float[] bounce = new float[Slots];
        readonly int[] bestGroup = new int[Kinds];
        readonly Label[] lengths = new Label[Slots];
        const int Pitch=93;
        const float Settle=.092f;
        readonly float[] fromX=new float[Slots], offsetX=new float[Slots], liftY=new float[Slots];
        int joinRight=-1, giftKind;
        float giftOrigin, slideDuration, arriving;
        Label wave, slowWord;
        VisualElement floorTrack, floorFill;
        VisualElement draw, focus, overlay, sparkles;
        // A swing meter for each monster winding up (several fight at once in a setup climb), made as needed.
        sealed class Meter { public VisualElement Wind, Zone, Fill; }
        readonly System.Collections.Generic.List<Meter> meters = new System.Collections.Generic.List<Meter>();
        ClimbCard nextCard;
        bool paused, cleared;
        float linger, rowClock, twinkleAt;
        int hover = -1;
        int shownKills=-1, shownWave=-1;
        int shownCount=-1, shownHover=-1;
        bool shownGold, shownOpening;
        // The charge the row shows (ChargeShown: 0 none, 1 ink, 2 orange, 3 gold) and the group size that turns it.
        int shownCharge, shownNeed = 2;
        float slideTime;
        int priorRate;
        // A climb with no setup given is climb 1 with the three starters.
        public MaskClimbScreen(MaskClimb run = null) { Run = run ?? new MaskClimb(Environment.TickCount, new ClimbSetup()); }

        public override void Enter()
        {
            priorRate=Application.targetFrameRate;
            if (Run.ActsDone == 0) runBest = ClimbStore.Progress.Farthest();
            ClimbMusic.Prepare();
            FrameCap();
            ClimbSettings.Changed += FrameCap;
            Root.AddToClassList(FeltPass.Keep);
            // Right mouse is reserved for slow motion, including when held over a button.
            Root.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) e.StopPropagation(); }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerUpEvent>(e => { if (e.button != 0) e.StopPropagation(); }, TrickleDown.TrickleDown);
            MakeStage();
            Warm();
            Header();
            Hand();
            MakePaperHud();
            MakeBossHud();
            MakeRunHud();
            MakeLead();
            MakeLessons();
            ApplyHud();
            Sync(0);
            ClimbCheats.Enter(this);
            // The climb's own play record (PlayLog.Climb*): written at a floor's end and the climb's end only.
            PlayLog.ClimbStart(Run);
        }

        /// <summary>
        /// The fight's frame cap (ClimbSettings.MovingCap). Again when Settings changes vertical sync.
        /// </summary>
        void FrameCap()
        {
            if (priorRate!=60) return;
            Application.targetFrameRate=ClimbSettings.MovingCap(priorRate);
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

        // The slow meter's track (2026-12-21: as wide as the Defend button that stood under it until Defend left the climb).
        const float FocusWidth = 192;

        void Header()
        {
            // Health is on each mask. The slow-time meter lies on the paper in the bottom right corner,
            // a mouse with its right button marked beside it (2026-12-21); brought over the row's tray in MakePaperHud.
            var slow = slowBox = Ui.Rect(Root,983,545,264,18,Color.clear,6);
            slow.name = "climb-slow";
            slowMouse = new VisualElement { pickingMode = PickingMode.Ignore };
            Ui.Place(slowMouse,2,0);
            Ui.Size(slowMouse,18,18);
            slowMouse.style.backgroundImage = new StyleBackground(ClimbGlyphs.Of(ClimbGlyphs.Glyph.Mouse));
            slowMouse.style.unityBackgroundImageTintColor = Muted;
            slow.Add(slowMouse);
            slowWord = Ui.Text(slow,26,9,"SLOW",12,Muted,true,0,.5f);
            slowTrack = Ui.Rect(slow,70,6,FocusWidth,6,Design.Hex(0x1d3236),3);
            focus = Ui.Rect(slow,70,6,FocusWidth,6,Design.Hex(0x69dbdf),3);
            // The floor and how much of it is done, small beside the pause button and as high (2026-12-22, his "more clear and
            // clean"): the count, the clock, the wave's number and the twist's name no longer stand over the fight. The wave
            // and the twist are said by their stamps as they come, and the pause sheet says the twist again.
            cornerTag = new ClimbStrip(Root) { Slant = 0 };
            float wide = CornerWide;
            Ui.Place(cornerTag,1203-wide,17);
            Ui.Size(cornerTag,wide,46);
            wave = Ui.Text(Root,1203-wide*.5f,35,"",15,Brass,true,.5f,.5f,stroke:true);
            floorTrack = Ui.Rect(Root,1217-wide,49,wide-28,5,new Color(0,0,0,.5f),2.5f);
            floorFill = Ui.Rect(floorTrack,0,0,0,5,Cream,2.5f);
            floorTrack.pickingMode = floorFill.pickingMode = PickingMode.Ignore;
            pauseOld = new UiButton(Root,1238,40,"II",Pause,50,46,18);
            // The test switches (the editor and a -dev build only, ClimbDev): the older ways to see the fight, F1 to F4; the
            // cream paper look, F5; the zooming camera, F6; the stages, F7. A player always has the climb's own stage.
            if (ClimbDev.On)
            {
                ViewButtons();
                PaperButton();
                ZoomButton();
                ShowDevButtons();
            }
            MakeStamps();
            MakeVignette();
            ApplyPaper();
        }

        /// <summary>The corner's tag, px: a deeper climb says its depth before the floor.</summary>
        float CornerWide => Run.Depth > 1 ? 206 : 128;

        void Hand()
        {
            tray = Ui.Rect(Root,0,540,1280,180,Design.Hex(0x0a0d14,.98f));
            wells.Add(Ui.Rect(tray,0,0,1280,2,Design.Hex(0x7a6440)));
            nextWord = Ui.Text(tray,74,26,"NEXT",13,Muted,true,.5f,.5f);
            nextCard = new ClimbCard(tray,46,42,56,74,0);
            nextFrame = Ui.Rect(tray,44,40,60,78,Color.clear,7);
            Ui.Border(nextFrame,2,Design.Hex(0x39424f));
            // Draw all the empty wells first, below the moving cards. Joined groups glow between wells and cards.
            for (int i=0;i<Slots;i++)
                wells.Add(Ui.Rect(tray,138+Pitch*i,24,87,116,Design.Hex(0x141a24),9,1,Design.Hex(0x252d39)));
            for (int i=0;i<Slots;i++)
            {
                halos[i] = new ClimbBox(tray,0,14,10,136,16);
                fuses[i] = new ClimbBox(tray,0,18,10,128,13);
                Show(halos[i],false);
                Show(fuses[i],false);
            }
            // The seams between the blocks take a click too (2026-12-23, the first critic: clicks on the line between two joined
            // blocks did nothing).
            var seams = Ui.Rect(tray,133,25,Pitch*Slots+6,114,Color.clear);
            Click(seams, () => { if (seamAt >= 0) Press(seamAt); });
            // One rule for the whole row, its blocks and its seams: the pointer is on the place it is over (PlaceAt), and a click
            // takes the block that was shown.
            void Points(VisualElement on)
            {
                on.RegisterCallback<PointerDownEvent>(e => seamAt = hover = PlaceAt(e.position,hover), TrickleDown.TrickleDown);
                on.RegisterCallback<PointerEnterEvent>(e => hover = PlaceAt(e.position,hover));
                on.RegisterCallback<PointerMoveEvent>(e => hover = PlaceAt(e.position,hover));
                on.RegisterCallback<PointerLeaveEvent>(e => hover = PlaceAt(e.position,hover));
            }
            Points(seams);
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
                Points(tile);
                Click(tile, () => Press(seamAt >= 0 ? seamAt : slot));
            }
            sparkles = Ui.Rect(tray,0,0,1280,180,Color.clear);
            for (int i=0;i<stars.Length;i++) stars[i]=new ClimbStar(sparkles);
            // The next block lights up from below as it comes, as a skill does while it cools down (2026-12-22: a thin line under
            // the whole row said it before, and nobody could tell what the line was).
            draw = Ui.Rect(tray,45,41,58,76,Ink,9);
            draw.pickingMode = PickingMode.Ignore;
            // Slow motion is taught on the swing itself until he has used it (MaskClimbLessons.cs).
        }

        int seamAt = -1;

        bool Rising => Run.Lifting || (Run.Aloft is MaskClimb.Foe up && up.Flight < up.CrestStart);

        /// <summary>Whether a click on the row plays a block now (a setup climb: at every moment of a floor).</summary>
        public bool TakesBlocks => InputEnabled && !paused && overlay == null && Run.CanPlay;
        /// <summary>A block may be moved now (Storm leading), asleep or not.</summary>
        bool MovesBlocks => InputEnabled && !paused && overlay == null && Run.Acting;
        /// <summary>The three upgrade cards are up and take a click or the keys 1, 2, 3.</summary>
        public bool Cards => InputEnabled && !paused && overlay != null && Run.State == Phase.Choosing;

        public void Play(int slot)
        {
            if (MovesBlocks && Run.Asleep && slot >= 0 && slot < Run.Row.Count) { StillAsleep(slot); return; }
            if (!TakesBlocks || slot < 0 || slot >= Run.Row.Count) return;
            int start = 0;
            while (start+Run.Span(start) <= slot) start += Run.Span(start);
            if (Run.Row[start].Big) { PlayBigBlock(start); return; }
            int kind = Run.Row[start].Kind;
            // The hunt takes blocks from over a gap too: all of them leave the row.
            bool hunts = Run.Lead == Fang && Run.Reached(slot,reach) > 1;
            if (hunts) start = reach[0];
            int size = hunts ? reach.Count : Run.Span(start), blocks = size;
            var rush = Run.Charger;
            float flareX = 139+Pitch*(start+.5f*(size-1))+43+.5f*(offsetX[start]+offsetX[start+size-1]);
            // Who the shot goes for, read before the rules resolve it (a kill moves the lead on to the next monster).
            castAt = size>=Run.SmashSize && rush?.InReach==true ? rush : Run.Attacker;
            int stayed = Run.Row.Count-blocks;
            // The cards that make this piece what it is, read before it leaves the row.
            var strong = Run.StrongBy(start,Run.Span(start));
            bool ripe = false;
            for (int i = start; i < start+Run.Span(start); i++) ripe |= Run.Ripe(i);
            if (!Run.Play(slot)) return;
            bool golden = start == goldAt;
            // Read after the cast: ice it broke may have joined the row up.
            bool linked = Run.LastLinks > 0, joined = Run.LastJoined;
            if (ClimbFrameLog.Running) ClimbFrameLog.Saw(size == 1 ? "cast1" : size == 2 ? "cast2" : "cast3");
            PulseCast(strong,ripe,size,kind);
            // Four or five blocks (a row card) sound, look and teach as a triple does.
            size = Math.Min(3,size);
            if (linked) Learn(ClimbLesson.Chain);
            LessonCast(size,golden,kind);
            // Frost leading keeps a joined piece: it freezes where it lies.
            bool kept = Run.Lead == Frost && start < Run.Row.Count && Run.Row[start].Kept && blocks > 1;
            if (kept) joined = false; else CloseRow(start,blocks,stayed,joined,kind,hunts ? reach : null);
            // The gap closed: the pieces on both sides joined.
            if (joined) Sfx.Once("join");
            shownCount = -1;
            castX = flareX;
            castKind = kind;
            Cast(kind,size);
            Flare(flareX,82,size);
            Sync(0);
        }

        Meter NewMeter()
        {
            var m = new Meter { Wind = Ui.Rect(bars,0,0,94,9,Design.Hex(0x0a0d14,.92f),4) };
            m.Zone = Ui.Rect(m.Wind,1,1,0,7,Brass,3);
            m.Fill = Ui.Rect(m.Wind,1,1,0,7,Cream,3);
            m.Wind.usageHints = UsageHints.DynamicTransform;
            m.Wind.pickingMode = PickingMode.Ignore;
            return m;
        }

        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        void CloseRow(int start,int count,int stayed,bool joined,int kind,System.Collections.Generic.List<int> taken = null)
        {
            if (joinRight>=0) JoinMarks(1,0);
            joinRight=joined ? start : -1;
            giftKind=kind;
            giftOrigin=Pitch*(start+.5f*(count-1))+43+.5f*(offsetX[start]+offsetX[Mathf.Min(start+count,Slots)-1]);
            arriving=0;
            // Retarget from the current positions, including any previous move still in flight.
            for (int i=0;i<Run.Row.Count;i++)
                // Past the ones that stayed: a block a row card put back at once comes in from the right.
            {
                int was=i<start ? i : i+count;
                // Taken from over a gap: the i-th of those that were left.
                if (taken != null) { was=i; foreach (int t in taken) if (t<=was) was++; }
                fromX[i]=i<stayed ? offsetX[Mathf.Min(was,Slots-1)]+Pitch*(was-i) : Pitch*1.1f;
            }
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
                if (cards[i].Kind!=kind || i==bigShown)
                {
                    fromX[kept]=offsetX[i]+Pitch*(i-kept);
                    kept++;
                    continue;
                }
                var tray=tiles[i].parent;
                var ghost=Ui.Rect(tray,139+Pitch*i+offsetX[i],25+liftY[i],87,114,Design.Hex(Darks[kind]),9,2,Design.Hex(0x5f5850));
                ghost.pickingMode=PickingMode.Ignore;
                PaperGhost(ghost,kind);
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
            focus.style.width = FocusWidth*Run.Focus/Run.FocusMax;
            draw.style.height = 76*(1-Mathf.Clamp01(Run.DrawProgress));
            if (shownKills!=Run.Kills)
            {
                shownKills=Run.Kills;
                floorFill.style.width = (CornerWide-28)*Mathf.Clamp01(shownKills/Mathf.Max(1f,Run.Total));
            }
            nextCard.Kind = Run.Next;
            // A broken mask's block is drawn and dropped: its Next card fades.
            nextCard.style.opacity = Run.Broken(Run.Next) ? .28f : 1;
            nextPiece.Kind = Run.Next;
            nextFace.Kind = Run.Next;
            nextPiece.style.opacity = nextFace.style.opacity = nextCard.style.opacity;
            if(shownWave!=Run.Wave)
            {
                shownWave=Run.Wave;
                wave.text = (Run.Depth > 1 ? $"DEPTH {Run.Depth}  ·  " : "")+$"FLOOR {Run.Floor}/{Last}";
                WaveStamp();
            }
            var foe = Run.Aloft ?? Run.Attacker;
            bool gap = Run.Break > 0;
            bool landing = foe?.LandingStrike == true;
            bool flight = foe?.Airborne == true && !foe.Aimed && !landing;
            // A charge on its way: the groups that would turn it carry its colour on their outline, the colour its path and
            // ring have now (ink winding up, orange in reach, gold in the perfect catch), and nothing else (2026-12-21: the
            // sparkles, lift and beat were read as a crit). The row answers the charger a click turns (Charger, the nearest);
            // while its group's shot is on the way the row is plain. A group goes where the rules send it: a charger in
            // reach first, then the leader at its crest (gold, as before), then a charger only winding up.
            var rush = Run.Charger;
            int shown = ChargeShown(rush);
            bool crest = foe?.AtCrest == true;
            // Only while a click on it would turn the charge (2026-12-23, the third critic: orange came a moment before NOW!, he
            // clicked at once and was hit). Until then the ones too small step back a little (StepRow), nothing more.
            int charge = shown >= 2 && !Unmarked(ClimbLesson.Charge) ? shown : 0;
            // The Thornheart's charge (and its backing off to charge) turns only for a triple.
            int need = Run.StopsAt(rush);
            // No charge, but a shield on its way in: the pieces that break it carry its colour (2026-12-23).
            if (shown < 2 && !Unmarked(ClimbLesson.Shield) && Run.Bearer is MaskClimb.Foe bearer) { charge = ShieldMark; need = bearer.Needs; }
            bool gold = crest && charge < 2;
            // A swing meter under each winding monster's health bar: where the eyes already are. The one whose swing lands
            // next is full strength, the others fainter.
            int used = 0;
            if (!gap)
            {
                var next = Run.Striker;
                foreach (var e in Run.Pack)
                {
                    bool fl = e == foe && flight;
                    if (e.Hp <= 0 || e.Small || (!fl && (e.Aimed || e.Rushing))) continue;
                    float fraction = fl ? e.Flight : e.Airborne ? e.SwingProgress/Windup : 1-Mathf.Min(Windup,Run.LandsIn(e))/Windup;
                    if ((!fl && fraction <= 0) || !actors.TryGetValue(e,out var marked)) continue;
                    if (used == meters.Count) meters.Add(NewMeter());
                    var m = meters[used++];
                    Show(m.Wind,true);
                    m.Wind.style.translate = new Translate(marked.MeterX,marked.MeterY+15);
                    // The next to land full size and strength; the others smaller and faint (their bodies a shade back too).
                    bool lead = fl || e == next;
                    m.Wind.style.opacity = lead ? 1 : .4f;
                    m.Wind.style.scale = new Scale(lead ? Vector3.one : new Vector3(.8f,.8f,1));
                    // The crest a lifted one can be smashed at (2026-12-21: a plain swing has no zone since Defend left).
                    Show(m.Zone,fl);
                    if (fl)
                    {
                        m.Zone.style.left = 1+92*e.CrestStart;
                        m.Zone.style.width = 92*(1-2*e.CrestStart);
                    }
                    m.Fill.style.left = fl ? 92*fraction-1 : 1;
                    m.Fill.style.top = fl ? -3 : 1;
                    m.Fill.style.height = fl ? 13 : 7;
                    m.Fill.style.width = fl ? 4 : 92*Mathf.Clamp01(fraction);
                }
            }
            for (int i = used; i < meters.Count; i++) Show(meters[i].Wind,false);
            bool opening = Run.State == Phase.Waiting && Run.Floor == 1;
            if (shownCount>=0 && shownCount<Run.Row.Count)
            {
                // A draw during a long slide follows the moving tail, even for the same mask.
                fromX[shownCount]=shownCount>0 && slideTime>0 ? fromX[shownCount-1] : 0;
                arriving=.1f;
                // A drawn block lands in the row: the softest tap.
                Sfx.Once("tap",1,.1f);
            }
            if (shownCount!=Run.Row.Count || shownOpening!=opening || shownGold!=gold || shownCharge!=charge || shownNeed!=need ||
                shownHover!=hover || IceChanged())
                RefreshRow(opening,gold,charge,need);
            StepIceMarks();
            if (slideTime>0 || arriving>0) MoveRow(dt);
            StepRow(dt,gold);
        }

        void RefreshRow(bool opening, bool gold, int charge = 0, int need = 2)
        {
            shownCharge=charge;
            shownNeed=need;
            shownCount=Run.Row.Count;
            shownOpening=opening;
            shownHover=hover;
            shownGold=gold;
            // A group that grew (a draw joined it, or a gap closed) bounces once.
            Span<int> best = stackalloc int[Kinds];
            bool grew = false;
            goldAt = GoldNow();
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
                if (n>1 && n==best[t.Kind] && n>bestGroup[t.Kind]) { bounce[i]=1; grew = true; }
                // The leader at its crest: a group big enough lifts and goes gold.
                bool smash = gold && n >= Run.SmashSize && t.Ice <= 0;
                // A charge on its way: a group that turns it carries the charge's colour on its outline, nothing more.
                bool answers = charge > 0 && n >= need && t.Ice <= 0;
                bool hot = hover >= first && hover < first+n && !Run.Asleep;
                cards[i].Kind=t.Kind;
                // The lesson's pick: tile 2 in the dark bar; on paper the whole piece holding it, so a pair never steps.
                // In the first climb of all only: later its gold rim lay on a plain block of 6 (2026-12-23).
                bool lesson = opening && Run.Lesson && first <= OpeningPiece && OpeningPiece < first+n;
                liftY[i]=smash ? -8 : hot || lesson ? -5 : 0;
                tile.style.translate=new Translate(offsetX[i]+lean[i],liftY[i]);
                bool accent = smash || lesson;
                var band = answers ? ChargeColor(charge,PaperLook) : Color.clear;
                PaperTile(i,first,n,t.Kind,hot,accent,band);
                PaintBig(i,t.Big,hot);
                // How many are joined, on the old paper row only: here one sees them, and "×" is how much harder a piece hits.
                // With leaping shots it is the one number a block has: the hits it makes.
                lengths[i].text = Run.Leaps ? (i == first+n-1 && !t.Big ? HitsLabel(i,first,n) : "") : PaperLook && first == i && n > 1 ? "×"+n : "";
                // An empty count shows nothing (on paper its plate would still show).
                Show(lengths[i],lengths[i].text.Length > 0);
                int marks = 0;
                for(int m = 0; m<Kinds; m++) if (Has(t.Gift,m) && marks < 2) (marks++ == 0 ? badge[i] : extra[i]).Kind = m;
                Show(badge[i],marks>0 && !t.Big);
                Show(extra[i],marks>1 && !t.Big);
            }
            for (int k=0;k<Kinds;k++) bestGroup[k]=best[k];
            // A group that grew: one soft snap for the whole bounce.
            if (grew) Sfx.Once("join",.9f);
        }

        public override void Tick(float dt)
        {
            if (!InputEnabled || ClimbCheats.Step(this)) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                // Esc steps back one sheet at a time: Settings, the give-up question, the pause.
                if (settingsPanel != null) settingsPanel.Close();
                else if (asking) PauseButtons();
                else Pause();
            }
            // The upgrade cards also take the keys 1, 2 and 3.
            // Space or Enter: the one big button of a climb's end.
            if (main != null && !paused && keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame)) PressMain();
            bool picked = false;
            if ((Cards || spoilsUp) && !paused && keys != null)
            {
                picked = true;
                if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) Pick(0);
                else if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) Pick(1);
                else if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) Pick(2);
                else if (keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame) Pick(3);
                else if (keys.rKey.wasPressedThisFrame) DealAgain();
            }
            // Behind the cards the next floor's sheet paints in.
            if (!paused && overlay != null)
            {
                PaperStep(dt);
                // Behind the cards the camera eases out, so the next floor opens wide.
                if (Run.State == Phase.Choosing) CameraStep(dt,true);
                StepPlace(dt);
            }
            if (paused || overlay != null) { if (aim != null) StepAim(dt); return; }
            if (ClimbDev.On) ViewKeys(keys);
            // 1 to 9 cast the block in that place of the row, as a click on it does.
            // (Not the same press that just took a card or a door.)
            if (keys != null && !picked)
                for (int i = 0; i < Slots; i++)
                    if (keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame || keys[(Key)((int)Key.Numpad1+i)].wasPressedThisFrame) Play(i);
            CameraStep(dt,false);
#if UNITY_EDITOR || DRAKEPG_SELFTEST
            ClimbBenchmark.BeginTick();
#endif
            // The climb's own clock: the floor's starts again at 0 where one floor runs straight into the next.
            float before = Run.ClimbTime;
            // Time never slows by itself (not on a hit, a kill, a charge or a lesson; he reads any of it as lag): only his
            // own hold on the right mouse button slows it.
            const float rate = 1;
            Run.Advance(Mathf.Min(dt,.12f),Mouse.current?.rightButton.isPressed == true || DriveSlow);
            float step = Run.ClimbTime - before;
            bool ended = Run.State != Phase.Fighting && Run.State != Phase.Waiting;
            Anim.TimeScale = ended ? 1 : rate*(Run.Slowing ? .25f : 1);
            Paint(Run.State == Phase.Fighting ? step : dt);
            PaperStep(dt);
            Feel(dt,ended ? 1 : rate*(Run.Slowing ? .25f : 1));
            RanOn();
            Sync(dt);
            StepHits();
            StepRushCount(dt);
            StepRun(dt);
            StepLead(dt);
            StepPlace(dt*(ended ? 1 : rate*(Run.Slowing ? .25f : 1)));
            // What the block under the pointer would do if clicked now (MaskClimbAim.cs).
            StepAim(dt);
            StepLessons(dt);
            StepStamp(dt);
            if (ended && !cleared) { cleared = true; EndStamp(); }
            // Quick to the cards and the result: the stage clear is heard and seen, then the next choice is up.
            // The last shots come home to the gauge before the cards cover it.
            if (ended && (linger += dt) >= (Run.State == Phase.Choosing ? .45f : .75f) && (homes.Count == 0 && gotAge > .4f || linger > 1.2f)) Result();
#if UNITY_EDITOR || DRAKEPG_SELFTEST
            ClimbBenchmark.EndTick();
#endif
        }

        /// <summary>Drivers: take that mask's next level (its card when it is offered).</summary>
        public void Choose(int kind) { if (Run.Doors.Count > 0) { Pick(0); return; } int broken = BrokenWorn(); Picked(InputEnabled && !paused && overlay != null && Run.Choose(kind),broken); }

        /// <summary>A click or key on upgrade card `index` (0 to 2).</summary>
        public void Pick(int index)
        {
            if (spoilsUp) { TakeSpoil(index); return; }
            int broken = BrokenWorn(); Picked(InputEnabled && !paused && overlay != null && (Run.Doors.Count > 0 ? Run.PickDoor(index) : Run.Pick(index)),broken);
        }

        int BrokenWorn()
        {
            int n = 0;
            foreach (int k in Run.Worn) if (Run.Broken(k)) n++;
            return n;
        }

        void Picked(bool done, int brokenBefore)
        {
            if (!done) return;
            Sfx.Play("swish");
            // A broken mask came back with the mend.
            if (BrokenWorn() < brokenBefore) Sfx.Once("heal",1.25f);
            // "Two upgrades": the cards come back for the second pick.
            if (Run.State == Phase.Choosing) { if (Run.Doors.Count > 0) DoorPanel(); else UpgradeCards(); return; }
            NextFloor();
        }

        VisualElement choice;

        /// <summary>The three upgrade cards and their heading, drawn again for a second pick.</summary>
        void UpgradeCards()
        {
            choice.Clear();
            bool two = Run.PicksLeft > 1;
            const bool paper = true;
            Title(choice,640,121,Run.InRun ? two ? "Take two" : OfferTitle() : two ? "Strengthen two masks" : "Strengthen a mask",49,Word(Cream));
            Ui.Text(choice,640,164,Run.InRun ? OffersFusion ? ClimbBook.FusedJoin+" Every mask mends." : "Every mask mends. A broken one comes back." : two ? $"Choose two upgrades for this climb. Every mask then mends {Run.MendAmount}; a broken one comes back."
                : $"Choose one upgrade for this climb. Every mask mends {Run.MendAmount}; a broken one comes back.",21,Word(Muted),false,.5f,.5f);
            var fan = CardFan(choice,204,Run.Offer.Count,out float x0);
            for (int i=0;i<Run.Offer.Count;i++)
            {
                var offered = Run.Offer[i];
                // A card taken for the first of two picks leaves its place empty; the keys stay where they were.
                if (offered.Taken) continue;
                if (offered.IsRow) { int at = i; RowCardPanel(fan,x0+i*375,0,offered.Row,i+1,()=>Pick(at)); continue; }
                if (Run.Leaps) { int at = i; MaskCardPanel(fan,x0+i*375,0,offered,i+1,()=>Pick(at)); continue; }
                int kind = offered.Kind, lv = Run.Levels[kind], index = i;
                bool line = offered.Line, full = !line && lv >= MaxLevel;
                // Above the row, so a click meant for a block never picks a card.
                var card = paper ? PaperCard(choice,89+i*375,204,352,341,kind) : Panel(choice,89+i*375,204,352,341);
                // Its key, 1 to 3.
                if (paper)
                {
                    var cap = new ClimbBox(card,14,14,34,32,6);
                    cap.Set(Color.clear,Tone.Ink,1.5f);
                    Fonts.Heavy(Ui.Text(cap,17,16,(i+1).ToString(),17,Tone.Ink,true,.5f,.5f));
                }
                else
                {
                    var key = Ui.Rect(card,14,14,34,32,Design.Hex(0x0e1219),6,2,Design.Hex(0xbdb39a));
                    Fonts.Heavy(Ui.Text(key,17,16,(i+1).ToString(),17,Cream,true,.5f,.5f));
                    Ui.Border(card,2,Design.Hex(Tints[kind]));
                }
                card.pickingMode = PickingMode.Position;
                new ClimbMask(card,176,68,113,kind);
                // A mask's own line: the same card, "This climb" where the level goes, the line itself as the words.
                string tag = line ? $"{Names[kind]}    This climb" : full ? $"{Names[kind]}    Lv {MaxLevel}" : $"{Names[kind]}    Lv {lv+1}";
                Ui.Text(card,176,142,tag,20,ClimbSkin.Edge(kind),true,.5f,.5f);
                Title(card,176,184,line ? ClimbBook.LineNames[kind] : full ? "At its best" : ClimbBook.LevelNames[kind,lv],31,Word(full ? Muted : Cream));
                string words = line ? ClimbBook.Signature[kind] : full ? "Every level is open. Picking it changes nothing." : ClimbBook.LevelWords[kind,lv];
                Ui.Text(card,176,236,words,20,Word(full ? Muted : Cream),false,.5f,.5f,294,align:TextAnchor.MiddleCenter);
                if (paper) PaperUi.Button(card,176,299,"Choose",()=>Pick(index),194,48,22,PaperPiece.Fill(kind),ClimbSkin.Edge(kind));
                else new UiButton(card,176,299,"Choose",()=>Pick(index),194,48);
                if (full) card.style.opacity = .6f;
                if (!paper)
                {
                    card.RegisterCallback<PointerEnterEvent>(_=>card.style.backgroundColor = Design.Hex(0x243b43));
                    card.RegisterCallback<PointerLeaveEvent>(_=>card.style.backgroundColor = Ink);
                }
                card.RegisterCallback<ClickEvent>(_=>Pick(index));
            }
            AgainButton(choice,585);
        }

        // The next floor on the same screen: the stage, masks and row carry on, and the floor's first wave is already
        // walking in (setup climbs). Only what belongs to one floor is reset.
        void NextFloor()
        {
            overlay.RemoveFromHierarchy();
            overlay = null;
            cleared = false;
            linger = 0;
            paid.Clear();
            lastPayoff = -9;
            if (joinRight >= 0) { JoinMarks(1,0); joinRight = -1; }
            for (int i = 0; i < Slots; i++) fromX[i] = offsetX[i] = liftY[i] = 0;
            slideTime = arriving = 0;
            hover = -1;
            shownWave = shownKills = shownCount = -1;
            // The monsters of the floor before are gone; the upward view climbs to the next floor.
            var gone = new System.Collections.Generic.List<Foe>();
            foreach (var e in spots.Keys) if (!Run.Pack.Contains(e)) gone.Add(e);
            foreach (var e in gone) spots.Remove(e);
            view.Climb();
            Sync(0);
        }

        ClimbSettingsPanel settingsPanel;
        bool asking, gaveUp;

        public bool Paused => paused;
        /// <summary>The climb's end screen is up (won or lost).</summary>
        public bool EndUp => overlay != null && !paused && (Run.State == Phase.Won || Run.State == Phase.Lost);
        /// <summary>The stamp's words while one shows (the frame log says what was on screen).</summary>
        public string StampNow => stamp != null && stamp.resolvedStyle.display == DisplayStyle.Flex && stamp.resolvedStyle.opacity > .01f ? stamp.text : "";
        public ClimbSettingsPanel SettingsPanel => settingsPanel;

        /// <summary>
        /// The pause button and Esc: everything in the fight stops (the rules, the tweens, the paint) until Resume. The
        /// fight never pauses or slows by itself.
        /// </summary>
        public void Pause()
        {
            if (!InputEnabled || (!paused && overlay != null)) return;
            if (paused) { Resume(); return; }
            paused = true;
            Sfx.Play("page");
            Anim.TimeScale = 0;
            // A stamp mid-slam would show through the veil: hidden until the fight runs again (StepStamp brings it back).
            foreach (var e in new VisualElement[] { stamp, stampShade, stampBand, stampSub }) Show(e,false);
            overlay = Veil(Design.Hex(0x0b1620,.81f));
            overlay.name = "climb-paused";
            PauseButtons();
        }

        public void Resume()
        {
            if (!paused || gaveUp) return;
            settingsPanel?.Close();
            paused = asking = false;
            Sfx.Play("page",1.12f);
            Anim.TimeScale = 1;
            overlay?.RemoveFromHierarchy();
            overlay = null;
        }

        void PauseButtons()
        {
            if (overlay == null) return;
            asking = false;
            overlay.Clear();
            Title(overlay,640,196,"Climb paused",44,Word(Cream));
            // What the corner no longer says: where he is, and this floor's twist in words.
            var twist = Run.CurrentTwist;
            Ui.Text(overlay,640,244,(Run.Tier > 0 ? $"Climb {Run.Tier}  ·  " : "")+$"Floor {Run.Floor}/{Last}"+(twist != ClimbTwist.None ? $"  ·  {ClimbBook.TwistName(twist)}: {DoorWords(twist)}" : ""),
                18,Word(Muted),false,.5f,.5f);
            Button(overlay,640,309,"Resume",Resume,310).name = "pause-resume";
            Button(overlay,640,383,"Settings",OpenSettings,310,main:false).name = "pause-settings";
            Button(overlay,640,457,"Give up",AskGiveUp,310,main:false).name = "pause-give-up";
            Button(overlay,640,531,"Title",TitleScreen,310,main:false).name = "pause-title";
            if (ClimbDev.On) Button(overlay,640,605,"Cheats",() => ClimbCheats.Open(this),310,main:false).name = "pause-cheats";
        }

        // The cheats' sheet is up over a running fight: it stands still, with no pause sheet under the other one.
        bool held;
        internal void HoldForCheats()
        {
            if (paused) return;
            held = paused = true;
            Anim.TimeScale = 0;
        }

        /// <summary>The cheats' sheet went: on with the fight, or back to the pause sheet it came from (`play`: on from there too).</summary>
        internal void AfterCheats(bool play)
        {
            if (held) { held = paused = false; Anim.TimeScale = 1; }
            else if (play && paused) Resume();
        }

        public void OpenSettings()
        {
            if (!paused || settingsPanel != null) return;
            var ink = InksOf(Run.Tier);
            settingsPanel = ClimbSettingsPanel.Open(Root, ink.Ink, ink.Accent, () => settingsPanel = null);
        }

        /// <summary>Asked once: "Give up this climb?", with what it pays.</summary>
        public void AskGiveUp()
        {
            if (!paused || overlay == null) return;
            asking = true;
            overlay.Clear();
            Title(overlay,640,236,"Give up this climb?",44,Word(Cream));
            int ink = ClimbStore.LossInk(Run);
            Ui.Text(overlay,640,296,ink > 0 ? $"It ends as lost and pays what a loss pays: +{ink} ink." : "It ends as lost.",22,Word(Muted),false,.5f,.5f);
            Button(overlay,640,383,"Give up",GiveUp,310,main:false).name = "pause-give-up-yes";
            Button(overlay,640,457,"Keep climbing",PauseButtons,310).name = "pause-give-up-no";
        }

        /// <summary>The climb ends as lost (paid as a loss, saved) and the masks room opens.</summary>
        public void GiveUp()
        {
            if (!paused || gaveUp) return;
            gaveUp = true;
            SaveLessons();
            var reward = ClimbStore.GiveUp(Run);
            Anim.TimeScale = 1;
            // Paused in the moment between the last boss's fall and its panel: the climb was won, so its ending still comes.
            if (reward.Ending) { asking = false; Ending(); return; }
            GameRoot.I.Go(new MaskClimbRoom());
        }

        // Climb again keeps the climb and the masks worn.
        void Restart()
        {
            Anim.TimeScale = 1;
            if (ClimbCheats.Again(Run)) return;
            GameRoot.I.Go(new MaskClimbScreen(Run.Setup != null ? new MaskClimb(Environment.TickCount,ClimbStore.Again(Run.Setup)) : null));
        }
        void MasksScreen() => LeaveTo(() => new MaskClimbRoom());
        void TitleScreen() => LeaveTo(() => new MaskClimbTitle());

        void Result()
        {
            SaveLessons();
            if (Run.State == Phase.Choosing) ClimbStore.KeepDeeds(Run);
            // The end of a climb covers the fight almost fully, so its words never sit on the dimmed row.
            overlay = Veil(Design.Hex(0x0c1820,Run.State == Phase.Choosing ? .84f : .94f));
            // The stage clear stamp is still up this early: take it down so it never shows through.
            stampAge = stampHold+1;
            StepStamp(0);
            if (Run.State == Phase.Choosing)
            {
                PlayLog.ClimbFloor(Run);
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                // The next floor's room is put up behind the cards, so the stage carries on when one is picked (its dark
                // picture was made in Warm).
                if (SpireOf(Run.Tier,Run.Floor+1) != SpireOf(Run.Tier,Run.Floor)) NewRoom(Run.Floor+1);
                long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
                // A new floor is a fresh sheet, painted in again while the cards are up.
                FreshSheet();
                long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
                if (ClimbFrameLog.Running) ClimbFrameLog.Saw($"result:room{(t1-t0)*1000.0/System.Diagnostics.Stopwatch.Frequency:0.0}ms;sheet{(t2-t1)*1000.0/System.Diagnostics.Stopwatch.Frequency:0.0}ms");
                Ui.Text(overlay,640,70,$"FLOOR {Run.Floor} CLEARED",21,Word(Brass),true,.5f,.5f);
                // The three cards dealt.
                Sfx.Once("deal");
                choice = Ui.Rect(overlay,0,0,1280,560,Color.clear);
                choice.pickingMode = PickingMode.Ignore;
                long t3 = System.Diagnostics.Stopwatch.GetTimestamp();
                UpgradeCards();
                if (ClimbFrameLog.Running) ClimbFrameLog.Saw($"result:cards{(System.Diagnostics.Stopwatch.GetTimestamp()-t3)*1000.0/System.Diagnostics.Stopwatch.Frequency:0.0}ms");
                // Where the next floor is, and its twist with what it does. Not in a run: no choice there hangs on it, and the
                // framed line under the cards was taken for a button (the second critic, 2026-12-23).
                if (Run.InRun) return;
                var twist = Run.NextTwist;
                string next = "Next   ·   "+Place(Run.Floor+1);
                if (twist != ClimbTwist.None) next += "   ·   "+ClimbBook.TwistName(twist);
                // A plain paper backing, so the lines never sit straight on the faded row (2026-12-21).
                float backTop = twist != ClimbTwist.None ? 606 : 623, backH = twist != ClimbTwist.None ? 74 : 40;
                var back = new ClimbBox(overlay,240,backTop,800,backH,12);
                back.Set(new Color(PaperCream.r,PaperCream.g,PaperCream.b,.97f),new Color(Tone.Ink.r,Tone.Ink.g,Tone.Ink.b,.35f),1.5f);
                back.pickingMode = PickingMode.Ignore;
                Ui.Text(overlay,640,twist != ClimbTwist.None ? 626 : 643,next,22,Word(Brass),true,.5f,.5f);
                if (twist != ClimbTwist.None) Ui.Text(overlay,640,660,ClimbBook.TwistWords(twist),18,Word(Muted),false,.5f,.5f);
            }
            else
            {
                bool won = Run.State == Phase.Won;
                var reward = ClimbStore.Finish(Run);
                string depth = Run.Depth > 1 ? $"   ·   DEPTH {Run.Depth}" : "";
                // A lost run's panel stands a little higher: its line has a mark over it, and what beat him under it.
                float up = !won && Run.InRun ? 12 : 0;
                Ui.Text(overlay,640,108-up,Run.Tier > 0 ? $"CLIMB {Run.Tier}{depth}   ·   FLOOR {Run.Floor}   /   {Last}" : $"FLOOR {Run.Floor}   /   {Last}",21,Word(Brass),true,.5f,.5f);
                Title(overlay,640,164-up,won ? (Run.Tier > 0 ? ClimbStore.BossName(Run.Tier)+" falls" : "The Spire is clear") : SoClose ? "So close" : "The climb ends here",52,Word(Cream));
                if (reward.Mask >= 0)
                {
                    // A first win: the new mask big, its name and its best size in words; what it does at level 1 only on hover.
                    int k = reward.Mask;
                    main = null;
                    // In a run it can be put on at once, so it says what it does, and under it stand the three it could take the
                    // place of (2026-12-23).
                    bool wear = Run.InRun && !Run.Wears(k);
                    float ring = wear ? 66 : 92, mid = wear ? 304 : 346;
                    Ui.Text(overlay,640,wear ? 216 : 232,"NEW MASK",18,Word(Brass),true,.5f,.5f);
                    var glow = new ClimbBox(overlay,640-ring,mid-ring,2*ring,2*ring,ring);
                    glow.Set(new Color(PaperPiece.Fill(k).r,PaperPiece.Fill(k).g,PaperPiece.Fill(k).b,.22f),ClimbSkin.Edge(k),2.5f);
                    new ClimbMask(overlay,640,mid,wear ? 116 : 160,k);
                    Title(overlay,640,wear ? 398 : 462,Names[k],wear ? 36 : 40,ClimbSkin.Edge(k));
                    if (wear)
                    {
                        Ui.Text(overlay,640,432,ClimbBook.LevelWords[k,0],20,Word(Cream),false,.5f,.5f);
                        Ui.Text(overlay,640,458,ClimbBook.BestWords(k),17,Word(Muted),true,.5f,.5f);
                        WearRow(k,502);
                    }
                    else Ui.Text(overlay,640,508,ClimbBook.BestWords(k),20,Word(Cream),false,.5f,.5f);
                    // Its level 1 in words, on hover over the mask, its name or its best size.
                    var hit = Ui.Rect(overlay,640-150,wear ? 238 : 254,300,wear ? 180 : 276,Color.clear);
                    Tooltip.Attach(hit,$"{Names[k]}  ·  {ClimbBook.JobName(JobOf[k])}",
                        $"Lv 1  {ClimbBook.LevelNames[k,0]}: {ClimbBook.LevelWords[k,0]}");
                    // Climb N open joins the ink line below.
                }
                else if (Run.InRun)
                {
                    RunTrack(won ? 246 : 254);
                    // A win counts what the run did and names the next card to find; a loss says what beat him, and nothing
                    // beside it but a card this very climb found (2026-12-22).
                    // No card before the climb that deals the first ones (2026-12-23, his "I don't know what masks do yet and i'm
                    // introduced to these things": "NEXT CARD" stood here after the very first boss).
                    bool cards = Run.CardsKnown, found = cards && reward.Cards != null && reward.Cards.Count > 0;
                    if (won) { RunNumbers(330); DeedStrip(reward,396); if (cards) FindLine(reward,458); }
                    else { BrokenBy(338,found); if (found) FindLine(reward,452); }
                }
                else
                {
                    for(int i=0;i<3;i++)
                    {
                        int kind = Run.Worn[i];
                        new ClimbMask(overlay,440+i*200,330,100,kind);
                        Ui.Text(overlay,440+i*200,403,$"{Names[kind]}   Lv {Run.Levels[kind]}",19,ClimbSkin.Edge(kind),true,.5f,.5f);
                    }
                    if (reward.Won)
                    {
                        int t = Mathf.Clamp(Run.Tier,1,3)-1;
                        string best = reward.NewBest ? "New best" : "Best "+ClimbStore.Clock(ClimbStore.Progress.Best[t]);
                        Ui.Text(overlay,640,470,$"Time {ClimbStore.Clock(reward.Time)}   ·   {best}",26,Word(reward.NewBest ? Brass : Cream),true,.5f,.5f);
                        if (reward.Opened > 0) Ui.Text(overlay,640,510,$"Climb {reward.Opened} is open",22,Word(Brass),true,.5f,.5f);
                    }
                }
                InkLine(reward);
                // A way to lead earned in this climb comes first, over this panel (asked for once the panel is all there).
                if (reward.Leads != null) Anim.After(0,() => NewWays(reward));
                // The first win of climb 3: one way on, so no button leaves before the ending is seen.
                if (reward.Ending) { Button(overlay,640,656,"Next",Ending,230,60,24); MainAction(Ending); return; }
                if (Run.InRun)
                {
                    // One big way on; the others small beside it. A lost run goes by the town when its ink lights something.
                    var next = won ? default : ClimbStore.Progress.Goal(true,Run.Setup?.Worn);
                    bool lights = next.Price > 0;
                    if (won) OnwardButton(640,656);
                    else if (lights) LightButton(640,656,next);
                    else Button(overlay,640,656,"Climb again",Restart,320,68,30);
                    MainAction(won ? ClimbOn : lights ? MasksScreen : Restart);
                    if (lights) Button(overlay,352,656,"Climb again",Restart,150,48,19,false);
                    else Button(overlay,352,656,"Town",MasksScreen,150,48,19,false);
                    Button(overlay,928,656,"Title",TitleScreen,150,48,19,false);
                    return;
                }
                // Three buttons of one size, the way on in colour; a mark on Masks when the ink buys something now.
                Button(overlay,390,656,"Climb again",Restart,230,60,24);
                var masksButton = Button(overlay,640,656,"Town",MasksScreen,230,60,24,false);
                Button(overlay,890,656,"Title",TitleScreen,230,60,24,false);
                if (Run.Tier > 0 && ClimbStore.Progress.Cheapest().Price > 0) BuyMark(masksButton,230);
            }
        }

        /// <summary>The ending, once: the first win of climb 3, after that climb's own panel.</summary>
        void Ending()
        {
            overlay?.RemoveFromHierarchy();
            overlay = EndingPanel(Root,Run.InRun ? ClimbOn : MasksScreen,Run.InRun ? "Climb on" : "Town");
        }

        /// <summary>The ending's panel, for the fight and for the masks room when it is still owed (the game was closed
        /// before it): the three bosses with the fastest win over each, then the whole run's time, ink and masks. Always in
        /// climb 3's inks. Its one button marks the ending seen, then calls `on`.</summary>
        internal static VisualElement EndingPanel(VisualElement root, Action on, string way = "Town")
        {
            var tone = ToneOf(3);
            Color Word(Color c) => c == Cream ? tone.Ink : c == Brass ? tone.Accent : ClimbSkin.Quiet;
            var veil = PaperCream;
            var sheet = Ui.Rect(root,0,0,1280,720,new Color(veil.r,veil.g,veil.b,.94f),blocksClicks: true);
            sheet.name = "climb-ending";
            var totals = ClimbStore.Progress.EndingTotals();
            Title(sheet,640,140,ClimbStore.BossName(3)+" down",52,Word(Cream));
            for (int i = 0; i < 3; i++)
            {
                Ui.Text(sheet,360+i*280,236,ClimbStore.BossName(i+1),24,Word(Cream),true,.5f,.5f);
                Ui.Text(sheet,360+i*280,272,ClimbTotals.Clock(totals.Best[i]),26,Word(Brass),true,.5f,.5f);
            }
            void Total(float x, string name, string number)
            {
                Ui.Text(sheet,x,372,name,18,Word(Brass),true,.5f,.5f);
                Title(sheet,x,424,number,52,Word(Cream));
            }
            Total(360,"TIME",ClimbTotals.Clock(totals.Time));
            Total(640,"INK",totals.Ink.ToString());
            Total(920,"MASKS",$"{totals.Masks} / {totals.AllMasks}");
            Ui.Text(sheet,640,540,way == "Climb on" ? "The climb goes on, a depth deeper" : "Climb on: deeper depths are open",22,Word(Muted),true,.5f,.5f);
            // A beat late, so a double click on Next never skips a panel that comes only once.
            Anim.After(.5f,() =>
            {
                void Seen() { ClimbStore.SawEnding(); on(); }
                PaperUi.Button(sheet,640,656,way,Seen,230,60,24,tone.Accent,tone.Ink);
            });
            return sheet;
        }

        /// <summary>One short line above the buttons: the ink this climb paid, counted up beside its pot; and what else
        /// is new that has no line of its own (the next climb open on a mask's first win, the next depth). In a run the next
        /// climb stands on the button that goes there (OnwardButton).</summary>
        void InkLine(ClimbReward reward)
        {
            if (Run.Tier <= 0) return;
            string more = reward.Mask >= 0 && reward.Opened > 0 ? Run.InRun ? "" : $"   ·   Climb {reward.Opened} is open"
                : reward.Deeper && reward.Depth >= 1 ? $"   ·   Depth {reward.Depth+1} is open"+(ClimbBook.CurseOf(reward.Depth+1) is ClimbCurse c ? ": "+ClimbBook.CurseWords(c).ToLowerInvariant() : "") : "";
            var row = Ui.Rect(overlay,0,540,1280,34,Color.clear);
            row.pickingMode = PickingMode.Ignore;
            // Laid out once with the final words, pot and words centred together; then counted up from 0 in place.
            var words = Ui.Text(row,640,17,$"+{reward.Ink} ink{more}",24,Word(Brass),true,0,.5f);
            Fonts.Heavy(words);
            var pot = new InkPot(row,600,2,30);
            bool placed = false;
            words.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (placed || words.layout.width <= 0) return;
                placed = true;
                float left = 640-(words.layout.width+38)*.5f;
                pot.style.left = left;
                words.style.left = left+38;
            });
            // Under it, how far his ink now is toward the next thing he cannot buy yet, that thing at the bar's end.
            var fill = InkBar(reward.Ink);
            if (reward.Ink <= 0) return;
            // Counted up with a tick a step (never two at once, so they thin out as the count slows), a coin at the end.
            int shownInk = 0;
            Anim.Float(0,1,.9f,u =>
            {
                int now = Mathf.RoundToInt(reward.Ink*u);
                words.text = $"+{now} ink{more}";
                fill?.Invoke(u);
                if (now != shownInk) { shownInk = now; Sfx.Once("tick",1+.25f*u,.055f); }
            },Ease.CubicOut).OnComplete(() => Sfx.Play("coin"));
            Sfx.Play("glint");
        }

        /// <summary>The bar under the ink line (none when nothing is out of reach); returns the count-up's step (0 to 1),
        /// which fills it from the ink before this climb to the ink now.</summary>
        Action<float> InkBar(int won)
        {
            // The city's next light (2026-12-23), whether his ink reaches it or not yet.
            var p = ClimbStore.Progress;
            var next = p.NextLight(Run.Setup?.Worn);
            if (next.Price <= 0) return null;
            int now = ClimbStore.Progress.Ink, before = Mathf.Max(0,now-won);
            const float W = 340, H = 12, Y = 584;
            float left = 640-W*.5f-24;
            // A pale track the length of the whole price, so the gold has something to measure against (2026-12-21).
            var track = new ClimbBox(overlay,left,Y,W,H,H*.5f);
            var ink = Word(Cream);
            var pale = PaperLook ? Color.Lerp(PaperCream,ink,.1f) : new Color(ink.r,ink.g,ink.b,.16f);
            track.Set(pale,new Color(ink.r,ink.g,ink.b,.5f),1.5f);
            var bar = new ClimbBox(overlay,left,Y,0,H,H*.5f);
            var gold = Word(Brass);
            bar.Set(gold,Color.clear,0);
            bar.pickingMode = PickingMode.Ignore;
            // The count under the bar's right end: "117 / 180", or "Ready" once the ink buys the thing at the end.
            var count = Ui.Text(overlay,left+W,Y+H+11,"",15,Word(Muted),true,1,.5f);
            Fonts.Heavy(count);
            void Fill(float u)
            {
                float have = Mathf.Lerp(before,now,u);
                float w = W*Mathf.Clamp01(have/next.Price);
                bar.style.width = w;
                bar.style.display = w < 1 ? DisplayStyle.None : DisplayStyle.Flex;
                int shown = Mathf.RoundToInt(have);
                count.text = shown >= next.Price ? "Ready" : $"{shown} / {next.Price}";
                count.style.color = shown >= next.Price ? gold : Word(Muted);
            }
            Fill(won > 0 ? 0 : 1);
            // The thing itself at the bar's end: a mask's face (a mastery step with its diamond), or its place in the town.
            float cx = left+W+42, cy = Y+H*.5f;
            var end = Ui.Rect(overlay,cx-26,cy-26,52,52,Color.clear);
            var (name, what) = p.Told(next);
            if (next.Mask >= 0)
            {
                new ClimbMask(end,26,26,46,next.Mask);
                if (next.Mastery)
                {
                    var pip = new ClimbBox(end,38,36,13,13,2);
                    pip.style.rotate = new Rotate(new Angle(45,AngleUnit.Degree));
                    pip.Set(Design.Hex(Darks[next.Mask]),PaperCream,1.5f);
                }
            }
            else TownHouse.Picture(end,26,26,58,next.At,p.Lit(next.At));
            // What it is, under the bar's left end: a picture alone says nothing.
            Fonts.Heavy(Ui.Text(overlay,left,Y+H+11,"Next light: "+name,15,Word(Cream),true,0,.5f));
            Tooltip.Attach(end,name,now >= next.Price ? $"{what}  ({next.Price} ink: yours to buy in the town)" : $"{what}  ({now} of {next.Price} ink)");
            return Fill;
        }

        /// <summary>A small ink pot on a cream disc at a button's top right: the ink buys something now.</summary>
        void BuyMark(VisualElement button,float w)
        {
            var disc = new ClimbBox(button,w-18,-12,30,30,15);
            disc.Set(PaperCream,Tone.Ink,2);
            disc.pickingMode = PickingMode.Ignore;
            new InkPot(disc,4,3,22).Paint(Tone.Ink,PaperCream);
        }

        public override void Exit()
        {
            // Left before its end (a climb that ended was written then).
            PlayLog.ClimbEnd(Run, "left", 0);
            SaveLessons();
            ClimbStore.KeepDeeds(Run);
            ClimbStore.Fight = null;
            DropPaper();
            PaperMonster.CardBorder = 0;
            ClimbSettings.Changed -= FrameCap;
            Anim.TimeScale = 1;
            Application.targetFrameRate=priorRate;
        }
    }
}
