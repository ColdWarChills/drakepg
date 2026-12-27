using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // What the mosquito does to a monster (2026-12-27; Rules/RoadMosquito.cs, RoadStraw.cs): whoever has to scratch himself shakes all over, whom he drinks from gets thinner with
    // every gulp, and whom he has emptied stands there folded up like an empty juice carton, tips over and is gone.
    internal sealed partial class RoadFoe
    {
        /// <summary>So much narrower it is at every gulp, and at most from being empty; seconds an empty one is still seen.</summary>
        const float GulpBy = .13f, ThinBy = .30f, DryStays = .66f;
        float gulp, shrunk, drunk = 9, itchy;

        /// <summary>The picture of each kind when it is empty, in the order of RoadKits.Foes (some have none: they fall as they always do).</summary>
        internal static readonly string[] DryArts = System.Array.ConvertAll(RoadKits.Foes, f => "road_dry_" + f.Art.Substring(f.Art.LastIndexOf('_') + 1));
        Sprite DryArt => Of.Kind < DryArts.Length && Art.Has(DryArts[Of.Kind]) ? Art.Get(DryArts[Of.Kind]) : null;

        /// <summary>He takes a gulp out of its head.</summary>
        public void Sips()
        {
            gulp = 1;
            drunk = 0;
        }

        /// <summary>It has slapped itself in the face.</summary>
        public void Slaps()
        {
            turn.Speed -= 620;
            squash.Speed += 11;
        }

        /// <summary>How wide it still is.</summary>
        float Slim => 1 - shrunk - GulpBy * gulp;

        void StepDry(float dt, ref float x, ref float angle, ref float crouch)
        {
            drunk += dt;
            gulp = Mathf.MoveTowards(gulp, 0, dt * 9);
            shrunk = Mathf.MoveTowards(shrunk, drunk < .3f ? ThinBy * Mathf.Clamp01(1 - (float)(Of.Hp / Of.MaxHp)) : 0, dt * (drunk < .3f ? 2 : .7f));
            itchy = Mathf.MoveTowards(itchy, Of.Itches > 0 && !(Of.Big && !Of.Struck) ? 1 : 0, dt * 12);
            if (itchy <= 0) return;
            x += itchy * 3.2f * Mathf.Sin(time * 47 + Of.Id);
            angle += itchy * (small ? 10 : 5.5f) * Mathf.Sin(time * 29 + Of.Id);
            crouch += itchy * .05f * (1 + Mathf.Sin(time * 23));
        }

        /// <summary>Not a drop is left in it.</summary>
        void Dries(Sprite empty)
        {
            if (small && fx.Flung > MostFlung) { Drop(); return; }
            fx.Flung++;
            if (!small) Sfx.Once("slurps", .62f, .08f);
            // (The small ones are drawn three times as big as they are seen, the big ones twice: scripts/climb_mosquito_things.py.)
            float k = (small ? 2 / 3f : 1) * grown, floor = Feet.y, tall = Art.Size(empty).y * k;
            var h = TakeHalf(world);
            h.At = Feet;
            h.R.sprite = empty;
            // (They are drawn looking left, as they come along the road.)
            h.R.flipX = Side < 0;
            h.R.color = skin;
            h.R.sharedMaterial = MaskClimbScreen.CardMaterial;
            Fx.BindTexture(h.R);
            h.R.transform.localPosition = new Vector3(0, tall * .5f / Design.PixelsPerUnit, 0);
            h.R.transform.localRotation = Quaternion.identity;
            h.R.transform.localScale = new Vector3(k, k, 1);
            h.R.sortingOrder = Design.Depth(floor) + 3;
            Hue(h.R, RoadHue.Of(RoadFight.Mosquito), small ? .30f : .22f);
            foreach (var r in Fig.Renderers) if (r != null) r.enabled = false;
            float off = Of.Id * 37 % 11 / 11f, back = Side * (74 + 12 * off);
            Anim.Float(0, 1, DryStays + .12f * off, u =>
            {
                if (h.R == null) return;
                if (Fig == null) { h.R.enabled = false; return; }
                // Drawn together like a bellows in one beat, a moment it stands there swaying, then over backwards.
                float t = u * DryStays, inn = Mathf.Clamp01(t / .09f), wobble = Mathf.Exp(-t * 11) * Mathf.Cos(t * 44), tips = Smooth(.24f, .42f, t), gone = 1 - Smooth(.54f, DryStays, t);
                h.Pivot.position = Design.World(h.At.x, h.At.y);
                h.Pivot.localRotation = Quaternion.Euler(0, 0, -back * tips * tips + 7 * Side * wobble);
                h.Pivot.localScale = new Vector3((.72f + .28f * inn - .14f * wobble) * gone, (1.5f - .5f * inn + .20f * wobble) * gone, 1);
                MaskClimbScreen.CardOn(h.R, h.At.x, floor, 0, 0);
                h.R.enabled = true;
                Shade(gone * .8f);
            }, Ease.Linear).OnComplete(() =>
            {
                fx.Flung--;
                if (h.R != null) h.R.flipX = false;
                Give(h, world);
                Drop();
            });
        }
    }
}
