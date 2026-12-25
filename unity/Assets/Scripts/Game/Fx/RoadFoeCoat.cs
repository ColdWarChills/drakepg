using Drakepg.Rules;
using UnityEngine;

namespace Drakepg
{
    // The raccoons' trick as one sees it (2026-12-25, the designer's "do more of those"; its rules: Rules/RoadCoat.cs): three of them on each other's shoulders in
    // one long coat, with a hat and a false moustache, and nobody is to notice. Two bodies, one for three of them and one for two (climb_foes.py, long_coat and
    // long_coat_two). Whoever is knocked out from under the others flies off low over the road and the rest comes down a step; toppled they go over as one, and
    // what is left is a coat. Drawing only.
    internal sealed partial class RoadFoe
    {
        /// <summary>How high two of them stand, how far they come down when one is gone, and how thick the coat lies there, px.</summary>
        const float TwoTall = 280, OneStep = 100, EmptyTall = 81;
        const string EmptyArt = "mon_cut_coat_empty";
        Figure three, two;
        /// <summary>In whose coat he came (-1: in nobody's).</summary>
        public int In = -1;
        /// <summary>So high over its feet it still is since one went from under it, and how fast it comes down.</summary>
        float above, drops;
        /// <summary>Which way he goes who is knocked out of the coat; null: any.</summary>
        Vector2? way;
        /// <summary>So high he stood in it who steps out of it.</summary>
        float stepsDown;
        /// <summary>Somebody comes down on it; he lies there with the others.</summary>
        bool pressed, lies;

        static string TwoArt(RoadFoeKind of) => of.Art + "_two";

        void MakeTwo()
        {
            if (Of.Of.Coat <= 0 || !Art.Has(TwoArt(Of.Of))) return;
            three = Fig;
            two = TakeBody(world, TwoArt(Of.Of), TwoTall, -Side);
        }

        // The other one of its two bodies goes with it.
        void DropTwo()
        {
            var other = Fig == two ? three : two;
            if (other != null) Give(other, world);
            three = two = null;
        }

        /// <summary>So high they reach just now, also while the upper ones are still coming down.</summary>
        public float Stands => Tall + above;

        /// <summary>One is out from under them, and so many are left.</summary>
        public void Lower(int left)
        {
            if (!Made || left != 2 || two == null || Fig == two) return;
            White(false);
            fx.Unstick(this);
            Fig.gameObject.SetActive(false);
            Fig = two;
            round = Fig.Shadow;
            Fig.gameObject.SetActive(true);
            above = OneStep;
            drops = 0;
        }

        /// <summary>Their gait, the step down and the fall.</summary>
        void StepCoat(float dt, ref float angle, ref float up, ref float raise)
        {
            if (Of.Of.Coat <= 0) return;
            // The higher one stands, the less steady.
            if (Of.Ice <= 0) angle += (1.2f + 2.6f * walk) * Mathf.Sin(time * (3 + 4 * walk) + Of.Id);
            if (above > 0)
            {
                drops += 4200 * dt;
                above = Mathf.Max(0, above - drops * dt);
                up += above;
                raise = Mathf.Max(raise, Mathf.Clamp01(above / 50));
                if (above <= 0)
                {
                    squash.Speed += 10;
                    Puff(0, 5);
                    Sfx.Play("thud", 1.2f);
                }
            }
            if (Of.Topples <= 0) return;
            // It leans towards them once more, and then over it goes, faster and faster.
            float u = 1 - (float)(Of.Topples / RoadFight.TopplesIn), over = Mathf.Clamp01((u - .16f) / .84f);
            over *= over;
            angle = angle * (1 - u) + 9 * Mathf.Sin(Mathf.Clamp01(u / .42f) * Mathf.PI) - 89 * over;
            up += 84 * over;
            raise = Mathf.Max(raise, Smooth(0, .3f, u));
        }

        /// <summary>He went over with the others: he lies on his back as he is flung out of it.</summary>
        public void WentOver() => lies = true;

        // About his middle, his head away from the three.
        void LaysDown()
        {
            float turned = 86 * Side, pivot = Tall * .5f, rad = turned * Mathf.Deg2Rad;
            var art = Fig.ArtRoot;
            art.localPosition = new Vector3(pivot * Mathf.Sin(rad), Lift + pivot * (1 - Mathf.Cos(rad)), 0) / (Design.PixelsPerUnit * Fig.transform.localScale.y);
            art.localRotation = Quaternion.Euler(0, 0, turned);
        }

        /// <summary>He was the one under all the others: low over the road, away from the three.</summary>
        public void KnockedOut() => way = new Vector2(Random.Range(980f, 1260f) * Aside, -Random.Range(170f, 280f));

        /// <summary>The last of them: down from the shoulders he stood on, on his own feet.</summary>
        public void StepsOut()
        {
            if (!Made) return;
            Inside = false;
            Seen(true);
            Feet = new Vector2((float)Of.X, RoadStage.Y(Of.Lane));
            Tall = Fig.TopY;
            Lift = stepsDown = OneStep;
            Fig.SetFeet(Feet.x, Feet.y);
        }

        /// <summary>Nobody is in it any more: it sinks together where it stands.</summary>
        public void Sinks() => Empty(Feet.x, .62f, 2.6f, .24f);

        /// <summary>There they lie, so far from its feet, and are out of it.</summary>
        public void Lies(float far) => Empty(Feet.x + far * .5f * Side, far / 300, 2.3f, .16f);

        /// <summary>The empty coat: from as wide and as high as it was with them in it to how it lies there, in so many seconds.</summary>
        void Empty(float x, float wide, float high, float seconds)
        {
            if (!Made) return;
            White(false);
            fx.Unstick(this);
            if (!Art.Has(EmptyArt)) { Drop(); return; }
            float floor = Feet.y;
            DropTwo();
            Give(Fig, world);
            Fig = TakeBody(world, EmptyArt, EmptyTall, -Side);
            round = Fig.Shadow;
            Feet = new Vector2(x, floor);
            Fig.SetFeet(x, floor);
            Fig.gameObject.SetActive(true);
            var art = Fig.ArtRoot;
            const float life = 1.5f;
            bool dusted = false;
            Anim.Float(0, 1, life, u =>
            {
                if (Fig == null) return;
                // Down it goes, a little too flat, and up again to how it lies.
                float s = Mathf.Clamp01(u * life / seconds), after = Mathf.Clamp01((u * life - seconds) / .22f), gone = Smooth(.88f, 1, u);
                float flat = Mathf.Lerp(high, 1, s * s) - .22f * Mathf.Sin(after * Mathf.PI), broad = Mathf.Lerp(wide, 1, s * s) + .08f * Mathf.Sin(after * Mathf.PI);
                art.localScale = new Vector3(broad, flat, 1) * (1 - gone);
                if (!dusted && gone > 0)
                {
                    dusted = true;
                    fx.Dust(x - 70, floor + 5, 5);
                    fx.Dust(x + 60, floor, 5);
                }
                foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, x, floor, 0, 0);
                RoadHero.Oval(shade, x, floor, 290, 0, 1 - gone);
            }, Ease.Linear).OnComplete(Drop);
        }

        /// <summary>Somebody comes down on it: it will be flat.</summary>
        public void Presses() => pressed = true;

        /// <summary>As flat as a pancake, and it stays so for a moment.</summary>
        void Flatten()
        {
            UnderHer();
            var art = Fig.ArtRoot;
            Vector3 rest = art.localPosition, from = art.localScale;
            float lean = Mathf.DeltaAngle(0, art.localEulerAngles.z);
            const float life = 1.05f;
            Anim.Float(0, 1, life, u =>
            {
                if (Fig == null) return;
                float s = u * life, down = Mathf.Clamp01(s / .05f), rings = Mathf.Clamp01((s - .05f) / .3f), gone = Smooth(.86f, 1, u);
                float flat = .17f + .06f * (1 - rings) * Mathf.Sin(rings * 3 * Mathf.PI);
                art.localPosition = Vector3.Lerp(rest, Vector3.zero, down);
                art.localRotation = Quaternion.Euler(0, 0, lean * (1 - down));
                art.localScale = new Vector3(Mathf.Lerp(from.x, Mathf.Sign(from.x) * 1.5f, down), Mathf.Lerp(from.y, flat, down), 1) * (1 - gone);
                foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, Feet.x, Feet.y, 0, 0);
                Shade(1 - gone);
            }, Ease.Linear).OnComplete(Drop);
        }
    }
}
