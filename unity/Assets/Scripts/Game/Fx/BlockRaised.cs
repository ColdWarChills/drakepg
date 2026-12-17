using System.Collections.Generic;
using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    internal sealed partial class BlockEffects
    {
        const long Jade = 0x68ffcf;
        static readonly long[] spiritColors = { 0xfffaca, Jade, 0x199d93 };
        static Material raisedPaper;
        sealed class Spirit
        {
            public BlockFight.Raised Actor;
            public Foe Source;
            public Figure Fig;
            public SpriteRenderer Circle, Flame, Star;
            public SpriteRenderer[] Charges;
            public float Start, X, From, Height, Scale, Recovery, Contact, Lift, Fade;
            public bool Casting, Spent;
            public float Lane => Actor.Slot == 0 ? 27 : -16;
            public float Reach => Fig == null ? 0 : (Fig.Monster?.ArmReach ?? 0) * Height + Fig.DrawnWidth * Scale * .34f;
        }
        readonly List<Spirit> spirits = new List<Spirit>();

        // A killing blow can still be in the air. Follow this exact body until its own fall starts.
        void QueueRaise(Foe source, BlockFight.Raised actor)
        {
            string type = actor.Move?.DamageType;
            spirits.Add(new Spirit { Actor = actor, Source = source, Casting = type == "magic" || type == "pierce" });
        }

        void Rise(Spirit s)
        {
            var a = s.Actor;
            s.Start = (float)f.Time;
            s.From = s.Source.X;
            s.Source = null;
            var fig = s.Fig = Figure.Create(world, s.From, Ground, a.Def.Look, 1);
            fig.name = "Raised " + a.Def.Name;
            kept.Add(fig.transform);
            fig.SetScale(Mathf.Min(1, 260 / Mathf.Max(1, fig.TopY)) * (float)f.SizeOf(a.Def) * .8f);
            s.Height = fig.TopY;
            s.Scale = fig.transform.localScale.y;
            s.X = s.From;
            fig.EnableBend();
            if (raisedPaper == null)
            {
                var shader = Resources.Load<Shader>("Fx/RaisedPaper");
                if (shader != null && shader.isSupported)
                    raisedPaper = new Material(shader) { hideFlags = HideFlags.DontSave };
            }
            if (raisedPaper != null && fig.Body != null) fig.Body.sharedMaterial = raisedPaper;
            else fig.SetTint(Design.Hex(Jade));
            foreach (var r in fig.Renderers) if (r.name == "shadow") r.enabled = false;
            s.Circle = Take("ring", Jade, 1, Design.Depth(Ground) - 30);
            s.Charges = new SpriteRenderer[f.Rules.Necromancy.MaxStrikes];
            for (int i = 0; i < s.Charges.Length; i++) s.Charges[i] = Take("star4", 0xfaffcc);
            Fx.CastCircle(world, s.From, Ground, Jade, 450);
            Fan(s.From, Ground - s.Height * .5f, Jade, 6);
            Sfx.Play("glint");
        }

        void ClearSpiritShot(Spirit s)
        {
            Give(s.Flame);
            Give(s.Star);
            s.Flame = s.Star = null;
        }

        void StepRaised(float dt)
        {
            if (dt <= 0) return;
            for (int i = spirits.Count - 1; i >= 0; i--)
            {
                var s = spirits[i];
                if (s.Source != null)
                {
                    if (f.Over) { spirits.RemoveAt(i); continue; }
                    if (!s.Source.Fallen && s.Source.Fig != null && f.Time - s.Actor.Born < .95) continue;
                    Rise(s);
                }
                if ((s.Spent || f.Over) && s.Recovery < .55f)
                {
                    if (s.Fade == 0) Fan(s.Fig.Feet.x, s.Fig.Feet.y - s.Height * .5f, Jade, 7);
                    s.Fade = Mathf.MoveTowards(s.Fade, 1, dt * 2.8f);
                    if (s.Fade >= 1)
                    {
                        ClearSpiritShot(s);
                        Give(s.Circle);
                        foreach (var star in s.Charges) Give(star);
                        kept.Remove(s.Fig.transform);
                        Object.Destroy(s.Fig.gameObject);
                        spirits.RemoveAt(i);
                        continue;
                    }
                }
                PoseSpirit(s, dt);
            }
        }

        // Leave the middle of the enemy free for the spell. The rear ally vaults over
        // the hero while the front one cuts low. Both meet the arc at contact.
        static float SweepAim(Foe target, int slot) => target.Aim +
            (slot == 0 ? Mathf.Min(66, target.Top0 * .28f) : -Mathf.Clamp(target.Top0 * .38f, 62, 106));

        void PoseSpirit(Spirit s, float dt)
        {
            var a = s.Actor;
            var fig = s.Fig;
            float age = (float)f.Time - s.Start;
            float rise = EaseBeat(age / .35f);
            float cross = EaseBeat((age - .2f) / .56f);
            float turn = EaseBeat((age - .44f) / .23f);
            float rest = a.Slot == 0 ? home + 104 : home - 144;
            float target = Mathf.Clamp(foe.X, home + 85, ViewRight - 28);
            bool ready = !f.Over && !s.Spent && !f.Walking && f.OnScreen(f.Battle);
            float until = ready ? (float)(a.NextHit - f.Time) : 10;
            float run = EaseBeat((1.05f - until) / .65f);
            float reach = s.Reach;
            float start = s.X;
            // A short run from the rear would stop inside the mage. Gather behind him,
            // then leap through. Run on foot when there's room to get past him.
            float approach = target - reach - 138;
            float set = s.Casting || approach < home + 87 ? rest : Mathf.Lerp(rest, approach, run);
            s.X = cross < 1 ? Mathf.Lerp(s.From, rest, cross) : Mathf.MoveTowards(s.X, set, dt * 740);
            float stride = cross < 1 ? 0 : Mathf.Abs(s.X - start + camVel * dt);
            float release = s.Casting ? .30f : .19f;
            float launch = EaseBeat(1 - until / release);
            float gather = EaseBeat((.60f - until) / (.60f - release)) * (1 - launch);
            float recoil = EaseBeat(s.Recovery / .84f);
            float hit = Mathf.Max(launch, recoil);
            float tip = s.Recovery > 0 ? s.Contact : target - reach - 12;
            float x = Mathf.Lerp(s.X - gather * 18, s.Casting ? s.X + 16 : tip, hit);
            float arc = Mathf.Sin(cross * Mathf.PI);
            float floor = Ground + s.Lane * cross;
            float lift = s.Casting ? gather * 22 : 4 * hit * (1 - hit) * (a.Def.Look.Shape == "beast" ? 9 : 32);
            float aim = a.Sweep ? SweepAim(foe,a.Slot) : foe.Aim;
            float up = s.Recovery > 0 ? s.Lift : Mathf.Max(0, floor - s.Height * .52f - aim);
            float y = floor - arc * (130 + a.Slot * 50) - lift - (s.Casting ? 0 : up * hit) - s.Fade * 70;
            float size = s.Scale * (.56f + .44f * rise) * (1 - .5f * s.Fade);
            float squash = .12f * gather - .07f * hit;
            fig.SetFeet(x, y);
            fig.Order = Design.Depth(Ground) + (hit > 0 || cross < 1 ? 200 : a.Slot == 0 ? 62 : -12);
            fig.transform.localScale = new Vector3(size * (turn * 2 - 1) * (1 + squash), size * rise * (1 - squash), 1);
            fig.SetAlpha((1 - s.Fade) * rise);
            if (fig.Bend != null)
            {
                fig.Bend.Lean = -13 * gather + hit * 16;
                fig.Bend.Crouch = gather * .5f + (1 - rise) * .9f;
            }
            fig.Monster?.Pose(dt, stride, s.Height, gather, hit, 0, s.Casting);
            s.Recovery = Mathf.MoveTowards(s.Recovery, 0, dt * 2.5f);

            // The ring identifies your side. One point of light goes out with each attack.
            float glow = (1 - s.Fade) * rise;
            float radius = Mathf.Clamp(fig.DrawnWidth * s.Scale / 100, .75f, 1.6f);
            if (a.Sweep) radius += .23f + .1f * Mathf.Sin(age * 20);
            s.Circle.color = Design.Hex(a.Sweep ? 0xffe491 : Jade);
            Place(s.Circle, x, floor, 0, radius, .19f);
            Alpha(s.Circle, glow * .85f);
            for (int j = 0; j < s.Charges.Length; j++)
            {
                var star = s.Charges[j];
                float k = j - (a.Remaining - 1) * .5f;
                Place(star, x + k * 17, floor + 11, 0, .28f, .34f);
                Alpha(star, j < a.Remaining ? glow : 0);
            }
            if (s.Casting && gather + launch > 0)
            {
                if (s.Flame == null)
                {
                    s.Flame = Take("dot", Jade);
                    s.Star = Take("star4", 0xfffcdc, 1, Fx.OrderFx + 1);
                }
                float px = Mathf.Lerp(x + reach, target, launch);
                float py = Mathf.Lerp(y - s.Height * .64f, aim, launch) - 42 * Mathf.Sin(launch * Mathf.PI);
                float scale = Mathf.Max(launch, gather);
                Place(s.Flame, px, py, 0, scale * (1 + launch), scale);
                Place(s.Star, px, py, 65 * launch, scale, scale);
            }
            else if (s.Flame != null) ClearSpiritShot(s);
        }

        void CommandSpirit(BattleEvent e)
        {
            var s = spirits.Find(v => v.Actor == e.Ally);
            if (s == null) return;
            Vector2 to = s.Fig != null ? s.Fig.Feet : new Vector2(s.Source.X,Ground);
            long dye = e.Left == 3 ? 0xffe491 : Jade;
            var star = Take("star4",dye);
            Vector2 from = Hand;
            Play(star,.23f,u =>
            {
                var p = Vector2.Lerp(from,to,u);
                float span = Mathf.Sin(u * Mathf.PI);
                Place(star,p.x,p.y - 60 * span,u * 130,span,span);
            });
            if (e.Left == 2) Fan(to.x,to.y - 36,Jade,5);
        }

        void RaisedImpact(Foe t, BattleEvent e, bool before)
        {
            var s = spirits.Find(v => v.Actor == e.Ally);
            bool high = e.Success && e.Ally.Slot != 0;
            float aim = e.Success ? SweepAim(t,e.Ally.Slot) : t.Aim;
            if (s != null && e.Place == 0)
            {
                s.Spent = e.Left == 0;
                s.Recovery = 1;
                s.Contact = t.X - s.Reach - 12;
                s.Lift = Mathf.Max(0, Ground + s.Lane - s.Height * .52f - aim);
                ClearSpiritShot(s);
                if (e.Success)
                {
                    float start = t.X - 42, finish = t.X + 115;
                    foreach (var target in lineUp)
                        if (target.X < ViewRight) finish = Mathf.Max(finish,target.X + 45);
                    var arc = Take("crescent",Jade,1,Fx.OrderFx+6);
                    Play(arc,.29f,u =>
                    {
                        float y = aim + (high ? 1 : -1) * u * 52;
                        Place(arc,Mathf.Lerp(start,finish,u),y,high ? 14 : -14,1.3f,1.45f);
                        Alpha(arc,1-u*u);
                    });
                }
            }
            t.Recoil = 1;
            t.Paper?.Hit(t.X, aim, .38f, null);
            t.Paper?.Wounded(FracOf(t, before));
            Flash(t.Fig, 50, Jade);
            if (e.Success && e.Place == 0) Fx.Slash(world, t.X, aim, 1, 0xffe491, high ? 14 : -14, true);
            if (!e.Success && s?.Casting != true) Fx.Slash(world, t.X, aim, 1, Jade, -29);
            Fx.HitSparks(world, t.X, aim, true, false, spiritColors);
            if (e.Place == 0) Sfx.Play("hit");
            FloatAt(t.X + 22, aim - 41, $"{e.Damage:0}", Design.Hex(Jade), 27,
                e.Place > 0 ? null : e.Success ? "Sweep" : e.Ally.Def.Name);
        }
    }
}
