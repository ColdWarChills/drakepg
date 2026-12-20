using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Drakepg.Rules.MaskClimb;

namespace Drakepg
{
    // The zooming camera of the all-around view (2026-12-20, F6): it pulls out while monsters are far or many and eases in
    // when the fight is close, so the hero, his masks and the hits are big. A boss on its way in pulls it out. The mouse
    // wheel zooms by hand; three seconds after the last turn the camera takes over again. Floor 1 starts at the fixed
    // view's framing (the masks room hands the hero over there); every later floor starts wide on the bare page (eased
    // out behind the cards) and eases in as the place paints in.
    //
    // How: only the camera moves (its zoom round the view's fixed centre). The paint, the pencil and the flecks are laid in
    // stage space, so they stay where they were put; the room and the paint sheet are made big enough for the widest
    // frame once, when the view is set up, never resized while the camera moves. Bars, words and numbers are placed
    // through the view's HudX/HudY, which follow the camera (StageView.Cam). Never reads a hit: no zoom punch, and
    // time is never touched. Off (F6) is the fixed view, exactly as before.
    public sealed partial class MaskClimbScreen
    {
        /// <summary>The zooming camera in the all-around view, on for the session until switched off.</summary>
        public static bool ZoomCam = true;
        // The camera's zoom (screen px per stage px) at its widest and closest; the fixed view is .6.
        const float Wide = .48f, Close = .85f;
        float camZoom, camGoal, camSpeed, camWait, camHand, handLeft;
        VisualElement zoomButton;

        /// <summary>Whether the camera steers itself now: the switch is on and the fight is drawn all around.</summary>
        bool Steered => ZoomCam && view is RingView;

        void ZoomButton()
        {
            var b = Ui.Rect(Root,20+5*74,54,68,26,Design.Hex(0x080b12,.66f),7,1,Design.Hex(0x4a5260));
            b.name = "climb-zoom";
            var label = Ui.Text(b,34,13,"F6 Zoom",12,Cream,true,.5f,.5f);
            label.pickingMode = PickingMode.Ignore;
            Click(b,() => SetZoomCam(!ZoomCam));
            zoomButton = b;
            MarkZoomButton();
        }

        void MarkZoomButton()
        {
            if (zoomButton == null) return;
            zoomButton.style.backgroundColor = ZoomCam ? Design.Hex(0x3a2e18,.95f) : Design.Hex(0x080b12,.66f);
            Ui.Border(zoomButton,ZoomCam ? 2 : 1,ZoomCam ? Brass : Design.Hex(0x4a5260));
        }

        /// <summary>The zooming camera on or off (F6, the Zoom button). Off puts back the fixed view at once.</summary>
        public void SetZoomCam(bool on)
        {
            ZoomCam = on;
            MarkZoomButton();
            if (World != null && hero != null) ApplyView();
        }

        /// <summary>The fixed view's framing at once (the start of the climb, which the masks room hands over at that
        /// framing, or a switched view); the camera takes it from there.</summary>
        void CamStart()
        {
            camZoom = camGoal = view.Zoom;
            camSpeed = camWait = handLeft = 0;
            view.Cam = camZoom/view.Zoom;
            GameRoot.I.ViewNow(view.Centre.x,view.Centre.y,camZoom);
        }

        /// <summary>One step of the camera; `cards`: the upgrade cards are up and the next floor waits wide.</summary>
        void CameraStep(float dt,bool cards)
        {
            if (!Steered || dt <= 0) return;
            float wheel = cards ? 0 : Mouse.current?.scroll.ReadValue().y ?? 0;
            if (wheel != 0)
            {
                camHand = Mathf.Clamp((handLeft > 0 ? camHand : camZoom)*(wheel > 0 ? 1.12f : 1/1.12f),Wide,Close);
                handLeft = 3;
            }
            float smooth;
            if (handLeft > 0 && !cards)
            {
                handLeft -= dt;
                // By hand it never goes so close that a monster near enough to strike is cut off.
                camGoal = Mathf.Min(camHand,Fit(true));
                camWait = 0;
                smooth = .22f;
            }
            else
            {
                float want = cards ? Wide : Fit(false);
                // Out at once; in only once it has wanted in for a moment, and not for small changes, so it never breathes.
                if (want < camGoal*.98f) { camGoal = want; camWait = 0; }
                else if (want > camGoal*1.05f) { camWait += dt; if (camWait > .8f) { camGoal = want; camWait = 0; } }
                else camWait = 0;
                smooth = camGoal < camZoom ? .9f : 1.6f;
            }
            camZoom = Mathf.SmoothDamp(camZoom,camGoal,ref camSpeed,smooth,Mathf.Infinity,dt);
            view.Cam = camZoom/view.Zoom;
            GameRoot.I.ViewNow(view.Centre.x,view.Centre.y,camZoom);
        }

        /// <summary>The closest zoom that keeps the hero, his masks and every monster on the stage clear of the corner
        /// words and the row (round the view's fixed centre); a boss still on its way in keeps it wide. `near`: only the
        /// monsters close enough to strike soon (the limit for the wheel).</summary>
        float Fit(bool near)
        {
            var c = view.Centre;
            float z = Close;
            var h = view.Hero;
            z = Room(z,c,h.x,h.y+20);
            z = Room(z,c,h.x,h.y-hero.TopY-10);
            for (int s = 0; s < 3; s++)
            {
                var m = view.MaskHome(s);
                z = Room(z,c,m.x-MaskSide*.6f,m.y-MaskSide*.6f);
                z = Room(z,c,m.x+MaskSide*.6f,m.y+MaskSide*.6f);
            }
            bool boss = false;
            foreach (var e in Run.Pack)
            {
                // Only those on the stage: the rest of a wave still queued far out would keep it wide all fight.
                if (!e.Visible || !actors.TryGetValue(e,out var a) || a.Fig == null) continue;
                if (e.Boss && e.X > Gate) boss = true;
                if (near && e.X > Gate+150) continue;
                var f = a.Fig.Feet;
                // Its feet, and over its head the bar and words.
                z = Room(z,c,f.x-50,f.y+12);
                z = Room(z,c,f.x+50,f.y-a.Fig.TopY-e.Height-46);
            }
            if (boss && !near) z = Mathf.Min(z,Wide+.04f);
            return Mathf.Clamp(z,Wide,Close);
        }

        // The zoom at most that keeps the stage point (x, y) inside the free part of the screen: 30 px from the sides
        // and the top (the corner words sit at the sides) and above the row (y 525).
        static float Room(float z,Vector2 c,float x,float y)
        {
            float dx = Mathf.Abs(x-c.x);
            if (dx > 1) z = Mathf.Min(z,610/dx);
            if (y < c.y-1) z = Mathf.Min(z,330/(c.y-y));
            else if (y > c.y+1) z = Mathf.Min(z,165/(y-c.y));
            return z;
        }
    }
}
