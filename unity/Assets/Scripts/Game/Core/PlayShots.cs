using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Drakepg
{
    /// <summary>
    /// The play record's own pictures: PlayLog asks for one at moments worth seeing later (a long pick in a fight, the
    /// hero low on HP, a new error, a long stretch in one room with nothing happening). One picture at a time, at
    /// least MinGap seconds apart, capped per kind and per session, none while the note box is up. A picture is the
    /// finished frame shrunk to 1280x720 and saved as a JPG; a failure is a warning (never an error: errors ask for
    /// pictures). The frame a picture is taken in is left out of PlayLog's slow-frame count.
    /// </summary>
    public static class PlayShots
    {
        public const int PerSession = 60, PerKind = 20, Width = 1280, Height = 720, Quality = 80;
        public const double MinGap = 10;

        /// <summary>PlayLog's slow-frame count skips frames up to this one (the capture's own cost).</summary>
        public static int IgnoreFramesUntil { get; private set; } = -1;

        static bool busy;
        static double lastAt;
        static int total;
        static readonly Dictionary<string, int> perKind = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            busy = false;
            lastAt = double.NegativeInfinity;
            total = 0;
            perKind.Clear();
            IgnoreFramesUntil = -1;
        }

        /// <summary>
        /// Ask for a picture of the next finished frame; `written` gets the JPG's bytes (null if it failed) and the milliseconds the capture took, on a later
        /// frame. False when refused: a capture in flight, the note box up, too soon after the last one, or a cap reached.
        /// </summary>
        public static bool Take(string kind, double now, Action<byte[], double> written)
        {
            if (busy || GameRoot.I == null || NoteBox.Busy) return false;
            if (now - lastAt < MinGap || total >= PerSession) return false;
            perKind.TryGetValue(kind, out var n);
            if (n >= PerKind) return false;
            busy = true;
            lastAt = now;
            total++;
            perKind[kind] = n + 1;
            try
            {
                GameRoot.I.StartCoroutine(Capture(written));
            }
            catch (Exception e)
            {
                busy = false;
                Debug.LogWarning("drakepg: play record picture not started: " + e.Message);
                return false;
            }
            return true;
        }

        static IEnumerator Capture(Action<byte[], double> written)
        {
            yield return new WaitForEndOfFrame();
            byte[] jpg = null;
            Texture2D full = null, small = null;
            RenderTexture rt = null;
            var was = RenderTexture.active;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                full = ScreenCapture.CaptureScreenshotAsTexture();
                rt = RenderTexture.GetTemporary(Width, Height, 0);
                Graphics.Blit(full, rt);
                RenderTexture.active = rt;
                small = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                small.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                small.Apply();
                jpg = small.EncodeToJPG(Quality);
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: play record picture failed: " + e.Message);
            }
            finally
            {
                RenderTexture.active = was;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (full != null) UnityEngine.Object.Destroy(full);
                if (small != null) UnityEngine.Object.Destroy(small);
                IgnoreFramesUntil = Time.frameCount + 1;
                busy = false;
            }
            try
            {
                written?.Invoke(jpg, clock.Elapsed.TotalMilliseconds);
            }
            catch (Exception e)
            {
                Debug.LogWarning("drakepg: play record picture not saved: " + e.Message);
            }
        }
    }
}
