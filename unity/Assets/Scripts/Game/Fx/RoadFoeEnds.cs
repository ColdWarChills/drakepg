using Drakepg.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drakepg
{
    // How a monster of the road goes (2026-12-24, his "more juicy killings"): by the hero who felled it. In Fire's skill it swells up
    // red-hot and bursts, Ranger cuts it in two and the halves fly on, Stone and Ram knock it clean out of the picture, whoever
    // stands in Frost's ice breaks like it. Nothing holds the fight for it. Drawing only; what is left of it draws Resources/Fx/PaperGone.cginc: the quarter on
    // its kind asks for hard edges and a line of ink where it is cut.
    internal sealed partial class RoadFoe
    {
        const int Bow = 0, Fire = 1, Frost = 5, Stone = 6, Ram = 8, MostFlung = 34;

        /// <summary>It is out of the fight. `by`: whose blow it was (the mask's number, -1 nobody's); `size`: the skill, 0 his own blow;
        /// `bursts`: in Fire's ball it goes off, in the flames of his lantern it only burns.</summary>
        public void Fall(int by, int size, bool bursts = true)
        {
            if (!Made) return;
            White(false);
            Tint(Color.white);
            if (Of.Of.Boss) GoOver();
            else if (slid && by == Frost) SlipOut();
            else if (frost > .2f || by == Frost && size > 0) Shatter();
            else if (by == Fire && size > 0 && size < RoadFight.Round && small && bursts) Burst();
            else if (by == Fire && size > 0 && (!small || bursts)) { fx.Blast(this); Burn(); }
            else if (by == Fire) Burn();
            else if (by == Bow) Halve(size);
            else if (by == Stone || by == Ram || small) Fling(by == Stone || by == Ram ? 1 + .25f * Mathf.Min(3, size) : .8f);
            else GoOver();
        }

        // What every end needs: the picture's middle in its own units, px a unit, how tall it is.
        Vector4 Mid(SpriteRenderer body, out float unit)
        {
            unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit;
            return new Vector4(0, Tall * .5f / Mathf.Max(.01f, unit), unit, Tall);
        }

        /// <summary>A tenth of a second it swells, brighter and brighter; then the rules let it burst (RoadCue.Pop) and it is gone.</summary>
        void Burst()
        {
            var art = Fig.ArtRoot;
            var from = art.localScale;
            var at = art.localPosition;
            float lift = 14 / (Design.PixelsPerUnit * Fig.transform.localScale.y);
            Anim.Float(0, 1, (float)RoadFight.PopIn, u =>
            {
                if (Fig == null) return;
                art.localScale = from * (1 + .34f * u * u);
                art.localPosition = at + new Vector3(0, lift * u, 0);
                Tint(Color.Lerp(Color.white, new Color(2.1f, 1.15f, .45f, 1), u));
                foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, Feet.x, Feet.y, 0, 0);
                Shade(1 - .5f * u);
            }, Ease.Linear).OnComplete(Drop);
        }

        /// <summary>It is ice for a blink, and in pieces.</summary>
        void Shatter()
        {
            var art = Fig.ArtRoot;
            var from = art.localScale;
            fx.Splinter(this);
            Anim.Float(0, 1, .08f, u =>
            {
                if (Fig == null) return;
                art.localScale = from * (1 + .10f * u);
                Tint(Color.Lerp(new Color(.8f, 1.05f, 1.4f, 1), new Color(1.1f, 1.4f, 1.7f, 1), u));
                foreach (var r in Fig.Renderers) if (r != null && r != round) MaskClimbScreen.CardOn(r, Feet.x, Feet.y, 0, 0);
            }, Ease.Linear).OnComplete(Drop);
        }

        /// <summary>Eaten away from its feet up.</summary>
        void Burn()
        {
            var body = Fig.Body;
            if (body == null) { Drop(); return; }
            var mid = Mid(body, out _);
            float seed = Random.Range(1f, 50f);
            fx.Lick(Feet, Tall);
            Anim.Float(0, 1, small ? .5f : .75f, u =>
            {
                if (Fig == null || body == null) return;
                foreach (var r in Fig.Renderers)
                {
                    if (r == null || r == round) continue;
                    MaskClimbScreen.CardOn(r, Feet.x, Feet.y, 0, 0);
                    MaskClimbScreen.GoneOn(r, 1.25f, u, seed, 0, mid);
                }
                Shade(1 - Smooth(.35f, .9f, u));
            }, Ease.Linear).OnComplete(Drop);
        }

        sealed class Half { public Transform Pivot; public SpriteRenderer R; public Vector2 At, Speed; public float Spin, Turn, Kind; public bool Lies; }

        /// <summary>Cut through the middle: the upper half flies on with the arrow, the lower one is knocked off its feet.</summary>
        void Halve(int size)
        {
            var body = Fig.Body;
            if (body == null || small && fx.Flung > MostFlung) { Drop(); return; }
            fx.Flung++;
            var mid = Mid(body, out _);
            var heart = Design.FromWorld(body.transform.TransformPoint(new Vector3(mid.x, mid.y, 0)));
            float floor = Feet.y, seed = Random.Range(1f, 50f), hard = 1 + .2f * size, line = Random.Range(-.5f, .5f), tall = Tall;
            bool mirrored = body.transform.lossyScale.x < 0;
            var halves = new Half[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1 : -1;
                var out_ = new Vector2(-Mathf.Sin(line), Mathf.Cos(line)) * side;
                var h = halves[i] = new Half { Kind = 2.25f * side, At = heart + new Vector2(mirrored ? -out_.x : out_.x, -out_.y) * tall * .1f };
                h.Pivot = new GameObject("half").transform;
                h.Pivot.SetParent(world, false);
                h.Pivot.position = Design.World(h.At.x, h.At.y);
                var go = new GameObject("card");
                go.transform.SetParent(h.Pivot, false);
                h.R = go.AddComponent<SpriteRenderer>();
                h.R.sprite = body.sprite;
                h.R.flipX = body.flipX;
                h.R.sharedMaterial = MaskClimbScreen.CardMaterial;
                go.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
                go.transform.localScale = body.transform.lossyScale;
                h.R.sortingOrder = Design.Depth(floor) + (i == 0 ? 640 : 20);
                h.Speed = i == 0 ? new Vector2(Random.Range(300f, 520f) * hard, -Random.Range(420f, 640f) * hard) : new Vector2(Random.Range(60f, 170f) * hard, -Random.Range(120f, 240f));
                h.Spin = i == 0 ? -Random.Range(320f, 620f) : Random.Range(60f, 190f);
            }
            // The halves show the figure's own picture, and that goes with the figure: it stays, unseen, until they are gone.
            foreach (var r in Fig.Renderers) if (r != null) r.enabled = false;
            if (shade != null) shade.enabled = false;
            const float life = .95f;
            float last = 0;
            Anim.Float(0, 1, life, u =>
            {
                float dt = (u - last) * life;
                last = u;
                foreach (var h in halves)
                {
                    if (h.R == null) return;
                    if (!h.Lies)
                    {
                        h.Speed.y += 1900 * dt;
                        h.At += h.Speed * dt;
                        h.Turn += h.Spin * dt;
                        if (h.At.y > floor - tall * .08f && h.Speed.y > 0) { h.At.y = floor - tall * .08f; h.Lies = true; }
                    }
                    // On the road it lies flat, and is gone.
                    float gone = 1 - Smooth(.78f, 1, u);
                    h.Pivot.position = Design.World(h.At.x, h.At.y);
                    h.Pivot.localRotation = Quaternion.Euler(0, 0, h.Turn);
                    h.Pivot.localScale = new Vector3(gone, gone * (h.Lies ? .6f : 1), 1);
                    MaskClimbScreen.CardOn(h.R, h.At.x, floor, 0, 0);
                    MaskClimbScreen.GoneOn(h.R, h.Kind, u, seed, line, mid);
                }
            }, Ease.Linear).OnComplete(() =>
            {
                fx.Flung--;
                foreach (var h in halves) if (h.Pivot != null) Object.Destroy(h.Pivot.gameObject);
                Drop();
            });
        }

        /// <summary>Knocked out of the picture: up and away, over and over, some of them right past the eye.</summary>
        void Fling(float hard)
        {
            var body = Fig.Body;
            if (fx.Flung > MostFlung || body == null) { Drop(); return; }
            fx.Flung++;
            float floor = Feet.y, unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit, tall = Tall;
            var at = Heart;
            var pivot = new GameObject("flung").transform;
            pivot.SetParent(world, false);
            pivot.position = Design.World(at.x, at.y);
            Fig.ArtRoot.SetParent(pivot, true);
            var start = pivot.localScale;
            bool near = Random.value < .5f;
            body.sortingOrder = near ? RoadHero.Top + 60 : Design.Depth(floor) - 200;
            var speed = new Vector2(Random.Range(240f, 640f), -Random.Range(560f, 940f)) * hard;
            float spin = -Random.Range(300f, 760f), flip = Random.Range(8f, 15f), phase = Random.Range(-.5f, .5f), life = Random.Range(.85f, 1.1f), last = 0, angle = 0;
            Anim.Float(0, 1, life, u =>
            {
                if (pivot == null || body == null) return;
                float dt = (u - last) * life;
                last = u;
                speed.y += 1750 * dt;
                at += speed * dt;
                angle += spin * dt;
                float over = Mathf.Cos(phase + u * life * flip), size = Mathf.Lerp(1, near ? 1.7f : .6f, u);
                pivot.position = Design.World(at.x, at.y);
                pivot.localRotation = Quaternion.Euler(0, 0, angle);
                pivot.localScale = new Vector3(start.x * size * (Mathf.Abs(over) < .12f ? .12f : over), start.y * size, 1);
                MaskClimbScreen.CardOn(body, at.x, floor, 0, 0, dark: Smooth(floor + 20, floor + 190, at.y) * .92f);
                RoadHero.Oval(shade, at.x, floor, tall * .8f, floor - at.y, 1 - Smooth(.12f, .5f, u));
            }, Ease.Linear).OnComplete(() =>
            {
                fx.Flung--;
                if (pivot != null) Object.Destroy(pivot.gameObject);
                Drop();
            });
        }

        /// <summary>Over it goes, lies there for a moment, and is gone in its own dust.</summary>
        void GoOver()
        {
            var body = Fig.Body;
            if (body == null) { Drop(); return; }
            bool boss = Of.Of.Boss;
            float tall = Tall;
            var art = Fig.ArtRoot;
            // As it stands right now: leaning, reared up and bigger. From there it goes over.
            var rest = art.localPosition;
            var grown = art.localScale;
            float lean = Mathf.DeltaAngle(0, art.localEulerAngles.z);
            float thick = body.sprite.bounds.size.x * .17f * Mathf.Abs(body.transform.lossyScale.x) / Mathf.Max(.01f, Mathf.Abs(Fig.transform.localScale.y) * Mathf.Abs(grown.x));
            float life = boss ? 1.9f : .95f, down = boss ? .52f : .36f;
            bool landed = false, dusted = false;
            Fig.Order -= 160;
            Anim.Float(0, 1, life, u =>
            {
                if (Fig == null || body == null) return;
                // Slow off its feet, then faster and faster, and one small bounce.
                float t = Mathf.Clamp01(u / down), fall = t * t * t, bounce = u > down ? Mathf.Sin(Mathf.Clamp01((u - down) / .16f) * Mathf.PI) * 6 : 0;
                float shake = boss && t < .5f ? Mathf.Sin(u * life * 70) * 3 * (1 - t * 2) : 0;
                art.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(lean, 84, fall) - bounce + shake);
                art.localPosition = Vector3.Lerp(rest, new Vector3(0, thick, 0), t);
                art.localScale = Vector3.Lerp(grown, Vector3.one, t);
                if (!landed && t >= 1)
                {
                    landed = true;
                    fx.Dust(Feet.x + tall * .45f, Feet.y, boss ? 13 : 4);
                    Sfx.Play("thud", boss ? .6f : .95f);
                    if (boss) GameRoot.I?.Kick(0, 14);
                }
                float gone = Smooth(.84f, 1, u);
                if (!dusted && gone > 0)
                {
                    dusted = true;
                    for (int i = 0; i < (boss ? 4 : 2); i++) fx.Dust(Feet.x + tall * (.15f + .28f * i), Feet.y + 6 - 5 * (i % 2), boss ? 12 : 6);
                }
                art.localScale *= 1 - gone;
                foreach (var r in Fig.Renderers)
                {
                    if (r == null || r == round) continue;
                    MaskClimbScreen.CardOn(r, Feet.x, Feet.y, 0, 0);
                }
                Shade((1 - .8f * Smooth(0, down, u)) * (1 - gone));
            }, Ease.Linear).OnComplete(Drop);
        }

        public void Drop()
        {
            if (Fig != null) Object.Destroy(Fig.gameObject);
            if (shade != null) Object.Destroy(shade.gameObject);
            Fig = null;
            shade = null;
        }
    }
}
