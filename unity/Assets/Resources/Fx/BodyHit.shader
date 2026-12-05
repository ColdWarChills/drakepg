// Element hits that land on a fighter the way game effects are made (Fx/FxBodySplash.cs, Fx.BodyHit), drawn over the body
// and round it through its shape map (Fx/FxBodyShape.cs), in smooth time. As stylized effects are built: a flash where it
// lands (a bloom of light, a ring thrown out, the body lit white); shapes that grow out of the body with a little
// overshoot instead of popping in; colours from a ramp over one strength (a hot or pale heart, a deep edge), in flat bands
// like layers of paper (`_Smooth` 0) or smooth (1); soft edges; light added round them; bits on top (embers, glints,
// slivers); and a slower end that breaks or eats the shapes away instead of fading them.
// Mode 0 fire: flames licking up off the body from where it landed, spreading round its outline, the body lit warm and
// scorched with an ember line, embers rising, smoke at the end. Mode 1 ice: crystals growing out of the outline round the
// hit (big near it, small further on), faceted and lit from inside as they grow, frost feathering over the body with
// glints, then they crack, break into slivers that fall and land by the feet, and a cold mist sinks off.
// `_T` seconds since the hit; `_Hit` xy where it landed (design px from the feet in the picture's own space), w its power
// 0-1; `_P` x the body's height (px), y a number of its own. Premultiplied output, light added on top.
Shader "Drakepg/BodyHit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _BendXf ("Bend object to figure", Vector) = (0,0,0,0)
        [PerRendererData] _BendJ ("Bend joints", Vector) = (0,0,0,0)
        [PerRendererData] _BendA0 ("Bend legs", Vector) = (1,0,0,1)
        [PerRendererData] _BendA1 ("Bend body", Vector) = (1,0,0,1)
        [PerRendererData] _BendA2 ("Bend head", Vector) = (1,0,0,1)
        [PerRendererData] _BendT01 ("Bend t01", Vector) = (0,0,0,0)
        [PerRendererData] _BendT2 ("Bend t2", Vector) = (0,0,0,0)
        [PerRendererData] _BendWave ("Bend wave", Vector) = (0,0,0,1)
        [PerRendererData] _UvRect ("Sprite rect in uv", Vector) = (0,0,1,1)
        [PerRendererData] _PivotUv ("Pivot in uv", Vector) = (0.5,0,0,0)
        [PerRendererData] _Px ("One design px in uv", Vector) = (0.004,0.004,0,0)
        [PerRendererData] _Grow ("Quad grown by", Float) = 1.7
        [PerRendererData] _GrowAt ("Grown about: object xy, uv zw", Vector) = (0,0,0,0)
        [PerRendererData] _Mode ("0 fire, 1 ice", Float) = 0
        [PerRendererData] _T ("Seconds since the hit", Float) = 0
        [PerRendererData] _P ("Height, seed", Vector) = (200,0,0,0)
        [PerRendererData] _Shape ("Shape map (Fx/FxBodyShape.cs)", 2D) = "black" {}
        [PerRendererData] _Hit ("Where it landed, -, power", Vector) = (0,0,0,1)
        [PerRendererData] _ShapeInfo ("Shape map px, flip, texel", Vector) = (1,1,0.002,0.002)
        [PerRendererData] _Smooth ("Ramp: 0 bands, 1 smooth", Float) = 0
        [PerRendererData] _Style ("0 game look, 1 cut paper, 2 folded, 3 torn, 4 stop-motion, 5 pop-up, 6 folded and cut, 7 puppet, 8-11 cut to the body", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex HitVert
            #pragma fragment HitFrag
            #pragma target 3.5
            #include "UnitySprites.cginc"
            #include "Bend.cginc"

            float4 _UvRect;
            float4 _PivotUv;
            float4 _Px;
            float _Grow;
            float4 _GrowAt;
            float _Mode;
            float _T;
            float4 _P;
            float4 _Hit;
            sampler2D _Shape;
            float4 _ShapeInfo;
            float _Smooth;
            float _Style;

            // Design px per screen pixel (set at the top of HitFrag: gradients can't be taken in loops and branches), and
            // the light added on top of what is laid over.
            static float gAA = 0.5;
            static float3 gAdd = 0;

            // How much of a screen pixel is inside an edge x design px away: never a cut.
            float Cov(float x) { return saturate(x / gAA + 0.5); }
            // The same, softened over w px.
            float Soft(float x, float w) { return saturate(x / max(w, gAA) + 0.5); }

            v2f HitVert(appdata_t IN)
            {
                // Grown about the picture's middle (room on every side, below the feet too), then bent with the body.
                IN.vertex.xy = _GrowAt.xy + (IN.vertex.xy - _GrowAt.xy) * _Grow;
                IN.vertex = BendVertex(IN.vertex);
                return SpriteVert(IN);
            }

            float Hash(float n) { return frac(sin(n * 127.1 + 311.7) * 43758.5453); }
            float Hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // Smooth value noise, 0-1, and four layers of it.
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), u.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), u.x), u.y);
            }
            float Fbm(float2 p)
            {
                float v = 0, w = 0.5;
                for (int i = 0; i < 4; i++) { v += VNoise(p) * w; p = p * 2.03 + 17.13; w *= 0.5; }
                return v / 0.9375;
            }

            // Cells: x the distance to the nearest cell's point, y how far on to the next (0 on an edge), z its number;
            // `rel` from p to that point (cell units).
            float3 CellsRel(float2 p, out float2 rel)
            {
                float2 i = floor(p), f = frac(p);
                float d1 = 8, d2 = 8, id = 0;
                rel = 0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 o = float2(x, y);
                        float2 r = o + Hash22(i + o) - f;
                        float d = dot(r, r);
                        if (d < d1) { d2 = d1; d1 = d; id = Hash2(i + o); rel = r; }
                        else if (d < d2) d2 = d;
                    }
                return float3(sqrt(d1), sqrt(d2) - sqrt(d1), id);
            }

            float EaseOut(float x) { x = saturate(x); return 1 - (1 - x) * (1 - x) * (1 - x); }
            // Out with a little overshoot, for things that grow.
            float EaseBack(float x) { x = saturate(x); float y = x - 1; return 1 + 2.7 * y * y * y + 1.7 * y * y; }

            // A colour over 0-1 through five stops: flat bands with softened steps (`_Smooth` 0) or smooth (1).
            float3 Ramp5(float v, float3 c0, float3 c1, float3 c2, float3 c3, float3 c4)
            {
                float x = saturate(v) * 4;
                float i = min(floor(x), 3);
                float f = x - i;
                f = lerp(smoothstep(0.38, 0.62, f), f, _Smooth);
                float3 a = i < 0.5 ? c0 : i < 1.5 ? c1 : i < 2.5 ? c2 : c3;
                float3 b = i < 0.5 ? c1 : i < 1.5 ? c2 : i < 2.5 ? c3 : c4;
                return lerp(a, b, f);
            }

            // Lays a colour over (straight alpha).
            void Over(inout float3 c, inout float a, float3 nc, float na)
            {
                na = saturate(na);
                float o = na + a * (1 - na);
                c = o > 1e-4 ? (nc * na + c * a * (1 - na)) / o : nc;
                a = o;
            }

            // Between the picture's px (from the feet) and the shape map's uv.
            float2 PosOfSu(float2 su) { return (lerp(_UvRect.xy, _UvRect.zw, su) - _PivotUv.xy) / _Px.xy; }
            float2 SuOfPos(float2 pos) { return (_PivotUv.xy + pos * _Px.xy - _UvRect.xy) / (_UvRect.zw - _UvRect.xy); }
            float4 ShapeRaw(float2 su) { return tex2Dlod(_Shape, float4(su, 0, 0)); }

            // The shape at pos: d px inside the outline (minus outside), n the way out (unit), T the half thickness there,
            // e the nearest outline point. Past the picture's own rect, measured to the border's nearest outline point.
            void ShapeAt(float2 pos, out float d, out float2 n, out float T, out float2 e)
            {
                float2 su = SuOfPos(pos);
                float2 sc = saturate(su);
                float4 m = ShapeRaw(sc);
                e = PosOfSu(m.gb);
                T = max(m.a * _ShapeInfo.x, 1);
                if (any(su != sc) || m.r < -900)
                {
                    float2 v = pos - e;
                    float l = length(v);
                    d = -l;
                    n = l > 1e-3 ? v / l : float2(0, 1);
                    return;
                }
                float2 tx = _ShapeInfo.zw;
                float2 g = float2(ShapeRaw(sc + float2(tx.x, 0)).r - ShapeRaw(sc - float2(tx.x, 0)).r,
                    ShapeRaw(sc + float2(0, tx.y)).r - ShapeRaw(sc - float2(0, tx.y)).r);
                float gl = length(g);
                float2 toE = (m.gb - sc) / tx;
                n = gl > 0.15 ? -g / gl : (length(toE) > 1e-3 ? normalize(toE) : float2(0, 1));
                d = m.r * _ShapeInfo.x;
            }

            // The nearest outline point to pos and the way out there, from one look at the map.
            void QuickShape(float2 pos, out float2 e, out float2 n)
            {
                float2 su = SuOfPos(pos);
                float4 m = ShapeRaw(saturate(su));
                e = PosOfSu(m.gb);
                float2 v = pos - e;
                float l = length(v);
                bool inside = m.r > 0 && all(su == saturate(su));
                n = l > 1e-3 ? (inside ? -v / l : v / l) : float2(0, 1);
            }

            // Signed px inside the outline at pos, from one look at the map.
            float DistAt(float2 pos)
            {
                float2 su = SuOfPos(pos);
                float4 m = ShapeRaw(saturate(su));
                if (any(su != saturate(su)) || m.r < -900) return -length(pos - PosOfSu(m.gb));
                return m.r * _ShapeInfo.x;
            }

            // How far the hit travels to reach pos: nearer along the outline than through the middle, and ragged, so a
            // front runs round the body's own shape first.
            float Travel(float2 pos, float d, float T, float seed)
            {
                return length(pos - _Hit.xy) * lerp(0.6, 1, saturate(d / max(T, 1))) * (0.85 + 0.3 * VNoise(pos / 16 + seed));
            }

            // The flash where it lands: a bloom of light, a thin ring thrown out, the body lit white round it.
            void Impact(float2 pos, float d, float t, float H, float pw, float3 hot, float3 ring)
            {
                float r = length(pos - _Hit.xy);
                float k = saturate(t / 0.14);
                float bloom = exp(-pow(r / (H * (0.07 + 0.06 * pw) * (0.6 + 0.9 * k)), 2)) * (1 - k) * (1 - k);
                gAdd += hot * 1.2 * bloom;
                float kr = saturate(t / 0.3);
                float R = H * (0.22 + 0.36 * pw) * EaseOut(kr);
                float w = lerp(4.5, 1.2, kr);
                gAdd += ring * 0.8 * (1 - kr) * (1 - kr) * saturate(1 - abs(r - R) / max(w, gAA));
                gAdd += float3(1, 1, 1) * 0.5 * Cov(d) * exp(-r / (H * 0.25)) * pow(saturate(1 - t / 0.12), 2);
            }

            // ---- Fire ----

            // The flames' strength at pos: rising off the burning patch round the hit (the body, near where it landed), so
            // they cover it and lick up over its top; `Hf` how high, `Rb` the patch's reach.
            float FlameSource(float2 pos, float Hf, float Rb)
            {
                float S = 0;
                for (int k = 0; k < 5; k++)
                {
                    float s = k / 4.0;
                    float2 p = pos - float2(0, s * Hf);
                    float dp = DistAt(p);
                    float reach = length(p - _Hit.xy);
                    float src = Soft(dp + 3, 3) * saturate(1.25 - reach / max(Rb, 1));
                    // and off the outline round it, so it burns up over the top of the body
                    src = max(src, Soft(4 - abs(dp), 2.5) * saturate(1.3 - reach / max(Rb * 1.15, 1)));
                    S = max(S, src * (1 - s * 0.62));
                }
                return S;
            }

            void FireHit(float2 pos, float t, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float d = DistAt(pos);
                float inBody = Cov(d);
                float r = length(pos - _Hit.xy);
                float env = EaseOut(t / 0.12) * (1 - smoothstep(0.5, 0.95, t));
                float Rb = H * (0.15 + 0.1 * pw) * (0.55 + 0.45 * EaseOut(t / 0.2));
                float Hf = H * (0.26 + 0.16 * pw);
                float3 c0 = float3(0.5, 0.07, 0.05), c1 = float3(0.88, 0.24, 0.06), c2 = float3(1, 0.53, 0.1);
                float3 c3 = float3(1, 0.84, 0.32), c4 = float3(1, 0.98, 0.88);
                float wide = saturate(1.3 - length(pos - _Hit.xy - float2(0, Hf * 0.4)) / (Rb + Hf * 0.9));

                // The body lit warm round the fire, and left sooty where it burned.
                gAdd += float3(1, 0.55, 0.2) * 0.2 * inBody * wide * wide * env;
                float soot = Soft((Fbm(pos / 8 + seed) + (1 - r / (H * 0.32)) - 1.05) * 30, 1.5);
                Over(c, a, float3(0.12, 0.07, 0.05), 0.42 * inBody * soot * smoothstep(0.15, 0.35, t) * (1 - smoothstep(0.85, 1.15, t)));

                // Smoke rising off the top of the fire late on, behind the flames.
                float ts = t - 0.3;
                if (ts > 0)
                {
                    float sm = Fbm(pos / 15 + float2(0, -t * 1.7) + seed * 2.1);
                    float zone = saturate(1.3 - length(pos - (_Hit.xy + float2(0, Hf * 1.1 + ts * 50))) / (Rb * 1.3));
                    float env2 = smoothstep(0, 0.2, ts) * (1 - smoothstep(0.45, 0.8, ts));
                    Over(c, a, float3(0.3, 0.26, 0.25), 0.26 * smoothstep(0.5, 0.72, sm) * zone * zone * env2);
                }

                // The flames: rising, swirled noise over the burning patch, coloured off the ramp (deep red at the
                // tips, a white heart low down), eaten away as they die.
                float S = FlameSource(pos, Hf, Rb);
                // Tall, thin noise rising fast: tongues; three layers only, so no specks.
                float2 q = float2(pos.x / 9, pos.y / 34 - t * 3.4);
                q.x += (VNoise(pos / 28 + float2(0, -t * 1.5) + seed) - 0.5) * 1.3;
                float N = (VNoise(q + seed * 1.7) * 0.6 + VNoise(q * 2.1 + 5.3) * 0.28 + VNoise(q * 4.3 + 9.1) * 0.12);
                float I = S * (0.25 + 1.15 * N) - (1 - env) * 1.2;
                float fa = smoothstep(0.34, 0.41, I);
                Over(c, a, Ramp5((I - 0.36) / 0.6, c0, c1, c2, c3, c4), fa);
                gAdd += float3(1, 0.45, 0.12) * (0.18 * S + 0.15 * wide * wide) * env * (1 - 0.6 * fa);

                // Embers flung up off it, wobbling, winking out.
                for (int i = 0; i < 18; i++)
                {
                    float fi = i + seed * 2.3;
                    float ang = Hash(fi * 1.3) * 6.2832;
                    float2 p0 = _Hit.xy + float2(cos(ang), sin(ang)) * H * 0.3 * sqrt(Hash(fi * 2.1));
                    float t0 = 0.04 + Hash(fi * 3.7) * 0.35;
                    float life = lerp(0.45, 0.9, Hash(fi * 4.1));
                    float tau = t - t0;
                    if (tau < 0 || tau > life) continue;
                    float k = tau / life;
                    float2 cp = p0 + float2(sin(tau * 7 + fi) * 6 + (Hash(fi * 7.9) - 0.5) * 90 * tau, tau * lerp(90, 190, Hash(fi * 5.3)) - 90 * tau * tau);
                    float rad = lerp(1.3, 2.6, Hash(fi * 6.1)) * (1 - k * 0.6);
                    float dd = length(pos - cp);
                    float tw = 0.75 + 0.25 * sin(tau * 40 + fi * 3);
                    Over(c, a, lerp(float3(1, 0.96, 0.75), float3(1, 0.5, 0.1), k), Soft(rad - dd, 0.8) * (1 - k) * tw);
                    gAdd += float3(1, 0.5, 0.12) * 0.5 * exp(-dd / 4) * (1 - k) * tw;
                }

                Impact(pos, d, t, H, pw, float3(1, 0.85, 0.55), float3(1, 0.6, 0.2));
            }

            // ---- Ice ----

            // Crystal i of the cluster growing out of the body round the hit: its root, way, length, half width, when it
            // is born and when it breaks.
            void Spike(float i, out float2 base, out float2 dir, out float L, out float W, out float born, out float tS)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float fi = i + seed * 1.71;
                float ang = i / 7 * 6.2832 + (Hash(fi * 1.1) - 0.5) * 0.7 + seed;
                dir = normalize(float2(cos(ang), sin(ang)) + float2(0, 0.75));
                base = _Hit.xy + float2((Hash(fi * 2.2) - 0.5) * 0.24, (Hash(fi * 2.9) - 0.6) * 0.14) * H;
                L = H * lerp(0.15, 0.36, Hash(fi * 3.3)) * (0.7 + 0.5 * pw);
                W = L * (0.2 + 0.12 * Hash(fi * 4.4));
                born = 0.02 + Hash(fi * 5.5) * 0.07;
                tS = 0.72 + Hash(fi * 6.6) * 0.12;
            }

            void IceHit(float2 pos, float t, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float d, T;
                float2 n, e;
                ShapeAt(pos, d, n, T, e);
                float inBody = Cov(d);
                float R = H * 0.55 * (0.6 + 0.5 * pw), speed = H * 2.4;
                float3 deep = float3(0.1, 0.22, 0.5), mid = float3(0.22, 0.5, 0.88), pale = float3(0.55, 0.82, 1);
                float3 ice = float3(0.84, 0.96, 1), white = float3(1, 1, 1);
                float2 Ld = normalize(float2(-_ShapeInfo.y, 1.3));

                // The body chilled where the cold has reached: lit cold, a crisp rime round its outline with glints in it;
                // melting away at the end.
                float rr = Travel(pos, d, T, seed);
                float born = 0.03 + rr / speed;
                float near = saturate(1 - rr / R);
                float melt = saturate((t - 0.95) / 0.5);
                if (t > born && near > 0)
                {
                    float grow = EaseOut((t - born) / 0.2);
                    gAdd += float3(0.2, 0.42, 0.65) * 0.45 * inBody * near * grow * (1 - melt);
                    float depth = (3 + 5 * pw + 0.1 * T) * (0.55 + 0.9 * Fbm(e / 14 + seed)) * grow * near;
                    float keep = smoothstep(melt - 0.12, melt + 0.12, Fbm(pos / 10 + seed * 1.3));
                    float fr = Soft(depth - d, 1.2) * inBody * keep;
                    Over(c, a, lerp(pale, ice, saturate(1 - d / max(depth, 1))), 0.75 * fr);
                    float spark = pow(saturate(VNoise(pos / 2.2 + floor(t * 10) * 1.7 + seed) * 1.15 - 0.15), 16);
                    gAdd += white * 1.5 * spark * fr;
                }

                // The cluster: crystals growing out of the body round the hit, each with two facets (the one turned to
                // the light pale), paler toward its tip, a bright line down the lit facet and a deep edge, lit from inside
                // as it grows; cracks flash across it, then it breaks.
                for (int i = 0; i < 7; i++)
                {
                    float2 base, dir;
                    float L, W, b, tS;
                    Spike(i, base, dir, L, W, b, tS);
                    if (t < b || t > tS + 0.04) continue;
                    float Lg = L * EaseBack((t - b) / 0.15);
                    float2 pp = float2(-dir.y, dir.x);
                    float u = dot(pos - base, dir), v = dot(pos - base, pp);
                    float halfw = W * saturate(1 - u / max(Lg, 1));
                    float edge = min(min((halfw - abs(v)) * Lg / sqrt(Lg * Lg + W * W), u + W * 0.5), Lg - u);
                    float cov = Soft(edge, 0.9);
                    if (cov <= 0.001) continue;
                    float lit = dot(pp * (v >= 0 ? 1 : -1), Ld) > 0 ? 1 : 0;
                    float up = saturate(u / max(Lg, 1));
                    float fi = i + seed * 1.71;
                    float val = 0.24 + 0.34 * up + 0.08 * Hash(fi * 9.1) + lit * 0.3;
                    val += 0.7 * exp(-(t - b) / 0.07);
                    val += lit * 0.4 * saturate(1 - abs(abs(v) - halfw * 0.45) / 1.2);
                    float3 col = Ramp5(val, deep, mid, pale, ice, white);
                    col = lerp(float3(0.06, 0.14, 0.36), col, Soft(edge - 1.2, 0.8));
                    float k = saturate((t - (tS - 0.08)) / 0.08);
                    float2 r2;
                    float3 cr = CellsRel(pos / 7 + fi * 13.1, r2);
                    col = lerp(col, white, k * Soft(0.7 - cr.y * 7, 0.6));
                    Over(c, a, col, cov * (1 - smoothstep(tS, tS + 0.04, t)));
                    gAdd += float3(0.35, 0.7, 1) * 0.05 * cov;
                    // A glint on its tip once it has grown.
                    float kg = saturate((t - b - 0.16 - Hash(fi * 6.3) * 0.3) / 0.22);
                    if (kg > 0 && kg < 1)
                    {
                        float s = sin(kg * 3.1416);
                        float2 gq = pos - (base + dir * Lg * 0.92);
                        gAdd += white * 1.1 * s * (exp(-length(gq) / 1.8) + exp(-abs(gq.x) / 0.6) * exp(-abs(gq.y) / (9 * s + 0.01)) + exp(-abs(gq.y) / 0.6) * exp(-abs(gq.x) / (9 * s + 0.01)));
                    }
                }
                // Cold light round the cluster while it stands.
                float cl = saturate(1.2 - length(pos - _Hit.xy) / (H * 0.42)) * EaseOut(t / 0.1) * (1 - smoothstep(0.7, 0.95, t));
                gAdd += float3(0.3, 0.6, 1) * 0.12 * cl * cl;

                // The slivers they break into: flung out, falling, spinning, landing by the feet.
                for (int j = 0; j < 21; j++)
                {
                    float2 base, dir;
                    float L, W, b, tS;
                    Spike(fmod(j, 7), base, dir, L, W, b, tS);
                    float tau = t - tS;
                    if (tau < 0 || tau > 0.8) continue;
                    float fj = j + seed * 3.17;
                    float2 start = base + dir * L * lerp(0.25, 0.85, Hash(fj * 2.7));
                    float2 pp = float2(-dir.y, dir.x);
                    float2 vel = dir * lerp(60, 170, Hash(fj * 3.3)) + pp * (Hash(fj * 6.6) - 0.5) * 120 + float2(0, lerp(30, 130, Hash(fj * 4.4)));
                    float g = 1100;
                    float y0 = start.y - 2;
                    float tL = (vel.y + sqrt(max(vel.y * vel.y + 2 * g * max(y0, 0), 0))) / g;
                    float tt = min(tau, tL);
                    float2 cpos = start + vel * tt + float2(0, -0.5 * g * tt * tt);
                    if (tau > tL) { cpos.x += vel.x * 0.2 * min(tau - tL, 0.15); cpos.y = 2; }
                    float spin = Hash(fj * 7.7) * 6.28 + (Hash(fj * 8.8) - 0.5) * 22 * tt;
                    float cs = cos(spin), sn = sin(spin);
                    float2 v2 = pos - cpos;
                    float2 q = float2(cs * v2.x + sn * v2.y, -sn * v2.x + cs * v2.y);
                    float hl = lerp(6, 13, Hash(fj * 9.9)) * (0.6 + 0.6 * pw);
                    float hw = hl * lerp(0.3, 0.45, Hash(fj * 10.1));
                    float sd = (1 - abs(q.x) / hw - abs(q.y) / hl) * hw * hl / sqrt(hw * hw + hl * hl);
                    float cov = Soft(sd, 0.8) * (1 - smoothstep(0.5, 0.8, tau));
                    if (cov <= 0.001) continue;
                    float lit = dot(float2(cs, sn) * (q.x >= 0 ? 1 : -1), Ld) > 0 ? 1 : 0;
                    float3 col = lit > 0.5 ? lerp(ice, white, 0.35) : mid;
                    col = lerp(deep * 0.7, col, Soft(sd - 0.9, 0.6));
                    col = lerp(col, white, exp(-tau / 0.06) * 0.7);
                    Over(c, a, col, cov);
                }

                // A cold mist sinking off where the crystals stood.
                float tm = t - 0.75;
                if (tm > 0)
                {
                    float env = smoothstep(0, 0.15, tm) * (1 - smoothstep(0.35, 0.8, tm));
                    float zone = saturate(1.2 - length(pos - _Hit.xy - float2(0, -tm * 40)) / (H * 0.45));
                    float m = Fbm(pos / 18 + float2(0, tm * 1.2) + seed);
                    Over(c, a, float3(0.86, 0.94, 1), 0.28 * smoothstep(0.5, 0.75, m) * zone * env * (1 - 0.8 * inBody));
                }

                Impact(pos, d, t, H, pw, float3(0.75, 0.92, 1), float3(0.6, 0.85, 1));
            }

            // ---- Paper looks (`_Style` 1-4) ----
            // The hit made of sheets of paper, as the backgrounds are: flat colours, each sheet's shadow cast away from the
            // light onto what is under it, a pale cut edge on its side turned to the light and a darker one away. 1 cut
            // paper moving smoothly; 2 folded paper (each piece creased down the middle, its halves in two tones); 3 torn
            // paper (ragged edges showing the paper's white core); 4 the cut paper in stop-motion (12 poses a second, each
            // cut again a little, as paper animation is shot).

            static float2 gLd = float2(0, 1);
            static float gStyle = 0;
            static float gTear = 0;
            static float gTear2 = 0;
            static float gPuppet = 0;   // drawn as the puppet (style 7): no marks on the body

            #define SHADOW_AT 4.5

            float SMax(float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (a - b) / k);
                return lerp(b, a, h) + k * h * (1 - h);
            }

            float2 Turn(float2 v, float ang)
            {
                float cs = cos(ang), sn = sin(ang);
                return float2(cs * v.x - sn * v.y, sn * v.x + cs * v.y);
            }

            // A sheet laid over: `sd` px inside its edge here, `sdX` the same SHADOW_AT px toward the light (its shadow
            // here, and which way its edge turns), `col` its colour, `k` how much of it there is.
            void Sheet(inout float3 c, inout float a, float sd, float sdX, float3 col, float k, float dist)
            {
                bool torn = gStyle > 2.5;
                if (torn)
                {
                    sd += gTear;
                    sdX += gTear;
                }
                Over(c, a, float3(0.1, 0.06, 0.05), 0.3 * Soft(sdX + 0.5, 3.5) * k);
                float cov = Cov(sd) * k;
                if (cov <= 0.001) return;
                float3 cc = col;
                if (torn)
                    cc = lerp(float3(0.97, 0.95, 0.9), col, Soft(sd - (0.6 + 1.0 * gTear2), 0.6));
                else
                {
                    float band = 1 - Soft(sd - 1.7, 0.7);
                    float face = saturate((sd - sdX) / dist);
                    float away = saturate((sdX - sd) / dist);
                    cc = lerp(cc, lerp(col, float3(1, 0.98, 0.93), 0.55), face * band);
                    cc = lerp(cc, col * 0.72, away * band * 0.6);
                }
                Over(c, a, cc, cov);
            }

            void Sheet(inout float3 c, inout float a, float sd, float sdX, float3 col, float k)
            {
                Sheet(c, a, sd, sdX, col, k, SHADOW_AT);
            }

            // A kite from `base` along `dir` (unit): L long, W half wide at `at` of the way; px inside its edge. `lit` above
            // 0 on the half turned to the light.
            float Kite(float2 p, float2 base, float2 dir, float L, float W, float at, out float lit)
            {
                float2 pp = float2(-dir.y, dir.x);
                float u = dot(p - base, dir), v = dot(p - base, pp);
                lit = v * (dot(pp, gLd) >= 0 ? 1 : -1);
                float av = abs(v);
                W = max(W, 0.01);
                float a0 = max(at * L, 0.01), a1 = max(L - at * L, 0.01);
                return min((W * u - a0 * av) / sqrt(W * W + a0 * a0), (W * (L - u) - a1 * av) / sqrt(W * W + a1 * a1));
            }

            // A flame tongue standing on `base`: round at its foot (w wide), a point h above, its upper part swaying (`ph`
            // the sway's phase); px inside its edge.
            float TongueB(float2 p, float2 base, float h, float w, float ph, float bend)
            {
                if (h < 1 || w < 0.5) return -1e4;
                float2 q = p - base;
                float s = saturate(q.y / h);
                float cx = w * bend * sin(s * 2.8 + ph) * s * s;
                float hw = w * pow(1 - s, 1.15);
                float spike = min(min((hw - abs(q.x - cx)) * 0.8, h - q.y), q.y + w * 0.3);
                return SMax(spike, w - length(q), w * 0.4);
            }

            float Tongue(float2 p, float2 base, float h, float w, float ph)
            {
                return TongueB(p, base, h, w, ph, 1.5);
            }

            // Tongue k of the paper fire at time tl: where it stands, how tall and wide, its sway's phase. `jit` the
            // stop-motion pose (0 when smooth), so each pose is cut a little differently.
            void PaperTongue(int k, float tl, float jit, out float2 base, out float h, out float w, out float ph)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float fk = k + seed * 1.37;
                float ox = (k - 2.5) / 2.5 * 0.85 + (Hash(fk * 1.3) - 0.5) * 0.3;
                base = _Hit.xy + float2(ox * H * 0.155, (Hash(fk * 2.1) - 0.6) * H * 0.06 - abs(ox) * H * 0.03);
                h = H * (0.2 + 0.11 * Hash(fk * 3.1)) * (0.8 + 0.5 * pw) * (1.25 - 0.45 * abs(ox));
                w = h * lerp(0.2, 0.27, Hash(fk * 4.7));
                float g = EaseBack((tl - Hash(fk * 5.3) * 0.07) / 0.18);
                float die = saturate((tl - 0.5 - 0.2 * Hash(fk * 6.1)) / 0.32);
                die *= die;
                float fl = 1 + 0.1 * sin(tl * 11 + fk * 3) + 0.06 * sin(tl * 23 + fk);
                if (jit > 0) fl += 0.1 * (Hash(fk * 7.7 + jit * 3.1) - 0.5);
                h *= g * (1 - die) * fl;
                w *= saturate(g * 1.4) * (1 - die * 0.6);
                base.y += die * H * 0.05;
                ph = tl * 7 + fk * 2.1 + (jit > 0 ? (Hash(fk + jit * 1.9) - 0.5) * 0.8 : 0);
            }

            float StarSd(float2 p, float R, float rot)
            {
                float2 q = p - _Hit.xy;
                float f = abs(frac((atan2(q.y, q.x) + rot) * 8 / 6.2832) - 0.5) * 2;
                return (R * lerp(0.45, 1, f * f) - length(q)) * 0.6;
            }

            // The paper star popping where it lands: an outer and an inner one, growing, then gone.
            void PaperStar(float2 pos, float tl, float H, float pw, float3 c0, float3 c1, inout float3 c, inout float a)
            {
                float k = tl / 0.2;
                if (k >= 1) return;
                float R = H * (0.08 + 0.05 * pw) * EaseBack(k * 2.5) * (1 - smoothstep(0.5, 1, k));
                if (R < 0.5) return;
                float rot = _P.y;
                float2 px = pos + gLd * SHADOW_AT;
                Sheet(c, a, StarSd(pos, R, rot), StarSd(px, R, rot), c0, 1);
                Sheet(c, a, StarSd(pos, R * 0.55, rot + 0.39), StarSd(px, R * 0.55, rot + 0.39), c1, 1);
            }

            // Burnt flakes of paper rising off the fire as it dies, turning over, their edges still glowing.
            void AshFlakes(float2 pos, float tl, float H, float pw, inout float3 c, inout float a)
            {
                float seed = _P.y;
                float2 shift = gLd * SHADOW_AT;
                for (int f = 0; f < 8; f++)
                {
                    float ff = f + seed * 2.9;
                    float tau = tl - (0.4 + Hash(ff * 1.7) * 0.3);
                    if (tau < 0 || tau > 0.65) continue;
                    float2 p0 = _Hit.xy + float2((Hash(ff * 2.3) - 0.5) * H * 0.26, H * (0.08 + 0.18 * Hash(ff * 3.1)));
                    float2 cp = p0 + float2(sin(tau * 5 + ff) * 7 + (Hash(ff * 4.1) - 0.5) * 50 * tau, tau * lerp(45, 95, Hash(ff * 5.9)));
                    float spin = ff * 1.3 + tau * lerp(3, 7, Hash(ff * 6.7)) * (Hash(ff * 9.1) > 0.5 ? 1 : -1);
                    float2 dir = float2(cos(spin), sin(spin));
                    float flip = cos(ff * 2.1 + tau * lerp(7, 12, Hash(ff * 8.3)));
                    float L = lerp(8, 13, Hash(ff * 7.3)) * (0.7 + 0.5 * pw);
                    float W = L * 0.45 * max(abs(flip), 0.06);
                    float2 kb = cp - dir * L * 0.5;
                    float lit, litX;
                    float s0 = Kite(pos, kb, dir, L, W, 0.5, lit), s1 = Kite(pos + shift, kb, dir, L, W, 0.5, litX);
                    float k = 1 - smoothstep(0.4, 0.65, tau);
                    Sheet(c, a, s0, s1, flip > 0 ? float3(0.2, 0.16, 0.15) : float3(0.38, 0.33, 0.3), k);
                    float st = s0 + (gStyle > 2.5 ? gTear : 0);
                    Over(c, a, float3(1, 0.52, 0.14), Cov(st) * (1 - Soft(st - 1.5, 0.5)) * k * saturate(1 - tau / 0.4));
                }
            }

            void PaperFire(float2 pos, float tl, float jit, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float d = DistAt(pos);
                float inBody = Cov(d);
                float r = length(pos - _Hit.xy);
                // The body lit warm, and a flat scorch mark left where it burned.
                if (gPuppet < 0.5)
                {
                    gAdd += float3(1, 0.55, 0.2) * 0.14 * inBody * saturate(1.2 - r / (H * 0.35)) * EaseOut(tl / 0.1) * (1 - smoothstep(0.5, 0.95, tl));
                    float burn = Fbm(pos / 9 + seed) * 0.6 + 1 - r / (H * 0.16);
                    Over(c, a, float3(0.26, 0.13, 0.07), 0.45 * inBody * Cov((burn - 0.95) * 25) * smoothstep(0.12, 0.3, tl) * (1 - smoothstep(0.85, 1.12, tl)));
                }

                // The flames: three sheets (red, orange, a yellow heart), each the tongues' outline at its own size.
                float2 tb[6];
                float th[6], tw[6], tp[6];
                for (int k = 0; k < 6; k++) PaperTongue(k, tl, jit, tb[k], th[k], tw[k], tp[k]);
                float2 px = pos + gLd * SHADOW_AT;
                bool folded = gStyle > 1.5 && gStyle < 2.5;
                for (int l = 0; l < 3; l++)
                {
                    float ws = l == 0 ? 1 : (l == 1 ? 0.64 : 0.34);
                    float hs = l == 0 ? 1 : (l == 1 ? 0.72 : 0.45);
                    float3 col = l == 0 ? float3(0.8, 0.17, 0.1) : (l == 1 ? float3(0.98, 0.5, 0.12) : float3(1, 0.85, 0.34));
                    if (folded)
                    {
                        // Folded: each tongue a kite creased down the middle, its halves in two tones.
                        for (int m = 0; m < 6; m++)
                        {
                            if (th[m] < 1) continue;
                            float ang = 0.2 * sin(tp[m] * 0.6) + (tb[m].x - _Hit.x) / (H * 0.13) * 0.2;
                            float2 dir = float2(sin(ang), cos(ang));
                            float L = th[m] * hs * 1.1, W = tw[m] * ws * 1.05;
                            float2 b = tb[m] - dir * W * 0.6 - float2(0, tw[m] * (1 - ws) * 0.2);
                            float lit, litX;
                            float s0 = Kite(pos, b, dir, L, W, 0.3, lit), s1 = Kite(px, b, dir, L, W, 0.3, litX);
                            Sheet(c, a, s0, s1, lerp(col * 0.76, min(col * 1.1 + 0.06, 1), Soft(lit, 0.6)), 1);
                        }
                    }
                    else
                    {
                        float s0 = -1e4, s1 = -1e4;
                        for (int m2 = 0; m2 < 6; m2++)
                        {
                            if (th[m2] < 1) continue;
                            float2 b = tb[m2] - float2(0, tw[m2] * (1 - ws) * 0.4);
                            s0 = SMax(s0, Tongue(pos, b, th[m2] * hs, tw[m2] * ws, tp[m2]), 4);
                            s1 = SMax(s1, Tongue(px, b, th[m2] * hs, tw[m2] * ws, tp[m2]), 4);
                        }
                        Sheet(c, a, s0, s1, col, 1);
                    }
                }
                AshFlakes(pos, tl, H, pw, c, a);
                PaperStar(pos, tl, H, pw, float3(1, 0.93, 0.62), float3(1, 0.6, 0.18), c, a);
            }

            // The frost collar's edge at p (d, T, e its shape there): a band just inside the outline with teeth cut
            // pointing out, as far round as the cold has reached; px inside.
            float Collar(float2 p, float d, float T, float2 e, float tl, float R, float speed)
            {
                float seed = _P.y;
                float rr = Travel(p, d, T, seed);
                float on = saturate(1 - rr / R) * EaseOut((tl - 0.03 - rr / speed) / 0.2) * (1 - smoothstep(0.9, 1.3, tl));
                if (on < 0.04) return -10;
                float2 rel;
                float3 cs = CellsRel(e / 13 + seed, rel);
                float tooth = (4 + 12 * cs.z) * saturate(1 - cs.x * 1.3) * on;
                return min(tooth + d, 4 * on - d) - 0.6;
            }

            void PaperIce(float2 pos, float tl, float jit, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float d, T, dX, TX;
                float2 n, e, nX, eX;
                ShapeAt(pos, d, n, T, e);
                float2 px = pos + gLd * SHADOW_AT;
                ShapeAt(px, dX, nX, TX, eX);
                float inBody = Cov(d);
                float R = H * 0.5 * (0.6 + 0.5 * pw), speed = H * 2.4;
                // The body lit cold where it reaches, and a frost collar cut round its outline there.
                float rr = Travel(pos, d, T, seed);
                float near = saturate(1 - rr / R) * EaseOut((tl - 0.03 - rr / speed) / 0.2);
                if (gPuppet < 0.5)
                {
                    gAdd += float3(0.2, 0.42, 0.65) * 0.3 * inBody * near * (1 - smoothstep(0.9, 1.3, tl));
                    Sheet(c, a, Collar(pos, d, T, e, tl, R, speed), Collar(px, dX, TX, eX, tl, R, speed), float3(0.86, 0.95, 1), 1);
                }

                // The crystals: paper pieces growing out round the hit, a pale one with a smaller blue one on it (folded:
                // one piece creased, two tones), breaking off later to fall, spinning and turning over.
                bool folded = gStyle > 1.5 && gStyle < 2.5;
                for (int i = 0; i < 7; i++)
                {
                    float2 base, dir;
                    float L, W, b, tS;
                    Spike(i, base, dir, L, W, b, tS);
                    if (tl < b) continue;
                    float fi = i + seed * 1.71;
                    if (jit > 0)
                    {
                        dir = Turn(dir, (Hash(fi * 3.9 + jit * 1.3) - 0.5) * 0.07);
                        L *= 1 + (Hash(fi * 4.3 + jit * 2.1) - 0.5) * 0.07;
                    }
                    float g = EaseBack((tl - b) / 0.15);
                    L *= g;
                    W *= saturate(g * 1.3);
                    float flip = 1, k = 1;
                    float tau = tl - tS;
                    if (tau > 0)
                    {
                        if (tau > 0.7) continue;
                        float2 mid = base + dir * L * 0.4;
                        float2 vel = dir * lerp(40, 110, Hash(fi * 7.1)) + float2(0, lerp(30, 110, Hash(fi * 7.9)));
                        float2 np = mid + vel * tau - float2(0, 500 * tau * tau);
                        np.y = max(np.y, 4);
                        dir = Turn(dir, (Hash(fi * 8.3) - 0.5) * 9 * tau);
                        flip = cos(tau * lerp(8, 14, Hash(fi * 8.9)));
                        base = np - dir * L * 0.4;
                        k = 1 - smoothstep(0.45, 0.7, tau);
                    }
                    float Wf = W * max(abs(flip), 0.05);
                    float3 pale = flip > 0 ? float3(0.74, 0.89, 1) : float3(0.95, 0.97, 1);
                    float lit, litX;
                    float s0 = Kite(pos, base, dir, L, Wf, 0.32, lit), s1 = Kite(px, base, dir, L, Wf, 0.32, litX);
                    if (folded)
                    {
                        float3 blue = flip > 0 ? float3(0.5, 0.75, 0.97) : float3(0.9, 0.95, 1);
                        Sheet(c, a, s0, s1, lerp(blue * 0.72, min(pale * 1.04, 1), Soft(lit, 0.6)), k);
                    }
                    else
                    {
                        Sheet(c, a, s0, s1, pale, k);
                        // The blue piece on it, toward its shaded side.
                        float2 pp = float2(-dir.y, dir.x) * (dot(float2(-dir.y, dir.x), gLd) >= 0 ? -1 : 1);
                        float2 b2 = base + dir * L * 0.12 + pp * Wf * 0.22;
                        float t0 = Kite(pos, b2, dir, L * 0.7, Wf * 0.5, 0.32, lit), t1 = Kite(px, b2, dir, L * 0.7, Wf * 0.5, 0.32, litX);
                        Sheet(c, a, t0, t1, flip > 0 ? float3(0.42, 0.68, 0.95) : float3(0.82, 0.9, 1), k);
                    }
                }
                PaperStar(pos, tl, H, pw, float3(0.96, 0.99, 1), float3(0.55, 0.8, 1), c, a);
            }

            // ---- Bolder paper looks (`_Style` 5-7) ----
            // 5 a pop-up book: a flat card slaps onto the body where it lands and the pieces fold up out of it on hinges
            // (back ones first), springing as they stand, then fold flat again. 6 folded and cut: one sheet folded in half,
            // cut and opened out (fire a red sheet with holes cut in it over a yellow one; ice a paper snowflake unfolding
            // like a fan). 7 a paper puppet: the cut paper fire or ice on a wooden stick, pushed up in front of the body,
            // wobbled, pulled away.

            // The card a pop-up stands on: a round sheet with a wavy edge, R across; px inside.
            float PageSd(float2 p, float R, float seed)
            {
                float2 q = p - _Hit.xy;
                float ang = atan2(q.y, q.x);
                return (R * (1 + 0.1 * sin(ang * 5 + seed) + 0.05 * sin(ang * 9 + seed * 2.3)) - length(q)) * 0.85;
            }

            // How far a pop-up piece stands (0 flat, 1 up, a little over while it springs): up from `st`, folded down
            // from `down`.
            float PopUp(float tl, float st, float down)
            {
                float since = max(tl - st, 0);
                float up = EaseBack((tl - st) / 0.14) * (1 + 0.07 * sin(since * 20) * exp(-since * 6));
                float f = saturate((tl - down) / 0.13);
                return up * (1 - f * f);
            }

            void PopFire(float2 pos, float tl, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float d = DistAt(pos);
                float r = length(pos - _Hit.xy);
                gAdd += float3(1, 0.55, 0.2) * 0.14 * Cov(d) * saturate(1.2 - r / (H * 0.35)) * EaseOut(tl / 0.1) * (1 - smoothstep(0.6, 0.95, tl));
                float pg = EaseBack(tl / 0.1) * (1 - EaseOut(saturate((tl - 0.88) / 0.15)));
                float Rp = H * (0.15 + 0.05 * pw) * pg;
                if (Rp > 0.5) Sheet(c, a, PageSd(pos, Rp, seed), PageSd(pos + gLd * 3, Rp, seed), float3(0.36, 0.11, 0.07), 1, 3);
                for (int l = 0; l < 3; l++)
                {
                    float ws = l == 0 ? 1 : (l == 1 ? 0.64 : 0.34);
                    float hs = l == 0 ? 0.95 : (l == 1 ? 0.7 : 0.44);
                    float3 col = l == 0 ? float3(0.82, 0.18, 0.1) : (l == 1 ? float3(0.98, 0.52, 0.13) : float3(1, 0.86, 0.35));
                    for (int m = 0; m < 6; m++)
                    {
                        float2 base;
                        float h, w, ph;
                        PaperTongue(m, 0.35, 0, base, h, w, ph);
                        float up = PopUp(tl, 0.03 + l * 0.06 + m * 0.012, 0.62 + (2 - l) * 0.06 + m * 0.012);
                        if (up < 0.02) continue;
                        h *= hs;
                        w *= ws;
                        // Standing up out of the card: foreshortened about its hinge, the bottom of its foot.
                        float2 hb = base - float2(0, w * 0.9);
                        float dist = 3 + 5 * saturate(up);
                        float2 q0 = pos - hb, q1 = pos + gLd * dist - hb;
                        float k = min(1, up);
                        float s0 = TongueB(hb + float2(q0.x, q0.y / up), base, h, w, ph, 0.8) * k;
                        float s1 = TongueB(hb + float2(q1.x, q1.y / up), base, h, w, ph, 0.8) * k;
                        Sheet(c, a, s0, s1, col * lerp(0.58, 1, saturate(up)), 1, dist);
                    }
                }
            }

            void PopIce(float2 pos, float tl, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float d = DistAt(pos);
                float r = length(pos - _Hit.xy);
                gAdd += float3(0.2, 0.42, 0.65) * 0.25 * Cov(d) * saturate(1.2 - r / (H * 0.35)) * EaseOut(tl / 0.1) * (1 - smoothstep(0.85, 1.2, tl));
                float pg = EaseBack(tl / 0.1) * (1 - EaseOut(saturate((tl - 1.15) / 0.15)));
                float Rp = H * (0.14 + 0.05 * pw) * pg;
                if (Rp > 0.5) Sheet(c, a, PageSd(pos, Rp, seed), PageSd(pos + gLd * 3, Rp, seed), float3(0.8, 0.9, 0.98), 1, 3);
                for (int i = 0; i < 7; i++)
                {
                    float2 base, dir;
                    float L, W, b, tS;
                    Spike(i, base, dir, L, W, b, tS);
                    float up = PopUp(tl, 0.04 + i * 0.03, 0.88 + i * 0.025);
                    if (up < 0.02) continue;
                    // Foreshortened along its length about its root.
                    float2 pp = float2(-dir.y, dir.x);
                    float dist = 3 + 5 * saturate(up);
                    float2 q0 = pos - base, q1 = pos + gLd * dist - base;
                    float2 m0 = base + dir * (dot(q0, dir) / up) + pp * dot(q0, pp);
                    float2 m1 = base + dir * (dot(q1, dir) / up) + pp * dot(q1, pp);
                    float lit, litX;
                    float k = min(1, up);
                    float s0 = Kite(m0, base, dir, L, W, 0.32, lit) * k, s1 = Kite(m1, base, dir, L, W, 0.32, litX) * k;
                    float3 cc = lerp(float3(0.5, 0.75, 0.97) * 0.72, float3(0.77, 0.92, 1), Soft(lit, 0.6)) * lerp(0.6, 1, saturate(up));
                    Sheet(c, a, s0, s1, cc, 1, dist);
                }
            }

            // The cut fire's outline at q (sheet px from the fold's foot; the folded half mirrored): a tall straight tongue
            // on the fold, two curling out either side.
            float CutFlame(float2 q, float s, float w)
            {
                float2 p = float2(abs(q.x), q.y);
                float f = TongueB(p, float2(0, 0), s * 1.3, w * 0.95, 0, 0);
                f = SMax(f, TongueB(p, float2(w * 1.15, -w * 0.1), s * 0.95, w * 0.78, -1.2, 1.2), 3);
                f = SMax(f, TongueB(p, float2(w * 2.15, -w * 0.3), s * 0.6, w * 0.6, -1.2, 1.4), 3);
                return f;
            }

            // The holes cut in it: a flame in the middle, a drop and a dot in each side tongue, half moons along the foot.
            float CutHoles(float2 q, float s, float w)
            {
                float2 p = float2(abs(q.x), q.y);
                float h = TongueB(p, float2(0, s * 0.24), s * 0.48, w * 0.36, 0, 0);
                h = max(h, TongueB(p, float2(w * 1.2, s * 0.14), s * 0.36, w * 0.27, -1.2, 1.0));
                h = max(h, w * 0.13 - length(p - float2(w * 1.38, s * 0.64)));
                h = max(h, TongueB(p, float2(w * 2.2, -w * 0.02), s * 0.22, w * 0.2, -1.2, 1.0));
                h = max(h, min(w * 0.26 - length(p - float2(w * 0.6, -w * 0.32)), length(p - float2(w * 0.6, -w * 0.2)) - w * 0.26));
                return h;
            }

            // The folded-and-cut fire at p: the red sheet's and the yellow one's edges (px inside), how far open the folded
            // half is, and how far across from the fold p is.
            void CutFireSd(float2 p, float tl, out float top, out float back, out float open, out float side)
            {
                float H = max(40, _P.x), pw = saturate(_Hit.w);
                float o = EaseOut(saturate((tl - 0.02) / 0.24));
                float cl = saturate((tl - 0.68) / 0.18);
                o *= 1 - cl * cl;
                float fall = saturate((tl - 0.82) / 0.3);
                float grow = lerp(0.55, 1, EaseBack(tl / 0.16));
                float2 q = (p - (_Hit.xy + float2(0, -H * 0.08 - H * 0.45 * fall * fall))) / grow;
                q.y /= 1 + 0.04 * sin(tl * 9);
                q.x -= 0.07 * sin(tl * 6.5) * max(q.y, 0);
                side = q.x;
                float k = grow;
                if (q.x < 0)
                {
                    q.x /= max(o, 0.03);
                    k *= max(o, 0.03);
                }
                float s = H * (0.21 + 0.08 * pw), w = s * 0.24;
                float f = CutFlame(q, s, w);
                top = min(f, -CutHoles(q, s, w)) * k;
                back = (f + 5) * k;
                open = o;
            }

            void CutFire(float2 pos, float tl, inout float3 c, inout float a)
            {
                float H = max(40, _P.x);
                float d = DistAt(pos);
                float r = length(pos - _Hit.xy);
                gAdd += float3(1, 0.55, 0.2) * 0.14 * Cov(d) * saturate(1.2 - r / (H * 0.35)) * EaseOut(tl / 0.1) * (1 - smoothstep(0.6, 0.95, tl));
                float t0, b0, o0, sd0, t1, b1, o1, sd1;
                CutFireSd(pos, tl, t0, b0, o0, sd0);
                CutFireSd(pos + gLd * SHADOW_AT, tl, t1, b1, o1, sd1);
                float fade = 1 - smoothstep(0.95, 1.12, tl);
                float shade = sd0 < 0 ? lerp(0.6, 1, o0) : 1;
                Sheet(c, a, b0, b1, float3(1, 0.8, 0.3) * shade, fade);
                float3 red = float3(0.82, 0.18, 0.1) * shade;
                red = lerp(red * 0.75, red, Soft(abs(sd0) - 0.7, 0.5));
                Sheet(c, a, t0, t1, red, fade);
            }

            // A paper snowflake's edge at q (from its middle, turned): six arms with two branches and a pointed tip each, a
            // ring with a hole in the middle; px inside. `wedge` which twelfth q is in (its fold).
            float FlakeSd(float2 q, float R, out float wedge, out float aa)
            {
                float r = length(q);
                aa = atan2(q.y, q.x);
                aa = aa < 0 ? aa + 6.2832 : aa;
                wedge = floor(aa / 0.5236);
                float a6 = fmod(aa, 1.0472);
                a6 = a6 > 0.5236 ? 1.0472 - a6 : a6;
                float2 p = r * float2(cos(a6), sin(a6));
                float hw = max(R * 0.075, 1.4);
                float f = min(hw - abs(p.y), R * 0.8 - p.x);
                float lit;
                f = max(f, Kite(p, float2(R * 0.66, 0), float2(1, 0), R * 0.36, R * 0.13, 0.4, lit));
                float2 bd = float2(0.5, 0.866);
                for (int k = 0; k < 2; k++)
                {
                    float2 o = float2(R * (k == 0 ? 0.36 : 0.6), 0);
                    float u = clamp(dot(p - o, bd), 0, R * (k == 0 ? 0.3 : 0.2));
                    f = max(f, hw * 0.85 - length(p - o - bd * u));
                }
                f = max(f, min(R * 0.27 - r, r - R * 0.17));
                f = max(f, R * 0.1 - r);
                f = min(f, r - R * 0.045);
                return f;
            }

            // A snowflake at `ctr`, R across, unfolding like a fan from `st`, turning; at the end it turns over and falls.
            float CutIceSd(float2 p, float2 ctr, float R, float tl, float st, float rot, float H, out float tone)
            {
                float o = EaseOut(saturate((tl - st) / 0.3));
                float fl = saturate((tl - 0.95) / 0.5);
                float2 q = Turn(p - (ctr - float2(0, H * 0.4 * fl * fl)), -(tl * 1.1 + rot));
                q.x /= max(abs(cos(fl * 4.5)), 0.06);
                float wedge, aa;
                float f = FlakeSd(q, R, wedge, aa);
                float r = length(q);
                if (o < 0.999) f = min(f, min(aa * r, (o * 6.2832 - aa) * r));
                if (o < 0.01) f = -1e3;
                float tw = frac(aa / 0.5236);
                float e = min(tw, 1 - tw) * 0.5236 * r;
                float t0 = fmod(wedge, 2) < 0.5 ? 1 : 0.84;
                tone = lerp(t0, 1.84 - t0, 0.5 * (1 - saturate(e / 0.8)));
                return f;
            }

            void CutIce(float2 pos, float tl, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float d = DistAt(pos);
                float r = length(pos - _Hit.xy);
                gAdd += float3(0.2, 0.42, 0.65) * 0.25 * Cov(d) * saturate(1.2 - r / (H * 0.35)) * EaseOut(tl / 0.1) * (1 - smoothstep(0.85, 1.2, tl));
                float R = H * (0.17 + 0.06 * pw);
                float fade = 1 - smoothstep(1.25, 1.5, tl);
                float2 sx = gLd * SHADOW_AT;
                for (int k = 0; k < 3; k++)
                {
                    float2 ctr = _Hit.xy + (k == 0 ? float2(-H * 0.17, H * 0.15) : (k == 1 ? float2(H * 0.16, H * 0.2) : float2(0, 0)));
                    float rr = k < 2 ? R * 0.4 : R;
                    float st = k < 2 ? 0.12 + 0.08 * k : 0.02;
                    float rot = seed + k * 1.7;
                    float tone, toneX;
                    float s0 = CutIceSd(pos, ctr, rr, tl, st, rot, H, tone), s1 = CutIceSd(pos + sx, ctr, rr, tl, st, rot, H, toneX);
                    Sheet(c, a, s0, s1, float3(0.88, 0.95, 1) * tone, fade);
                }
            }

            // The paper puppet: the cut paper fire (or folded ice) held still on a wooden stick, pushed up in front of the
            // body with a wobble, pulled down out of sight at the end.
            void Puppet(float2 pos, float tl, bool fire, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), pw = saturate(_Hit.w);
                PaperStar(pos, tl, H, pw, fire ? float3(1, 0.93, 0.62) : float3(0.96, 0.99, 1), fire ? float3(1, 0.6, 0.18) : float3(0.55, 0.8, 1), c, a);
                float up = EaseBack(tl / 0.22);
                float gone = saturate((tl - (fire ? 0.75 : 1.05)) / 0.22);
                float2 piv = _Hit.xy - float2(0, H * 0.55);
                float2 off = float2(0, -H * 0.5 * (1 - up) - H * 0.75 * gone * gone);
                float ang = 0.14 * sin(tl * 13) * exp(-tl * 2.5) + 0.05 * sin(tl * 6.5 + 1);
                float2 pp = Turn(pos - piv - off, -ang) + piv;
                float2 ppX = Turn(pos + gLd * SHADOW_AT - piv - off, -ang) + piv;
                float2 sa = float2(_Hit.x, _Hit.y - H * 0.62), sb = float2(_Hit.x, _Hit.y - H * 0.03);
                float s0 = 3.5 - length(pp - float2(_Hit.x, clamp(pp.y, sa.y, sb.y)));
                float s1 = 3.5 - length(ppX - float2(_Hit.x, clamp(ppX.y, sa.y, sb.y)));
                float3 wood = lerp(float3(0.46, 0.29, 0.16), float3(0.66, 0.46, 0.27), Soft(1.2 - abs(pp.x - _Hit.x + 1), 0.6));
                Sheet(c, a, s0, s1, wood, 1);
                gPuppet = 1;
                gStyle = fire ? 1 : 2;
                if (fire) PaperFire(pp, 0.3, 0, c, a);
                else PaperIce(pp, 0.45, 0, c, a);
            }

            // ---- Paper cut to the body's own shape (`_Style` 8-11) ----
            // 8 outline layers: the body's outline grown out in three sheets behind it (fire red, orange, yellow; ice blue to
            // white), their edges cut into flames where they face up (ice: icicles where they face down). 9 a paper double:
            // the body's own outline cut in the element's colours, peeling back off it on a hinge at the feet, then back in.
            // 10 contour layers: the body covered in sheets that follow its forms inward (each of the hero's pieces its own; a
            // big body in a band along its edges). 11 both 8 and 10. All flow (the designer, 2026-12-05: "smoother, more
            // fluent"): the flames are round tongues that slide up the outline, the sheets swell and thin in a wave running up
            // the body, they spread from the hit (inner sheets a little after) and pull back the same way, inner sheets first.

            // Flames or icicles along an outline at its point e (normal n), px they reach out: fire round tongues where it
            // faces up or sideways, their pattern sliding up the outline; ice icicles hanging where it faces down and short
            // crystals where it faces up, each growing in its own time.
            float EdgeTeeth(float2 e, float2 n, float tl, bool fire, float seed)
            {
                if (fire)
                {
                    float2 q = e / 24 + seed;
                    float f1 = VNoise(q + float2(0, -tl * 2.8));
                    float f2 = VNoise(q * 2.1 + float2(5.3, -tl * 4.6));
                    float fl = saturate(f1 * 0.68 + f2 * 0.32);
                    return (5 + 40 * fl * fl) * saturate(n.y * 0.9 + 0.35);
                }
                float2 rel;
                float3 cs = CellsRel(e / 15 + seed, rel);
                float across = abs(dot(rel, float2(-n.y, n.x)));
                float grow = smoothstep(0.05 + 0.25 * cs.z, 0.4 + 0.25 * cs.z, tl);
                float len = (8 + 22 * cs.z) * saturate(-n.y * 1.1 + 0.15) + (4 + 8 * cs.z) * saturate(n.y);
                return len * grow * saturate(1 - across * 2.2);
            }

            // The wave the sheets swell and thin in, running up the body.
            float SheetWave(float2 e, float l, float tl, bool fire, float seed)
            {
                return sin(e.y / 28 - tl * (fire ? 9 : 4) + l * 1.1 + seed);
            }

            // Outline layer l at a point d px inside the outline (n, e there), grown as far as `on` (0-1); px inside. The
            // fire's three sheets share one flame pattern, nested like a flame's colours.
            float LayerSd(float d, float2 n, float2 e, float l, float on, float tl, bool fire, float seed)
            {
                float wave = 1 + (fire ? 0.22 : 0.08) * SheetWave(e, l, tl, fire, seed);
                float grow = (l < 0.5 ? 14 : (l < 1.5 ? 8 : 3.5)) * on * wave;
                float tooth = EdgeTeeth(e, n, tl, fire, seed + l * (fire ? 0.35 : 3.7)) * (l < 0.5 ? 1 : (l < 1.5 ? 0.66 : 0.36)) * on;
                return (grow + tooth + d) / (1 + tooth * 0.08) - 0.6;
            }

            // How far out layer l is at a point the hit travels rr to: it spreads from the hit (the inner sheets a little
            // after), then pulls back the same way from the hit on, the inner sheets first. A point outside the body is at
            // most about 0.6 H of travel from the hit, so both fronts cross the whole body over their whole time.
            float LayerOn(float rr, float l, float tl, bool fire, float H)
            {
                float x = saturate((tl - l * 0.05) / 0.4);
                float reach = (H * 0.65 + 40) * (1 - (1 - x) * (1 - x));
                float t0 = (fire ? 0.6 : 0.95) - l * 0.07;
                float back = (H * 0.65 + 80) * smoothstep(t0, t0 + 0.42, tl) - 40;
                return saturate((reach - rr) / 40) * saturate((rr - back) / 40) * (1 - smoothstep(t0 + 0.38, t0 + 0.45, tl));
            }

            // The outline layers (`ang` 0), or the paper double turned back `ang` about the feet; laid behind the body.
            void ShapeLayers(float2 pos, float tl, bool fire, float ang, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y;
                float behind = 1 - Cov(DistAt(pos) + 0.5);
                float2 q = pos, qX = pos + gLd * SHADOW_AT;
                if (ang != 0)
                {
                    q = Turn(q, -ang) / 1.05;
                    qX = Turn(qX, -ang) / 1.05;
                }
                float d, T, dX, TX;
                float2 n, e, nX, eX;
                ShapeAt(q, d, n, T, e);
                ShapeAt(qX, dX, nX, TX, eX);
                float rr = Travel(q, d, T, seed), rrX = Travel(qX, dX, TX, seed);
                for (int l = 0; l < 3; l++)
                {
                    float on, onX;
                    if (ang != 0)
                    {
                        // The double comes up whole, then thins away, inner sheet first.
                        float t0 = (fire ? 0.6 : 0.9) - l * 0.07;
                        on = smoothstep(0, 0.22, tl - l * 0.04) * (1 - smoothstep(t0, t0 + 0.35, tl));
                        onX = on;
                    }
                    else
                    {
                        on = LayerOn(rr, l, tl, fire, H);
                        onX = LayerOn(rrX, l, tl, fire, H);
                    }
                    float3 col = fire ? (l == 0 ? float3(0.8, 0.17, 0.1) : (l == 1 ? float3(0.98, 0.5, 0.12) : float3(1, 0.85, 0.34)))
                                      : (l == 0 ? float3(0.42, 0.66, 0.93) : (l == 1 ? float3(0.72, 0.88, 1) : float3(0.95, 0.98, 1)));
                    Sheet(c, a, LayerSd(d, n, e, l, on, tl, fire, seed), LayerSd(dX, nX, eX, l, onX, tl, fire, seed), col, behind);
                }
            }

            // How far back the paper double has turned: it peels off, sways, goes back in.
            float DoubleAngle(float tl, bool fire)
            {
                float back = 1 - smoothstep(fire ? 0.55 : 0.85, fire ? 1.0 : 1.35, tl);
                return (0.16 * EaseBack(tl / 0.32) + 0.03 * sin(tl * 10) * exp(-tl * 4)) * back;
            }

            // Contour layer l's edge at a point (d, T, e its shape, rr how far the hit travels to it, `pos` where it is): it
            // starts l * 0.3 of the part's half thickness in from the outline, wavy, and on a big body (a part thicker than
            // `cap` px) stops at k * cap in, so a thick body burns in a band along its edges and keeps its middle. It spreads
            // from the hit over `span` px and later pulls back the same way, inner sheets first; both fronts ragged.
            float ContourSd(float2 pos, float d, float T, float2 e, float rr, float l, float tl, bool fire, float seed, float cap, float span)
            {
                float2 rel;
                float wob = fire ? (VNoise(e / 14 + float2(0, -tl * 2.6) + l * 0.4 + seed) - 0.5) * 0.4
                                 : (CellsRel(e / 13 + l * 4.3 + seed, rel).x - 0.4) * 0.3;
                wob += (fire ? 0.08 : 0.03) * SheetWave(e, l, tl, fire, seed);
                float Tc = min(T, cap);
                float sd = d - (l * 0.3 + wob) * Tc + (l < 0.5 ? 3 : 0);
                float k = l < 0.5 ? 1.6 : (l < 1.5 ? 1.35 : 1.1);
                float inner = (k + wob) * cap - d;
                float x = saturate((tl - l * 0.05) / 0.4);
                float reach = span * (1 - 0.2 * l) * (1 - (1 - x) * (1 - x));
                float t0 = (fire ? 0.5 : 0.85) - l * 0.07;
                float back = (span + 80) * smoothstep(t0, t0 + 0.45, tl) - 40;
                float front = min(reach - rr, rr - back) + (VNoise(pos / 16 + l * 2.3 + seed) - 0.5) * 34;
                return min(min(sd, inner), front);
            }

            void ContourLayers(float2 pos, float tl, bool fire, inout float3 c, inout float a)
            {
                float H = max(40, _P.x), seed = _P.y, pw = saturate(_Hit.w);
                float d, T, dX, TX;
                float2 n, e, nX, eX;
                float2 px = pos + gLd * SHADOW_AT;
                ShapeAt(pos, d, n, T, e);
                ShapeAt(px, dX, nX, TX, eX);
                float span = H * 0.6 * (0.6 + 0.5 * pw);
                float rr = Travel(pos, d, T, seed), rrX = Travel(px, dX, TX, seed);
                float cap = max(14, H * 0.08);
                float lit = saturate((span * EaseOut(tl / 0.45) - rr) / 30) * (1 - smoothstep(fire ? 0.5 : 0.85, fire ? 1.0 : 1.4, tl));
                gAdd += (fire ? float3(1, 0.55, 0.2) : float3(0.2, 0.42, 0.65)) * 0.12 * Cov(d) * lit;
                for (int l = 0; l < 3; l++)
                {
                    float3 col = fire ? (l == 0 ? float3(0.8, 0.17, 0.1) : (l == 1 ? float3(0.98, 0.5, 0.12) : float3(1, 0.85, 0.34)))
                                      : (l == 0 ? float3(0.93, 0.97, 1) : (l == 1 ? float3(0.68, 0.86, 1) : float3(0.4, 0.64, 0.93)));
                    Sheet(c, a, ContourSd(pos, d, T, e, rr, l, tl, fire, seed, cap, span), ContourSd(px, dX, TX, eX, rrX, l, tl, fire, seed, cap, span), col, 0.9);
                }
            }

            fixed4 HitFrag(v2f IN) : SV_Target
            {
                float2 at = _GrowAt.z + _GrowAt.w > 0 ? _GrowAt.zw : _PivotUv.xy;
                float2 uv = at + (IN.texcoord - at) * _Grow;
                float2 pos = (uv - _PivotUv.xy) / _Px.xy;
                gAA = max(max(fwidth(pos.x), fwidth(pos.y)), 0.05);
                gAdd = 0;
                float3 c = 0;
                float a = 0;
                float st = round(_Style);
                gStyle = st;
                gLd = normalize(float2(-_ShapeInfo.y, 1.3));
                if (st < 0.5)
                {
                    if (_Mode < 0.5) FireHit(pos, _T, c, a);
                    else IceHit(pos, _T, c, a);
                }
                else if (st > 7.5)
                {
                    gStyle = 1;
                    bool fire = _Mode < 0.5;
                    if (st < 8.5) ShapeLayers(pos, _T, fire, 0, c, a);
                    else if (st < 9.5) ShapeLayers(pos, _T, fire, DoubleAngle(_T, fire), c, a);
                    else if (st < 10.5) ContourLayers(pos, _T, fire, c, a);
                    else
                    {
                        ContourLayers(pos, _T, fire, c, a);
                        ShapeLayers(pos, _T, fire, 0, c, a);
                    }
                }
                else if (st > 4.5)
                {
                    gStyle = 1;
                    if (st < 5.5)
                    {
                        if (_Mode < 0.5) PopFire(pos, _T, c, a);
                        else PopIce(pos, _T, c, a);
                    }
                    else if (st < 6.5)
                    {
                        if (_Mode < 0.5) CutFire(pos, _T, c, a);
                        else CutIce(pos, _T, c, a);
                    }
                    else Puppet(pos, _T, _Mode < 0.5, c, a);
                }
                else
                {
                    float tl = _T, jit = 0;
                    if (st > 3.5)
                    {
                        tl = floor(_T * 12) / 12;
                        jit = floor(_T * 12) + 1;
                        gStyle = 1;
                    }
                    if (gStyle > 2.5)
                    {
                        gTear = (VNoise(pos / 3.6 + 3.7) - 0.5) * 1.8 + (VNoise(pos / 1.5 + 11.1) - 0.5) * 0.5;
                        gTear2 = VNoise(pos / 2.4 + 5.5);
                    }
                    if (_Mode < 0.5) PaperFire(pos, tl, jit, c, a);
                    else PaperIce(pos, tl, jit, c, a);
                }
                // Faded out toward the quad's own border, so nothing ever ends in a straight cut there.
                float2 q = (IN.texcoord - _UvRect.xy) / (_UvRect.zw - _UvRect.xy);
                float k = IN.color.a * smoothstep(0, 0.07, min(min(q.x, 1 - q.x), min(q.y, 1 - q.y)));
                return fixed4(c * a * k + gAdd * k, a * k);
            }
        ENDCG
        }
    }
}
