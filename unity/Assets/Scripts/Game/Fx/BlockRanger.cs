using System;
using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    internal sealed partial class BlockEffects
    {
        const float ArrowTime = .22f, DrawTime = .13f;
        static readonly MoveLook ArrowLook = new MoveLook
        {
            Plays = "An arrow from the bow", Owns = true, OwnFlight = true, FromHand = true,
            Lead = DrawTime + ArrowTime, Flight = ArrowTime,
            Fly = (fx,t,e,b,land) => fx.Arrow(t, ArrowTime, 0, 0, land),
            Land = (fx,t,e,b) => fx.ArrowStrike(t)
        };
        SpriteRenderer targetRing, targetInner;
        SpriteRenderer[] pins;

        void StepMark()
        {
            Foe marked = null;
            if (f.MarkedTarget != null && !f.Over)
                foreach (var t in lineUp) if (t.Battle == f.MarkedTarget) marked = t;
            if (marked == null || marked.Fig == null)
            {
                if (pins == null) return;
                Give(targetRing); Give(targetInner);
                foreach (var pin in pins) Give(pin);
                pins = null;
                return;
            }
            if (pins == null)
            {
                targetRing = Take("ring",0x5b261c);
                targetInner = Take("ring",0xffd461,1,Fx.OrderFx+1);
                pins = new SpriteRenderer[f.Rules.Ranger.Marks];
                for (int j=0;j<pins.Length;j++) pins[j]=Take("star4",0xfff497,1,Fx.OrderFx+2);
            }
            float x = marked.X, y = marked.Aim - marked.Top0 * .14f;
            float size = .40f + .03f * Mathf.Sin((float)f.Time * 7);
            Place(targetRing,x,y,0,size+.03f,size+.03f);
            Place(targetInner,x,y,0,size,size);
            for (int i=0;i<pins.Length;i++)
            {
                float k = i - (f.Marks-1) * .5f;
                Place(pins[i],x + k * 13,y,0,.32f,.46f);
                Alpha(pins[i],i < f.Marks ? 1 : 0);
            }
        }

        // One damage event per victim. Hold the bar and the fall until the last arrow lands.
        float FireArrows(Foe t, BattleEvent e, bool before)
        {
            int count = e.Left;
            float duration = ArrowTime + e.Place * LineTravel;
            float fraction = FracOf(t,before);
            var back = e.Place == 0 ? null : t;
            if (back != null) back.Held += e.Damage;
            else { held += e.Damage; HeldFor = t.Battle; }
            var land = t.Blows.Launch(() =>
            {
                Unhold(e.Damage,back);
                if (t.Fig == null || t.Fallen) return;
                t.Paper?.Wounded(fraction);
                ArrowStrike(t);
                FloatAt(t.X+28,t.Aim-44,$"{e.Damage:0}",Design.Hex(0xffe393),27,
                    count > 1 ? $"{e.Move} ×{count}" : e.Move);
            },() => Unhold(e.Damage,back));
            int left = count;
            for (int i = 0; i < count; i++)
            {
                float spread = i - (count-1)*.5f;
                float flight = duration + i*.037f;
                Anim.After(DrawTime,() => Arrow(t, flight, spread, e.ShotSlot, () => { if (--left == 0) land(); }));
            }
            return DrawTime + duration + (count-1)*.037f;
        }

        void Arrow(Foe t, float seconds, float spread, int shot, Action land)
        {
            var arrow = Take("ranger_arrow",0xffffff,1,Fx.OrderFx+4);
            var trail = Take("lens",shot == 1 ? 0xffca4e : 0xc3ffb4,.78f,Fx.OrderFx+3);
            float arc = shot == 3 ? 110 + 28 * spread : shot == 1 ? 52 : 6;
            if (spread == 0 || spread == .5f) Sfx.Play("whoosh");
            var from = Ends(out var grip,out _) ? grip : HandNow();
            arc *= Mathf.Clamp((t.X - from.x) / 380, .28f, 1);
            Fly(from,t,new Vector2(-FoeWidth(t)*.12f,spread*13),seconds,arc,(p,h,u) =>
            {
                float angle = h*Mathf.Deg2Rad;
                var tail = p - new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*49;
                Place(trail,tail.x,tail.y,h,1.3f,.6f);
                Place(arrow,p.x,p.y,h,1,1);
            },() => { Give(arrow); Give(trail); land(); });
        }

        void ArrowStrike(Foe t)
        {
            t.Recoil = 1;
            Flash(t.Fig,45,0xffe7a4);
            Fx.HitSparks(world,t.X,t.Aim,false,false);
        }
    }
}
