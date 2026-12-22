using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using Drakepg.Rules;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Drakepg.EditorTools
{
    // Call in Play from the climb. Drive the same entry points as a click. Never touch the campaign.
    public static class MaskClimbDrive
    {
        public static string Status = "Idle";
        static bool active;
        // Check real panel picks and pointer callbacks, including a second click mid-slide.
        public static string CheckHand(int fps)
        {
            if (active || !(GameRoot.I?.Screen is MaskClimbScreen) || fps<24 || fps>240)
                return "Need an idle climb in Play and 24 to 240 fps.";
            GameRoot.I.StartCoroutine(CheckHandLoop(fps));
            return Status;
        }

        static IEnumerator CheckHandLoop(int fps)
        {
            active=true;
            int prior=Time.captureFramerate, picks=0, presses=0;
            var wait=new WaitForEndOfFrame();
            try
            {
                Time.captureFramerate=fps;
                Status="Checking hand";
                for(int pass=0;pass<4;pass++)
                {
                    var screen=new MaskClimbScreen(new MaskClimb(12));
                    GameRoot.I.Go(screen,0);
                    yield return new WaitForSecondsRealtime(.4f);
                    var run=screen.Run;
                    var cards=new VisualElement[MaskClimb.Slots];
                    for(int i=0;i<cards.Length;i++) cards[i]=screen.Root.Q("climb-mask-"+i);
                    bool full=false, cleared=false, drew=false;
                    float restX=0;
                    int frames=pass==2 ? fps*5 : pass==3 ? fps*2 : fps/2;
                    for(int tick=0;tick<frames;tick++)
                    {
                        yield return wait;
                        if(GameRoot.I.Screen!=screen || !screen.InputEnabled){ Status="Hand check interrupted"; yield break; }
                        for(int i=0;i<run.Row.Count;i++)
                        {
                            if(!Reachable(cards[i]))
                            { Status=$"Covered mask {i} on pass {pass} frame {tick}"; yield break; }
                            if(i>0 && cards[i].worldBound.xMin<cards[i-1].worldBound.xMax-1)
                            { Status=$"Overlap at {i} on pass {pass} frame {tick}"; yield break; }
                            picks++;
                        }
                        int slot=-1;
                        if(tick==0) { restX=cards[0].worldBound.center.x; slot=2; }
                        else if(pass<2)
                        {
                            if(tick==Mathf.RoundToInt(.05f*fps)) slot=pass==0 ? 2 : 3;
                            if(tick==Mathf.RoundToInt(.09f*fps)) slot=0;
                        }
                        else if(pass==2 && !full && run.Row.Count==MaskClimb.Slots && run.DrawProgress>.93f)
                        { full=true; slot=0; }
                        else if(pass==3 && !cleared && run.Time>=.74f)
                        { cleared=true; slot=0; }
                        else if(pass==3 && cleared && !drew && run.Row.Count==3)
                        {
                            if(cards[0].worldBound.center.x<=restX+1)
                            { Status="Draw missed the moving row"; yield break; }
                            drew=true;
                            slot=2;
                        }
                        if(slot<0) continue;
                        var card=cards[slot];
                        int kind=run.Row[slot].Kind, count=run.Row.Count, first=0;
                        while(first+run.Span(first)<=slot) first+=run.Span(first);
                        int size=run.Span(first);
                        using(var click=PointerDownEvent.GetPooled(new Event { type=EventType.MouseDown, button=0, mousePosition=card.worldBound.center }))
                        {
                            var picked=card.panel.Pick(card.worldBound.center);
                            click.target=picked;
                            picked.SendEvent(click);
                        }
                        if(run.Row.Count!=count-size || run.Shots.Count==0 || run.Shots[run.Shots.Count-1].Kind!=kind)
                        { Status=$"Wrong play {slot} on pass {pass} frame {tick}"; yield break; }
                        presses++;
                    }
                    if(pass==2 && !full){ Status="Full hand missed"; yield break; }
                    if(pass==3 && !drew){ Status="New mask missed"; yield break; }
                }
                Status=$"Passed hand at {fps} fps, {picks} picks, {presses} plays";
            }
            finally
            {
                Time.captureFramerate=prior;
                active=false;
            }
        }

        // For a matched pair of clips, open seed 2 and record the first charge at .02 and .95.
        // Keep the same hand and make just one click in wave two. Skip saving the setup frames.
        public static string Record(string folder, int frames = 0, bool earlyOpening = false, int fps = 24,
            bool clipOnly = false, float rushAt = -1)
        {
            if (active || !(GameRoot.I?.Screen is MaskClimbScreen)) return "Open the climb in Play first.";
            if (rushAt>=0 && (rushAt>=1 || !clipOnly || earlyOpening || frames<=0))
                return "For a charge use clipOnly, a frame count and a fraction in [0,1).";
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(Loop(folder,frames,earlyOpening,Mathf.Clamp(fps,24,120),clipOnly,rushAt));
            return Status;
        }

        static IEnumerator Loop(string folder, int frames, bool earlyOpening, int fps, bool clipOnly, float rushAt)
        {
            active = true;
            int oldRate = Time.captureFramerate, frame=0, floor=0;
            float next=0, delay=0, decision=0;
            var rt = new RenderTexture(1920,1080,0);
            var buffer = new Texture2D(1920,1080,TextureFormat.RGB24,false);
            var wait = new WaitForEndOfFrame();
            try
            {
                Time.captureFramerate = fps;
                Status = "Starting";
                for (int tick=0;tick<250*fps;tick++)
                {
                    yield return wait;
                    if (!(GameRoot.I.Screen is MaskClimbScreen s)) { Status="Screen changed"; yield break; }
                    if (clipOnly && frame>=frames) { Status="Clip complete. "+Status; yield break; }
                    var c=s.Run;
                    if (c.Floor!=floor)
                    {
                        floor=c.Floor;
                        delay=.9f;
                        next=decision=0;
                    }
                    bool deciding=c.State==MaskClimb.Phase.Choosing;
                    bool end=c.State==MaskClimb.Phase.Lost || c.State==MaskClimb.Phase.Won;
                    Status=$"Floor {floor} wave {c.Wave} {c.State} at {c.Time:0.0}s, HP {c.Health}, smashes {c.Smashes}, reversals {c.Reversals}, joins {c.Joined}";
                    if (delay>0) delay-=Time.deltaTime;
                    else if (rushAt>=0)
                    {
                        if (c.Wave==1)
                        {
                            if (c.State==MaskClimb.Phase.Waiting) s.Play(2);
                            else if (c.Time>=.76f && next==0) { s.Play(0); next=1; }
                        }
                        else if (c.Wave==2 && c.Attacker?.InReach==true && c.Attacker.RushPrecision>=rushAt)
                            s.Play(0);
                    }
                    else if (earlyOpening)
                    {
                        if (frame>=frames) { Status="Early shot. "+Status; yield break; }
                        if (c.State==MaskClimb.Phase.Waiting) s.Play(2);
                        else if (c.Time>=.2f && next==0) { s.Play(0); next=1; }
                    }
                    else if (deciding || end)
                    {
                        decision+=Time.deltaTime;
                        if (decision>=2.6f)
                        {
                            if(end){Status="Done. "+Status; yield break;}
                            s.Choose(c.Worn[floor%3]);
                        }
                    }
                    else if (c.Attacker?.Rushing==true)
                    {
                        if (c.Attacker.InReach && c.Attacker.X<MaskClimb.Front+85)
                        {
                            int group=Pick(c);
                            if(group>=0) s.Play(group);
                        }
                    }
                    else if (c.Time>=next && c.Row.Count>0 && c.Attacker?.Visible==true)
                    {
                        int pick=Pick(c);
                        if(pick>=0)
                        {
                            s.Play(pick);
                            next=c.Time+.46f;
                        }
                    }
                    if (rushAt>=0 && c.Wave==1) continue;
                    bool still = (delay>.2f && delay<.25f) || ((end || deciding) && decision>1.8f && decision<1.86f);
                    if (frame>=frames && !still) continue;
                    var tex=ScreenCapture.CaptureScreenshotAsTexture();
                    float k0=Mathf.Min(tex.width/Design.Width,tex.height/Design.Height);
                    var scale=new Vector2(Design.Width*k0/tex.width,Design.Height*k0/tex.height);
                    var before=RenderTexture.active;
                    Graphics.Blit(tex,rt,scale,(Vector2.one-scale)*.5f);
                    RenderTexture.active=rt;
                    buffer.ReadPixels(new Rect(0,0,1920,1080),0,0);
                    RenderTexture.active=before;
                    var jpg=buffer.EncodeToJPG(94);
                    if (frame<frames) File.WriteAllBytes(Path.Combine(folder,$"f{frame++:0000}.jpg"),jpg);
                    if (still) File.WriteAllBytes(Path.Combine(folder,$"floor{floor}_{c.State}.jpg"),jpg);
                    Object.Destroy(tex);
                }
                Status="Timed out. "+Status;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        // Before and after pictures for a look pass. Open `seed`, play it with the driver's picks, save the first `frames`
        // frames for a clip and named stills on game events, so both sides match even when hit stop shifts the frames:
        // wave1 (1.6 s in), perfect (a reversal), spirits (two allies, one firing), x3 (a triple cast), wave3 (floor 1's
        // last wave). Stills keyed on the rules, not the frame count.
        public static string Capture(string folder, int seed, int frames = 600, int fps = 60)
        {
            if (active || !(GameRoot.I?.Screen is MaskClimbScreen)) return "Open the climb in Play first.";
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(CaptureLoop(folder,seed,frames,Mathf.Clamp(fps,24,120)));
            return Status;
        }

        static IEnumerator CaptureLoop(string folder, int seed, int frames, int fps)
        {
            active = true;
            int oldRate = Time.captureFramerate, frame=0;
            var rt = new RenderTexture(1920,1080,0);
            var buffer = new Texture2D(1920,1080,TextureFormat.RGB24,false);
            var wait = new WaitForEndOfFrame();
            var stills = new System.Collections.Generic.Dictionary<string,int>();
            string[] names = { "wave1", "perfect", "spirits", "x3", "wave3" };
            int reversals=0;
            float next=0;
            try
            {
                Time.captureFramerate = fps;
                var screen = new MaskClimbScreen(new MaskClimb(seed));
                GameRoot.I.Go(screen,0);
                yield return new WaitForSecondsRealtime(.5f);
                var c = screen.Run;
                for (int tick=0;tick<90*fps;tick++)
                {
                    yield return wait;
                    if (GameRoot.I.Screen!=screen) { Status="Screen changed"; yield break; }
                    bool done = frame>=frames;
                    foreach (var n in names) if (!stills.ContainsKey(n) || stills[n]>=0) done=false;
                    if (done || c.State==MaskClimb.Phase.Lost || c.State==MaskClimb.Phase.Won || c.Floor>1) break;
                    Status=$"Capture seed {seed}: wave {c.Wave} at {c.Time:0.00}s, frame {frame}, stills {stills.Count}";
                    // Arm each still on its event and save it a few frames on, once the hit's effects are on screen.
                    void Arm(string n, bool on, int delay) { if (on && !stills.ContainsKey(n)) stills[n]=delay; }
                    Arm("wave1", c.Wave==1 && c.Time>=1.6f, 0);
                    Arm("perfect", c.Reversals>reversals, 3);
                    reversals=c.Reversals;
                    bool allyShot=false;
                    foreach (var shot in c.Shots) if (shot.Caster!=null && shot.Wait<=0) allyShot=true;
                    Arm("spirits", c.Allies.Count==2 && allyShot, 2);
                    bool triple=false;
                    foreach (var shot in c.Shots) if (shot.Caster==null && shot.Size==3) triple=true;
                    Arm("x3", triple, 5);
                    Arm("wave3", c.Wave==MaskClimb.Waves && c.Attacker!=null && c.Attacker.Visible && c.Break<=0, 30);
                    string save=null;
                    foreach (var n in names)
                        if (stills.TryGetValue(n,out int left) && left>=0)
                        {
                            if (left==0 && save==null) save=n;
                            stills[n]=left-1;
                        }
                    if (c.State==MaskClimb.Phase.Fighting || c.State==MaskClimb.Phase.Waiting) Bot(screen,c,ref next);
                    if (frame>=frames && save==null) continue;
                    var jpg=Grab(rt,buffer);
                    if (frame<frames) File.WriteAllBytes(Path.Combine(folder,$"f{frame++:0000}.jpg"),jpg);
                    if (save!=null) File.WriteAllBytes(Path.Combine(folder,$"seed{seed}_{save}.jpg"),jpg);
                }
                Status=$"Captured seed {seed}: {frame} frames, stills "+string.Join(",",stills.Keys);
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        static byte[] Grab(RenderTexture rt, Texture2D buffer)
        {
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            float k0=Mathf.Min(tex.width/Design.Width,tex.height/Design.Height);
            var scale=new Vector2(Design.Width*k0/tex.width,Design.Height*k0/tex.height);
            var before=RenderTexture.active;
            Graphics.Blit(tex,rt,scale,(Vector2.one-scale)*.5f);
            RenderTexture.active=rt;
            buffer.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            RenderTexture.active=before;
            Object.Destroy(tex);
            return buffer.EncodeToJPG(94);
        }

        // The look pass's payoff check. The seeds rarely draw a Fire triple, so in a fresh climb this opens the fight, then
        // adds one triple of a mask to the rules' shots (test only) and plays its cast, for each mask in turn, and times the
        // frames round it at a 150 fps cap without vsync (like the benchmark). With `folder` it saves every third frame
        // of each payoff instead, at a fixed 60 fps, for a look.
        public static string Payoffs(string folder = null)
        {
            if (active || !(GameRoot.I?.Screen is MaskClimbScreen)) return "Open the climb in Play first.";
            if (folder!=null) Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(PayoffLoop(folder));
            return Status;
        }

        static IEnumerator PayoffLoop(string folder)
        {
            active=true;
            int oldRate=Time.captureFramerate, oldTarget=Application.targetFrameRate, oldSync=QualitySettings.vSyncCount;
            var rt=folder!=null ? new RenderTexture(1920,1080,0) : null;
            var buffer=folder!=null ? new Texture2D(1920,1080,TextureFormat.RGB24,false) : null;
            var wait=new WaitForEndOfFrame();
            var report=new System.Text.StringBuilder();
            var cast=typeof(MaskClimbScreen).GetMethod("Cast",BindingFlags.NonPublic|BindingFlags.Instance);
            string[] names={ "ranger", "fire", "necro" };
            try
            {
                if (folder!=null) Time.captureFramerate=60;
                else { QualitySettings.vSyncCount=0; Application.targetFrameRate=150; }
                foreach (int kind in new[] { MaskClimb.Fire, MaskClimb.Bow, MaskClimb.Dead })
                {
                    var screen=new MaskClimbScreen(new MaskClimb(12));
                    GameRoot.I.Go(screen,0);
                    yield return new WaitForSecondsRealtime(.6f);
                    var c=screen.Run;
                    screen.Play(2);
                    for (int i=0;i<600 && !(c.Attacker?.Visible==true && c.Shots.Count==0 && c.Attacker.X<1300);i++) yield return wait;
                    double calm=0;
                    for (int i=0;i<30;i++) { yield return wait; calm=Math.Max(calm,Time.unscaledDeltaTime*1000); }
                    c.Shots.Add(new MaskClimb.Shot { X=MaskClimb.HandX, From=MaskClimb.HandX, Kind=kind, Effects=1<<kind, Power=60,
                        Left=5, Size=3, Speed=kind==MaskClimb.Bow ? 1790 : 1390 });
                    cast?.Invoke(screen,new object[] { kind, 3 });
                    double worst=0, sum=0;
                    int n=0;
                    for (int i=0;i<90;i++)
                    {
                        yield return wait;
                        if (GameRoot.I.Screen!=screen) break;
                        double ms=Time.unscaledDeltaTime*1000;
                        worst=Math.Max(worst,ms);
                        sum+=ms;
                        n++;
                        if (folder!=null && i%3==0 && i<60) File.WriteAllBytes(Path.Combine(folder,$"{names[kind]}_{i:00}.jpg"),Grab(rt,buffer));
                    }
                    report.Append($"{names[kind]} worst {worst:0.0} ms mean {sum/Math.Max(1,n):0.0} (calm worst {calm:0.0}); ");
                }
                Status="Payoffs: "+report;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                Application.targetFrameRate=oldTarget;
                QualitySettings.vSyncCount=oldSync;
                if (rt!=null) Object.Destroy(rt);
                if (buffer!=null) Object.Destroy(buffer);
            }
        }

        // --- Setup climbs (2026-12-19): a whole climb of a tier with three masks, stills on what happens, or frame times ---

        static string ProgressFile(string folder) => Path.Combine(folder ?? Application.temporaryCachePath, "climb-progress-test.json");

        /// <summary>
        /// Play one whole setup climb with the bot (upgrades go round the worn masks). With `folder`, at a fixed 60 fps,
        /// stills named `name_*` are saved on events (twist, thorns, burst, bolt, chill, frozen, shatter, elite, boss,
        /// after, result). Without, it plays in real time and reports frame times. Progress goes to a test file (the tier
        /// open, the worn masks owned), never his. `keepAlive` refills the masks (for stills of a win only); `focus` sends every upgrade to one mask.
        /// </summary>
        public static string Climb(string name, int tier, int[] worn, int seed, string folder = null, bool keepAlive = false, int focus = -1, int view = -1,
            int paper = -1)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            // The paper look: 1 on, 0 off, -1 as it is.
            if (paper >= 0) MaskClimbScreen.PaperLook = paper == 1;
            if (folder!=null) Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(ClimbLoop(name,tier,worn,seed,folder,keepAlive,focus,view));
            return Status;
        }

        static IEnumerator ClimbLoop(string name, int tier, int[] worn, int seed, string folder, bool keepAlive, int focus, int view)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=folder!=null ? new RenderTexture(1920,1080,0) : null;
            var buffer=folder!=null ? new Texture2D(1920,1080,TextureFormat.RGB24,false) : null;
            var wait=new WaitForEndOfFrame();
            var taken=new System.Collections.Generic.HashSet<string>();
            var pending=new System.Collections.Generic.Dictionary<string,int>();
            var watch=System.Diagnostics.Stopwatch.StartNew();
            double worst=0, sum=0;
            int frames=0, slow=0, verySlow=0;
            // Each slow counted frame: its time, where in the climb, wall seconds since the call, GCs since the start and
            // what the paper look did that frame, so a spike can be pinned to a cause.
            var spikes=new System.Collections.Generic.List<string>();
            float called=Time.realtimeSinceStartup;
            int gc0=GC.CollectionCount(0);
            string file=ProgressFile(folder);
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                p.Open=Mathf.Max(p.Open,tier);
                foreach (int k in worn) if (!p.Owns(k)) p.Owned.Add(k);
                if (folder!=null) Time.captureFramerate=60;
                var setup=new ClimbSetup { Tier=tier, Worn=worn };
                MaskClimbScreen last=null;
                // Tier 0: the old climb with no setup (the benchmark's), which must never count or save.
                GameRoot.I.Go(new MaskClimbScreen(tier>0 ? new MaskClimb(seed,setup) : new MaskClimb(seed)),0);
                yield return new WaitForSecondsRealtime(.5f);
                float next=0, decision=0, since=0, waveT=0;
                int lastWave=-1, lastFloor=-1;
                int[] seen=new int[32];
                // The gaps, in game seconds: the front wave's last kill to the next leader on screen, a floor's last kill
                // to the cards, a pick to the next floor's monsters moving, the climb's end to its result; and frames
                // mid-floor where a click with blocks in the row would do nothing.
                var waveGaps=new System.Collections.Generic.List<float>();
                var cardGaps=new System.Collections.Generic.List<float>();
                var moveGaps=new System.Collections.Generic.List<float>();
                float endGap=-1, clock=0, cleared=-1, picked=-1, ended=-1, waveFell=-1, pickedX=0;
                int blocked=0, fightFrames=0;
                for (int tick=0;tick<60*400;tick++)
                {
                    yield return wait;
                    double ms=watch.Elapsed.TotalMilliseconds;
                    watch.Restart();
                    if (!(GameRoot.I.Screen is MaskClimbScreen s)) { Status="Screen changed"; yield break; }
                    var c=s.Run;
                    if (s!=last) { last=s; next=0; Array.Clear(seen,0,seen.Length); SetView(s,view); }
                    if (c.Floor!=lastFloor) { lastFloor=c.Floor; since=0; next=0; decision=0; }
                    since+=Time.deltaTime;
                    waveT+=Time.deltaTime;
                    clock+=Time.deltaTime;
                    bool waveFall=false;
                    if (c.Floor*10+c.Wave!=lastWave)
                    {
                        waveFall=lastWave/10==c.Floor;
                        if (waveFall) waveFell=clock;
                        lastWave=c.Floor*10+c.Wave; waveT=0;
                    }
                    if (waveFell>=0 && c.Attacker?.Visible==true) { waveGaps.Add(clock-waveFell); waveFell=-1; }
                    bool inFloor=c.State==MaskClimb.Phase.Fighting || c.State==MaskClimb.Phase.Waiting;
                    if (inFloor && c.Row.Count>0) { fightFrames++; if (!s.TakesBlocks) blocked++; }
                    if (c.State==MaskClimb.Phase.Choosing && cleared<0 && cardGaps.Count<c.Floor) cleared=clock;
                    if (cleared>=0 && s.Cards) { cardGaps.Add(clock-cleared); cleared=-1; }
                    if (picked>=0 && c.Attacker?.Visible==true) { moveGaps.Add(clock-picked); picked=-1; }
                    if ((c.State==MaskClimb.Phase.Won || c.State==MaskClimb.Phase.Lost) && ended<0) ended=clock;
                    if (ended>=0 && endGap<0 && ResultUp(s)) endGap=clock-ended;
                    bool fight=c.State==MaskClimb.Phase.Fighting;
                    // Floor 1 skips its first second (the screen's start); later floors count from their first frame.
                    if (folder==null && fight && (c.Floor>1 || since>1))
                    {
                        worst=Math.Max(worst,ms); sum+=ms; frames++;
                        if (ms>25) slow++;
                        if (ms>50) verySlow++;
                        if (ms>25 && spikes.Count<24)
                            spikes.Add($"{ms:0}ms f{c.Floor}w{c.Wave} +{since:0.00}s @{Time.realtimeSinceStartup-called:0.0}s gc{GC.CollectionCount(0)-gc0} [{MaskClimbScreen.PaperNote}]");
                    }
                    MaskClimbScreen.PaperNote="";
                    if (keepAlive && fight) foreach (int k in c.Worn) c.Masks[k]=c.Full(k);
                    Status=$"{name}: climb {tier} floor {c.Floor} wave {c.Wave} {c.State} at {c.Time:0.0}s, health {c.Health}, stills {string.Join(",",taken)}";
                    // Stills, each once: armed on the rules' state or on what the screen drew, saved a few frames on.
                    void Arm(string n,bool on,int delay) { if (on && !taken.Contains(n) && !pending.ContainsKey(n)) pending[n]=delay; }
                    bool New(MaskClimb.Effect e) { int i=(int)e; bool d=s.Seen[i]>seen[i]; return d; }
                    int thorns=0, chilled=0;
                    bool frozen=false, elite=false, boss=false, bossIn=false, eliteIn=false;
                    foreach (var e in c.Pack)
                    {
                        if (e.Boss) bossIn=true;
                        if (e.Elite) eliteIn=true;
                        if (!e.Visible) continue;
                        thorns=Math.Max(thorns,e.Thorns);
                        if (e.Chill>0) chilled++;
                        if (e.Stun>0) frozen=true;
                        if (e.Elite && e.X<1300) elite=true;
                        if (e.Boss && e.X<1300) boss=true;
                    }
                    Arm("twist",c.CurrentTwist!=ClimbTwist.None && since>.35f && since<.5f,0);
                    Arm("thorns",thorns>=4,0);
                    Arm("burst",New(MaskClimb.Effect.Burst),2);
                    Arm("bolt",New(MaskClimb.Effect.Bolt),2);
                    Arm("chill",chilled>=3,0);
                    Arm("frozen",frozen,3);
                    Arm("shatter",New(MaskClimb.Effect.Shatter),2);
                    // Stone, Shell, Ram and Fang: a shove, a warded swing or a mend on screen.
                    Arm("four",New(MaskClimb.Effect.Shove) || New(MaskClimb.Effect.Warded),3);
                    Arm("ally",c.Allies.Count>=1 && fight,4);
                    Arm("allies",c.Allies.Count>=2 && fight,4);
                    bool triple=false;
                    foreach (var shot in c.Shots) if (shot.Caster==null && shot.Size==3) triple=true;
                    Arm("x3",triple,5);
                    Arm("stampboss",bossIn && waveT>.4f && waveT<.55f,0);
                    Arm("stampmid",eliteIn && waveT>.4f && waveT<.55f,0);
                    Arm("elite",elite && fight,20);
                    Arm("boss",boss && fight,20);
                    Arm("after",c.State==MaskClimb.Phase.Choosing && s.Cards && decision>.3f,0);
                    // The front wave's last monster falling while the next walks in.
                    Arm("flow",waveFall,3);
                    bool walking=false, standing=false;
                    foreach (var e in c.Pack) { if (e.Enter>0 && e.Visible) walking=true; else if (e.Enter<=0) standing=true; }
                    Arm("walkin",walking && standing && c.Pack.Count>=3,0);
                    Arm("result",(c.State==MaskClimb.Phase.Won || c.State==MaskClimb.Phase.Lost) && decision>2.2f,0);
                    for (int i=0;i<seen.Length;i++) seen[i]=s.Seen[i];
                    string save=null;
                    foreach (var n in new System.Collections.Generic.List<string>(pending.Keys))
                    {
                        if (pending[n]>0) { pending[n]--; continue; }
                        if (save==null) { save=n; pending.Remove(n); }
                    }
                    if (save!=null && folder!=null)
                    {
                        File.WriteAllBytes(Path.Combine(folder,$"{name}_{save}.jpg"),Grab(rt,buffer));
                        taken.Add(save);
                    }
                    if (c.State==MaskClimb.Phase.Choosing)
                    {
                        if (s.Cards) decision+=Time.deltaTime;
                        if (decision>=(folder!=null ? .6f : .4f))
                        {
                            s.Choose(focus>=0 ? focus : c.Worn[c.Floor%3]);
                            if (c.Pack.Count>0) { picked=clock; pickedX=c.Pack[0].X; }
                        }
                    }
                    else if (c.State==MaskClimb.Phase.Won || c.State==MaskClimb.Phase.Lost)
                    {
                        decision+=Time.deltaTime;
                        if (decision>=2.6f) break;
                    }
                    else if (since>(c.Floor==1 ? .9f : 0)) Bot(s,c,ref next);
                }
                var end=(GameRoot.I.Screen as MaskClimbScreen)?.Run;
                string timing=folder==null ? $"; frames {frames}, mean {sum/Math.Max(1,frames):0.0} ms, worst {worst:0.0} ms, over 25 ms {slow}, over 50 ms {verySlow}, gc {GC.CollectionCount(0)-gc0}; slow: {string.Join(" | ",spikes)}" : "";
                string Gaps(System.Collections.Generic.List<float> g) => g.Count==0 ? "-" : string.Join("/",g.ConvertAll(x=>x.ToString("0.00")));
                timing+=$"; gaps: wave {Gaps(waveGaps)}; cards {Gaps(cardGaps)}; pick to leader on screen {Gaps(moveGaps)}; result {endGap:0.00}; mid-floor frames with blocks {fightFrames}, click refused {blocked}";
                Status=$"{name}: climb {tier} ended {end?.State} on floor {end?.Floor}, time {end?.ClimbTime:0.0}s, health {end?.Health}, owned {string.Join(",",ClimbStore.Progress.Owned)}, open {ClimbStore.Progress.Open}, wins {string.Join(",",ClimbStore.Progress.Wins)}, file saved {File.Exists(file)}{timing}; stills {string.Join(",",taken)}";
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                ClimbStore.Use(null);
                if (rt!=null) Object.Destroy(rt);
                if (buffer!=null) Object.Destroy(buffer);
            }
        }

        /// <summary>The masks screen on a test progress file: fresh, then with everything open and Storm shown.</summary>
        /// <summary>
        /// The screens outside the climb, for a check that the paper look's renderer change leaves them as they were:
        /// the title and the masks menu. Stills `title.jpg`, `masks.jpg`.
        /// </summary>
        public static string Others(string folder)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(OthersLoop(folder));
            return Status;
        }

        static IEnumerator OthersLoop(string folder)
        {
            active=true;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return new WaitForSecondsRealtime(1.2f);
                yield return new WaitForEndOfFrame();
                File.WriteAllBytes(Path.Combine(folder,"title.jpg"),Grab(rt,buffer));
                ClimbStore.Use(ProgressFile(folder));
                GameRoot.I.Go(new MaskClimbRoom(),0);
                yield return new WaitForSecondsRealtime(1f);
                yield return new WaitForEndOfFrame();
                File.WriteAllBytes(Path.Combine(folder,"masks.jpg"),Grab(rt,buffer));
                GameRoot.I.Go(new MaskClimbTitle(),0);
                Status=$"Others saved; screen {GameRoot.I.Screen?.GetType().Name}";
            }
            finally
            {
                active=false;
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        public static string Menu(string folder)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(MenuLoop(folder));
            return Status;
        }

        static IEnumerator MenuLoop(string folder)
        {
            active=true;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var menu=new MaskClimbRoom();
                GameRoot.I.Go(menu,0);
                yield return new WaitForSecondsRealtime(.8f);
                File.WriteAllBytes(Path.Combine(folder,"masks_fresh.jpg"),Grab(rt,buffer));
                menu.OpenAll();
                menu.Pick(3,MaskClimb.Thorn,MaskClimb.Storm,MaskClimb.Frost);
                menu.Show(MaskClimb.Storm);
                yield return new WaitForSecondsRealtime(.5f);
                File.WriteAllBytes(Path.Combine(folder,"masks_open.jpg"),Grab(rt,buffer));
                // The real way in: pick climb 2 with Thorn, Ranger, Fire, start, then Restart and the pause menu.
                menu.Pick(2,MaskClimb.Thorn,MaskClimb.Bow,MaskClimb.Fire);
                menu.Start();
                yield return new WaitForSecondsRealtime(.8f);
                var first=GameRoot.I.Screen as MaskClimbScreen;
                string a=first==null ? "no climb" : $"climb {first.Run.Tier} worn {string.Join(",",first.Run.Worn)}";
                typeof(MaskClimbScreen).GetMethod("Restart",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(first,null);
                yield return new WaitForSecondsRealtime(.8f);
                var again=GameRoot.I.Screen as MaskClimbScreen;
                string b=again==null || again==first ? "no restart" : $"climb {again.Run.Tier} worn {string.Join(",",again.Run.Worn)}";
                again?.Pause();
                yield return new WaitForSecondsRealtime(.5f);
                File.WriteAllBytes(Path.Combine(folder,"pause.jpg"),Grab(rt,buffer));
                Status=$"Menu stills saved; file written {File.Exists(file)}, exists {ClimbStore.Exists}; started {a}; restarted {b}; last setup {ClimbStore.LastSetup.Tier} {string.Join(",",ClimbStore.LastSetup.Worn)}";
            }
            finally
            {
                active=false;
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        // --- The masks room (2026-12-20) ---

        /// <summary>
        /// The masks room on test progress files, at a fixed 60 fps: a still of each thing it does (room_brush_in,
        /// room_rest, inspect_worn/locked/owned, two_worn_not_ready, wear_flight, all_open, climb2/3_picked,
        /// back_from_win), the refused fourth mask, a climb started from its door and the way back to it. Leaves on the
        /// title, so his own progress file is never pointed at while a room is open.
        /// </summary>
        public static string Room(string folder)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(RoomLoop(folder));
            return Status;
        }

        static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return new WaitForEndOfFrame();
        }

        static IEnumerator RoomLoop(string folder)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder), won=Path.Combine(folder,"climb-progress-won.json");
            var log=new System.Text.StringBuilder();
            void Save(string n) => File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer));
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            try
            {
                Time.captureFramerate=60;
                foreach (var f in new[] { file, won }) if (File.Exists(f)) File.Delete(f);
                ClimbStore.Use(file);
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                // Keyed on the room's state, not frame counts: the place's picture is made in real time.
                yield return Until(() => room.BrushedFor >= .7f,1200);
                Save("room_brush_in");
                yield return Until(() => room.Settled,600);
                yield return Frames(20);
                Save("room_rest");
                log.Append($"fresh: tier {room.Tier} worn {string.Join(",",room.Wearing)} file {File.Exists(file)}; ");
                room.Show(MaskClimb.Dead);
                yield return Frames(4);
                Save("inspect_worn");
                room.Show(MaskClimb.Thorn);
                yield return Frames(4);
                Save("inspect_locked");
                room.Hide();
                room.Toggle(MaskClimb.Fire);
                yield return Frames(45);
                room.Show(MaskClimb.Fire);
                yield return Frames(4);
                Save("inspect_owned");
                room.Hide();
                yield return Frames(4);
                Save("two_worn_not_ready");
                room.Start();
                yield return Frames(4);
                log.Append($"start with two: screen {GameRoot.I.Screen?.GetType().Name}; ");
                room.Toggle(MaskClimb.Fire);
                yield return Frames(13);
                Save("wear_flight");
                yield return Frames(40);
                room.OpenAll();
                yield return Frames(30);
                Save("all_open_arriving");
                yield return Until(() => room.Settled,600);
                yield return Frames(10);
                Save("all_open");
                room.Toggle(MaskClimb.Thorn);
                yield return Frames(4);
                log.Append($"fourth refused: worn {string.Join(",",room.Wearing)}; ");
                room.Pick(2,MaskClimb.Thorn,MaskClimb.Storm,MaskClimb.Frost);
                yield return Frames(60);
                Save("climb2_picked");
                room.Pick(3,MaskClimb.Frost,MaskClimb.Dead,MaskClimb.Bow);
                yield return Frames(60);
                Save("climb3_picked");
                // Back from climb 1's first win: Thorn owned but not yet seen by the room.
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                ClimbStore.Use(won);
                var p=ClimbStore.Progress;
                p.Owned.Add(MaskClimb.Thorn);
                p.Open=2;
                p.Wins[0]=1;
                p.Best[0]=214;
                ClimbStore.Remember(new ClimbSetup { Tier=1, Worn=new[] { 0,1,2 } });
                log.Append($"won file: new Thorn {ClimbStore.IsNew(MaskClimb.Thorn)}; ");
                var back=new MaskClimbRoom();
                GameRoot.I.Go(back,0);
                yield return Until(() => back.ArrivalInk(MaskClimb.Thorn) >= .5f,1200);
                log.Append($"arrival ink at still {back.ArrivalInk(MaskClimb.Thorn):0.00}; ");
                Save("back_from_win");
                yield return Until(() => back.Settled,600);
                yield return Frames(10);
                Save("back_from_win_after");
                log.Append($"after: Thorn new {ClimbStore.IsNew(MaskClimb.Thorn)}; ");
                // The door: a climb from the room opens in the all-around view; its Masks button comes back here.
                back.Pick(2,MaskClimb.Thorn,MaskClimb.Bow,MaskClimb.Fire);
                yield return Frames(10);
                back.Start();
                yield return Frames(60);
                var fight=GameRoot.I.Screen as MaskClimbScreen;
                log.Append(fight==null ? "door: no climb; " : $"door: climb {fight.Run.Tier} worn {string.Join(",",fight.Run.Worn)} view {fight.ViewIndex}; ");
                if (fight!=null)
                {
                    yield return Frames(60);
                    Save("climb_from_room");
                    typeof(MaskClimbScreen).GetMethod("MasksScreen",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(fight,null);
                    yield return Frames(40);
                    log.Append($"masks button: {GameRoot.I.Screen?.GetType().Name}; ");
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Room: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                if (GameRoot.I.Screen is MaskClimbRoom) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>
        /// The room with all ten masks open on a test progress file (`room_ten.jpg`), then Fang's card (`card.jpg`), at a
        /// fixed 60 fps. Leaves on the title.
        /// </summary>
        public static string Ten(string folder)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(TenLoop(folder));
            return Status;
        }

        static IEnumerator TenLoop(string folder)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                yield return Until(() => room.Settled,1200);
                room.OpenAll();
                yield return Frames(30);
                yield return Until(() => room.Settled,900);
                yield return Frames(20);
                File.WriteAllBytes(Path.Combine(folder,"room_ten.jpg"),Grab(rt,buffer));
                room.Show(MaskClimb.Fang);
                yield return Frames(6);
                File.WriteAllBytes(Path.Combine(folder,"card.jpg"),Grab(rt,buffer));
                room.Hide();
                Status=$"Ten: owned {string.Join(",",ClimbStore.Progress.Owned)}";
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                if (GameRoot.I.Screen is MaskClimbRoom) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        // A real press at an element's middle: the event goes to what the pointer would hit there.
        static string Press(VisualElement e)
        {
            if (e?.panel == null) return "missing";
            var at=e.worldBound.center;
            var picked=e.panel.Pick(at);
            bool mine=false;
            for (var q=picked;q!=null;q=q.parent) if (q==e) mine=true;
            using (var ev=PointerDownEvent.GetPooled(new Event { type=EventType.MouseDown, button=0, mousePosition=at }))
            {
                ev.target=picked;
                picked?.SendEvent(ev);
            }
            return mine ? "pressed "+e.name : $"{e.name} covered by {picked?.name}";
        }

        static void Move(VisualElement e, Vector2 at)
        {
            using (var ev=PointerMoveEvent.GetPooled(new Event { type=EventType.MouseDrag, button=0, mousePosition=at })) { ev.target=e; e.SendEvent(ev); }
        }

        static void Release(VisualElement e, Vector2 at)
        {
            using (var ev=PointerUpEvent.GetPooled(new Event { type=EventType.MouseUp, button=0, mousePosition=at })) { ev.target=e; e.SendEvent(ev); }
        }

        /// <summary>
        /// The masks room's row and its buying (2026-12-21): a fresh file's room (`0_room_fresh.jpg`), then a copy of
        /// `from` (a progress file, read only) in `folder` with Storm taken away, at a fixed 60 fps: `1_room_rest.jpg`;
        /// Ram's card for sale (`2_forsale_card.jpg`); Fang bought by a click on its price tag; Storm's pennant clicked;
        /// Wear with the row full (`3_place_pick.jpg`); a click on the middle place; a drag from one end to the other; a
        /// swap button; a fire upgrade's price clicked; then into a climb, comparing each worn mask's place and size on
        /// screen just before and after. Every step but the cards' opening is a pointer event. Leaves on the title.
        /// </summary>
        public static string RoomRow(string folder, string from)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(RoomRowLoop(folder, from));
            return Status;
        }

        static IEnumerator RoomRowLoop(string folder, string from)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            void Save(string n) => File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer));
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            // A mask's centre and side in screen px, as drawn now (its face sprite's bounds through the game camera).
            string OnScreen(Renderer r)
            {
                var cam=GameRoot.I.Camera;
                var b=r.bounds;
                Vector3 a=cam.WorldToScreenPoint(b.min), c=cam.WorldToScreenPoint(b.max);
                return $"({(a.x+c.x)*.5f:0},{(a.y+c.y)*.5f:0}) {Mathf.Abs(c.x-a.x):0}px";
            }
            try
            {
                Time.captureFramerate=60;
                // The fresh file first (a new player's room): no ink, the first cues.
                string fresh=Path.Combine(folder,"climb-progress-fresh.json");
                if (File.Exists(fresh)) File.Delete(fresh);
                ClimbStore.Use(fresh);
                var first=new MaskClimbRoom();
                GameRoot.I.Go(first,0);
                yield return Until(() => first.Settled,1200);
                yield return Frames(60);
                Save("0_room_fresh");
                log.Append($"fresh: places {string.Join(",",first.Places)} ink {first.Ink} cue '{first.CueNow}'; ");

                File.Copy(from,file,true);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                p.Owned.Remove(MaskClimb.Storm);
                ClimbStore.Remember(ClimbStore.LastSetup);
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                yield return Until(() => room.Settled,1200);
                yield return Frames(20);
                Save("1_room_rest");
                log.Append($"rest: places {string.Join(",",room.Places)} ink {room.Ink} cue '{room.CueNow}'; ");
                // A for-sale card (Ram: long words). A click on the mask opens it; the hook stands in for that click.
                room.Show(MaskClimb.Ram);
                yield return Frames(6);
                Save("2_forsale_card");
                room.Hide();
                yield return Frames(6);
                // Buy Fang with a real click on its pedestal's price tag.
                int before=room.Ink;
                log.Append($"tag: {Press(room.Root.Q("room-tag-"+MaskClimb.Fang))}; ");
                yield return Frames(50);
                var count=room.Root.Q("room-ink")?.Query<Label>().First();
                log.Append($"bought Fang {ClimbStore.Progress.Owns(MaskClimb.Fang)}: ink {before} -> {room.Ink}, the count shows {count?.text}; ");
                // A prize pennant opens its card.
                log.Append($"pennant: {Press(room.Root.Q("room-prize-"+MaskClimb.Storm))}, card {room.Shown}; ");
                yield return Frames(6);
                // Fang's card, Wear with the row full: a place is asked for.
                room.Show(MaskClimb.Fang);
                yield return Frames(6);
                log.Append($"wear: {Press(room.Root.Q("room-card-action"))}; ");
                yield return Frames(30);
                Save("3_place_pick");
                log.Append($"placing {room.Placing} places {string.Join(",",room.Places)}; ");
                var place1=room.Root.Q("room-worn-1");
                log.Append($"place 1: {Press(place1)}; ");
                Release(place1,place1.worldBound.center);
                yield return Frames(45);
                log.Append($"now {string.Join(",",room.Places)} placing {room.Placing}; ");
                // A real drag from the right end to the left end.
                var a=room.Root.Q("room-worn-0");
                var b=room.Root.Q("room-worn-2");
                log.Append($"drag: {Press(a)}; ");
                for (int i=1;i<=12;i++)
                {
                    Move(a,Vector2.Lerp(a.worldBound.center,b.worldBound.center,i/12f));
                    yield return null;
                }
                Release(a,b.worldBound.center);
                yield return Frames(45);
                log.Append($"after the drag {string.Join(",",room.Places)}; ");
                log.Append($"swap button: {Press(room.Root.Q("room-swap-0"))}; ");
                yield return Frames(45);
                log.Append($"after the swap button {string.Join(",",room.Places)}; ");
                // The fire: its card and a real click on the first upgrade's price.
                room.ShowCampCard();
                yield return Frames(6);
                before=room.Ink;
                log.Append($"fire: {Press(room.Root.Q("room-hero-0"))}; ");
                yield return Frames(6);
                log.Append($"ink {before} -> {room.Ink}, slow {ClimbStore.Progress.Hero[0]}; ");
                room.Hide();
                yield return Frames(30);
                var places=room.Places;
                var figs=(Array)typeof(MaskClimbRoom).GetField("figs",flags).GetValue(room);
                var roomAt=new string[3];
                for (int i=0;i<3;i++)
                {
                    var m=figs.GetValue(places[i]);
                    roomAt[i]=OnScreen((Renderer)m.GetType().GetField("Face").GetValue(m))+$" side {room.MaskSize(places[i]):0}";
                }
                room.Start();
                yield return Until(() => GameRoot.I.Screen is MaskClimbScreen,600);
                var fight=GameRoot.I.Screen as MaskClimbScreen;
                yield return Frames(3);
                if (fight!=null)
                {
                    var masks=(Array)typeof(MaskClimbScreen).GetField("masks",flags).GetValue(fight);
                    for (int i=0;i<3;i++)
                    {
                        var m=masks.GetValue(fight.Run.Worn[i]);
                        log.Append($"slot {i} ({fight.Run.Worn[i]}): room {roomAt[i]} fight {OnScreen((Renderer)m.GetType().GetField("Face").GetValue(m))}; ");
                    }
                    log.Append($"fight view {fight.ViewIndex}; ");
                }
                else log.Append("no climb started; ");
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="RoomRow: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                if (!(GameRoot.I.Screen is MaskClimbTitle)) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>
        /// The paper HUD and the climb's title, on a test progress file at a fixed 60 fps: the room on a fresh file (does
        /// it settle), `title.jpg`, `row_ten.jpg` (all ten tiles), `fight_row.jpg` (a single, a pair and a triple put in
        /// the row, the triple under the pointer) and `fight_row_dark.jpg` (the same with F5 off). Leaves on the title.
        /// </summary>
        public static string Hud(string folder)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(HudLoop(folder));
            return Status;
        }

        static IEnumerator HudLoop(string folder)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            bool oldPaper=MaskClimbScreen.PaperLook;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            string note="";
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                yield return Until(() => room.Settled,1200);
                note+=$"fresh room settled {room.Settled}; ";
                var title=new MaskClimbTitle();
                GameRoot.I.Go(title,0);
                yield return Until(() => title.Settled,1200);
                yield return Frames(90);
                File.WriteAllBytes(Path.Combine(folder,"title.jpg"),Grab(rt,buffer));
                var s=new MaskClimbScreen(new MaskClimb(7,new ClimbSetup { Tier=1, Worn=new[] { 0,1,2 } }));
                GameRoot.I.Go(s,0);
                yield return Frames(150);
                // Ten tiles on a sheet over the fight.
                var sheet=Ui.Rect(s.Root,0,0,1280,720,Design.Hex(0xfff4dc),blocksClicks:true);
                MaskClimbScreen.PaperLineup(sheet,100,280);
                yield return Frames(4);
                File.WriteAllBytes(Path.Combine(folder,"row_ten.jpg"),Grab(rt,buffer));
                sheet.RemoveFromHierarchy();
                // A single, a pair and a triple: Ranger, Necro x2, Fire x3, Ranger.
                var flags=BindingFlags.NonPublic|BindingFlags.Instance;
                var row=(System.Collections.Generic.List<MaskClimb.Tile>)typeof(MaskClimb).GetField("row",flags).GetValue(s.Run);
                row.Clear();
                foreach (int k in new[] { 0,2,2,1,1,1,0 }) row.Add(new MaskClimb.Tile(k));
                // The last Ranger carries a Fire gift (its badge over the face).
                var gifted=row[6]; gifted.Gift=1<<1; row[6]=gifted;
                typeof(MaskClimbScreen).GetField("shownCount",flags).SetValue(s,-1);
                typeof(MaskClimbScreen).GetField("hover",flags).SetValue(s,3);
                yield return Frames(3);
                File.WriteAllBytes(Path.Combine(folder,"fight_row.jpg"),Grab(rt,buffer));
                s.SetPaper(false);
                yield return Frames(3);
                File.WriteAllBytes(Path.Combine(folder,"fight_row_dark.jpg"),Grab(rt,buffer));
                s.SetPaper(true);
                yield return Frames(3);
                note+=$"row {s.Run.Row.Count}, state {s.Run.State}";
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Hud: "+note;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                MaskClimbScreen.PaperLook=oldPaper;
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>
        /// What grows between climbs, on a test progress file at a fixed 60 fps: climb 1 won fast (every monster is
        /// killed as it comes, the upgrade cards picked), its end screen with the ink line (`end_ink.jpg`); the room,
        /// a mask bought and a price card (`room_buy.jpg`); a hero step and the camp open (`hero_spot.jpg`); ink topped
        /// up on the file for a mastery step; climb 1 at depth 2 started from the door. Leaves on the title.
        /// </summary>
        public static string Growth(string folder)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(GrowthLoop(folder));
            return Status;
        }

        static IEnumerator GrowthLoop(string folder)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            void Save(string n) => File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer));
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                var fight=new MaskClimbScreen(new MaskClimb(11,p.Setup(1,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead })));
                GameRoot.I.Go(fight,0);
                yield return Frames(30);
                var c=fight.Run;
                for (int i=0;i<60*120 && c.State!=MaskClimb.Phase.Won && c.State!=MaskClimb.Phase.Lost;i++)
                {
                    if (c.State==MaskClimb.Phase.Waiting) fight.Play(0);
                    else if (c.State==MaskClimb.Phase.Fighting) { foreach (var e in c.Pack) if (e.Visible) e.Hp=0; }
                    else if (c.State==MaskClimb.Phase.Choosing && fight.Cards) fight.Choose(c.Worn[c.Floor%3]);
                    Status=$"Growth climb: frame {i}, floor {c.Floor} wave {c.Wave} {c.State}, cards {fight.Cards}, screen {GameRoot.I.Screen?.GetType().Name}";
                    yield return new WaitForEndOfFrame();
                }
                yield return Until(() => ResultUp(fight),600);
                yield return Frames(80);
                Save("end_ink");
                log.Append($"climb: {c.State}, waves {c.WavesCleared}, twists {c.TwistsCleared}; ink {p.Ink}; ");
                typeof(MaskClimbScreen).GetMethod("MasksScreen",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(fight,null);
                yield return Until(() => GameRoot.I.Screen is MaskClimbRoom,600);
                var room=GameRoot.I.Screen as MaskClimbRoom;
                if (room==null) { Status="Growth: no room after the climb"; yield break; }
                yield return Until(() => room.Settled,1200);
                yield return Frames(20);
                bool bought=room.Buy(MaskClimb.Stone);
                log.Append($"bought Stone {bought} (owned {p.Owns(MaskClimb.Stone)}), ink {p.Ink}; ");
                bool step=room.HeroStep(Rules.ClimbGrowth.Slow);
                log.Append($"hero step {step}, ink {p.Ink}; ");
                yield return Frames(70);
                room.Show(MaskClimb.Shell);
                yield return Frames(6);
                Save("room_buy");
                room.ShowCampCard();
                yield return Frames(6);
                Save("hero_spot");
                p.Ink+=100;
                bool master=room.Master(MaskClimb.Bow);
                log.Append($"topped up 100; mastery Ranger {master} (steps {p.Mastery[MaskClimb.Bow]}), ink {p.Ink}; ");
                room.Show(MaskClimb.Bow);
                yield return Frames(6);
                Save("mastery_card");
                room.Hide();
                room.Depth(1,2);
                log.Append($"depth picked {room.DepthPicked(1)} (max {p.MaxDepth(1)}); ");
                room.Pick(1,MaskClimb.Stone,MaskClimb.Bow,MaskClimb.Fire);
                yield return Frames(10);
                room.Start();
                yield return Frames(90);
                var deep=GameRoot.I.Screen as MaskClimbScreen;
                log.Append(deep==null ? "door: no climb; " : $"door: climb {deep.Run.Tier} depth {deep.Run.Depth}, floor-1 twist {deep.Run.TwistOf(1)}, Ranger Lv {deep.Run.Levels[MaskClimb.Bow]}, slow {deep.Run.FocusMax:0.##}s, lead hp {deep.Run.Pack[0].Full}; ");
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Growth: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                if (!(GameRoot.I.Screen is MaskClimbTitle)) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>Frame times in the room in real time, like the payoff check (vSync off, a 150 fps cap), for `seconds`.</summary>
        public static string RoomTiming(string folder, float seconds = 20)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            GameRoot.I.StartCoroutine(RoomTimingLoop(folder,seconds));
            return Status;
        }

        static IEnumerator RoomTimingLoop(string folder, float seconds)
        {
            active=true;
            int oldTarget=Application.targetFrameRate, oldSync=QualitySettings.vSyncCount;
            var wait=new WaitForEndOfFrame();
            try
            {
                QualitySettings.vSyncCount=0;
                Application.targetFrameRate=150;
                ClimbStore.Use(ProgressFile(folder));
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                yield return new WaitForSecondsRealtime(.5f);
                double worst=0, sum=0, firstWorst=0;
                int n=0, slow=0;
                var watch=System.Diagnostics.Stopwatch.StartNew();
                float start=Time.realtimeSinceStartup;
                // Hovering and a wear and take off on the way, so the flights are in the count.
                bool flew=false;
                while (Time.realtimeSinceStartup-start<seconds)
                {
                    yield return wait;
                    double ms=watch.Elapsed.TotalMilliseconds;
                    watch.Restart();
                    if (n>0) { worst=Math.Max(worst,ms); sum+=ms; if (ms>25) slow++; }
                    if (Time.realtimeSinceStartup-start<3) firstWorst=Math.Max(firstWorst,ms);
                    n++;
                    if (!flew && Time.realtimeSinceStartup-start>6) { flew=true; room.Toggle(room.Wearing[1]); }
                    if (flew && Time.realtimeSinceStartup-start>9 && room.Wearing.Count<3) room.Toggle(MaskClimb.Fire);
                }
                Status=$"Room timing: {n} frames, mean {sum/Math.Max(1,n-1):0.00} ms, worst {worst:0.0} ms (first 3 s worst {firstWorst:0.0}), over 25 ms {slow}";
            }
            finally
            {
                active=false;
                Application.targetFrameRate=oldTarget;
                QualitySettings.vSyncCount=oldSync;
                if (GameRoot.I.Screen is MaskClimbRoom) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
            }
        }

        /// <summary>
        /// Every monster a climb can draw, standing in two lines-ups (pools, chargers, the mid boss and the boss), for a
        /// size and readability check on the dark stage. Stills `lineup{tier}_a/b.jpg`.
        /// </summary>
        public static string Lineup(string folder, int tier)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(LineupLoop(folder,tier));
            return Status;
        }

        static IEnumerator LineupLoop(string folder, int tier)
        {
            active=true;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                int[][] all = tier==1 ? new[] { new[] {1,2,3,4,10}, new[] {5,6,7,8,9} }
                    : tier==2 ? new[] { new[] {11,12,13,14,15}, new[] {16,17,18,19,20} }
                    : new[] { new[] {21,22,23,24,25}, new[] {26,27,28,29,30} };
                for (int part=0;part<2;part++)
                {
                    var run=new MaskClimb(7,new ClimbSetup { Tier=tier, Worn=new[] {3,4,5} });
                    run.Pack.Clear();
                    float x=470;
                    for (int i=0;i<5;i++)
                    {
                        int src=all[part][i];
                        bool boss=src%10==0, elite=src==15 || src==25;
                        run.Pack.Add(new MaskClimb.Foe { Id=i, Source=src, Boss=boss, Elite=elite, X=x, Full=100, Hp=100,
                            Speed=150, Mass=boss ? 2.4f : elite ? 1.9f : 1 });
                        // The first line-up also shows a monster's states standing still: 6 thorns, chilled, frozen.
                        var f=run.Pack[run.Pack.Count-1];
                        if (part==0 && i==0) f.Thorns=MaskClimb.ThornCap;
                        if (part==0 && i==1) f.Chill=30;
                        if (part==0 && i==2) f.Stun=30;
                        x+=boss ? 250 : 200;
                    }
                    GameRoot.I.Go(new MaskClimbScreen(run),0);
                    yield return new WaitForSecondsRealtime(1.2f);
                    File.WriteAllBytes(Path.Combine(folder,$"lineup{tier}_{(part==0 ? "a" : "b")}.jpg"),Grab(rt,buffer));
                }
                Status=$"Lineup {tier} saved";
            }
            finally
            {
                active=false;
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>Switch a climb screen to view 0-4 (side, all around, upward, road, from above), as F1-F4 and F7 do.</summary>
        static void SetView(MaskClimbScreen s, int view)
        {
            if (view>=0) typeof(MaskClimbScreen).GetMethod("SetView")?.Invoke(s,new object[] { view });
        }

        /// <summary>
        /// Stills of one seeded climb in one view, at a fixed 60 fps with the effects' random seeded too, so two runs of
        /// the same view match frame for frame: `{name}_f{n}.jpg` at each frame in `at`, `{name}_crowd.jpg` (4+ monsters
        /// on screen mid-fight) and `{name}_charge.jpg` (a charger running in, its cue up). Stops after the last still.
        /// `switchAt`/`switchTo`: change the view mid-fight at those frames (0-3 directly, 10-13 by pressing F1-F4, 20-23
        /// by clicking the corner button), with a still `{name}_s{frame}.jpg` a few frames after each; `crowd`/`charge`
        /// off keeps a run going to the last frame in `at`.
        /// </summary>
        public static string Stills(string folder, string name, int view, int seed, int[] at, int tier = 1, int[] worn = null,
            int[] switchAt = null, int[] switchTo = null, bool events = true, int paper = -1)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            if (paper >= 0) MaskClimbScreen.PaperLook = paper == 1;
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(StillsLoop(folder,name,view,seed,at ?? new int[0],tier,worn ?? new[] { 0,1,2 },
                switchAt ?? new int[0],switchTo ?? new int[0],events));
            return Status;
        }

        static void Switch(MaskClimbScreen s, int to)
        {
            // 40: F5, 41: a click on the Paper button (the paper look on and off), 42: the zooming camera on and off (F6).
            if (to==40) { KeysAudit.Press("F5"); return; }
            if (to==42) { s.SetZoomCam(!MaskClimbScreen.ZoomCam); return; }
            if (to==41)
            {
                var p=s.Root.Q("climb-paper");
                if (p==null) { Debug.LogError("No paper button"); return; }
                var down=new Event { type=EventType.MouseDown, button=0, mousePosition=p.worldBound.center };
                using (var ev=PointerDownEvent.GetPooled(down)) { ev.target=p; p.SendEvent(ev); }
                return;
            }
            if (to>=20)
            {
                var b=s.Root.Q("climb-view-"+(to-20));
                if (b==null) { Debug.LogError("No view button "+(to-20)); return; }
                var press=new Event { type=EventType.MouseDown, button=0, mousePosition=b.worldBound.center };
                using (var ev=PointerDownEvent.GetPooled(press)) { ev.target=b; b.SendEvent(ev); }
            }
            else if (to>=10) KeysAudit.Press("F"+(to-9));
            else SetView(s,to);
        }

        /// <summary>The next `Stills` of a climb begin on this floor of it (0: at its start), as a cheat start does, with everything if `FromAll`.</summary>
        public static int FromFloor;
        public static bool FromAll;
        /// <summary>The pointer rests on this block of the row for the next `Stills` (-1: nowhere).</summary>
        public static int HoverSlot = -1;

        static IEnumerator StillsLoop(string folder, string name, int view, int seed, int[] at, int tier, int[] worn,
            int[] switchAt, int[] switchTo, bool events)
        {
            var shots=new System.Collections.Generic.List<int>();
            foreach (int n in switchAt) shots.Add(n+4);
            if (Array.Exists(switchTo,v => (v>=10 && v<20) || v==40)) KeysAudit.BeginInput();
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            var wait=new WaitForEndOfFrame();
            var taken=new System.Collections.Generic.List<string>();
            string file=ProgressFile(folder);
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                p.Open=Mathf.Max(p.Open,tier);
                foreach (int k in worn) if (!p.Owns(k)) p.Owned.Add(k);
                Time.captureFramerate=60;
                UnityEngine.Random.InitState(seed);
                var setup=new ClimbSetup { Tier=tier, Worn=worn };
                GameRoot.I.Go(new MaskClimbScreen(FromFloor>0 ? MaskClimb.CheatStart(new ClimbSetup { Tier=1, Worn=worn, Run=true },tier,FromFloor,FromAll,seed) :
                    new MaskClimb(seed,setup)),0);
                MaskClimbScreen s=null;
                int frame=0, last=0;
                foreach (int n in at) last=Mathf.Max(last,n);
                bool crowd=!events, charge=!events, hitTaken=!events, floorTaken=!events, floor3Taken=!events, aimTaken=!events;
                bool threeTaken=false, windTaken=false, reachTaken=false, farTaken=false, middleTaken=false;
                int reachWait=-1, middleWait=-1, middleHad=0;
                float next=0, since=0, floorSince=0;
                int hits=-1, hitWait=-1, lastFloor=1;
                for (int tick=0;tick<60*300;tick++)
                {
                    yield return wait;
                    if (!(GameRoot.I.Screen is MaskClimbScreen now)) continue;
                    if (now!=s) { s=now; UnityEngine.Random.InitState(seed); SetView(s,view); frame=0; }
                    frame++;
                    var c=s.Run;
                    if (HoverSlot>=0) typeof(MaskClimbScreen).GetField("hover",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(s,HoverSlot<c.Row.Count ? HoverSlot : -1);
                    since+=Time.deltaTime;
                    Status=$"{name}: frame {frame} floor {c.Floor} wave {c.Wave} {c.State}, stills {string.Join(",",taken)}";
                    string save=null;
                    if (Array.IndexOf(at,frame)>=0) save="f"+frame;
                    int sw=Array.IndexOf(switchAt,frame);
                    if (sw>=0 && sw<switchTo.Length) Switch(s,switchTo[sw]);
                    if (save==null && shots.Contains(frame)) save="s"+frame+"_v"+s.ViewIndex;
                    bool fight=c.State==MaskClimb.Phase.Fighting;
                    int shown=0;
                    foreach (var e in c.Pack) if (e.Visible) shown++;
                    var lead=c.Attacker;
                    if (save==null && !crowd && fight && shown>=4 && since>3 && c.Shots.Count>0) { crowd=true; save="crowd"; }
                    // A mask marked and about to be hit: the leader at the front, most of its wind-up gone.
                    if (save==null && !aimTaken && fight && since>3 && lead!=null && lead.Visible && !lead.Rushing && !lead.Airborne &&
                        lead.Target>=0 && lead.SwingProgress>.6f*MaskClimb.Windup && lead.SwingProgress<.85f*MaskClimb.Windup)
                    { aimTaken=true; save="aim"; }
                    if (save==null && !charge && fight && lead!=null && lead.Rushing && !lead.Aimed && lead.Enter<=0 &&
                        c.Break<=0 && lead.Stride>.3f && lead.Stride<.6f) { charge=true; save="charge"; }
                    // The charge mark mid wind-up, and in reach (2026-12-21: the mark explains itself).
                    if (save==null && !windTaken && fight && c.Break<=0)
                        foreach (var e in c.Pack)
                            if (e.Hp>0 && e.Rushing && !e.Aimed && !e.InReach && e.Winding>MaskClimb.Windup*.55f) { windTaken=true; save="windup"; break; }
                    if (save==null && !reachTaken && fight && c.Break<=0)
                        foreach (var e in c.Pack)
                            if (e.Hp>0 && e.Rushing && !e.Aimed && e.InReach) { reachTaken=true; reachWait=8; break; }
                    // A few frames into the reach, so the light has run on into the ring.
                    if (save==null && reachWait>=0 && reachWait--==0) save="reach";
                    // A charge winding up at a mask that is not the nearest on its side (its line runs on past the nearer ones).
                    if (save==null && !farTaken && fight && c.Break<=0)
                        foreach (var e in c.Pack)
                        {
                            if (e.Hp<=0 || !e.Rushing || e.Aimed || e.InReach || e.Winding<=MaskClimb.Windup*.55f || e.Target<0) continue;
                            int near=MaskClimb.MetFirst(c.RoadOf(e)), slot=-1;
                            for (int k=0;k<3;k++) if (c.Worn[k]==e.Target) slot=k;
                            if (slot>=0 && slot!=near) { farTaken=true; save="far"; break; }
                        }
                    // Climb 3's far road landing a blow on the middle mask, its number still up: the rule of that stage.
                    if (!middleTaken && middleWait<0 && fight && c.Roads>2)
                        foreach (var e in c.Pack)
                            if (e.Hp>0 && !e.Small && !e.Rushing && c.RoadOf(e)==2 && e.Winding>0 && c.LandsIn(e)<.05f)
                            { middleWait=9; middleHad=c.Masks[c.Worn[1]]; break; }
                    if (save==null && middleWait>=0 && middleWait--==0 && c.Masks[c.Worn[1]]<middleHad) { middleTaken=true; save="middle"; }
                    // Three standing at their places on one side, two of them winding up (2026-12-21: told apart).
                    if (save==null && !threeTaken && fight && since>3)
                    {
                        int[] at3=new int[MaskClimb.MostRoads], wind=new int[MaskClimb.MostRoads];
                        foreach (var e in c.Pack)
                        {
                            if (e.Hp<=0 || e.Place<0 || e.Rushing || e.X>MaskClimb.Front+e.Place*MaskClimb.PlaceGap+1) continue;
                            int g=c.RoadOf(e);
                            at3[g]++;
                            if (e.Winding>.3f) wind[g]++;
                        }
                        for (int g=0;g<at3.Length;g++) if (at3[g]>=3 && wind[g]>=2) { threeTaken=true; save="three"; }
                    }
                    // A hit a few frames on (its splash and ink in the air), and the next floor just begun.
                    int nowHits=s.Seen[(int)MaskClimb.Effect.Hit];
                    if (!hitTaken && hitWait<0 && since>4 && hits>=0 && nowHits>hits) hitWait=3;
                    hits=nowHits;
                    if (save==null && hitWait>=0 && hitWait--==0) { hitTaken=true; save="hit"; }
                    if (c.Floor!=lastFloor) { lastFloor=c.Floor; floorSince=0; }
                    floorSince+=Time.deltaTime;
                    if (save==null && !floorTaken && c.Floor==2 && fight && floorSince>.35f) { floorTaken=true; save="floor2"; }
                    // Climb 1's floor 3 is another room (the fen): the paper's fresh sheet over a rebuilt stage.
                    if (save==null && !floor3Taken && c.Floor==3 && fight && floorSince>.35f) { floor3Taken=true; save="floor3"; }
                    if (save!=null) { File.WriteAllBytes(Path.Combine(folder,$"{name}_{save}.jpg"),Grab(rt,buffer)); taken.Add(save); }
                    if (frame>=last && crowd && charge && hitTaken && floorTaken && floor3Taken && aimTaken) break;
                    if (c.State==MaskClimb.Phase.Choosing) { if (s.Cards) s.Choose(c.Worn[c.Floor%3]); }
                    else if (c.State==MaskClimb.Phase.Won || c.State==MaskClimb.Phase.Lost) break;
                    else if (since>.9f) Bot(s,c,ref next);
                }
                Status=$"{name}: stills {string.Join(",",taken)}";
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                // Off the climb before the real progress file is back: a climb left running would lose onto it.
                GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (Array.Exists(switchTo,v => (v>=10 && v<20) || v==40)) KeysAudit.EndInput();
            }
        }

        /// <summary>
        /// The row answering a charge (2026-12-21), on a test progress file, one seeded climb in one view played by the bot:
        /// `{name}_windup.jpg` (a charge winding up with a group in the row that turns it), `{name}_reach.jpg` (8 frames into
        /// its reach) and `{name}_turned.jpg` (3 frames after the bot's group turns a charge). From each turn on, for 12
        /// frames, it counts the frames NOW!, the mark or the row's colour still show for the turned one: the result is in
        /// Status ("linger now/mark/row": the last frame after the click each still showed, -1 = gone by the first frame after it). Stops
        /// after the turned still, or at the end of floor 1.
        /// </summary>
        public static string ChargeRow(string folder, string name, int view, int seed, int paper = -1)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            if (paper >= 0) MaskClimbScreen.PaperLook = paper == 1;
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(ChargeRowLoop(folder,name,view,seed));
            return Status = name+": started";
        }

        static IEnumerator ChargeRowLoop(string folder, string name, int view, int seed)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            var wait=new WaitForEndOfFrame();
            var taken=new System.Collections.Generic.List<string>();
            var lingers=new System.Collections.Generic.List<string>();
            string file=ProgressFile(folder);
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                p.Open=Mathf.Max(p.Open,1);
                foreach (int k in new[] { 0,1,2 }) if (!p.Owns(k)) p.Owned.Add(k);
                Time.captureFramerate=60;
                UnityEngine.Random.InitState(seed);
                var fresh=new MaskClimbScreen(new MaskClimb(seed,new ClimbSetup { Tier=1, Worn=new[] { 0,1,2 } }));
                GameRoot.I.Go(fresh,0);
                MaskClimbScreen s=null;
                bool windTaken=false, reachTaken=false, turnTaken=false;
                int reachWait=-1, turnFrame=-1, frame=0;
                MaskClimb.Foe turned=null;
                int lastNow=-1, lastMark=-1, lastRow=-1;
                float next=0, since=0;
                for (int tick=0;tick<60*120;tick++)
                {
                    yield return wait;
                    // Only this run's own climb (a screen left from an earlier run may still be up for a frame).
                    if (!(GameRoot.I.Screen is MaskClimbScreen now) || now!=fresh) continue;
                    if (now!=s) { s=now; UnityEngine.Random.InitState(seed); SetView(s,view); frame=0; }
                    frame++;
                    var c=s.Run;
                    since+=Time.deltaTime;
                    bool fight=c.State==MaskClimb.Phase.Fighting;
                    string save=null;
                    var rush=c.Charger;
                    var seen=s.ChargeSeen(rush);
                    // The row in its charge colour (state 1: ink) with a group in it that turns the charge.
                    if (!windTaken && fight && rush!=null && seen.row==1 && rush.Winding>MaskClimb.Windup*.55f)
                    {
                        int need=rush.Boss && c.Move==MaskClimb.BossMove.Charge ? 3 : 2;
                        for (int k=0;k<c.Row.Count;k+=c.Span(k)) if (c.Span(k)>=need && c.Row[k].Ice<=0) { windTaken=true; save="windup"; break; }
                    }
                    if (!reachTaken && fight && rush!=null && rush.InReach) { reachTaken=true; reachWait=8; }
                    if (save==null && reachWait>=0 && reachWait--==0) save="reach";
                    // A turn: the charger the row answers has its group's shot on the way.
                    if (turned==null && rush!=null && rush.Aimed && rush.Rushing && rush.Hp>0) { turned=rush; turnFrame=frame; lastNow=lastMark=lastRow=-1; }
                    if (turned!=null)
                    {
                        int d=frame-turnFrame;
                        var t=s.ChargeSeen(turned);
                        if (t.now) lastNow=d;
                        if (t.mark>0) lastMark=d;
                        if (t.row>0 && c.Charger==turned) lastRow=d;
                        if (save==null && !turnTaken && d==3) { turnTaken=true; save="turned"; }
                        if (d>=12)
                        {
                            lingers.Add($"now {lastNow} mark {lastMark} row {lastRow}");
                            turned=null;
                        }
                    }
                    if (save!=null) { File.WriteAllBytes(Path.Combine(folder,$"{name}_{save}.jpg"),Grab(rt,buffer)); taken.Add(save); }
                    Status=$"{name}: frame {frame}, stills {string.Join(",",taken)}, linger (frames after the click) {string.Join("; ",lingers)}";
                    if (windTaken && reachTaken && turnTaken && turned==null) break;
                    if (c.State==MaskClimb.Phase.Choosing) { if (s.Cards) s.Choose(c.Worn[c.Floor%3]); }
                    else if (c.State==MaskClimb.Phase.Won || c.State==MaskClimb.Phase.Lost) break;
                    else if (since>.9f) Bot(s,c,ref next);
                }
                Status=$"{name}: done, stills {string.Join(",",taken)}, linger (frames after the click) {string.Join("; ",lingers)}";
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                // Off the climb before the real progress file is back: a climb left running would lose onto it.
                GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>
        /// Settings and pause, on a test progress file: the title's Settings opened and the volume moved
        /// (`settings.jpg`); climb 1 played by the bot to wave 2 (letters counted every frame against the boot warm-up,
        /// and the labels' font assets checked to be the warmed ones); paused, two pictures 30 frames apart compared;
        /// Settings from the pause; the pause screen (`pause.jpg`); Give up asked and confirmed, the room reached with the
        /// loss's ink on the file. The volume and the settings keys are put back. Leaves on the title.
        /// </summary>
        public static string Settings(string folder)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(SettingsLoop(folder));
            return Status = "Settings: started";
        }

        static IEnumerator SettingsLoop(string folder)
        {
            active=true;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            int oldVolume=ClimbSettings.Volume;
            bool hadVolume=PlayerPrefs.HasKey("climb.volume");
            string note="";
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var title=new MaskClimbTitle();
                GameRoot.I.Go(title,0);
                yield return Until(() => title.Settled,1200);
                yield return Frames(30);
                title.Settings();
                yield return Frames(3);
                title.SettingsPanel.DragVolume(60);
                yield return Frames(3);
                note+=$"title settings: volume {ClimbSettings.Volume}% listener {AudioListener.volume:0.00}; ";
                File.WriteAllBytes(Path.Combine(folder,"settings.jpg"),Grab(rt,buffer));
                title.SettingsPanel.Close();
                note+=$"closed {title.SettingsPanel==null}; ";

                var setup=ClimbStore.Progress.Setup(1,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead });
                var s=new MaskClimbScreen(new MaskClimb(7,setup));
                GameRoot.I.Go(s,0);
                yield return Frames(40);
                int letters0=Fonts.LetterCount(), last=letters0, grew=0;
                float next=0;
                var c=s.Run;
                for (int i=0;i<60*40 && c.Wave<2 && c.State!=MaskClimb.Phase.Lost;i++)
                {
                    BotStep(s,c,ref next);
                    yield return null;
                    int now=Fonts.LetterCount();
                    if (now!=last) { grew++; note+=$"letters +{now-last} at wave {c.Wave} t {c.Time:0.0}; "; last=now; }
                }
                // The wave 2 banner's frames.
                yield return Frames(30);
                int now2=Fonts.LetterCount();
                note+=$"fight to wave {c.Wave} floor {c.Floor}: letters {letters0}->{now2} (frames that added some: {grew}); ";
                var stampLabel=s.Root.Query<Label>().ToList().Find(l => l.text==s.StampNow && s.StampNow.Length>0);
                var anyLabel=s.Root.Query<Label>().First();
                var a1=stampLabel!=null ? Fonts.AssetOf(stampLabel) : null;
                var a2=anyLabel!=null ? Fonts.AssetOf(anyLabel) : null;
                note+=$"stamp asset warmed {(a1==null ? "n/a" : Fonts.Warmed.Contains(a1).ToString())}, a label's asset warmed {(a2==null ? "n/a" : Fonts.Warmed.Contains(a2).ToString())}; ";

                int inkBefore=ClimbStore.Progress.Ink, pays=ClimbStore.LossInk(c);
                s.Pause();
                yield return Frames(10);
                var shotA=Grab(rt,buffer);
                var pixA=buffer.GetPixels32();
                float time0=c.Time;
                yield return Frames(30);
                Grab(rt,buffer);
                var pixB=buffer.GetPixels32();
                int differ=0;
                for (int i=0;i<pixA.Length;i++)
                    if (Mathf.Abs(pixA[i].r-pixB[i].r)+Mathf.Abs(pixA[i].g-pixB[i].g)+Mathf.Abs(pixA[i].b-pixB[i].b)>24) differ++;
                note+=$"paused {s.Paused}: rules time {time0:0.000}->{c.Time:0.000}, pixels changed in 30 frames {differ}; ";
                File.WriteAllBytes(Path.Combine(folder,"pause.jpg"),shotA);
                s.OpenSettings();
                yield return Frames(3);
                File.WriteAllBytes(Path.Combine(folder,"pause_settings.jpg"),Grab(rt,buffer));
                note+=$"settings from pause {s.SettingsPanel!=null}; ";
                s.SettingsPanel.Close();
                s.AskGiveUp();
                yield return Frames(3);
                File.WriteAllBytes(Path.Combine(folder,"give_up.jpg"),Grab(rt,buffer));
                s.GiveUp();
                yield return Until(() => GameRoot.I.Screen is MaskClimbRoom,300);
                yield return Frames(60);
                note+=$"gave up: room {GameRoot.I.Screen is MaskClimbRoom}, ink {inkBefore}->{ClimbStore.Progress.Ink} (a loss pays {pays}), state {c.State}";
                File.WriteAllBytes(Path.Combine(folder,"room_after.jpg"),Grab(rt,buffer));
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Settings: "+note;
            }
            finally
            {
                active=false;
                ClimbSettings.SetVolume(oldVolume);
                if (!hadVolume) PlayerPrefs.DeleteKey("climb.volume");
                PlayerPrefs.Save();
                ClimbStore.Use(null);
                if (File.Exists(file)) File.Delete(file);
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (!Status.StartsWith("Settings: ") || Status=="Settings: started") Status="Settings stopped: "+note;
            }
        }

        static void BotStep(MaskClimbScreen s, MaskClimb c, ref float next) => Bot(s,c,ref next);

        static bool ResultUp(MaskClimbScreen s) =>
            typeof(MaskClimbScreen).GetField("overlay",BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(s)!=null;

        // The driver's play from Loop: open with the Fire mask, turn charges with a group, block a windup in the
        // window, otherwise play the best group about every half second.
        // --- The first minutes (2026-12-20) ---

        /// <summary>
        /// A new player's first minutes on a test progress file (`fresh` deletes it first; else the same file again): the
        /// room before any climb, then climb 1 built the way the room builds it (ClimbStore decides the gentle floor), the
        /// bot through floors 1 and 2 (it waits `idle` seconds first, doing nothing), the cards picked, then the room after
        /// it. Logs every cue as it comes up and each thing as it is learned. With `pictures`: cue_click, cue_defend and
        /// room_first (1920x1080) in `folder`. `stopAfter` > 0 ends the climb that many seconds in (the idle check).
        /// </summary>
        public static string FirstMinutes(string folder, bool fresh = true, float idle = 0, bool pictures = false, float stopAfter = 0)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(FirstLoop(folder, fresh, idle, pictures, stopAfter));
            return Status;
        }

        static IEnumerator FirstLoop(string folder, bool fresh, float idle, bool pictures, float stopAfter)
        {
            active=true;
            Status="First minutes: running";
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=Path.Combine(folder,"first-minutes-progress.json");
            var log=new System.Text.StringBuilder();
            void Save(string n) { if (pictures) File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer)); }
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            try
            {
                Time.captureFramerate=60;
                if (fresh && File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                yield return Until(() => room.Settled,1200);
                yield return Frames(60);
                log.Append($"room before: cue '{room.CueNow}'; ");
                var setup=ClimbStore.Lessoned(ClimbStore.Progress.Setup(1,new[] { MaskClimb.Bow, MaskClimb.Fire, MaskClimb.Dead }));
                var screen=new MaskClimbScreen(new MaskClimb(20261220,setup));
                GameRoot.I.Go(screen,0);
                yield return Frames(30);
                var c=screen.Run;
                log.Append($"climb: gentle {c.Lesson}, state {c.State}, monsters {c.Pack.Count}; ");
                float clock=0, next=0, slowUntil=-1;
                int shownLog=0;
                bool clickPic=false, idleNoted=false;
                for (int tick=0;tick<60*360;tick++)
                {
                    yield return new WaitForEndOfFrame();
                    if (GameRoot.I.Screen!=screen) { log.Append("screen changed; "); break; }
                    clock+=Time.deltaTime;
                    MaskClimbScreen.DriveSlow=clock<slowUntil;
                    // Pictures on the frame a cue is first fully up.
                    for (;shownLog<screen.CueLog.Count;shownLog++)
                    {
                        string e=screen.CueLog[shownLog];
                        if (!clickPic && e.StartsWith("cue Click")) { clickPic=true; Save("cue_click"); }
                    }
                    if (idle>0 && !idleNoted && clock>=idle)
                    {
                        idleNoted=true;
                        log.Append($"after {idle:0}s idle: state {c.State}, health {c.Health}/{MaskClimb.MaxHealth}, wave {c.Wave}, monsters {c.Pack.Count}, front x {(c.Pack.Count>0 ? c.Pack[0].X : 0):0}, cue '{screen.CueNow}'; ");
                    }
                    if (stopAfter>0 && clock>=stopAfter) break;
                    if (c.State==MaskClimb.Phase.Won || c.State==MaskClimb.Phase.Lost) { log.Append($"climb ended {c.State} on floor {c.Floor}; "); break; }
                    if (c.State==MaskClimb.Phase.Choosing)
                    {
                        if (screen.Cards) { yield return Frames(20); screen.Choose(c.Worn[c.Floor%3]); }
                        continue;
                    }
                    if (c.Floor>=3) break;
                    if (clock<idle) continue;
                    // A learner: a cue is waited for until it is fully up, then he does what it shows. Until a thing is
                    // learned he never does it by himself (no joined piece, no best size piece).
                    string want=screen.CueNow;
                    bool Up(string n) => screen.CueLog.Exists(e => e.StartsWith("cue "+n));
                    if (want!="")
                    {
                        if (!Up(want)) continue;
                        if (want=="Slow") { if (slowUntil<clock) slowUntil=clock+.8f; }
                        else if (screen.CuePiece>=0 && c.Time>=next) { screen.Play(screen.CuePiece); next=c.Time+.46f; }
                        continue;
                    }
                    bool joined=ClimbStore.Learned(ClimbLesson.Together), best=ClimbStore.Learned(ClimbLesson.BestSize);
                    Bot(screen,c,ref next,(k,n) =>
                        (n==1 || joined) && (best || c.Floor<2 || n<2 || n!=MaskClimb.BestOf[c.Row[k].Kind]));
                }
                MaskClimbScreen.DriveSlow=false;
                log.Append($"floor {c.Floor} wave {c.Wave} health {c.Health}; cues: {string.Join(" | ",screen.CueLog)}; ");
                if (stopAfter<=0)
                {
                    // Back in the room, with the ink the climb paid (the climb's Exit saves its marks).
                    if (c.State!=MaskClimb.Phase.Won && c.State!=MaskClimb.Phase.Lost) ClimbStore.GiveUp(c);
                    var after=new MaskClimbRoom();
                    GameRoot.I.Go(after,0);
                    yield return Until(() => after.Settled,1200);
                    yield return Frames(90);
                    log.Append($"room after: ink {after.Ink}, cue '{after.CueNow}'; ");
                    Save("room_first");
                    after.ShowCampCard();
                    yield return Frames(30);
                    log.Append($"camp open: cue '{after.CueNow}'; ");
                    Save("room_camp");
                    after.HeroStep(Math.Max(0,ClimbStore.Progress.Cheapest().Thing));
                    yield return Frames(30);
                    log.Append($"after a buy: cue '{after.CueNow}'; ");
                }
                string learned="";
                foreach (ClimbLesson l in Enum.GetValues(typeof(ClimbLesson))) if (ClimbStore.Learned(l)) learned+=l+",";
                Status="First minutes: "+log+"learned "+learned;
            }
            finally
            {
                active=false;
                MaskClimbScreen.DriveSlow=false;
                Time.captureFramerate=oldRate;
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        // --- A whole run (2026-12-22) ---

        /// <summary>A left press on a button, as his mouse would (every button of the climb answers the press).</summary>
        static void Tap(VisualElement on)
        {
            if (on==null) return;
            using (var e=PointerDownEvent.GetPooled(new Event { type=EventType.MouseDown, button=0, mousePosition=on.worldBound.center }))
            {
                e.target=on;
                on.SendEvent(e);
            }
        }

        static string NameUnder(VisualElement root, Vector2 at)
        {
            var e=root.panel.Pick(root.LocalToWorld(at));
            while (e!=null && string.IsNullOrEmpty(e.name)) e=e.parent;
            return e?.name ?? "nothing";
        }

        /// <summary>A left press and release at a point of the screen's design space; the panel finds what is under it.</summary>
        static void Press(VisualElement root, Vector2 at)
        {
            var where=root.LocalToWorld(at);
            using (var e=PointerDownEvent.GetPooled(new Event { type=EventType.MouseDown, button=0, mousePosition=where })) root.panel.visualTree.SendEvent(e);
            using (var e=PointerUpEvent.GetPooled(new Event { type=EventType.MouseUp, button=0, mousePosition=where })) root.panel.visualTree.SendEvent(e);
        }

        /// <summary>The town on a copy of `save` (null: a new file), step by step: "wait 60" (frames), "shot name", "show 12" (a
        /// card), "hide", "light 13" (buys what a place sells), "press 3" (the printer's card), "toll 1", "pick 1 0 1 2" (a
        /// climb and its masks), "over 5" (the pointer on a place), "row 1" (on a place of the row, -1 off), "wear 6" (wears or takes off a mask), "clicks" (real presses on every place and button into clicks.txt), "time 8" (real frame times into time.txt).</summary>
        public static string TownWalk(string folder, string save, string[] steps, int width = 1920, int height = 1080)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(TownWalkLoop(folder,save,steps,width,height));
            return Status;
        }

        static IEnumerator TownWalkLoop(string folder, string save, string[] steps, int width, int height)
        {
            active=true;
            Status="Town: running";
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(width,height,0);
            var buffer=new Texture2D(width,height,TextureFormat.RGB24,false);
            string file=Path.Combine(folder,"town-progress.json");
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                if (save!=null) File.Copy(save,file);
                ClimbStore.Use(file);
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                for (int i=0;i<900 && room.BrushedFor<0;i++) yield return new WaitForEndOfFrame();
                foreach (string step in steps)
                {
                    var word=step.Split(' ');
                    int N(int i) => int.Parse(word[i]);
                    switch (word[0])
                    {
                        case "wait": yield return Frames(N(1)); break;
                        case "settle": for (int i=0;i<900 && !room.Settled;i++) yield return new WaitForEndOfFrame(); break;
                        case "shot": yield return new WaitForEndOfFrame(); File.WriteAllBytes(Path.Combine(folder,word[1]+".jpg"),Grab(rt,buffer)); break;
                        case "show": room.Show(N(1)); break;
                        case "hide": room.Hide(); break;
                        case "light": if (!room.Light(N(1))) Debug.LogError("Town: could not light "+N(1)); break;
                        case "press": room.Press(N(1)); break;
                        case "toll": room.Toll(N(1)); break;
                        case "over": room.Over(N(1)); break;
                        case "row": room.RowUnder=N(1); break;
                        case "wear": room.Toggle(N(1)); break;
                        case "time":
                        {
                            // Real frame times for that many seconds, at a 150 cap.
                            int target=Application.targetFrameRate, sync=QualitySettings.vSyncCount;
                            Time.captureFramerate=0; QualitySettings.vSyncCount=0; Application.targetFrameRate=150;
                            var all=new System.Collections.Generic.List<double>();
                            for (int i=0;i<20;i++) yield return new WaitForEndOfFrame();
                            var watch=System.Diagnostics.Stopwatch.StartNew();
                            float from=Time.realtimeSinceStartup;
                            string slowOnes="";
                            while (Time.realtimeSinceStartup-from<N(1)) 
                            {
                                int gc=System.GC.CollectionCount(0);
                                yield return new WaitForEndOfFrame();
                                double now=watch.Elapsed.TotalMilliseconds;
                                if (now>16) slowOnes+=$" [{Time.realtimeSinceStartup-from:0.00}s {now:0}ms gc {System.GC.CollectionCount(0)-gc}]";
                                all.Add(now); watch.Restart();
                            }
                            Time.captureFramerate=60; QualitySettings.vSyncCount=sync; Application.targetFrameRate=target;
                            double sum=0; int over=0; foreach (var ms in all) { sum+=ms; if (ms>16) over++; }
                            all.Sort();
                            File.WriteAllText(Path.Combine(folder,"time.txt"),$"{all.Count} frames, mean {sum/all.Count:0.00} ms, 99 of 100 under {all[all.Count*99/100]:0.0}, worst {all[all.Count-1]:0.0}, over 16 ms {over}{slowOnes}, {Screen.width}x{Screen.height}, GC {System.GC.GetTotalMemory(false)/1048576} MB");
                            break;
                        }
                        case "pick": room.Pick(N(1),N(2),N(3),N(4)); break;
                        case "clicks":
                        {
                            // Real presses through the panel (nothing names their target): at every place's roof, middle and foot,
                            // what card opens; then what lies under the middle of each button. A miss starts with "!!".
                            var said=new System.Text.StringBuilder();
                            var root=room.Root;
                            int missed=0;
                            for (int place=0;place<TownHouse.Spots.Length;place++)
                            {
                                var spot=TownHouse.Spots[place];
                                float high=TownHouse.High(place);
                                var points=new[] { TownHouse.SignAt(place), spot.Feet-new Vector2(0,high*.75f), spot.Feet-new Vector2(0,high*.45f), spot.Feet-new Vector2(0,high*.12f) };
                                foreach (var at in points)
                                {
                                    room.Hide();
                                    yield return Frames(2);
                                    // A price tag buys on the spot; anywhere else on the place opens its card.
                                    string under=NameUnder(root,at);
                                    bool seen=ClimbStore.Progress.Seen(place), tag=under=="room-tag-"+place;
                                    int ink=ClimbStore.Progress.Ink;
                                    Press(root,at);
                                    yield return Frames(2);
                                    bool bought=ClimbStore.Progress.Ink<ink;
                                    bool good=tag ? bought || room.CardShown==place : !bought && room.CardShown==(seen ? place : -1);
                                    if (!good) missed++;
                                    said.AppendLine($"{(good ? "ok" : "!!")} {spot.Key} at {at.x:0},{at.y:0} {(seen ? "seen" : "dark")}: under it {under}, card {room.CardShown}{(bought ? $", bought for {ink-ClimbStore.Progress.Ink}" : "")}");
                                }
                                int own=0, all=0;
                                var others=new HashSet<string>();
                                for (int gx=0;gx<9;gx++) for (int gy=0;gy<9;gy++)
                                {
                                    var at=spot.Feet+new Vector2((gx/8f-.5f)*spot.Wide*.6f,-(.08f+gy/8f*.7f)*high);
                                    string found=NameUnder(root,at);
                                    all++;
                                    if (found=="room-stand-"+place) own++; else others.Add(found);
                                }
                                said.AppendLine($"   {own} of {all} points of it are its own{(others.Count>0 ? "; else "+string.Join(", ",others) : "")}");
                            }
                            room.Hide();
                            yield return Frames(2);
                            foreach (var e in root.Query<VisualElement>().Where(v => v.name!=null && v.pickingMode==PickingMode.Position && v.resolvedStyle.display!=DisplayStyle.None && System.Text.RegularExpressions.Regex.IsMatch(v.name,"^room-(title|climb|swap|worn|crown|door|along|depth|ink|open)")).ToList())
                            {
                                var under=root.panel.Pick(e.worldBound.center);
                                bool good=under==e || under!=null && e.Contains(under);
                                if (!good) missed++;
                                said.AppendLine($"{(good ? "ok" : "!!")} {e.name} {e.worldBound.width:0}x{e.worldBound.height:0}: {under?.name ?? "nothing"}");
                            }
                            File.WriteAllText(Path.Combine(folder,"clicks.txt"),$"missed {missed}\n{said}");
                            break;
                        }
                    }
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(5);
                Status="Town: done";
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                if (GameRoot.I!=null && !(GameRoot.I.Screen is MaskClimbTitle)) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (Status=="Town: running") Status="Town stopped";
            }
        }

        /// <summary>
        /// One still of every screen, on a test progress file or a copy of `save` (his progress, read only): the title; the
        /// masks room new, then with everything open and a leader, a mask's card, the upgrades; the first seconds of each
        /// climb's fight; the settings. Leaves on the title.
        /// </summary>
        public static string Stills(string folder, string save = null, int width = 1920, int height = 1080)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(StillsLoop(folder,save,width,height));
            return Status;
        }

        static IEnumerator StillsLoop(string folder, string save, int width, int height)
        {
            active=true;
            Status="Stills: running";
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(width,height,0);
            var buffer=new Texture2D(width,height,TextureFormat.RGB24,false);
            string file=Path.Combine(folder,"stills-progress.json");
            void Save(string n) => File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer));
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                if (save!=null) File.Copy(save,file);
                ClimbStore.Use(file);
                var title=new MaskClimbTitle();
                GameRoot.I.Go(title,0);
                yield return Until(() => title.Settled,900);
                yield return Frames(30);
                Save("title");
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                yield return Until(() => room.Settled,900);
                yield return Frames(30);
                Save("room_new");
                if (save==null) { room.OpenAll(); yield return Frames(20); }
                foreach (int k in room.Wearing) if (ClimbStore.Progress.CanLead(k)) { room.Crown(k); break; }
                yield return Frames(60);
                Save("room_open");
                room.Show(MaskClimb.Frost);
                yield return Frames(20);
                Save("room_card");
                room.Show(-2);
                yield return Frames(20);
                Save("room_upgrades");
                room.Hide();
                for (int tier=1;tier<=3;tier++)
                {
                    var worn=tier==1 ? new[] { 0,1,2 } : tier==2 ? new[] { 3,4,5 } : new[] { 6,7,9 };
                    var c=new MaskClimb(77,ClimbStore.Lessoned(new ClimbSetup { Tier=tier, Worn=worn, Run=true }));
                    var s=new MaskClimbScreen(c);
                    GameRoot.I.Go(s,0);
                    // Nobody plays the first seconds; then a planner, so the casts are in the pictures too.
                    for (int i=0;i<60*13 && (c.State==MaskClimb.Phase.Fighting || c.State==MaskClimb.Phase.Waiting);i++)
                    {
                        yield return new WaitForEndOfFrame();
                        if (i==200 || i>420 && i%60==20) Save($"fight_{tier}_{i}");
                        if ((c.State==MaskClimb.Phase.Waiting ? i==90 : i>400 && i%40==0) && s.TakesBlocks)
                        {
                            int slot=ClimbRunBot.NextCast(c,ClimbRunBot.Hand.Masher);
                            s.Play(slot<0 ? 0 : slot);
                        }
                    }
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(20);
                Status="Stills done";
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                if (GameRoot.I!=null && !(GameRoot.I.Screen is MaskClimbTitle)) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (Status=="Stills: running") Status="Stills stopped";
            }
        }

        /// <summary>
        /// A whole run as a new player starts it, on a test progress file (never his): climb 1 with its lessons, the cards,
        /// the doors, the bosses' spoils, on through climb 3 and the ending into the next lap, until it is lost or `acts`
        /// climbs are won; then the end panel. `hand` 0 mashes, 1 waits for good pieces, 2 plans. `help` over 1 makes every
        /// monster that much weaker (a sure way through every screen). `worn` "5,2,7": those masks instead, everything opened.
        /// `depth` begins that deep, `cards` "13,20" with those row cards in hand, `lead` that mask leading (one of the worn).
        /// Stills by name in `folder`. Leaves on the title.
        /// </summary>
        public static string FullRun(string folder, int hand = 1, int acts = 4, float help = 1, int seed = 77, int tier = 1, string worn = null, int depth = 1, string cards = null, int lead = -1, int print = -1, int toll = -1)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(FullRunLoop(folder, (ClimbRunBot.Hand)hand, acts, help, seed, tier, worn, depth, cards, lead, print, toll));
            return Status;
        }

        static IEnumerator FullRunLoop(string folder, ClimbRunBot.Hand hand, int acts, float help, int seed, int tier, string worn, int depth, string cards, int lead, int print, int toll)
        {
            active=true;
            Status="Full run: running";
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=Path.Combine(folder,"full-run-progress.json");
            var log=new System.Text.StringBuilder();
            var taken=new HashSet<string>();
            void Save(string n) { if (taken.Add(n)) File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer)); }
            var hover=typeof(MaskClimbScreen).GetField("hover",BindingFlags.NonPublic|BindingFlags.Instance);
            var press=typeof(MaskClimbScreen).GetMethod("PressMain",BindingFlags.NonPublic|BindingFlags.Instance);
            var rng=new System.Random(seed);
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                // `tier` over 1 begins at that climb (every climb opened on the test file), to see the late screens sooner.
                bool late=tier>1 || worn!=null || depth>1 || cards!=null || lead>=0 || print>=0 || toll>=0;
                if (late) ClimbStore.Progress.UnlockAll();
                // The printer's card and the bell's curse, as picked in the town.
                if (print>=0) { ClimbStore.Progress.Plates|=1<<print; ClimbStore.PickPrint(print); }
                if (toll>=0) ClimbStore.PickToll(toll);
                var three=worn!=null ? Array.ConvertAll(worn.Split(','),int.Parse) : new[] { 0,1,2 };
                var begin=ClimbStore.Lessoned(late ? ClimbStore.Progress.Setup(tier,three,depth,lead) : ClimbStore.LastSetup);
                if (cards!=null)
                {
                    begin.Kept=new ClimbKept { StartTier=tier, StartDepth=depth };
                    foreach (var one in cards.Split(',')) begin.Kept.Cards[int.Parse(one)]=1;
                }
                GameRoot.I.Go(new MaskClimbScreen(new MaskClimb(seed,begin)),0);
                yield return Frames(20);
                float next=0;
                int won=0, wait=0, chainFrames=0, hadCards=0, flown=0;
                var strongFrames=new int[RowCards.Count];
                MaskClimb.Foe turned=null, boss=null;
                int fell=0;
                MaskClimb known=null;
                var helped=new HashSet<MaskClimb.Foe>();
                for (int tick=0;tick<60*60*14;tick++)
                {
                    yield return new WaitForEndOfFrame();
                    if (!(GameRoot.I.Screen is MaskClimbScreen s)) { log.Append("left the climb; "); break; }
                    var c=s.Run;
                    if (c!=known) { known=c; boss=null; fell=0; next=0; wait=0; hadCards=c.CardsTaken; flown=0; log.Append($"climb {c.Tier} depth {c.Depth}, cards {c.CardsTaken}; "); }
                    if (tick%600==0) Status=$"Full run: climb {c.Tier} floor {c.Floor} wave {c.Wave} {c.State} health {c.Health}; "+log;
                    if (s.SpoilsShown)
                    {
                        if (++wait<40) continue;
                        Save("spoils_"+c.Tier);
                        wait=0;
                        s.Pick(rng.Next(c.Offer.Count));
                        continue;
                    }
                    if (c.State==MaskClimb.Phase.Won || c.State==MaskClimb.Phase.Lost)
                    {
                        if (!s.EndUp || ++wait<100) continue;
                        // A way to play earned: its page first, then let it lead.
                        var way=s.Root.Q("climb-new-way");
                        if (way!=null)
                        {
                            yield return Frames(90);
                            Save("new_way_"+c.Tier+"_"+tick);
                            Tap(way.Q("way-take"));
                            yield return Frames(30);
                            continue;
                        }
                        Save((c.State==MaskClimb.Phase.Won ? "won_" : "lost_")+c.Tier+(taken.Contains("won_"+c.Tier) ? "_ending" : ""));
                        if (c.State==MaskClimb.Phase.Lost || won>=acts) { log.Append($"{c.State} on climb {c.Tier} floor {c.Floor}, chain {c.RunChain}, felled {c.RunFelled}, {c.RunTime:0} s, casts {string.Join("/",c.Casts)}, broken {string.Join(" ",c.Breaks.ConvertAll(b => $"f{b.Floor}w{b.Wave} mask {b.Mask} by {b.Source}{(b.Charge ? " charge" : "")}"))}; "); break; }
                        wait=0;
                        press.Invoke(s,null);
                        if (!(GameRoot.I.Screen is MaskClimbScreen) || !s.SpoilsShown)
                        {
                            // The ending's button has no key: press it as he would.
                            yield return Frames(60);
                            var ending=s.Root.Q("climb-ending");
                            if (ending!=null) { Save("ending"); ClimbStore.SawEnding(); s.ClimbOn(); }
                        }
                        won++;
                        continue;
                    }
                    if (c.State==MaskClimb.Phase.Choosing)
                    {
                        // The climb's clock starts again on every floor.
                        next=0;
                        if (!s.Cards || ++wait<45) continue;
                        wait=0;
                        if (s.DoorsUp) { log.Append($"[f{c.Floor} health {c.Health} at {c.ClimbTime:0} s] "); Save("doors_"+c.Tier+"_"+c.Floor); s.Pick(rng.Next(2)); }
                        else
                        {
                            Save("cards_"+c.Tier+"_"+c.Floor);
                            if (c.CanRedeal) { s.DealAgain(); yield return Frames(20); Save("cards_again_"+c.Tier); }
                            int at=rng.Next(c.Offer.Count);
                            for (int i=0;i<c.Offer.Count;i++) if (c.Offer[i].IsRow && rng.Next(3)>0) at=i;
                            for (int i=0;i<3 && s.Cards && !s.DoorsUp && c.Offer[at].Taken;i++) at=(at+1)%c.Offer.Count;
                            s.Pick(at);
                        }
                        continue;
                    }
                    if (help>1) foreach (var e in c.Pack) if (helped.Add(e)) e.Hp=e.Full=Mathf.Max(1,Mathf.RoundToInt(e.Full/help));
                    if (c.Floor==1 && c.Tier==1 && s.CueNow=="Click" && c.Time>1.2f) Save("opening");
                    if (c.Chain>0) { if (++chainFrames==20) Save("chain_"+c.Chain); if (chainFrames<24) continue; }
                    else chainFrames=0;
                    // A card just taken: on its way to its name beside the row, and there.
                    if (c.CardsTaken>hadCards && c.State==MaskClimb.Phase.Fighting && ++flown>=8)
                    {
                        if (flown==8) Save("card_shown_"+c.Tier+"_"+c.Floor);
                        if (flown==28) Save("card_flies_"+c.Tier+"_"+c.Floor);
                        if (flown==54) { Save("card_lands_"+c.Tier+"_"+c.Floor); hadCards=c.CardsTaken; flown=0; }
                    }
                    if (c.BigSlot>=0 && s.CueNow=="Big") Save("big_cue");
                    if (c.Depth>1 && c.Floor==1 && c.Time>1.1f) Save("deep_open");
                    if ((c.Toll>=0 || c.Printed>=0) && c.Floor==1 && c.Wave<=2 && s.StampAge>.7f && s.StampAge<.8f) Save("town_stamp_"+c.Tier+"_"+c.Wave);
                    if (c.Depth>1 && c.Row.Count>=c.Room-1) { bool ice=false; foreach (var t in c.Row) ice|=t.Ice>0 && t.Ice<MaskClimb.IceMelting; if (ice) Save("deep_ice"); }
                    if (cards!=null && c.State==MaskClimb.Phase.Fighting)
                        for (int i=0;i<c.Row.Count;i+=c.Span(i)) if (c.StrongBy(i,c.Span(i)) is RowCard by) { if (++strongFrames[(int)by]==4) Save("strong_"+by); break; }
                    if (c.BossFoe!=null && c.BossFoe.Visible && c.BossFoe.X<700) Save("boss_"+c.Tier);
                    // The boss falls, and the crowd with it.
                    if (c.BossFoe!=null && c.BossFoe.Visible) { boss=c.BossFoe; fell=0; }
                    else if (boss!=null && boss.Hp<=0 && ++fell<=24)
                    {
                        if (fell==3 || fell==12 || fell==24) Save("boss_falls_"+c.Tier+(fell==3 ? "_a" : fell==12 ? "_b" : "_c"));
                        continue;
                    }
                    int near=0; foreach (var e in c.Pack) if (e.Visible && e.X<900) near++;
                    if (near>=3) Save($"fight_{c.Tier}_{c.Floor}_{c.Wave}");
                    // A charge at the masks: thrown back with a group most of the time, as a player who watches does.
                    var rush=c.Charger;
                    if (rush!=null && rush.Rushing && !rush.Aimed && rush.Winding>0 && rush.InReach && s.TakesBlocks && turned!=rush)
                    {
                        turned=rush;
                        int g=ClimbRunBot.NextCast(c,ClimbRunBot.Hand.Masher);
                        if (rng.Next(3)>0 && g>=0 && c.Span(g)>=c.SmashSize) { s.Play(g); next=c.Time+.6f; continue; }
                    }
                    if (c.Time<next || !s.TakesBlocks) continue;
                    if (c.Lead>=0)
                    {
                        // The leader's own marks, a few moments of each floor.
                        if (tick%240==0) Save($"lead_{c.Lead}_{c.Floor}_{c.Wave}_{tick/240}");
                        if (c.MovesLeft>0 && hand!=ClimbRunBot.Hand.Masher && ClimbRunBot.NextMove(c,out int from,out int to) && s.Shift(from,to))
                        {
                            for (int i=0;i<4;i++) yield return new WaitForEndOfFrame();
                            Save("lead_move");
                            next=c.Time+.45f;
                            continue;
                        }
                    }
                    int slot=ClimbRunBot.NextCast(c,hand);
                    if (slot<0) continue;
                    if (c.Row[slot].Big)
                    {
                        // The big block: pointed at, then its three moves.
                        string big="big_"+c.Tier+"_"+c.Floor;
                        hover.SetValue(s,slot);
                        for (int i=0;i<16;i++) yield return new WaitForEndOfFrame();
                        Save(big+"_a");
                        s.Play(s.Run.BigSlot);
                        for (int i=0;i<60;i++)
                        {
                            yield return new WaitForEndOfFrame();
                            if (i==12 || i==30 || i==48) Save(big+(i==12 ? "_b" : i==30 ? "_c" : "_d"));
                        }
                        next=c.Time+.4f;
                        continue;
                    }
                    if (c.HasChains && c.Bridges(slot,c.Span(slot)) && !taken.Contains("would"))
                    {
                        hover.SetValue(s,slot);
                        for (int i=0;i<12;i++) yield return new WaitForEndOfFrame();
                        Save("would");
                    }
                    // A gold piece: the other masks lean in while it is pointed at, then act one after the other.
                    int size=c.Span(slot), shots=0; foreach (var n in taken) if (n.StartsWith("team_")) shots++;
                    bool team=c.CallsTeam(c.Row[slot].Kind,size) && near>=1 && shots<12;
                    if (team)
                    {
                        hover.SetValue(s,slot);
                        for (int i=0;i<14;i++) yield return new WaitForEndOfFrame();
                        Save("team_"+shots+"a_aim");
                    }
                    int before=c.LinksCast;
                    s.Play(slot);
                    if (team) for (int i=0;i<34;i++)
                    {
                        yield return new WaitForEndOfFrame();
                        if (i==16 || i==26) Save("team_"+shots+(i==16 ? "b" : "c")+"_act");
                    }
                    if (c.LinksCast>before && !taken.Contains("link")) { for (int i=0;i<9;i++) yield return new WaitForEndOfFrame(); Save("link"); }
                    next=c.Time+.5f+(float)rng.NextDouble()*.2f;
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(20);
                Status="Full run: "+log+"pictures "+string.Join(",",taken);
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                if (GameRoot.I!=null && GameRoot.I.Screen is MaskClimbScreen) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (Status=="Full run: running") Status="Full run stopped: "+log;
            }
        }

        /// <summary>
        /// The lost panel in its states, on a test progress file: the first run ever lost on floor 2, the Thornheart with a
        /// sixth left, a run past the best one, and one short of it. The masks stand on their last health, so what reaches
        /// them first breaks them; nobody casts. `lost_<name>.jpg`, and `pause.jpg`; `only` takes one of them. Leaves on the
        /// title.
        /// </summary>
        public static string Losses(string folder, int seed = 11, string only = null)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(LossesLoop(folder,seed,only));
            return Status;
        }

        static IEnumerator LossesLoop(string folder, int seed, string only)
        {
            active=true;
            Status="Losses: running";
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            void Save(string n) => File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer));
            // Climb, floor, the floors ever cleared in each climb, the boss's health left in % (0: no boss waited for).
            var cases=new (string name,int tier,int floor,int[] far,int boss)[]
            {
                ("first",1,2,new[] { 0,0,0 },0), ("close",1,4,new[] { 3,0,0 },17), ("further",2,3,new[] { 4,1,0 },0), ("short",3,2,new[] { 4,4,2 },0),
            };
            try
            {
                Time.captureFramerate=60;
                foreach (var one in cases)
                {
                    if (only!=null && one.name!=only) continue;
                    if (File.Exists(file)) File.Delete(file);
                    ClimbStore.Use(file);
                    var p=ClimbStore.Progress;
                    if (one.tier>1) p.UnlockAll();
                    p.Far=one.far;
                    var setup=p.Setup(one.tier,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead },1);
                    setup.Run=true;
                    var c=new MaskClimb(seed,setup);
                    typeof(MaskClimb).GetProperty("Floor").SetValue(c,one.floor-1);
                    typeof(MaskClimb).GetMethod("BeginFloor",flags).Invoke(c,null);
                    // The run past the best one finds a row card on the way: a chain of six.
                    if (one.name=="further") typeof(MaskClimb).GetProperty("BestChain").SetValue(c,6);
                    var s=new MaskClimbScreen(c);
                    GameRoot.I.Go(s,0);
                    for (int i=0;i<60*75 && !s.EndUp && (one.name!="short" || c.State!=MaskClimb.Phase.Lost);i++)
                    {
                        yield return new WaitForEndOfFrame();
                        Status=$"Losses: {one.name} floor {c.Floor} wave {c.Wave} {c.State} health {c.Health}; {log}";
                        if (one.name=="further" && i==60)
                        {
                            s.Pause();
                            yield return Frames(20);
                            Save("pause");
                            s.Resume();
                        }
                        if (c.State==MaskClimb.Phase.Waiting) { s.Play(0); continue; }
                        if (c.State!=MaskClimb.Phase.Fighting) continue;
                        var b=c.BossFoe;
                        // The boss breaks them himself, with his charge.
                        bool ready=one.boss==0 || b!=null && b.InReach;
                        foreach (int k in c.Worn) if (!c.Broken(k)) c.Masks[k]=ready ? 1 : c.Full(k);
                        if (one.boss==0) continue;
                        if (b!=null) b.Hp=Mathf.Max(1,b.Full*one.boss/100);
                        foreach (var e in c.Pack) if (e!=b && e.Visible && e.Enter<=0) e.Hp=0;
                    }
                    // Several breakers side by side: a charger, a pack and a plain swing.
                    if (one.name=="short")
                    {
                        c.Breaks.Clear();
                        c.Breaks.Add(new MaskClimb.MaskBreak { Floor=one.floor, Wave=1, Mask=2, Source=22, Charge=true });
                        c.Breaks.Add(new MaskClimb.MaskBreak { Floor=one.floor, Wave=2, Mask=1, Source=106 });
                        c.Breaks.Add(new MaskClimb.MaskBreak { Floor=one.floor, Wave=2, Mask=0, Source=26 });
                    }
                    log.Append($"{one.name}: {c.State} floor {c.Floor}, broken by {string.Join(", ",c.Breaks.ConvertAll(x => $"{x.Source}{(x.Charge ? " charge" : "")}>{x.Mask}"))}; ");
                    // The panel in the middle of coming up, then whole.
                    for (int i=0;i<120 && !s.EndUp;i++) yield return new WaitForEndOfFrame();
                    yield return Frames(48);
                    if (one.name=="further") Save("lost_further_half");
                    yield return Frames(90);
                    Save("lost_"+one.name);
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(20);
                Status="Losses done: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                if (GameRoot.I!=null && !(GameRoot.I.Screen is MaskClimbTitle)) GameRoot.I.Go(new MaskClimbTitle(),0);
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (Status.StartsWith("Losses: ")) Status="Losses stopped: "+log;
            }
        }

        /// <summary>
        /// Armour and the card pool, on a test progress file: climb 1 at depth 2. The monsters in front of the first
        /// armoured one are cleared so it leads; `armoured.jpg` with its plates on; a Fire single on it (a bounce: no
        /// damage, no burn), then a Fire pair (a crack: damage and burn); the floor cleared; `cards_pool.jpg` with the
        /// cards up, and a card with a mask's own line taken. Leaves on the title.
        /// </summary>
        public static string Armour(string folder, int seed = 4)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(ArmourLoop(folder,seed));
            return Status;
        }

        static IEnumerator ArmourLoop(string folder, int seed)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            void Save(string n) => File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer));
            var cast=typeof(MaskClimb).GetMethod("CastNow",BindingFlags.NonPublic|BindingFlags.Instance);
            var start=typeof(MaskClimb).GetMethod("StartNow",BindingFlags.NonPublic|BindingFlags.Instance);
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                var fight=new MaskClimbScreen(new MaskClimb(seed,p.Setup(1,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead },2)));
                GameRoot.I.Go(fight,0);
                yield return Frames(30);
                var c=fight.Run;
                start.Invoke(c,null);
                MaskClimb.Foe armoured=null;
                int stage=0, wait=0, bounces=0, cracks=0, hpBefore=0;
                for (int i=0;i<60*90 && stage<4;i++)
                {
                    yield return new WaitForEndOfFrame();
                    Status=$"Armour: frame {i} stage {stage} floor {c.Floor} {c.State}";
                    if (c.State==MaskClimb.Phase.Lost || c.State==MaskClimb.Phase.Won) break;
                    if (armoured==null) foreach (var e in c.Pack) if (e.Armored) { armoured=e; break; }
                    if (armoured==null) continue;
                    // Clear the ones in front so the armoured one leads.
                    foreach (var e in c.Pack) if (e!=armoured && e.Visible && e.Id<armoured.Id) e.Hp=0;
                    var lead=c.Attacker;
                    bool grounded=lead==armoured && armoured.Visible && !armoured.Airborne && armoured.Height<=0 && armoured.Velocity<=0 && !armoured.Rushing;
                    if (stage==0 && grounded && armoured.X<900 && ++wait>20)
                    {
                        Save("armoured");
                        hpBefore=armoured.Hp;
                        cast.Invoke(c,new object[] { MaskClimb.Fire,1 });
                        stage=1; wait=0;
                    }
                    else if (stage==1 && fight.Seen[(int)MaskClimb.Effect.Bounce]>0)
                    {
                        if (wait++==4) Save("armoured_bounce");
                        if (wait<5) continue;
                        bounces=fight.Seen[(int)MaskClimb.Effect.Bounce];
                        log.Append($"single: bounces {bounces}, hp {armoured.Hp}/{hpBefore}, burn {armoured.Burn:0.0}, armoured {armoured.Armored}; ");
                        stage=2; wait=0;
                    }
                    else if (stage==2 && grounded && ++wait>10)
                    {
                        cast.Invoke(c,new object[] { MaskClimb.Fire,2 });
                        stage=3; wait=0;
                    }
                    else if (stage==3 && fight.Seen[(int)MaskClimb.Effect.Crack]>0)
                    {
                        if (wait++==3) Save("armour_crack");
                        if (wait<4) continue;
                        cracks=fight.Seen[(int)MaskClimb.Effect.Crack];
                        log.Append($"pair: cracks {cracks}, hp {armoured.Hp}/{hpBefore}, burn {armoured.Burn:0.0}, armoured {armoured.Armored}; ");
                        stage=4;
                    }
                }
                // The rest of floor 1 at once, then the cards.
                for (int i=0;i<60*60 && c.State!=MaskClimb.Phase.Choosing;i++)
                {
                    if (c.State==MaskClimb.Phase.Lost) break;
                    foreach (var e in c.Pack) if (e.Visible) e.Hp=0;
                    yield return new WaitForEndOfFrame();
                }
                for (int i=0;i<600 && !fight.Cards;i++) yield return new WaitForEndOfFrame();
                yield return Frames(40);
                string offer="";
                int line=-1;
                for (int i=0;i<c.Offer.Count;i++)
                {
                    var k=c.Offer[i];
                    offer+=(i>0 ? ", " : "")+ClimbBook.MaskNames[k.Kind]+(k.Line ? " line" : " Lv"+(c.Levels[k.Kind]+1));
                    if (k.Line && line<0) line=i;
                }
                Save("cards_pool");
                log.Append($"cards: {offer}; ");
                if (line>=0)
                {
                    int kind=c.Offer[line].Kind;
                    fight.Pick(line);
                    yield return Frames(30);
                    log.Append($"took {ClimbBook.MaskNames[kind]}'s line: has it {c.HasLine(kind)}, floor {c.Floor} {c.State}; ");
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Armour: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                ClimbStore.Use(null);
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>
        /// The glance pass (2026-12-21), on a test progress file: climb 1 at depth 2 in the all-around view with paper and
        /// the zooming camera. `wave.jpg` once four or more stand round the hero (nothing cast before); `status.jpg` with
        /// statuses set by hand on the monsters (burn and curses on the leader, chill and thorns on one, frozen on another)
        /// while the leader winds up at a mask; `cast.jpg` a few frames after a pair is cast at a leader on the hero's left
        /// (or either side after a wait); `bounce.jpg` a few frames after a single bounces off armour, if one does. The bot
        /// plays between. Leaves on the title.
        /// </summary>
        public static string Glance(string folder, int seed = 4)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(GlanceLoop(folder,seed));
            return Status;
        }

        static IEnumerator GlanceLoop(string folder, int seed)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            void Save(string n) { File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer)); log.Append(n+" "); }
            var start=typeof(MaskClimb).GetMethod("StartNow",BindingFlags.NonPublic|BindingFlags.Instance);
            bool paper=MaskClimbScreen.PaperLook, zoom=MaskClimbScreen.ZoomCam;
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                MaskClimbScreen.ZoomCam=true;
                UnityEngine.Random.InitState(seed);
                var fight=new MaskClimbScreen(new MaskClimb(seed,p.Setup(1,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead },2)));
                GameRoot.I.Go(fight,0);
                yield return Frames(20);
                SetView(fight,4);
                var c=fight.Run;
                start.Invoke(c,null);
                bool wave=false, status=false, cast=false, bounce=false;
                int statusWait=-1, castWait=-1, bounceWait=-1, bounces=0, sinceCast=0;
                float next=0;
                for (int i=0;i<60*120;i++)
                {
                    yield return new WaitForEndOfFrame();
                    Status=$"Glance: frame {i} floor {c.Floor} wave {c.Wave} {c.State}: {log}";
                    if (c.State==MaskClimb.Phase.Lost || c.State==MaskClimb.Phase.Won) break;
                    if (c.State==MaskClimb.Phase.Choosing) { if (fight.Cards) fight.Choose(c.Worn[c.Floor%3]); continue; }
                    int standing=0;
                    foreach (var e in c.Pack) if (e.Visible && e.Enter<=0 && e.Hp>0) standing++;
                    if (!wave)
                    {
                        if (standing>=4 || i>60*20) { wave=true; Save("wave"); log.Append($"({standing} standing) "); }
                        continue;
                    }
                    var lead=c.Attacker;
                    if (!status)
                    {
                        if (statusWait<0 && lead!=null && lead.Visible && !lead.Rushing && !lead.Airborne && lead.SwingProgress>.35f*MaskClimb.Windup)
                        {
                            int n=0;
                            foreach (var e in c.Pack)
                            {
                                if (!e.Visible || e.Hp<=0) continue;
                                if (n==0) { e.Burn=Mathf.Max(e.Burn,2); e.Cursed=true; e.Curses=Mathf.Max(e.Curses,2); }
                                else if (n==1) { e.Chill=Mathf.Max(e.Chill,3); e.Thorns=Mathf.Max(e.Thorns,4); }
                                else if (n==2) e.Stun=Mathf.Max(e.Stun,2);
                                if (++n>=3) break;
                            }
                            statusWait=3;
                        }
                        if (statusWait>=0 && statusWait--==0) { status=true; Save("status"); }
                        continue;
                    }
                    if (!cast)
                    {
                        sinceCast++;
                        if (castWait<0 && lead!=null && lead.Visible && (fight.AttackerSide<0 || sinceCast>60*30) && fight.TakesBlocks)
                        {
                            int pair=-1;
                            for (int k=0;k<c.Row.Count;k+=c.Span(k)) if (c.Span(k)>=2 && !c.Broken(c.Row[k].Kind)) { pair=k; break; }
                            if (pair<0) for (int k=0;k<c.Row.Count;k++) if (!c.Broken(c.Row[k].Kind)) { pair=k; break; }
                            if (pair>=0) { log.Append($"(side {fight.AttackerSide}, before {fight.HeroNow}) "); fight.Play(pair); castWait=4; }
                        }
                        if (castWait>=0)
                        {
                            // The hero's place and turn each frame of the cast, for the log.
                            log.Append($"[{fight.HeroNow}] ");
                            if (castWait--==0) { cast=true; Save("cast"); bounces=fight.Seen[(int)MaskClimb.Effect.Bounce]; castWait=-2; }
                            continue;
                        }
                        // The bot plays on while the leader stands on the right, so leaders change.
                        Bot(fight,c,ref next);
                        continue;
                    }
                    if (castWait<=-2 && castWait>-20) { log.Append($"[{fight.HeroNow}] "); castWait-=3; }
                    if (!bounce)
                    {
                        int seen=fight.Seen[(int)MaskClimb.Effect.Bounce];
                        if (bounceWait<0 && seen>bounces) bounceWait=4;
                        if (bounceWait>=0 && bounceWait--==0) { bounce=true; Save("bounce"); }
                        if (i>60*90) break;
                    }
                    else break;
                    Bot(fight,c,ref next);
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Glance: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                ClimbStore.Use(null);
                MaskClimbScreen.PaperLook=paper;
                MaskClimbScreen.ZoomCam=zoom;
                Object.Destroy(rt);
                Object.Destroy(buffer);
            }
        }

        /// <summary>
        /// The music (2026-12-21), on a test progress file, in real time (the audio clock is real): the title (room loop),
        /// Settings with the Music slider (`settings_music.jpg` in `folder`, 1920x1080) and both sliders moved, the room (the
        /// same voice, still running), climb 1 (its loop), the pause duck, floors cleared to the boss (the boss loop), the
        /// boss killed (the win stinger over the fading loop), the room again (the room loop back). Read from the audio
        /// sources. Also each new synth sound's level next to its neighbours (gated RMS, dB). Puts both volumes back.
        /// </summary>
        public static string Music(string folder)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(MusicLoop(folder));
            return Status = "Music: started";
        }

        static IEnumerator MusicLoop(string folder)
        {
            active=true;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            int oldVolume=ClimbSettings.Volume, oldMusic=ClimbSettings.Music;
            bool hadVolume=PlayerPrefs.HasKey("climb.volume"), hadMusic=PlayerPrefs.HasKey("climb.music");
            var log=new System.Text.StringBuilder();
            IEnumerator Wait(float s) { float end=Time.unscaledTime+s; while (Time.unscaledTime<end) yield return null; }
            void Note(string what) { log.Append(what+": "+ClimbMusic.Describe()+" | "); Status="Music: "+what; }
            try
            {
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                ClimbSettings.SetVolume(100);
                ClimbSettings.SetMusic(ClimbSettings.DefaultMusic);
                var title=new MaskClimbTitle();
                GameRoot.I.Go(title,0);
                // A Go asked during the start-up's own switch waits its turn: on until this title is the screen.
                for (int i=0;i<600 && (GameRoot.I.Screen!=title || title.Root==null);i++) yield return null;
                yield return Wait(3);
                Note("title");
                title.Settings();
                yield return Frames(4);
                File.WriteAllBytes(Path.Combine(folder,"settings_music.jpg"),Grab(rt,buffer));
                var voice=Array.Find(ClimbMusic.Sources,v => v.isPlaying && v.loop);
                float v0=voice!=null ? voice.volume : -1;
                title.SettingsPanel.DragVolume(30);
                yield return Frames(3);
                float v1=voice!=null ? voice.volume : -1, listener1=AudioListener.volume;
                title.SettingsPanel.DragVolume(100);
                title.SettingsPanel.DragMusic(80);
                yield return Frames(3);
                float v2=voice!=null ? voice.volume : -1, listener2=AudioListener.volume;
                log.Append($"sliders: effects 30% -> music vol {v0:0.000}->{v1:0.000}, listener {listener1:0.00}; music 80% -> music vol {v2:0.000} (0.8^2={.64f:0.000}), listener {listener2:0.00}; ignoresListener {voice?.ignoreListenerVolume} | ");
                title.SettingsPanel.DragMusic(ClimbSettings.DefaultMusic);
                title.SettingsPanel.Close();
                yield return Frames(3);
                float roomAt=voice!=null ? voice.time : -1;
                var room=new MaskClimbRoom();
                GameRoot.I.Go(room,0);
                yield return Wait(2);
                log.Append($"room voice same and running: {voice!=null && voice.isPlaying}, time {roomAt:0.00}->{voice?.time:0.00} | ");
                Note("room");

                var setup=ClimbStore.Progress.Setup(1,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead });
                var s=new MaskClimbScreen(new MaskClimb(7,setup));
                GameRoot.I.Go(s,0);
                yield return Wait(2.5f);
                Note("climb floor "+s.Run.Floor);
                s.Pause();
                yield return Wait(.6f);
                Note("paused");
                s.Resume();
                yield return Wait(.5f);
                var c=s.Run;
                var start=typeof(MaskClimb).GetMethod("StartNow",BindingFlags.NonPublic|BindingFlags.Instance);
                if (c.State==MaskClimb.Phase.Waiting) start.Invoke(c,null);
                bool Boss() { if (c.Floor!=MaskClimb.Last) return false; foreach (var e in c.Pack) if (e.Boss && e.Visible) return true; return false; }
                for (int i=0;i<60*240 && !Boss() && c.State!=MaskClimb.Phase.Lost;i++)
                {
                    if (c.State==MaskClimb.Phase.Choosing) { if (s.Cards) s.Choose(c.Worn[c.Floor%3]); }
                    else
                    {
                        if (c.State==MaskClimb.Phase.Waiting) start.Invoke(c,null);
                        foreach (var e in c.Pack) if (e.Visible) e.Hp=0;
                    }
                    if (i%120==0) Status=$"Music: to the boss, floor {c.Floor} wave {c.Wave} {c.State}";
                    yield return null;
                }
                yield return Wait(.3f);
                log.Append($"boss on stage: floor {c.Floor} wave {c.Wave}, stamp '{s.StampNow}', music wants {ClimbMusic.Wanted} | ");
                yield return Wait(2.2f);
                Note($"boss floor {c.Floor} wave {c.Wave}");
                for (int i=0;i<60*60 && c.State!=MaskClimb.Phase.Won && c.State!=MaskClimb.Phase.Lost;i++)
                {
                    foreach (var e in c.Pack) if (e.Visible) e.Hp=0;
                    yield return null;
                }
                yield return Wait(.4f);
                Note("ended "+c.State+" +0.4 s");
                yield return Wait(2f);
                Note("ended +2.4 s");
                var back=new MaskClimbRoom();
                GameRoot.I.Go(back,0);
                yield return Wait(2f);
                Note("room again");
                log.Append("first plays: "+string.Join(", ",ClimbMusic.FirstPlays)+" | ");

                // The new sounds' levels next to their neighbours (synth renders, gated RMS).
                var clipFor=typeof(Sfx).GetMethod("ClipFor",BindingFlags.NonPublic|BindingFlags.Static);
                var loud=typeof(Sfx).GetMethod("Loudness",BindingFlags.NonPublic|BindingFlags.Static,null,new[] { typeof(float[]),typeof(int) },null);
                foreach (var n in new[] { "stamp","join","deal","tick","cue","tap","hit","click","swish","glint","page","coin","heal" })
                {
                    var args=new object[] { n,0f,0f };
                    var clip=(AudioClip)clipFor.Invoke(null,args);
                    if (clip==null) continue;
                    var data=new float[clip.samples*clip.channels];
                    clip.GetData(data,0);
                    float rms=(float)loud.Invoke(null,new object[] { data,clip.frequency*clip.channels })*(float)args[1];
                    log.Append($"{n} {20*Mathf.Log10(Mathf.Max(rms,1e-6f)):0.0} dB; ");
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Music: "+log;
            }
            finally
            {
                active=false;
                ClimbSettings.SetVolume(oldVolume);
                ClimbSettings.SetMusic(oldMusic);
                if (!hadVolume) PlayerPrefs.DeleteKey("climb.volume");
                if (!hadMusic) PlayerPrefs.DeleteKey("climb.music");
                PlayerPrefs.Save();
                ClimbStore.Use(null);
                if (File.Exists(file)) File.Delete(file);
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (!Status.StartsWith("Music: ") || !Status.Contains("first plays")) Status="Music stopped: "+log;
            }
        }

        /// <summary>
        /// The reading fixes (2026-12-21), on a test progress file, climb 1 depth 1 in the all-around view with paper and the
        /// zooming camera: `row.jpg` (a best-size triple, a pair that is not, the job chips, the slow meter, the wave's words
        /// low, the first cue up), the hero's turn after a killing shot on his left (logged), the charge lane
        /// (`glance/lane.jpg`), every floor won by hand to `cards.jpg` (the first offer with a line card) and `end.jpg` (the
        /// new mask and the ink bar), then the room with the depths link pressed and a mask card (`glance/room_card.jpg`).
        /// </summary>
        public static string Fix3(string folder, int seed = 4)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            Directory.CreateDirectory(Path.Combine(folder,"glance"));
            GameRoot.I.StartCoroutine(Fix3Loop(folder,seed));
            return Status;
        }

        static IEnumerator Fix3Loop(string folder, int seed)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            void Save(string n) { File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer)); log.Append("["+n+"] "); }
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var start=typeof(MaskClimb).GetMethod("StartNow",flags);
            bool paper=MaskClimbScreen.PaperLook, zoom=MaskClimbScreen.ZoomCam;
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                MaskClimbScreen.ZoomCam=true;
                UnityEngine.Random.InitState(seed);
                var fight=new MaskClimbScreen(new MaskClimb(seed,p.Setup(1,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead })));
                GameRoot.I.Go(fight,0);
                yield return Frames(20);
                SetView(fight,4);
                var c=fight.Run;
                start.Invoke(c,null);
                // Until monsters stand round him.
                for (int i=0;i<60*8;i++)
                {
                    int standing=0;
                    foreach (var e in c.Pack) if (e.Visible && e.Enter<=0 && e.Hp>0) standing++;
                    if (standing>=2 && i>90) break;
                    yield return new WaitForEndOfFrame();
                }
                // The row: Fire, a Ranger triple (its best size), Necro, a Fire pair (not its best), Necro, Ranger.
                var row=(System.Collections.Generic.List<MaskClimb.Tile>)typeof(MaskClimb).GetField("row",flags).GetValue(c);
                row.Clear();
                foreach (int k in new[] { 1,0,0,0,2,1,1,2,0 }) row.Add(new MaskClimb.Tile(k));
                typeof(MaskClimbScreen).GetField("shownCount",flags).SetValue(fight,-1);

                typeof(MaskClimbScreen).GetMethod("WaveStamp",flags).Invoke(fight,null);
                yield return Frames(14);
                Save("row");
                var stamp=(Label)typeof(MaskClimbScreen).GetField("stamp",flags).GetValue(fight);
                var sub=(Label)typeof(MaskClimbScreen).GetField("stampSub",flags).GetValue(fight);
                var cue=(VisualElement)typeof(MaskClimbScreen).GetField("cueRow",flags).GetValue(fight);
                var slow=fight.Root.Q("climb-slow");
                log.Append($"stamp '{stamp.text}' {stamp.worldBound} sub '{sub.text}' {sub.worldBound} low {fight.LowStampUp}; cue {fight.CueNow} shown {cue.resolvedStyle.display} {cue.worldBound}; slow {slow?.worldBound}; ");
                yield return Frames(50);
                log.Append($"after the stamp: cue {fight.CueNow} {cue.resolvedStyle.display} {cue.worldBound}; ");
                // The hero's turn: a killing shot at a leader on his left.
                float next=0;
                bool turned=false, lane=false;
                for (int i=0;i<60*60 && !(turned && lane);i++)
                {
                    yield return new WaitForEndOfFrame();
                    if (c.State!=MaskClimb.Phase.Fighting && c.State!=MaskClimb.Phase.Waiting) break;
                    var lead=c.Attacker;
                    if (!lane && lead!=null && lead.Rushing && !lead.Aimed && lead.Enter<=0)
                    {
                        yield return Frames(6);
                        File.WriteAllBytes(Path.Combine(folder,"glance","lane.jpg"),Grab(rt,buffer));
                        lane=true;
                        log.Append("[lane] ");
                        continue;
                    }
                    if (!turned && lead!=null && lead.Visible && !lead.Rushing && fight.AttackerSide<0 && fight.TakesBlocks && c.Row.Count>0)
                    {
                        lead.Hp=1;
                        log.Append($"turn: before {fight.HeroNow}; ");
                        fight.Play(0);
                        for (int f=0;f<16;f++) { yield return new WaitForEndOfFrame(); if (f%5==4) log.Append($"[{fight.HeroNow}] "); }
                        log.Append($"lead dead {lead.Hp<=0}, side now {fight.AttackerSide}; ");
                        turned=true;
                        continue;
                    }
                    Bot(fight,c,ref next);
                }
                // Every floor won by hand; the cards pictured at the first offer with a line card.
                bool cards=false;
                for (int i=0;i<60*240 && c.State!=MaskClimb.Phase.Won && c.State!=MaskClimb.Phase.Lost;i++)
                {
                    if (c.State==MaskClimb.Phase.Waiting) fight.Play(0);
                    else if (c.State==MaskClimb.Phase.Fighting) { foreach (var e in c.Pack) if (e.Visible) e.Hp=0; }
                    else if (c.State==MaskClimb.Phase.Choosing && fight.Cards)
                    {
                        bool line=false;
                        foreach (var k in c.Offer) if (k.Line && !k.Taken) line=true;
                        if (!cards && (line || c.Floor>=MaskClimb.Last-1))
                        {
                            yield return Frames(40);
                            Save("cards");
                            log.Append($"cards at floor {c.Floor}, line {line}; ");
                            cards=true;
                        }
                        fight.Choose(c.Worn[c.Floor%3]);
                    }
                    Status=$"Fix3: floor {c.Floor} wave {c.Wave} {c.State}: {log}";
                    yield return new WaitForEndOfFrame();
                }
                yield return Until(() => ResultUp(fight),600);
                yield return Frames(80);
                Save("end");
                log.Append($"end: {c.State}, ink {p.Ink}, owned {p.Owned.Count}; ");
                typeof(MaskClimbScreen).GetMethod("MasksScreen",flags).Invoke(fight,null);
                yield return Until(() => GameRoot.I.Screen is MaskClimbRoom,600);
                var room=GameRoot.I.Screen as MaskClimbRoom;
                if (room!=null)
                {
                    yield return Until(() => room.Settled,1200);
                    int before=p.MaxDepth(1);
                    room.OpenDepths();
                    log.Append($"depths: max {before} -> {p.MaxDepth(1)}, link {room.Root.Q("room-open-depths")!=null}; ");
                    room.Show(MaskClimb.Thorn);
                    yield return Frames(8);
                    File.WriteAllBytes(Path.Combine(folder,"glance","room_card.jpg"),Grab(rt,buffer));
                }
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Fix3: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                ClimbStore.Use(null);
                MaskClimbScreen.PaperLook=paper;
                MaskClimbScreen.ZoomCam=zoom;
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (!Status.StartsWith("Fix3: ") || Status.StartsWith("Fix3: floor")) Status="Fix3 stopped: "+log;
            }
        }

        /// <summary>
        /// The review's fourth fixes (2026-12-21), on a test progress file: climb 1 at depth 2 (armour) in the all-around
        /// view with paper and the zooming camera. `fight.jpg` once four or more stand round the hero, the leader is mid
        /// wind-up and an armoured one is in view (statuses set by hand on the others: thorns 4 and curses 2, chill, frozen;
        /// the row staged with a best-size Ranger triple); then every floor won by hand, `cards.jpg` at the first cards and
        /// `end.jpg` on the end screen. Logs which conditions held, each side's count and the cards' masks. Leaves on the title.
        /// </summary>
        public static string Fix4(string folder, int seed = 4)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(Fix4Loop(folder,seed));
            return Status;
        }

        static IEnumerator Fix4Loop(string folder, int seed)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            void Save(string n) { File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer)); log.Append("["+n+"] "); }
            IEnumerator Until(Func<bool> done,int most) { for (int i=0;i<most && !done();i++) yield return new WaitForEndOfFrame(); }
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var start=typeof(MaskClimb).GetMethod("StartNow",flags);
            bool paper=MaskClimbScreen.PaperLook, zoom=MaskClimbScreen.ZoomCam;
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                MaskClimbScreen.ZoomCam=true;
                UnityEngine.Random.InitState(seed);
                var fight=new MaskClimbScreen(new MaskClimb(seed,p.Setup(1,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead },2)));
                GameRoot.I.Go(fight,0);
                yield return Frames(20);
                SetView(fight,4);
                var c=fight.Run;
                start.Invoke(c,null);
                var spots=(System.Collections.IDictionary)typeof(MaskClimbScreen).GetField("spots",flags).GetValue(fight);
                string Sides()
                {
                    int l=0, r=0;
                    foreach (System.Collections.DictionaryEntry d in spots)
                    {
                        var e=(MaskClimb.Foe)d.Key;
                        if (e.Hp<=0 || !e.Visible) continue;
                        float a=(float)d.Value.GetType().GetField("Angle").GetValue(d.Value);
                        if (Mathf.Cos(a*Mathf.Deg2Rad)>=0) r++; else l++;
                    }
                    return $"left {l} right {r}";
                }
                bool staged=false, statuses=false, shot=false;
                int statusWait=-1;
                for (int i=0;i<60*60 && !shot;i++)
                {
                    yield return new WaitForEndOfFrame();
                    Status=$"Fix4: frame {i} floor {c.Floor} wave {c.Wave} {c.State}: {log}";
                    if (c.State!=MaskClimb.Phase.Fighting && c.State!=MaskClimb.Phase.Waiting) break;
                    if (c.State==MaskClimb.Phase.Waiting) { fight.Play(0); continue; }
                    int standing=0;
                    bool armoured=false;
                    foreach (var e in c.Pack) if (e.Visible && e.Enter<=0 && e.Hp>0) { standing++; if (e.Armored) armoured=true; }
                    // The masks stay whole while it waits (nothing is cast).
                    foreach (int k in c.Worn) c.Masks[k]=Mathf.Max(c.Masks[k],c.Full(k)/2);
                    if (!staged && standing>=2)
                    {
                        var row=(System.Collections.Generic.List<MaskClimb.Tile>)typeof(MaskClimb).GetField("row",flags).GetValue(c);
                        row.Clear();
                        foreach (int k in new[] { 1,0,0,0,2,1,1,2 }) row.Add(new MaskClimb.Tile(k));
                        typeof(MaskClimbScreen).GetField("shownCount",flags).SetValue(fight,-1);
                        staged=true;
                    }
                    var lead=c.Attacker;
                    bool winding=lead!=null && lead.Visible && !lead.Rushing && !lead.Airborne && lead.SwingProgress>.4f*MaskClimb.Windup;
                    if (statusWait<0 && staged && (standing>=4 || i>60*40) && (armoured || i>60*40) && winding)
                    {
                        int n=0;
                        foreach (var e in c.Pack)
                        {
                            if (!e.Visible || e.Hp<=0 || e==lead) continue;
                            if (n==0) { e.Thorns=Mathf.Max(e.Thorns,4); e.Cursed=true; e.Curses=Mathf.Max(e.Curses,2); }
                            else if (n==1) e.Chill=Mathf.Max(e.Chill,3);
                            else if (n==2) e.Stun=Mathf.Max(e.Stun,2);
                            if (++n>=3) break;
                        }
                        statuses=n>0;
                        statusWait=3;
                        log.Append($"(standing {standing}, armoured {armoured}, winding {lead.SwingProgress/MaskClimb.Windup:0.00}, {Sides()}) ");
                    }
                    if (statusWait>=0 && statusWait--==0)
                    {
                        Save("fight");
                        var slow=fight.Root.Q("climb-slow");
                        log.Append($"statuses {statuses}, slow {slow?.worldBound}; ");
                        shot=true;
                    }
                }
                // Every floor won by hand; the first cards pictured.
                bool cards=false;
                for (int i=0;i<60*240 && c.State!=MaskClimb.Phase.Won && c.State!=MaskClimb.Phase.Lost;i++)
                {
                    if (c.State==MaskClimb.Phase.Waiting) fight.Play(0);
                    else if (c.State==MaskClimb.Phase.Fighting) { foreach (var e in c.Pack) if (e.Visible) e.Hp=0; }
                    else if (c.State==MaskClimb.Phase.Choosing && fight.Cards)
                    {
                        if (!cards)
                        {
                            yield return Frames(40);
                            Save("cards");
                            string offer="";
                            foreach (var k in c.Offer) offer+=ClimbBook.MaskNames[k.Kind]+(k.Line ? " line" : " Lv")+", ";
                            log.Append($"cards at floor {c.Floor}: {offer}");
                            cards=true;
                        }
                        fight.Choose(c.Worn[c.Floor%3]);
                    }
                    Status=$"Fix4: floor {c.Floor} wave {c.Wave} {c.State}: {log}";
                    yield return new WaitForEndOfFrame();
                }
                yield return Until(() => ResultUp(fight),600);
                yield return Frames(80);
                Save("end");
                log.Append($"end: {c.State}, ink {p.Ink}; ");
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Fix4: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                ClimbStore.Use(null);
                MaskClimbScreen.PaperLook=paper;
                MaskClimbScreen.ZoomCam=zoom;
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (!Status.StartsWith("Fix4: ") || Status.StartsWith("Fix4: floor")) Status="Fix4 stopped: "+log;
            }
        }

        /// <summary>
        /// The cast preview (2026-12-21), on a test progress file: climb 1 wearing Frost, Necromancer and Shell, paper on.
        /// Side view: `aim_side.jpg` with the pointer held (DriveAim) on a Frost single once a monster stands at the masks;
        /// `aim_lifted.jpg` on the same Frost single while a Necromancer single has the leader in the air. All around:
        /// `aim_ring.jpg` on a Frost pair. Logs what the rules' preview said each time. Leaves on the title.
        /// </summary>
        public static string Aim(string folder, int seed = 4)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(AimLoop(folder,seed));
            return Status;
        }

        static IEnumerator AimLoop(string folder, int seed)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            bool paper=MaskClimbScreen.PaperLook;
            try
            {
                Time.captureFramerate=60;
                if (File.Exists(file)) File.Delete(file);
                ClimbStore.Use(file);
                var p=ClimbStore.Progress;
                UnityEngine.Random.InitState(seed);
                var setup=p.Setup(1,new[] { MaskClimb.Frost,MaskClimb.Dead,MaskClimb.Shell },1);
                // Not the lesson floor: its words would sit on the marks (the test file has learned every cue).
                setup.Lessons=false;
                foreach (ClimbLesson l in Enum.GetValues(typeof(ClimbLesson))) ClimbStore.Learn(l);
                var fight=new MaskClimbScreen(new MaskClimb(seed,setup));
                GameRoot.I.Go(fight,0);
                yield return Frames(20);
                SetView(fight,0);
                var c=fight.Run;
                typeof(MaskClimb).GetMethod("StartNow",flags).Invoke(c,null);
                var row=(System.Collections.Generic.List<MaskClimb.Tile>)typeof(MaskClimb).GetField("row",flags).GetValue(c);
                var pv=(CastPreview)typeof(MaskClimbScreen).GetField("preview",flags).GetValue(fight);
                void Lay(params int[] kinds)
                {
                    row.Clear();
                    foreach (int k in kinds) row.Add(new MaskClimb.Tile(k));
                    typeof(MaskClimbScreen).GetField("shownCount",flags).SetValue(fight,-1);
                }
                string Said()
                {
                    var s=$"slot {MaskClimbScreen.DriveAim}: {ClimbBook.MaskNames[pv.Kind]} x{pv.Size}, hits";
                    for (int i=0;i<pv.Count;i++) s+=$" #{pv.Hits[i].Id}({pv.Marks[i]})";
                    if (pv.Passed!=null) s+=$", passes under #{pv.Passed.Id}";
                    if (pv.Stunned!=null) s+=$", stuns #{pv.Stunned.Id}";
                    return s+(pv.FliesOn ? ", flies on" : "")+$", chill {pv.ChillSeconds:0}s";
                }
                void Save(string n) { File.WriteAllBytes(Path.Combine(folder,n+".jpg"),Grab(rt,buffer)); log.Append($"[{n}] {Said()}; "); }
                void Keep() { foreach (int k in c.Worn) c.Masks[k]=Mathf.Max(c.Masks[k],c.Full(k)*3/4); }
                bool Standing(MaskClimb.Foe e) => e!=null && e.Visible && e.Enter<=0 && !e.Airborne && !e.Rushing && e.Height<=0 && e.Velocity<=0 && e.X<=MaskClimb.Front+1;
                int frost=MaskClimb.Frost, dead=MaskClimb.Dead, shell=MaskClimb.Shell;
                int step=0;
                for (int i=0;i<60*90 && step<3;i++)
                {
                    yield return new WaitForEndOfFrame();
                    Status=$"Aim: frame {i} step {step} floor {c.Floor} wave {c.Wave} {c.State}: {log}";
                    Keep();
                    if (c.State==MaskClimb.Phase.Choosing) { if (fight.Cards) fight.Choose(c.Worn[0]); continue; }
                    if (c.State!=MaskClimb.Phase.Fighting && c.State!=MaskClimb.Phase.Waiting) break;
                    var lead=c.Attacker;
                    int seen=0;
                    foreach (var e in c.Pack) if (e.Visible && e.Hp>0) seen++;
                    if (step==0 && Standing(lead) && seen>=2)
                    {
                        // The Frost single on a grounded front monster.
                        Lay(frost,shell,dead,frost,frost,shell,dead);
                        MaskClimbScreen.DriveAim=0;
                        yield return Frames(4);
                        Save("aim_side");
                        // A Necromancer single lifts it; the Frost single then passes under.
                        fight.Play(2);
                        step=1;
                    }
                    else if (step==1 && lead!=null && lead.Airborne && lead.Height>70)
                    {
                        MaskClimbScreen.DriveAim=0;
                        yield return Frames(1);
                        Save("aim_lifted");
                        MaskClimbScreen.DriveAim=-1;
                        SetView(fight,4);
                        step=2;
                    }
                    else if (step==2 && Standing(lead) && seen>=2)
                    {
                        yield return Frames(30);
                        Lay(frost,shell,frost,frost,shell,dead);
                        MaskClimbScreen.DriveAim=2;
                        yield return Frames(4);
                        Save("aim_ring");
                        MaskClimbScreen.DriveAim=-1;
                        // The real pointer: a mouse moved onto the Frost single's tile (no drive slot), then off the row.
                        var tile=fight.Root.Q("climb-mask-0");
                        var panel=fight.Root.panel;
                        var o=RuntimePanelUtils.ScreenToPanel(panel,Vector2.zero);
                        var u=RuntimePanelUtils.ScreenToPanel(panel,new Vector2(100,100))-o;
                        var centre=tile.worldBound.center;
                        var screen=new Vector2((centre.x-o.x)/u.x*100,Screen.height-(centre.y-o.y)/u.y*100);
                        var mouse=UnityEngine.InputSystem.Mouse.current;
                        string Hovered() => $"hover {typeof(MaskClimbScreen).GetField("hover",flags).GetValue(fight)}, shown {(float)typeof(MaskClimbScreen).GetField("aimShown",flags).GetValue(fight):0.00}, preview {(pv.Valid ? $"slot {pv.Start} x{pv.Size}" : "none")}";
                        if (mouse!=null)
                        {
                            UnityEngine.InputSystem.LowLevel.InputState.Change(mouse.position,screen);
                            yield return Frames(4);
                            log.Append($"[pointer on tile 0 at {screen.x:0},{screen.y:0}] {Hovered()}; ");
                            // Clicked: the row slides under the still pointer; the block now there shows its cast.
                            fight.Play(0);
                            yield return Frames(30);
                            log.Append($"[after the cast, pointer still] {Hovered()}; ");
                            UnityEngine.InputSystem.LowLevel.InputState.Change(mouse.position,new Vector2(Screen.width*.5f,Screen.height*.9f));
                            yield return Frames(8);
                            log.Append($"[pointer off the row] {Hovered()}; ");
                        }
                        else log.Append("(no mouse) ");
                        // The other two views must not break.
                        for (int v=2;v<4;v++)
                        {
                            SetView(fight,v);
                            MaskClimbScreen.DriveAim=2;
                            yield return Frames(6);
                            log.Append($"[view {v}] {Said()}; ");
                        }
                        MaskClimbScreen.DriveAim=-1;
                        step=3;
                    }
                }
                if (step<3) log.Append($"(stopped at step {step}: {c.State}) ");
                MaskClimbScreen.DriveAim=-1;
                GameRoot.I.Go(new MaskClimbTitle(),0);
                yield return Frames(10);
                Status="Aim: "+log;
            }
            finally
            {
                active=false;
                MaskClimbScreen.DriveAim=-1;
                Time.captureFramerate=oldRate;
                ClimbStore.Use(null);
                MaskClimbScreen.PaperLook=paper;
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (!Status.StartsWith("Aim: ") || Status.StartsWith("Aim: frame")) Status="Aim stopped: "+log;
            }
        }

        /// <summary>The bosses' moves (2026-12-21): for each climb (1 Thornheart, 2 Stormcoil, 3 Frostbinder) the first
        /// three floors are won by hand, the boss's floor cleared down to the boss, and the picture saved .4 s into its
        /// first announced move as `thornheart.jpg`, `serpent.jpg`, `sorcerer.jpg`. Ring view on paper, a test file.</summary>
        public static string Bosses(string folder, int seed = 7, int from = 1, int to = 3)
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(BossesLoop(folder,seed,from,to));
            return Status;
        }

        static IEnumerator BossesLoop(string folder, int seed, int from, int to)
        {
            active=true;
            int oldRate=Time.captureFramerate;
            var rt=new RenderTexture(1920,1080,0);
            var buffer=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            string file=ProgressFile(folder);
            var log=new System.Text.StringBuilder();
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            var start=typeof(MaskClimb).GetMethod("StartNow",flags);
            bool paper=MaskClimbScreen.PaperLook, zoom=MaskClimbScreen.ZoomCam;
            string[] names={ "thornheart","serpent","sorcerer" };
            try
            {
                Time.captureFramerate=60;
                MaskClimbScreen.ZoomCam=true;
                for (int tier=from;tier<=to;tier++)
                {
                    if (File.Exists(file)) File.Delete(file);
                    ClimbStore.Use(file);
                    var p=ClimbStore.Progress;
                    UnityEngine.Random.InitState(seed+tier);
                    var fight=new MaskClimbScreen(new MaskClimb(seed+tier,p.Setup(tier,new[] { MaskClimb.Bow,MaskClimb.Fire,MaskClimb.Dead },1)));
                    GameRoot.I.Go(fight,0);
                    yield return Frames(20);
                    SetView(fight,4);
                    var c=fight.Run;
                    start.Invoke(c,null);
                    bool shot=false, hurt=false;
                    for (int i=0;i<60*240 && !shot;i++)
                    {
                        yield return new WaitForEndOfFrame();
                        Status=$"Bosses: {names[tier-1]} floor {c.Floor} wave {c.Wave} {c.State} cue {c.Cue:0.00}: {log}";
                        foreach (int k in c.Worn) c.Masks[k]=Mathf.Max(c.Masks[k],c.Full(k)*3/4);
                        if (c.State==MaskClimb.Phase.Waiting) { fight.Play(0); continue; }
                        if (c.State==MaskClimb.Phase.Choosing) { if (fight.Cards) fight.Choose(c.Worn[c.Floor%3]); continue; }
                        if (c.State!=MaskClimb.Phase.Fighting) break;
                        var b=c.BossFoe;
                        foreach (var e in c.Pack)
                            if (e.Visible && e.Enter<=0 && e!=b && !e.Called) e.Hp=0;
                        if (b==null) continue;
                        // The serpent's first call comes at two thirds of its health.
                        if (tier==2 && !hurt && b.Enter<=0) { b.Hp=b.Full*2/3-1; hurt=true; }
                        if (c.Cue>0 && c.Cue<=MaskClimb.CueTime-.4f)
                        {
                            File.WriteAllBytes(Path.Combine(folder,names[tier-1]+".jpg"),Grab(rt,buffer));
                            string mark="";
                            if (tier==2)
                            {
                                var bolt=(Transform)typeof(MaskClimbScreen).GetField("callBolt",flags).GetValue(fight);
                                var art=(SpriteRenderer)typeof(MaskClimbScreen).GetField("callBoltArt",flags).GetValue(fight);
                                var at=Design.FromWorld(bolt.position);
                                mark=$", bolt {bolt.gameObject.activeInHierarchy} at {at.x:0},{at.y:0} size {art.bounds.size.x*Design.PixelsPerUnit:0}px alpha {art.color.a:0.00} order {art.sortingOrder}";
                            }
                            log.Append($"[{names[tier-1]}] move {c.Move}, boss hp {b.Hp}/{b.Full}, pulling {b.Pulling}, calling {c.Calling!=null}, frozen {c.Frozen}, at {c.Time:0.0}s{mark}; ");
                            shot=true;
                        }
                    }
                    if (!shot) log.Append($"[{names[tier-1]} no picture: {c.State} floor {c.Floor}] ");
                    // Then the answer, played through: a triple into the charge, the heavy landing and felled, the ice
                    // clicked once and thawed by the pair beside it.
                    var row=(System.Collections.Generic.List<MaskClimb.Tile>)typeof(MaskClimb).GetField("row",flags).GetValue(c);
                    void Lay(params int[] kinds)
                    {
                        row.Clear();
                        foreach (int k in kinds) row.Add(new MaskClimb.Tile(k));
                        typeof(MaskClimbScreen).GetField("shownCount",flags).SetValue(fight,-1);
                    }
                    int w0=c.Worn[0], w1=c.Worn[1], w2=c.Worn[2];
                    if (shot && tier==1) Lay(w0,w0,w0,w1,w2,w1);
                    int step=0, landed=0;
                    MaskClimb.Foe heavy=null;
                    for (int i=0;shot && i<60*10 && step<9 && c.State==MaskClimb.Phase.Fighting;i++)
                    {
                        yield return new WaitForEndOfFrame();
                        foreach (int k in c.Worn) c.Masks[k]=Mathf.Max(c.Masks[k],c.Full(k)*3/4);
                        var b=c.BossFoe;
                        if (b==null) { log.Append("(boss gone) "); break; }
                        if (tier==1)
                        {
                            if (step==0 && b.Rushing && b.InReach && b.X<MaskClimb.Front+85)
                            {
                                bool gold=c.SmashSize==3;
                                fight.Play(0);
                                yield return Frames(30);
                                File.WriteAllBytes(Path.Combine(folder,"thornheart_turned.jpg"),Grab(rt,buffer));
                                log.Append($"triple in reach (smash size 3: {gold}): reversals {c.Reversals}, open {b.Open:0.0}, stun {b.Stun:0.0}; ");
                                step=9;
                            }
                        }
                        else if (tier==2)
                        {
                            if (step==0 && c.HelperUp)
                            {
                                foreach (var e in c.Pack) if (e.Called) heavy=e;
                                log.Append($"heavy landed, haste {b.Haste:0.0}; ");
                                step=1;
                                landed=i;
                            }
                            else if (step==1 && i-landed>=60 && heavy!=null)
                            {
                                File.WriteAllBytes(Path.Combine(folder,"serpent_heavy.jpg"),Grab(rt,buffer));
                                heavy.Hp=0;
                                step=2;
                            }
                            else if (step==2 && !c.HelperUp)
                            {
                                log.Append($"heavy felled: haste {b.Haste:0.0}, serpent stun {b.Stun:0.0}; ");
                                step=9;
                            }
                        }
                        else
                        {
                            int f=-1;
                            for (int k=0;k<row.Count;k++) if (row[k].Ice>0) { f=k; break; }
                            if (step==0 && f>=0)
                            {
                                yield return Frames(20);
                                File.WriteAllBytes(Path.Combine(folder,"sorcerer_ice.jpg"),Grab(rt,buffer));
                                int before=row.Count;
                                fight.Play(f);
                                log.Append($"frozen block {f}: a click on it took {before-row.Count} blocks; ");
                                // The pair beside it, of another mask, then cast.
                                int ice=row[f].Kind, other=ice==w0 ? w1 : w0;
                                var kinds=new System.Collections.Generic.List<int>();
                                for (int k=0;k<row.Count;k++) kinds.Add(row[k].Kind==other && k!=f ? (other==w1 ? w2 : w1) : row[k].Kind);
                                int a=f>=2 ? f-2 : f+1;
                                kinds[a]=other; kinds[a+1]=other;
                                float left=row[f].Ice;
                                Lay(kinds.ToArray());
                                var iced=row[f];
                                iced.Ice=left;
                                row[f]=iced;
                                yield return Frames(2);
                                fight.Play(a);
                                yield return Frames(2);
                                log.Append($"pair at {a} beside it: frozen {c.Frozen}, sorcerer stun {b.Stun:0.0}; ");
                                step=9;
                            }
                        }
                    }
                    if (shot && step<9) log.Append($"(answer not reached: step {step}, {c.State}) ");
                    GameRoot.I.Go(new MaskClimbTitle(),0);
                    yield return Frames(10);
                }
                Status="Bosses: "+log;
            }
            finally
            {
                active=false;
                Time.captureFramerate=oldRate;
                ClimbStore.Use(null);
                MaskClimbScreen.PaperLook=paper;
                MaskClimbScreen.ZoomCam=zoom;
                Object.Destroy(rt);
                Object.Destroy(buffer);
                if (!Status.StartsWith("Bosses: [") && !Status.StartsWith("Bosses: ")) Status="Bosses stopped: "+log;
                else if (Status.StartsWith("Bosses: ") && Status.Contains(" floor ")) Status="Bosses stopped: "+log;
            }
        }

        /// <summary>After FirstMinutes: the title, the test file let go (his own file is pointed at again only then).</summary>
        public static string ToTitle()
        {
            if (active || GameRoot.I == null) return "Need Play and an idle driver.";
            PlayLog.MarkDriven();
            GameRoot.I.Go(new MaskClimbTitle(),0);
            ClimbStore.Use(null);
            return "Title";
        }

        /// <summary>Whether a click at `e`'s middle reaches it (nothing covers it).</summary>
        static bool Reachable(VisualElement e)
        {
            if (e?.panel == null) return false;
            var hit = e.panel.Pick(e.worldBound.center);
            for (var p = hit; p != null; p = p.parent) if (p == e) return true;
            return false;
        }

        static void Bot(MaskClimbScreen s, MaskClimb c, ref float next, Func<int,int,bool> allow = null)
        {
            if (c.State==MaskClimb.Phase.Waiting) { s.Play(2); next=c.Time+.46f; return; }
            // The nearest charger (in a stream others fight at the masks meanwhile).
            var rush=c.Charger;
            if (rush?.Rushing==true && !rush.Aimed && rush.Winding>0 && rush.InReach && rush.X<MaskClimb.Front+85)
            {
                int group=Pick(c,allow);
                if(group>=0) s.Play(group);
            }
            else if (c.Time>=next && c.Row.Count>0 && c.Attacker?.Visible==true)
            {
                int pick=Pick(c,allow);
                if(pick>=0)
                {
                    s.Play(pick);
                    next=c.Time+.46f;
                }
            }
        }

        static int Pick(MaskClimb c, Func<int,int,bool> allow = null)
        {
            var e=c.Attacker;
            if(e.Airborne && (!e.AtCrest || e.Lift>48)) return -1;
            bool timed=e.Airborne || e.InReach;
            if(!timed && (e.Impact>0 || e.Height>0 || (c.Row.Count<4 && e.Winding<.62f))) return -1;
            int pick=-1, best=-1;
            for(int k=0;k<c.Row.Count;k+=c.Span(k))
            {
                int n=c.Span(k);
                if(timed && n==1) continue;
                if(allow!=null && !allow(k,n)) continue;
                int value=timed ? n*20 : n+(c.Bridges(k,n)?7:0)+(n==1 && e.CanLift?6:0);
                if(c.Row[k].Gift!=0) value+=4;
                if(value>best) { best=value;pick=k; }
            }
            return pick;
        }
    }
}
