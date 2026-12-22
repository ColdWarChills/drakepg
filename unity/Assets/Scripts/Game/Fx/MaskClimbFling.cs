using Drakepg.Rules;
using UnityEngine;
using static Drakepg.Rules.MaskClimb;
using static Drakepg.ClimbMask;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Drakepg
{
    // A small one struck down is knocked out of the crowd (2026-12-23, "that umpf that's in ball x pit like gameplay"): the
    // whole cut-out flies off the way the blow went, turns over and over as card does, comes down past the edge of the road
    // and falls out of the light. Fire burns it up on the way, the skull riddles it. The bigger ones keep their own ends
    // (MaskClimbFalls.cs). Drawing only.
    public sealed partial class MaskClimbScreen
    {
        const int MostFlung = 46;
        int flung;

        void Fling(Actor a, int id, Vector2 way, float floor, int by)
        {
            var f = a.Fig;
            var body = f.Body;
            if (a.Shadow != null) a.Shadow.gameObject.SetActive(false);
            if (flung >= MostFlung || body == null)
            {
                Object.Destroy(f.gameObject);
                if (a.Shade != null) Object.Destroy(a.Shade.gameObject);
                return;
            }
            flung++;
            float tall = f.TopY, unit = Mathf.Abs(body.transform.lossyScale.y) * Design.PixelsPerUnit;
            var mid = new Vector4(0, tall * .5f / Mathf.Max(.01f, unit), unit, tall);
            var at = Design.FromWorld(body.transform.TransformPoint(new Vector3(mid.x, mid.y, 0)));
            f.SetTint(Color.white);
            var pivot = new GameObject("flung").transform;
            pivot.SetParent(World, false);
            pivot.position = Design.World(at.x, at.y);
            f.ArtRoot.SetParent(pivot, true);
            var start = pivot.localScale;
            // Toward the eye and over the front edge, or back over the crowd into the cut.
            bool near = Random.value < .62f;
            body.sortingOrder = near ? view.FigureOrder(floor + 150, id) + 40 : view.FigureOrder(floor - 40, id);
            var speed = new Vector2(way.x * 250 + Random.Range(-190f, 190f), -Random.Range(430f, 760f) + Mathf.Min(0, way.y) * 180);
            float spin = (speed.x >= 0 ? -1 : 1) * Random.Range(260f, 620f), flip = Random.Range(9f, 17f), phase = Random.Range(-.5f, .5f);
            float seed = Random.Range(1f, 50f), turn = 0, life = Random.Range(.82f, 1f), last = 0, to = near ? 1.42f : .66f, edge = near ? floor + 34 : floor - 60;
            int how = by == Fire ? 1 : by == Dead ? 4 : 0;
            Anim.Float(0, 1, life, u =>
            {
                if (pivot == null || body == null) return;
                float dt = (u - last) * life;
                last = u;
                speed.y += 2050 * dt;
                at += speed * dt;
                turn += spin * dt;
                float over = Mathf.Cos(phase + u * life * flip), size = Mathf.Lerp(1, to, u);
                pivot.position = Design.World(at.x, at.y);
                pivot.localRotation = Quaternion.Euler(0, 0, turn);
                pivot.localScale = new Vector3(start.x * size * (Mathf.Abs(over) < .12f ? .12f : over), start.y * size, 1);
                CardOn(body, at.x, floor, dark: Smooth(edge, edge + 190, at.y) * .92f);
                if (how != 0) GoneOn(body, how, Smooth(.22f, how == 1 ? .95f : .8f, u), seed, 0, mid);
                if (a.Shade != null) LayShade(a.Shade, body.sprite, new Vector2(at.x, floor), Mathf.Max(0, floor - at.y), unit, unit * .6f, tall, .55f * (1 - Smooth(.12f, .5f, u)));
            }, Ease.Linear).OnComplete(() =>
            {
                flung--;
                if (pivot != null) Object.Destroy(pivot.gameObject);
                if (f != null) Object.Destroy(f.gameObject);
                if (a.Shade != null) Object.Destroy(a.Shade.gameObject);
            });
        }
    }
}
