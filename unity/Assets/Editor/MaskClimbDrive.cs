using System.Collections;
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
                            if(!BlockDrive.Reachable(cards[i]))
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
                    Status=$"Floor {floor} wave {c.Wave} {c.State} at {c.Time:0.0}s, HP {c.Health}, smashes {c.Smashes}, reversals {c.Reversals}, joins {c.Joined}, counters {c.Parries}";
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
                            s.Choose(floor%3);
                        }
                    }
                    else if (c.Attacker?.Rushing==true)
                    {
                        if (c.Attacker.InReach && c.Attacker.X<MaskClimb.Front+85)
                        {
                            int group=Pick(c);
                            if(group>=0) s.Play(group);
                            else s.DefendNow();
                        }
                    }
                    else if (c.Attacker?.Winding>1.1f && c.GuardWindow) s.DefendNow();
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

        static int Pick(MaskClimb c)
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
                int value=timed ? n*20 : n+(c.Bridges(k,n)?7:0)+(n==1 && e.CanLift?6:0);
                if(c.Row[k].Gift!=0) value+=4;
                if(value>best) { best=value;pick=k; }
            }
            return pick;
        }
    }
}
