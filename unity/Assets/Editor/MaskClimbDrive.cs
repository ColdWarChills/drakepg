using System.Collections;
using System.IO;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg.EditorTools
{
    // Call in Play from the climb. Drive the same entry points as a click. Never touch the campaign.
    public static class MaskClimbDrive
    {
        public static string Status = "Idle";
        static bool active;
        public static string Record(string folder, int frames = 0)
        {
            if (active || !(GameRoot.I?.Screen is MaskClimbScreen)) return "Open the climb in Play first.";
            Directory.CreateDirectory(folder);
            GameRoot.I.StartCoroutine(Loop(folder,frames));
            return Status;
        }

        static IEnumerator Loop(string folder, int frames)
        {
            active = true;
            int oldRate = Time.captureFramerate, frame=0, floor=0;
            float next=0, delay=0, decision=0;
            var rt = new RenderTexture(1920,1080,0);
            var buffer = new Texture2D(1920,1080,TextureFormat.RGB24,false);
            var wait = new WaitForEndOfFrame();
            try
            {
                Time.captureFramerate = 24;
                Status = "Starting";
                for (int tick=0;tick<4500;tick++)
                {
                    yield return wait;
                    if (!(GameRoot.I.Screen is MaskClimbScreen s)) { Status="Screen changed"; yield break; }
                    var c=s.Run;
                    if (c.Floor!=floor)
                    {
                        floor=c.Floor;
                        delay=.9f;
                        next=decision=0;
                    }
                    bool deciding=c.State==MaskClimb.Phase.Choosing;
                    bool end=c.State==MaskClimb.Phase.Lost || c.State==MaskClimb.Phase.Won;
                    Status=$"Floor {floor} {c.State} at {c.Time:0.0}s, HP {c.Health}, joins {c.Joined}, counters {c.Parries}";
                    if (delay>0) delay-=Time.deltaTime;
                    else if (deciding || end)
                    {
                        decision+=Time.deltaTime;
                        if (decision>=2.6f)
                        {
                            if(end){Status="Done. "+Status; yield break;}
                            s.Choose(floor%3);
                        }
                    }
                    else if (c.Attacker?.Winding>1.1f && c.Rest==0) s.DefendNow();
                    else if (c.Time>=next && c.Row.Count>0 && c.Attacker?.Visible==true)
                    {
                        int pick=0,best=-1;
                        for(int k=0;k<c.Row.Count;k+=c.Span(k))
                        {
                            int n=c.Span(k);
                            int value=n+(c.Bridges(k,n)?7:0)+(c.Row[k].Gift!=0?5:0);
                            if(value>best) { best=value;pick=k; }
                        }
                        s.Play(pick);
                        next=c.Time+.76f;
                    }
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
    }
}
