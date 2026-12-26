using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Drakepg
{
    // The Mammoth's trunk (2026-12-26; RoadFoeSneeze.cs says when it does what): no cut piece like all the rest of a monster, but a tube that is bent and blown up anew for every
    // picture (Resources/Fx/MonsterTrunk.cginc), in the same colours, light and ink. It hangs on the head and swings after it: every joint of it has a weight of its own, the
    // tip the most. Turned round with the head it flies over in one arc.
    public sealed partial class PaperMonster
    {
        /// <summary>What never changes about it (Resources/Data/foes.json): which way it grows out of the face, degrees (0 ahead, 90 down), its length and half its thickness in
        /// hundredths of the monster's height, its colours.</summary>
        sealed class Hose
        {
            public float Way, Long, Thick;
            public Color Light, Base, Shade, Crease, TipLight, Tip, TipShade;
        }

        // One way to hold it: `Way` and `Long` as above, `Red` how much of its end is sore, `Tight` how much its skin is stretched; and at seven joints from the root to the
        // tip how far it is bent off `Way` (over 0 = down, for one that looks to the right) and how thick it is there.
        sealed class Held
        {
            public float Way, Long, Red, Tight, Wide;
            public float[] Bend, Thick;
        }
        const int Joints = 7, Sections = 44;
        static readonly Held Hangs = new Held { Way = 84, Long = 56, Red = 7.8f, Bend = new float[] { 0, 5, 5, -4, -27, -62, -84 }, Thick = new[] { 1, .98f, .88f, .76f, .66f, .57f, .62f } };
        static readonly Held Lifts = new Held { Way = 40, Long = 66, Red = 7.9f, Tight = .1f, Bend = new float[] { 0, 0, -20, -50, -77, -93, -100 }, Thick = new[] { 1, 1.08f, 1.32f, 1.55f, 1.30f, .80f, .62f } };
        static readonly Held Full = new Held { Way = 10, Long = 74, Red = 7.4f, Tight = 1, Bend = new float[] { 0, -18, -30, -32, -29, -25, -24 }, Thick = new[] { 1, .95f, 2.05f, 3.25f, 2.90f, 1.20f, .62f } };
        static readonly Held Horn = new Held { Way = 6, Long = 62, Red = 16, Wide = 1, Bend = new float[] { 0, 0, 1, 2, 3, 3, 2 }, Thick = new[] { 1, .88f, .77f, .74f, .90f, 1.25f, 2 } };
        static readonly Held Curled = new Held { Way = 50, Long = 52, Red = 7.4f, Bend = new float[] { 0, -17, -47, -85, -123, -153, -170 }, Thick = Hangs.Thick };

        /// <summary>How full of air its trunk is (0 to 1); how much it blows, stretched out like a horn; how much it whizzes about like a balloon somebody has let go; how much
        /// it is curled up, its tip asking what that was.</summary>
        public float Air, Blow, Loose, Curl;
        /// <summary>As a horn it is only so much of its length: there is not always room for all of it before its face.</summary>
        public float Room = 1;

        // How this one's hangs now: the direction and the thickness at each joint, with how fast they change.
        sealed class Swinging
        {
            public readonly float[] Way = new float[Joints], WaySpeed = new float[Joints], To = new float[Joints], Thick = new float[Joints], ThickSpeed = new float[Joints], ThickTo = new float[Joints];
            public float Long, LongSpeed, Red, Tight, Wide, Since, Time;
            // How many times round it has gone, in degrees; which way the head looked last.
            public float Laps;
            public bool Hung, Back;
        }
        Swinging swing;

        // One tube, joint by joint, for the picture that is painted right now.
        static readonly Vector2[] mid = new Vector2[Sections + 1], across = new Vector2[Sections + 1];
        static readonly float[] half = new float[Sections + 1], lit = new float[Sections + 1];
        static readonly int SkinLightId = Shader.PropertyToID("_SkinLight"), SkinBaseId = Shader.PropertyToID("_SkinBase"), SkinShadeId = Shader.PropertyToID("_SkinShade"), SkinCreaseId = Shader.PropertyToID("_SkinCrease"),
            TipLightId = Shader.PropertyToID("_TipLight"), TipBaseId = Shader.PropertyToID("_TipBase"), TipShadeId = Shader.PropertyToID("_TipShade"), TrunkInkId = Shader.PropertyToID("_TrunkInk"), TrunkId = Shader.PropertyToID("_Trunk");

        /// <summary>It has one.</summary>
        public bool HasTrunk => swing != null;
        Vector2 tipAt, tipWay = Vector2.right;
        /// <summary>Where the end of it is in the picture just painted, in the picture's own units from the middle between its feet, y up; and which way it points there.</summary>
        public Vector2 Tip => (tipAt - V(50 * aspect, 100)) * V(1, -1) * PrintSize.y * .01f;
        public Vector2 TipWay => tipWay * V(1, -1);

        static Hose ReadHose(JToken p)
        {
            Color Of(JToken hex) => Design.Hex(Convert.ToInt32((string)hex, 16));
            JToken skin = p["skin"], tip = p["tip"];
            return new Hose
            {
                Way = (float)p["way"], Long = (float)p["long"], Thick = (float)p["thick"],
                Light = Of(skin[0]), Base = Of(skin[1]), Shade = Of(skin[2]), Crease = Of(skin[3]), TipLight = Of(tip[0]), Tip = Of(tip[1]), TipShade = Of(tip[2])
            };
        }

        void Unhang()
        {
            Air = Blow = Loose = Curl = 0;
            Room = 1;
            if (swing != null) (swing.Hung, swing.Laps) = (false, 0);
        }

        // Where every joint wants to be, and how it gets there. `turn`: how far the head is turned now, degrees.
        void Swing(Hose of, float turn)
        {
            var s = swing;
            float dt = Mathf.Min(.1f, s.Since);
            s.Since = 0;
            s.Time += dt;
            float air = Mathf.Clamp01(Air), up = air < .4f ? air / .4f : (air - .4f) / .6f, free = (1 - air) * (1 - Blow) * (1 - Curl) * (1 - Loose);
            Held a = air < .4f ? Hangs : Lifts, b = air < .4f ? Lifts : Full;
            float Mix(float hangs, float lifts, float curled, float horn) => Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(hangs, lifts, up), curled, Curl), horn, Blow);
            float way = Mix(a.Way, b.Way, Curled.Way, Horn.Way) + of.Way - Hangs.Way + 38 * Loose * Mathf.Sin(s.Time * 21), k = of.Long / Hangs.Long;
            float to = Mix(a.Long, b.Long, Curled.Long, Horn.Long * Room) * k, soft = 1 - Mathf.Exp(-22 * dt), quick = 1 - Mathf.Exp(-45 * dt);
            // Turned round it points the other way.
            bool back = Nod < 0;
            float root = back ? turn - 180 - way : turn + way;
            if (s.Hung && back != s.Back)
            {
                // Raised it flies over the head as that is knocked round; else it goes the short way.
                float now = s.Way[0];
                bool over = back && air + Blow > .3f;
                s.Laps = over ? -360 * Mathf.Ceil((root - now) / 360) : -360 * Mathf.Round((root - now) / 360);
            }
            s.Back = back;
            for (int i = 0; i < Joints; i++)
            {
                float far = i / (Joints - 1f), bend = Mix(a.Bend[i], b.Bend[i], Curled.Bend[i], Horn.Bend[i]);
                // It swings with its steps, and a little as it stands; full to bursting it trembles; let go it lashes about.
                bend += free * far * (walking * 13 * Mathf.Sin(step * Mathf.PI * 2 - i * .55f) + (1 - walking) * 5 * Mathf.Sin(s.Time * 1.7f - i * .5f));
                bend += air * air * air * (1 - Blow) * 2.6f * Mathf.Sin(s.Time * 61 + i * 1.9f) + Blow * far * 5 * Mathf.Sin(s.Time * 83 - i);
                bend += Loose * far * (88 * Mathf.Sin(s.Time * 34 - i * 1.15f) + 46 * Mathf.Sin(s.Time * 23 + i * .7f));
                s.To[i] = root + s.Laps + (back ? -bend : bend);
                s.ThickTo[i] = Mix(a.Thick[i], b.Thick[i], Curled.Thick[i], Horn.Thick[i]) * (1 + .035f * air * air * Mathf.Sin(s.Time * 47 + i * 2.1f));
            }
            if (!s.Hung)
            {
                s.Hung = true;
                s.Laps = 0;
                s.Time = 0;
                Array.Copy(s.To, s.Way, Joints);
                Array.Copy(s.ThickTo, s.Thick, Joints);
                Array.Clear(s.WaySpeed, 0, Joints);
                Array.Clear(s.ThickSpeed, 0, Joints);
                (s.Long, s.LongSpeed) = (to, 0);
                soft = quick = 1;
            }
            int n = Mathf.Clamp(Mathf.CeilToInt(dt * 120), 0, 12);
            float h = n > 0 ? dt / n : 0;
            for (; n > 0; n--)
            {
                for (int i = 0; i < Joints; i++)
                {
                    float far = i / (Joints - 1f), stiff = Mathf.Lerp(1500, 210, far) * (1 + 2.5f * Blow + 1.5f * Loose), brake = 2 * Mathf.Lerp(.90f, .42f, far) * Mathf.Sqrt(stiff);
                    s.WaySpeed[i] += ((s.To[i] - s.Way[i]) * stiff - s.WaySpeed[i] * brake) * h;
                    s.Way[i] += s.WaySpeed[i] * h;
                    float tough = 620 * (1 + 3 * Blow);
                    s.ThickSpeed[i] += ((s.ThickTo[i] - s.Thick[i]) * tough - s.ThickSpeed[i] * .78f * Mathf.Sqrt(tough)) * h;
                    s.Thick[i] += s.ThickSpeed[i] * h;
                }
                s.LongSpeed += ((to - s.Long) * 760 - s.LongSpeed * 25) * h;
                s.Long += s.LongSpeed * h;
            }
            s.Red += (Mix(a.Red, b.Red, Curled.Red, Horn.Red) - s.Red) * quick;
            s.Tight += (Mix(a.Tight, b.Tight, 0, 0) - s.Tight) * soft;
            s.Wide += (Blow - s.Wide) * quick;
        }

        // Its thickness goes smoothly from joint to joint.
        float ThickAt(float at)
        {
            int k = Mathf.Clamp((int)at, 0, Joints - 2);
            float u = at - k, b = swing.Thick[k], c = swing.Thick[k + 1], a = swing.Thick[Mathf.Max(0, k - 1)], d = swing.Thick[Mathf.Min(Joints - 1, k + 2)];
            return Mathf.Max(.30f, b + .5f * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a))));
        }

        /// <summary>The trunk, out of `root` on the face. Between two GL.Begin of the cut pieces (pass 0).</summary>
        void Trunk(Part p, Vector2 root, float turn)
        {
            var of = p.Hose;
            var s = swing;
            Swing(of, turn);
            var at = root;
            float each = s.Long / Sections;
            for (int i = 0; i <= Sections; i++)
            {
                float u = i * (Joints - 1f) / Sections;
                int k = Mathf.Min(Joints - 2, (int)u);
                var way = Dir(Mathf.Lerp(s.Way[k], s.Way[k + 1], u - k));
                mid[i] = at;
                across[i] = V(-way.y, way.x);
                half[i] = ThickAt(u) * of.Thick;
                // The light comes from the upper left: the picture is mirrored on the road.
                lit[i] = -.6f * across[i].x - .8f * across[i].y;
                at += way * each;
            }
            tipWay = Dir(s.Way[Joints - 1]);
            tipAt = mid[Sections] + tipWay * (.3f * half[Sections]);

            material.SetColor(SkinLightId, of.Light);
            material.SetColor(SkinBaseId, of.Base);
            material.SetColor(SkinShadeId, of.Shade);
            material.SetColor(SkinCreaseId, of.Crease);
            material.SetColor(TipLightId, of.TipLight);
            material.SetColor(TipBaseId, of.Tip);
            material.SetColor(TipShadeId, of.TipShade);
            material.SetColor(TrunkInkId, inked ? RoadBody.Ink : Design.Hex(0x2a1c1a));
            material.SetVector(TrunkId, new Vector4(s.Long * pixels, 1 - s.Red / Mathf.Max(1, s.Long), Mathf.Clamp01(s.Tight), 0));
            GL.End();
            if (inked)
            {
                float off = (2.6f + .012f * drawn) * 100 / drawn;
                material.SetPass(7);
                GL.Begin(GL.TRIANGLES);
                Tube(0, 0, V(off * .8f, off));
                GL.End();
            }
            const float Line = .47f;
            material.SetPass(6);
            GL.Begin(GL.TRIANGLES);
            Tube(1, Line, Vector2.zero);
            Tube(0, -Line, Vector2.zero);
            // Under its root there is no edge: a disc in the face's own colour.
            Patch(3, 0, root, V(half[0], 0), V(0, half[0]), half[0] * .97f);
            GL.End();
            material.SetPass(0);
            GL.Begin(GL.TRIANGLES);
        }

        // All of it once, `more` thicker: in ink (1), or in its colours. The line begins a little way from the face.
        void Tube(int ink, float more, Vector2 off)
        {
            float Room(int i) => more * Mathf.Clamp01((i / (float)Sections - .075f) / .10f);
            for (int i = more > 0 ? 3 : 0; i < Sections; i++)
            {
                Rib(i, 1, Room(i), ink, off); Rib(i, -1, Room(i), ink, off); Rib(i + 1, 1, Room(i + 1), ink, off);
                Rib(i + 1, 1, Room(i + 1), ink, off); Rib(i, -1, Room(i), ink, off); Rib(i + 1, -1, Room(i + 1), ink, off);
            }
            // Its round end, and the hole in that.
            float r = half[Sections] + more, deep = Mathf.Lerp(.5f, .22f, swing.Wide) * half[Sections] + more;
            var end = mid[Sections] + off;
            Patch(1, ink, end, tipWay * deep, across[Sections] * r, r, 0);
            if (ink == 0 && more < 0) Patch(2, 0, end + tipWay * (.06f * r), tipWay * (Mathf.Lerp(.20f, .30f, swing.Wide) * r), across[Sections] * (Mathf.Lerp(.60f, .80f, swing.Wide) * r), r * .4f);
        }

        void Rib(int i, float side, float more, int ink, Vector2 off)
        {
            // (A little beyond its edge, so that the edge itself can be soft.)
            float r = half[i] + more, px = r * pixels, v = side * (1 + 1.2f / Mathf.Max(1, px));
            GL.MultiTexCoord3(0, i / (float)Sections, v * px, px);
            GL.MultiTexCoord3(1, lit[i], 0, ink);
            // (Its shadow comes out from under it: at the root there is none.)
            Vertex(mid[i] + across[i] * (v * r) + off * Mathf.Clamp01((i / (float)Sections - .04f) / .16f));
        }

        // Something round: `x` and `y` are its two half axes, `r` how big it is for its edge; `from` 0: only its half towards `x`.
        void Patch(int what, int ink, Vector2 at, Vector2 x, Vector2 y, float r, float from = -1.25f)
        {
            void Corner(float u, float v)
            {
                GL.MultiTexCoord3(0, u, v, r * pixels);
                GL.MultiTexCoord3(1, lit[Sections], what, ink);
                Vertex(at + x * u + y * v);
            }
            const float To = 1.25f;
            Corner(from, -To); Corner(To, -To); Corner(To, To);
            Corner(To, To); Corner(from, To); Corner(from, -To);
        }
    }
}
