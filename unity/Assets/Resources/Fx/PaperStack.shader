// What the masks do to the paper (Game/Fx/PaperStack.cs, 2026-12-22): every spell is a stack of cut sheets, drawn as a shape
// a sheet. Raised: each smaller sheet lies on the last and throws its shadow on it (flames, bursts, moons, bolts, thorns).
// Cut in: each sheet is a hole in the floor, a smaller one under every larger one, with the light under the floor coming
// through (slits, burn holes, lace, tears). Nothing fades: a flame sinks, a burst is cut away from its middle, a hole shuts.
// Sizes are design px. Every edge is soft by the screen pixel's own size; no grain.
Shader "Drakepg/PaperStack"
{
    Properties
    {
        [PerRendererData] _Of ("Shape, size, age (s), progress 0-1", Vector) = (0,100,0,0)
        [PerRendererData] _Go ("Seed, count, open 0-1, turn (rad)", Vector) = (0,5,1,0)
        [PerRendererData] _Box ("Box w, h, origin x, y (px)", Vector) = (100,100,0,0)
        [PerRendererData] _How ("Cut in, sheets, card thickness, how flat it lies", Vector) = (0,4,3,1)
        [PerRendererData] _Glow ("Its light, strength", Vector) = (0,0,0,0)
        [PerRendererData] _More ("Shape's own: a, b, c, d", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            // In the editor it is ready before the first picture, not drawn as cyan squares until it is.
            #pragma editor_sync_compilation
            // Three smaller programs instead of one with every shape in it: it compiles in seconds and runs lighter
            // (PaperStack.cs picks the material by the shape's number).
            #pragma multi_compile_local_fragment BURN_SET CARD_SET CUT_SET
            #include "UnityCG.cginc"
            #include "PaperLight.cginc"

            #define SHEETS 5
            #define TAU 6.2831853

            float4 _Of, _Go, _Box, _How, _Glow, _More;
            float4 _Ink[SHEETS];                    // the outermost sheet first

            #define SIZE _Of.y
            #define AGE _Of.z
            #define U _Of.w
            #define SEED _Go.x
            #define COUNT _Go.y
            #define OPEN _Go.z

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 b : TEXCOORD0; float2 at : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.b = (v.uv - .5) * _Box.xy;
                o.at = PaperStage(mul(unity_ObjectToWorld, v.vertex).xyz);
                return o;
            }

            float hash21(float2 p)
            {
                p = p - 289.0 * floor(p / 289.0);
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p), u = f * f * (3 - 2 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x), lerp(hash21(i + float2(0, 1)), hash21(i + 1), u.x), u.y);
            }
            // -1 to 1.
            float wob(float x, float row) { return vnoise(float2(x, row * 7.13 + SEED * 3.7)) * 2 - 1; }
            float2 rot(float2 p, float a) { float s = sin(a), c = cos(a); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }
            // Hand-made fire: its shape changes a dozen times a second, its place moves smoothly.
            float Boil(float rate) { return floor(AGE * rate) / rate; }
            float wrap(float c, float n) { return c - n * floor(c / n); }

            float Seg(float2 p, float2 a, float2 b)
            {
                float2 d = b - a;
                return length(p - a - d * saturate(dot(p - a, d) / max(1e-3, dot(d, d))));
            }

            // --- Raised shapes: how far inside sheet k this spot lies, in px ---

            // Three tongues out of one foot (the origin); up is y.
            float Flame(float2 q, int k)
            {
                float S = SIZE * (1 - .17 * k) * OPEN;
                if (S < 5) return -100;
                float t = Boil(13), w = SIZE * (.25 - .043 * k) * (.5 + .5 * OPEN), best = -100;
                [unroll] for (int i = 0; i < 3; i++)
                {
                    float h = hash21(float2(i * 3.1, SEED)), side = i == 0 ? 0 : i == 1 ? -1 : 1;
                    float tall = i == 0 ? 1 : .48 + .24 * h, thick = i == 0 ? 1 : .62;
                    float y = q.y / (S * tall), p = saturate(y);
                    float sway = wob(y * 1.5 - t * 2.7 + i * 5.1, i + k * .07) * w * 1.35 * p + wob(t * 1.3, 9 + i) * w * .5 * p * p;
                    float x = q.x - side * w * .78 * (1 - .4 * p) - sway;
                    float wide = w * thick * 1.62 * pow(p + .015, .42) * pow(1 - p, .92);
                    best = max(best, min((wide - abs(x)) * .82, min((1 - y) * S * .5, q.y + 1)));
                }
                return best;
            }

            // A ball of fire flying toward +x, its tongues streaming behind.
            float Comet(float2 q, int k)
            {
                float t = Boil(15), R = SIZE * (1 - .2 * k), a = atan2(q.y, q.x);
                float best = R * (1 + .09 * wob(a * 1.4 + 9, t * 6 + k)) - length(q);
                [unroll] for (int i = 0; i < 5; i++)
                {
                    float lane = i - 2;
                    float L = SIZE * OPEN * (3.7 - .62 * abs(lane)) * (1 - .16 * k) * (1 + .32 * wob(t * 4.1, 20 + i));
                    float x = -q.x / max(1, L), p = saturate(x);
                    float c = lane * R * .40 * (1 - .25 * p) + wob(x * 2.3 - t * 7, 30 + i) * SIZE * .5 * p;
                    float wide = R * (i == 2 ? .66 : .46) * pow(1 - p, .75);
                    best = max(best, min((wide - abs(q.y - c)) * .85, min(R * .7 - q.x, (1 - x) * L * .4)));
                }
                return best;
            }

            // A burst seen from the front: COUNT lobes a sheet; the middle is cut away until only snippets are left. _More.x:
            // 0 spikes, 1 round puffs; _More.y: how deep the lobes are cut.
            float Burst(float2 q, int k)
            {
                float r = length(q), a = atan2(q.y, q.x) / TAU, n = max(4, COUNT);
                float go = 1 - pow(1 - saturate(U * 1.9 + .12), 2.8);
                float t = a * n + hash21(float2(SEED, k)) * .7, c = floor(t), f = abs(frac(t) - .5) * 2;
                float h = hash21(float2(wrap(c, n), SEED * 1.7 + k * 3.3));
                float lobe = lerp(pow(1 - f, 1.15), sqrt(saturate(1 - f * f)), _More.x);
                float deep = _More.y;
                float far = SIZE * go * (1 - .165 * k) * (1 - deep + deep * lobe * (.62 + .56 * h));
                float cut = smoothstep(.30, 1, U);
                float near = SIZE * cut * (1.10 + .02 * k) * (1 + .10 * wob(a * 9, 3 + k)) - 3;
                // _More.z: broken blocks instead of petals, each with straight sides and a flat end, on a rough core.
                [branch] if (_More.z > .5)
                {
                    float S = SIZE * go * (1 - .165 * k), wide = (.30 + .12 * h) / n * TAU;
                    float off = abs(frac(t) - .5) / n * TAU, side = S * .62 * sin(wide) - r * sin(min(off, 1.5));
                    float end = S * (.56 + .50 * h) - r * cos(min(off, 1.5)) + (frac(t) - .5) * S * .16 * (h - .5) * 4;
                    float core = S * (1 - deep) * (1 + .06 * wob(a * 7, k)) - r;
                    float d = max(core, min(end, side));
                    return min(d, cut > 0 ? r - near : 1000);
                }
                return min((far - r) * lerp(.62, .85, _More.x), cut > 0 ? r - near : 1000);
            }

            // A snipped star: four long points, four short ones between them.
            float Star(float2 q, int k)
            {
                float go = 1 - pow(1 - saturate(U * 2.4 + .2), 2.6), thin = 1 - smoothstep(.35, 1, U);
                float S = SIZE * go * (1 - .22 * k), best = -100;
                [unroll] for (int i = 0; i < 2; i++)
                {
                    float2 p = abs(i == 0 ? q : rot(q, TAU / 8)) / max(1, S * (i == 0 ? 1 : .58));
                    float v = pow(pow(p.x, .56) + pow(p.y, .56), 1 / .56);
                    best = max(best, (thin * (1.02 - .25 * (1 - thin)) - v) * S * .30);
                }
                return best;
            }

            // A crescent, its back toward +x.
            float Moon(float2 q, int k)
            {
                float S = SIZE;
                float a = S * (1 - .055 * k) - length(q + float2(S * .5, 0));
                float b = length(q + float2(S * (.92 - .03 * k), 0)) - S * (.93 + .015 * k);
                return min(a, b);
            }

            // Corner j of a bolt of n legs; it jumps a dozen times a second.
            float2 Knot(float j, float n, float t)
            {
                if (j < .5) return 0;
                if (j > n - .5) return float2(SIZE, 0);
                float side = fmod(j, 2) < .5 ? 1 : -1;
                return float2((j + (hash21(float2(j + 9, SEED + t * 5)) - .5) * .55) * SIZE / n, side * SIZE * _More.x * (.45 + .9 * hash21(float2(j, SEED + t * 7))));
            }

            // A bolt from the origin to (SIZE, 0), COUNT px thick, cut with scissors: every leg starts broad past its corner and
            // thins to the next one.
            float Bolt(float2 q, int k)
            {
                float t = Boil(15), n = clamp(round(SIZE / 66), 3, 9), P = SIZE / n, c = floor(q.x / P), best = -100;
                float W = COUNT * OPEN, in_ = k * W * .24;
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float j = c + i;
                    [branch] if (j < -.5 || j > n - .5) continue;
                    float2 a = Knot(j, n, t), b = Knot(j + 1, n, t);
                    float run = max(4, b.x - a.x), slope = (b.y - a.y) / run, g = saturate((q.x - a.x) / run);
                    // Thin where it begins, a point where it ends.
                    float ends = min(1, min(.45 + q.x / P, (SIZE - q.x) / (P * .85)));
                    float mid = a.y + slope * (q.x - a.x) - (b.y > a.y ? 1 : -1) * W * .55 * (1 - g);
                    float wide = W * lerp(1.42, .62, g) * ends;
                    best = max(best, min((wide - abs(q.y - mid)) / sqrt(1 + slope * slope) - in_, min(q.x - a.x, b.x - q.x + in_ * 2) + 1.5 - in_));
                }
                return best;
            }

            // COUNT thorns out of the ground, each folded down its length: sheet 2 is the fold's lit side.
            float Thorns(float2 q, int k)
            {
                float best = -100;
                int n = (int)clamp(COUNT, 1, 7);
                [loop] for (int i = 0; i < n; i++)
                {
                    float m = i - (n - 1) * .5, h = hash21(float2(i, SEED));
                    float up = saturate(OPEN * 1.25 - .12 * h) , L = SIZE * (1 - .15 * abs(m)) * (.78 + .3 * h) * up;
                    if (L < 6) continue;
                    float2 p = rot(q - float2(m * SIZE * .15, 0), m * .26 + (h - .5) * .24);
                    float y = p.y / L, w = SIZE * (.075 + .02 * h);
                    float x = p.x - (h > .5 ? 1 : -1) * SIZE * .16 * y * y;
                    float d = min((w * pow(saturate(1 - y), .85) - k * 2.4 - abs(x)) * .95, p.y + 2);
                    if (k == 2) d = min(d + 2.4, -x * (h > .5 ? 1 : -1));
                    best = max(best, d);
                }
                return best;
            }

            // COUNT ice crystals out of the ground: a dark rim, the body, and two folded faces.
            float Crystals(float2 q, int k)
            {
                float best = -100;
                int n = (int)clamp(COUNT, 1, 7);
                [loop] for (int i = 0; i < n; i++)
                {
                    float m = i - (n - 1) * .5, h = hash21(float2(i + 3, SEED));
                    float L = SIZE * (1 - .17 * abs(m)) * (.74 + .34 * h) * saturate(OPEN * 1.2 - .1 * h);
                    if (L < 6) continue;
                    float2 p = rot(q - float2(m * SIZE * .17, 0), m * .23 + (h - .5) * .16);
                    float w = SIZE * (.085 + .03 * h) * (.6 + .4 * saturate(p.y / (L * .5)));
                    float d = min(min(w - abs(p.x), (L - p.y - abs(p.x) * 1.5) * .6), p.y + 2) - min(k, 1) * 2.2;
                    // The faces between the folds.
                    if (k == 2) d = min(d, w * .1 - p.x);
                    if (k == 3) d = min(d, min(w * -.32 - p.x, (L * .78 - p.y - abs(p.x) * 1.5) * .6));
                    best = max(best, d);
                }
                return best;
            }

            // A slab of card shoved up out of the floor: its front, its lit top, a crack.
            float Slabs(float2 q, int k)
            {
                float best = -100;
                int n = (int)clamp(COUNT, 1, 5);
                [loop] for (int i = 0; i < n; i++)
                {
                    float m = i - (n - 1) * .5, h = hash21(float2(i + 5, SEED));
                    float L = SIZE * (1 - .20 * abs(m)) * (.62 + .42 * h) * saturate(OPEN * 1.2 - .1 * h);
                    if (L < 6) continue;
                    float2 p = rot(q - float2(m * SIZE * .33, 0), m * .14 + (h - .5) * .2);
                    float w = SIZE * (.15 + .04 * h), top = L + p.x * (h - .5) * .5;
                    float d = min(min(w - abs(p.x), top - p.y), p.y + 2) - min(k, 1) * 2.2;
                    if (k == 2) d = min(d, min(p.y - top + SIZE * .10, w - 4 - abs(p.x)));
                    if (k == 3) d = min(d, 1.6 - abs(p.x + w * .2 + (p.y - top * .5) * .3 + 3 * wob(p.y / 14, i)));
                    best = max(best, d);
                }
                return best;
            }

            // A folded fan opening over the origin: odd pleats lie on the even ones.
            float Fan(float2 q, int k)
            {
                float r = length(q), a = atan2(q.x, q.y), n = max(6, COUNT);
                float half_ = _More.x * OPEN, t = (a / max(.01, half_) * .5 + .5) * n, f = frac(t);
                float S = SIZE * (1 - .02 * k), edge = S * (.93 + .07 * sqrt(saturate(1 - pow(f * 2 - 1, 2))));
                float d = min(min(edge - r, r - S * .16), (half_ - abs(a)) * r) - (k > 0 ? 2.2 : 0);
                float pleat = half_ * 2 / n * r;
                if (k == 2) d = min(d, (fmod(floor(t), 2) < .5 ? 1 : -1) * min(f, 1 - f) * pleat);
                if (k == 3) d = min(d, 3 - abs(r - S * .74));
                return d;
            }

            // A little paper ghost: a round head, a wavy hem, two eyes cut out of its front sheet.
            float Ghost(float2 q, int k)
            {
                float S = SIZE * (.6 + .4 * OPEN), w = S * (.30 - .035 * k);
                float x = q.x - wob(q.y / S * 1.3 - AGE * 1.8, 4) * S * .14 * saturate(.7 - q.y / S);
                float head = w - length(float2(x, q.y - S * .66));
                float hem = S * (.10 + .035 * k) + S * .07 * sin(x / S * 21 + AGE * 6) + S * .10 * saturate(abs(x) / w) ;
                float body = min(min(w * (1 + .16 * (1 - q.y / S)) - abs(x), q.y - hem), S * .68 - q.y);
                float d = max(head, body);
                if (k >= 2)
                {
                    float eye = length((float2(abs(x), q.y) - float2(S * .105, S * .66)) / float2(.72, 1)) - S * .058;
                    d = min(d, eye);
                }
                return d;
            }

            // Three claws dragged across, from the top left to the bottom right.
            float Claws(float2 q, int k)
            {
                q = rot(q, .62);
                float best = -100;
                [unroll] for (int i = 0; i < 3; i++)
                {
                    float m = i - 1, L = SIZE * (1 - .16 * abs(m)) * .5, run = OPEN * 2 - 1;
                    float2 p = float2(q.x - m * SIZE * .06, q.y - m * SIZE * .24 - SIZE * .10 * (1 - pow(q.x / SIZE * 2, 2)));
                    float f = p.x / L;
                    float w = COUNT * (1 - f * f) * (1 - U) * (1 - .26 * k);
                    float ragged = 1 + .22 * wob(q.x / 11, 5 + i);
                    best = max(best, min(w * ragged - abs(p.y), (run - f) * L) * .9);
                }
                return best;
            }

            // A ring of pleated card running out: COUNT strips, each folded down its middle (sheet 2 its half in the light, 3 the
            // fold), edge to edge at first; then they come apart and shrink to nothing.
            float Crease(float2 q, int k)
            {
                if (k > 3) return -100;
                float n = max(8, floor(COUNT)), t = atan2(q.y, q.x) / TAU * n + .5, c = wrap(floor(t), n), f = frac(t) - .5, h = hash21(float2(c, SEED));
                float go = 1 - pow(1 - U, 2.3), apart = smoothstep(.30, .92, U), left = saturate(1 - apart * (.72 + .55 * h));
                float R = SIZE * (.24 + .76 * go), arc = R * TAU / n;
                float wide = arc * .5 * left + 1.5 * (1 - apart), tall = SIZE * _More.x * .5 * (.30 + .70 * left) * saturate(U * 8 + .2);
                float x = f * arc, y = length(q) - R - apart * SIZE * .13 * (h - .35);
                // Folded card stands out at the fold: both rims of the ring are a zigzag.
                float d = min(wide - abs(x), (tall * (1.30 - 1.15 * abs(f)) - abs(y)) * .85) - min(k, 1) * 1.7;
                float a = c / n * TAU, lit = dot(float2(-sin(a), cos(a)), float2(-.52, .85)) >= 0 ? 1 : -1;
                if (k >= 2) d = min(d, x * lit);
                if (k == 3) d = min(d, 1.7 - x * lit);
                return d;
            }

            float Side(float2 p, float2 a, float2 b) { float2 d = normalize(b - a); return (p.x - a.x) * d.y - (p.y - a.y) * d.x; }

            // The bolt everyone draws: two long triangles, base to base (a shot, its point toward +x).
            float Zap(float2 q, int k)
            {
                float S = SIZE * (.7 + .3 * OPEN) * (1 + .05 * sin(AGE * 47)), in_ = k * S * .030, best = -100;
                float2 p = q / float2(1.18, .80);
                [unroll] for (int i = 0; i < 2; i++)
                {
                    float2 m = (i == 0 ? p : -p) / S;
                    float2 A = float2(-.531, 0), C = float2(.029, .096), B = float2(.192, -.356);
                    float d = min(min(Side(m, A, C), Side(m, B, A)) * S - in_, Side(m, C, B) * S - in_ * .55);
                    best = max(best, d);
                }
                return best * .85;
            }

            // Paper streamers behind something that flies toward +x: COUNT ribbons waving, turning over (sheet 2 their bright
            // face), a swallow's tail cut in each end.
            float Streamers(float2 q, int k)
            {
                if (k > 2) return -100;
                float best = -100, x = -q.x;
                int n = (int)clamp(COUNT, 1, 5);
                [loop] for (int i = 0; i < n; i++)
                {
                    float m = i - (n - 1) * .5, h = hash21(float2(i, SEED));
                    float L = max(8, SIZE * OPEN * (1 - .13 * abs(m)) * (.86 + .28 * h)), p = saturate(x / L);
                    float a = x / (SIZE * .105) - AGE * 23 + i * 2.3;
                    float mid = m * SIZE * .105 * (.45 + p) + sin(a) * SIZE * .052 * (.2 + p);
                    float turn = cos(a + .9), w = SIZE * .047 * (.34 + .66 * abs(turn)) * (1 - .30 * p), off = abs(q.y - mid);
                    float d = min((w - off) * .85, min(x + 6, (L - x - max(0, w - off) * 1.5) * .6)) - min(k, 1) * 1.5;
                    if (k == 2) d = min(d, turn * w * 1.5);
                    best = max(best, d);
                }
                return best;
            }

            // A sight: a thin ring of card SIZE px round, COUNT teeth pointing in. _More.x: how long a tooth is, _More.y: half the
            // ring's width, _More.z: half a tooth's width (px).
            float Sight(float2 q, int k)
            {
                if (k > 2) return -100;
                float r = length(q), n = max(3, COUNT), f = abs(frac(atan2(q.y, q.x) / TAU * n) - .5) / n * TAU;
                float in_ = SIZE - r, x = sin(f) * r, L = max(1, _More.x), w = _More.z;
                float tooth = min((w * (1 - in_ / L) - x) * L / sqrt(L * L + w * w), in_ + 1);
                float d = max(_More.y - abs(in_), tooth) - k * 1.5;
                return d;
            }

            // --- Holes in the floor (y runs away from the eye) ---

            // One clean cut along x, COUNT px wide in the middle.
            float Slit(float2 q, int k)
            {
                float L = SIZE * .5, f = q.x / L;
                return min((COUNT * OPEN * (1 - f * f) - k * 2.6 * OPEN) - abs(q.y), (1 - abs(f)) * L * .3);
            }

            // A cut that follows a shot: it opens behind its head (_More.x px along x) and shuts _More.y px behind it.
            // COUNT px wide; _More.z: 0 a clean cut, 1 punched dots, 2 a torn zigzag, 3 a scorched line.
            float Trail(float2 q, int k)
            {
                float back = _More.x - q.x, ends = smoothstep(-6, 26, q.x) * smoothstep(-4, 22, _More.w - q.x);
                float wide = COUNT * smoothstep(0, 46, back) * (1 - smoothstep(.25, 1, back / max(1, _More.y))) * OPEN * ends;
                if (_More.z < .5) return (wide - k * 2) - abs(q.y);
                if (_More.z < 1.5)
                {
                    float n = COUNT * 3.1, c = floor(q.x / n) + .5;
                    float b2 = _More.x - c * n;
                    float r = COUNT * smoothstep(0, 40, b2) * (1 - smoothstep(.35, 1, b2 / max(1, _More.y))) * OPEN * step(c * n, _More.w);
                    return r - k * 2 - length(q - float2(c * n, 0));
                }
                if (_More.z < 2.5)
                {
                    float n = 34, c = floor(q.x / n), f = frac(q.x / n);
                    float y = lerp(hash21(float2(c, SEED)), hash21(float2(c + 1, SEED)), f) * 2 - 1;
                    return ((wide - k * 2) - abs(q.y - y * 15)) * .7;
                }
                return (wide * (1 + .5 * wob(q.x / 13, 2 + k)) - k * 2.2) - abs(q.y - 3 * wob(q.x / 30, 8));
            }

            // Burnt through: a ragged round edge.
            float Burn(float2 q, int k)
            {
                float r = length(q), S = SIZE * OPEN;
                float rag = (vnoise(q / (SIZE * .34) + SEED * 5.1 + k * .23) - .5) * .62 + (vnoise(q / 13 + SEED + k * .4) - .5) * .20;
                return (S * (1 + rag) - k * 5 * OPEN - r) * .85;
            }

            // Burnt down to dark coal, the glow in its cracks. Coarse and turned, or the noise's own grid shows as little bricks.
            float3 Coal(float2 q, float3 light)
            {
                float2 r = float2(q.x * .825 - q.y * .565, q.x * .565 + q.y * .825), t = float2(q.x * .9 + q.y * .435, q.y * .9 - q.x * .435);
                float n = vnoise(r / 42 + SEED) + .5 * vnoise(t / 20 + SEED + 7);
                float crack = smoothstep(0, 1, 1 - abs(n - .75) / .075), heat = .3 + .85 * vnoise(r / 92 + float2(1, AGE * .7));
                return float3(.15, .06, .055) * (.85 + .45 * vnoise(t / 59 + 4)) + light * crack * heat;
            }

            // A pointed leaf along +x from the origin.
            float Leaf(float2 p, float l, float w)
            {
                float t = saturate(p.x / l);
                return min(w * sin(3.14159 * pow(t, .72)) - abs(p.y), min(p.x, l - p.x));
            }

            // How far a ring of the pattern at radius `at` (of 1) has been punched.
            float Punched(float at) { return smoothstep(at, at + .20, OPEN * 1.22); }

            // A paper doily: rings of punched dots, petals and arches, a rosette or (_More.x) a skull in the middle.
            float Lace(float2 q, int k)
            {
                q = rot(q, _More.y);
                float S = SIZE, r = length(q), a = atan2(q.y, q.x), best = -100, in_ = k * 2.1;
                const float n = 12;
                // Petals pointing out, and dots at their tips.
                float w = TAU / n, b = (frac(a / w) - .5) * w;
                float2 p = float2(cos(b), sin(b)) * r;
                float o = Punched(.40);
                best = max(best, Leaf(p - float2(S * .40, 0), S * .19 * o, S * .052 * o));
                o = Punched(.62);
                best = max(best, S * .023 * o - length(p - float2(S * .645, 0)));
                // Arches between two petals, a small diamond in each.
                float b2 = (frac(a / w + .5) - .5) * w;
                float2 p2 = float2(cos(b2), sin(b2)) * r;
                o = Punched(.66);
                float arch = min(Leaf(p2 - float2(S * .56, 0), S * .30 * o, S * .092 * o), S * .036 * o - abs(length(p2 - float2(S * .70, 0)) - S * .080) );
                best = max(best, arch);
                best = max(best, (S * .034 * o - abs(p2.x - S * .70) * .8 - abs(p2.y)) * .8);
                // The rim: small dots, then scallops.
                float b3 = (frac(a / (w * .5)) - .5) * w * .5;
                float2 p3 = float2(cos(b3), sin(b3)) * r;
                o = Punched(.84);
                best = max(best, S * .021 * o - length(p3 - float2(S * .90, 0)));
                best = max(best, min(S * .012 * o - abs(length(p3 - float2(S * .885, 0)) - S * .108), p3.x - S * .925));
                // The inner ring.
                o = Punched(.26);
                best = max(best, S * .022 * o - length(p2 - float2(S * .365, 0)));
                if (_More.x < .5)
                {
                    float c = TAU / 6, b4 = (frac(a / c) - .5) * c;
                    float2 p4 = float2(cos(b4), sin(b4)) * r;
                    o = Punched(.0);
                    best = max(best, Leaf(p4 - float2(S * .06, 0), S * .24 * o, S * .058 * o));
                }
                else
                {
                    // The skull stays paper; the round window behind it, its eyes, nose and teeth are cut out.
                    float2 s = float2(q.x, q.y) / S;
                    o = Punched(.05);
                    float head = .185 - length((s - float2(0, .045)) / float2(1, .94));
                    float jaw = min(.108 - abs(s.x), min(s.y + .225, .02 - s.y)) ;
                    float horn = 100;
                    float2 h = float2(abs(s.x), s.y);
                    horn = min(.115 - length(h - float2(.205, .165)), length(h - float2(.245, .215)) - .115);
                    float bone = max(max(head, jaw), horn);
                    float eye = .056 - length((h - float2(.078, .025)) / float2(1, .9));
                    float nose = min(.028 - abs(s.x) - (s.y + .075) * .55, s.y + .118);
                    float teeth = min(.0075 - abs(abs(abs(s.x) - .036) - .018 ), min(.045 - abs(s.y + .185), .1));
                    float cut = max(eye, max(nose, teeth)) * S;
                    float window = min((.325 * o - length(s)) * S, -bone * S - 2);
                    best = max(best, max(window, cut * o - (1 - o) * 20));
                }
                return best - in_;
            }

            // A torn zigzag along x with ragged lips, COUNT px wide.
            float Tear(float2 q, int k)
            {
                float L = SIZE * .5, f = q.x / L, n = SIZE / 7, c = floor(q.x / n), g = frac(q.x / n);
                float y = lerp(hash21(float2(c, SEED)), hash21(float2(c + 1, SEED)), g) * 2 - 1;
                float rag = 1 + .30 * wob(q.x / 9, k + 1);
                return min(((COUNT * OPEN * (1 - f * f)) * rag - k * 2.4 * OPEN - abs(q.y - y * SIZE * .10)) * .66, (1 - abs(f)) * L * .3);
            }

            // Folded in six and snipped.
            float Flake(float2 q, int k)
            {
                float S = SIZE, r = length(q), a = atan2(q.y, q.x) / (TAU / 6);
                a = abs(a - round(a)) * TAU / 6;
                float2 p = float2(cos(a), sin(a)) * r / S;
                float o = Punched(.0), best = min(.040 * o - p.y, .96 * o - p.x);
                o = Punched(.28); best = max(best, min(.030 * o - abs(p.y - (p.x - .34) * 1.15) * .7, min(.60 - p.x, p.x - .34)));
                o = Punched(.52); best = max(best, min(.028 * o - abs(p.y - (p.x - .60) * 1.15) * .7, min(.79 - p.x, p.x - .60)));
                o = Punched(.05); best = max(best, (.17 * o - max(p.x, dot(p, float2(.866, .5)))) );
                float b = atan2(q.y, q.x) / (TAU / 6) + .5;
                b = (b - round(b)) * TAU / 6;
                float2 m = float2(cos(b), sin(b)) * r / S;
                o = Punched(.4); best = max(best, (.060 * o - abs(m.x - .40) - abs(m.y) * 1.3) * .7);
                o = Punched(.7); best = max(best, .026 * o - length(m - float2(.62, 0)));
                return best * S - k * 2.2;
            }

            // COUNT dots punched in a ring, one after another.
            float Dots(float2 q, int k)
            {
                float n = max(3, COUNT), a = (atan2(q.y, q.x) / TAU + .5) * n, c = floor(a), b = (a - c - .5) * TAU / n;
                float o = saturate(OPEN * 2.2 - wrap(c + floor(SEED), n) / n * 1.2);
                return SIZE * .17 * o - k * 2 - length(float2(cos(b), sin(b)) * length(q) - float2(SIZE * .80, 0));
            }

            // Two spread wings of feather cuts, their tips up and out (toward +y).
            float Wings(float2 q, int k)
            {
                float best = -100, S = SIZE;
                float2 p = float2(abs(q.x), q.y + S * .16);
                [unroll] for (int i = 0; i < 6; i++)
                {
                    float o = saturate(OPEN * 1.6 - i * .11);
                    float2 l = rot(p - float2(S * .07, 0), -(1.30 - i * .27));
                    best = max(best, Leaf(l - float2(S * .13, 0), S * (.86 - .075 * i) * o, S * (.058 - .003 * i) * o));
                }
                return best - k * 2.2;
            }

            // A cloud: six round lobes on a flat foot, breathing; the origin is its middle.
            float Cloud(float2 q, int k)
            {
                float S = SIZE * OPEN, best = -100;
                if (S < 6) return -100;
                [unroll] for (int i = 0; i < 6; i++)
                {
                    float m = (i - 2.5) / 2.5, h = hash21(float2(i, SEED));
                    float r = S * (.34 - .17 * m * m + .05 * h) * (1 + .035 * sin(AGE * (1.2 + h) + i * 2.1));
                    best = max(best, r - length(q - float2(m * S * .68, S * (.13 - .13 * m * m + .05 * h))));
                }
                // Flat under it; each sheet a little smaller and higher than the one before.
                return min(best, (q.y + S * .17) * 1.0) - (k > 0 ? 2.4 : 0) - S * .085 * max(0, k - 1);
            }

            // A tangle of briars: four arches out of the ground, spikes along both their sides, a lighter line down the middle.
            float Briar(float2 q, int k)
            {
                float best = -100;
                [loop] for (int i = 0; i < 4; i++)
                {
                    float h = hash21(float2(i + 7, SEED)), R = SIZE * (.34 + .17 * h) * saturate(OPEN * 1.15 - .1 * h);
                    if (R < 5) continue;
                    float2 p = q - float2((i - 1.5) * SIZE * .25, (h - .75) * SIZE * .16);
                    p.x *= 1.18 - .3 * h;
                    float r = length(p), f = abs(frac(atan2(p.y, p.x) * (13 + i) / 6.2831853 + h) * 2 - 1);
                    float w = SIZE * (.034 + .085 * pow(saturate(1 - f * 2.1), 1.2));
                    float d = min((w - abs(r - R)) * .8, q.y + 2) - min(k, 1) * 2;
                    if (k == 2) d = min(d, SIZE * .014 - abs(r - R - SIZE * .008));
                    best = max(best, d);
                }
                return best;
            }

            // --- What only the cards of the heroes' third level use (Game/Fx/RoadFxPicks.cs): 18 and 19 ---

            // Splinters of ice flying out of one spot, SIZE px far: COUNT long ones and as many short ones between them, each folded down
            // its length (sheet 2 its half in the light, 3 the shine on it). At the end they shrink to nothing.
            float Splinters(float2 q, int k)
            {
                float best = -100, n = max(4, floor(COUNT)), t = atan2(q.y, q.x) / TAU * n;
                float go = 1 - pow(1 - saturate(U * 1.15 + .10), 3), left = 1 - smoothstep(.40, 1, U);
                [loop] for (int i = 0; i < 6; i++)
                {
                    float out_ = i < 3 ? 1 : 0, c = floor(t + .5 - .5 * out_) + i - 4 + 3 * out_, own = wrap(c, n);
                    float h = hash21(float2(own, SEED + 5.3 * (1 - out_))), g = hash21(float2(own + 11, SEED + 2.1 + 5 * (1 - out_)));
                    float a = (c + .5 * out_ + (h - .5) * .45) / n * TAU;
                    float L = SIZE * lerp(.26 + .12 * g, .44 + .18 * g, out_) * (.25 + .75 * left), tip = SIZE * go * lerp(.50 + .18 * h, .86 + .14 * h, out_);
                    float2 p = rot(q, -a);
                    float x = (p.x - tip + L * .5) / (L * .5), w = SIZE * lerp(.066, .098, out_) * (.75 + .5 * g), lit = h > .5 ? 1 : -1;
                    // (A thin line would still throw its shadow: at the end each is less than nothing.)
                    float d = (min(1, min((x + 1) / .6, (1 - x) / 1.4)) * w - abs(p.y)) * .92 - (1 - left) * (w + 7) - min(k, 1) * 1.8;
                    if (k == 2) d = min(d, p.y * lit);
                    if (k == 3) d = min(d, min(p.y * lit - w * .34, (.35 - abs(x + .1)) * L * .5));
                    best = max(best, d);
                }
                return best;
            }

            // A block of the row as a card, its corners cut off: SIZE px high, COUNT px wide, _More.x of that while it turns over. Sheet 1 its
            // face, 2 the window in it, 3 the light behind that.
            float Block(float2 q, int k)
            {
                float turn = max(.05, abs(_More.x)), in_ = k == 0 ? 0 : k == 1 ? 5 : k == 2 ? 17 : 27;
                float2 h = float2(COUNT, SIZE) * .5 - in_, p = abs(float2(q.x / turn, q.y));
                float c = k == 0 ? 13 : 10;
                return min(min((h.x - p.x) * turn, h.y - p.y), (h.x + h.y - c - p.x - p.y) * .7071 * turn);
            }

            float CardShape(float2 q, int k)
            {
                if (k > 3) return -100;
                [branch] if (_More.w > .5) return Block(q, k);
                return Splinters(q, k);
            }

            // How far the nearest crack in the ice is, px: its cells are about 62 by 31.
            float Crack(float2 p)
            {
                float2 g = p / float2(62, 31) + SEED, c = floor(g), f = g - c, r = 0;
                float near_ = 9, best = 9;
                [loop] for (int i = 0; i < 9; i++)
                {
                    float2 b = float2(fmod(i, 3), floor(i / 3.0)) - 1, o = b + .12 + .76 * float2(hash21(c + b), hash21(c + b + 57)) - f;
                    float d = dot(o, o);
                    if (d < near_) { near_ = d; r = o; }
                }
                [loop] for (int j = 0; j < 9; j++)
                {
                    float2 b = float2(fmod(j, 3), floor(j / 3.0)) - 1, o = b + .12 + .76 * float2(hash21(c + b), hash21(c + b + 57)) - f, e = o - r;
                    if (dot(e, e) > 1e-4) best = min(best, dot(.5 * (r + o), normalize(e)));
                }
                return best * 36;
            }

            // How far the ice reaches at this place of its edge, 0 to 1: straight cuts between corners `apart` px from each other.
            float Rim(float x, float apart, float row)
            {
                float c = floor(x / apart);
                return lerp(hash21(float2(c, row + SEED)), hash21(float2(c + 1, row + SEED)), x / apart - c);
            }

            // A sheet of ice that lies on the road, seen from the side as the road is: SIZE px to both sides, COUNT px deep to both. _More: how far
            // it has run out from its left end (0-1), how wide its cracks are and how far its pieces have shrunk (px), where a glint is on it
            // (px from its middle). Sheet 0: its cut side, toward us; 1 its pale rim; 2 the ice; 3 the light on it; 4 the cracks.
            float Ice(float2 q, int k)
            {
                float2 p = float2(q.x, q.y * _How.w);
                float H = COUNT, e = min(p.x + SIZE, min(SIZE, (2 * SIZE + 20) * _More.x - SIZE) - p.x);
                // Its ends run out in points.
                float far_ = min(H * (.72 + .28 * Rim(p.x, 58, 3)), H * .10 + max(0, e) * .60), near_ = min(H * (.74 + .26 * Rim(p.x, 47, 9)), H * .16 + max(0, e) * .85);
                float d = min(min(far_ - p.y, p.y + near_ + (k == 0 ? 8 : 0)), e * .8) - (k > 1 ? 2.8 : 0);
                [branch] if (_More.y + _More.z > .01)
                {
                    float c = Crack(p);
                    if (k == 4) return min(d - 2, _More.y - c);
                    d = min(d, c - _More.z);
                }
                if (k == 4) return -100;
                [branch] if (k == 3)
                {
                    float s = p.x + p.y * 1.5, c = floor(s / 92), h = hash21(float2(c, SEED)), g = hash21(float2(c, SEED + 4));
                    float streak = min(2 + 9 * h - abs(s - (c + .3 + .4 * g) * 92), H * (.22 + .34 * g) - abs(p.y - H * (h - .5) * .9));
                    float glint = max(17 - abs(s - _More.w), 4.5 - abs(s - _More.w - 34));
                    d = min(d - 2.5, max(streak, glint) * .6);
                }
                return d;
            }

            float Shape(float2 q, int k)
            {
                int s = (int)(_Of.x + .5);
            #if defined(CUT_SET)
                [branch] if (s == 20) return Slit(q, k);
                [branch] if (s == 21) return Trail(q, k);
                [branch] if (s == 22) return Burn(q, k);
                [branch] if (s == 23) return Lace(q, k);
                [branch] if (s == 24) return Tear(q, k);
                [branch] if (s == 25) return Flake(q, k);
                [branch] if (s == 27) return Dots(q, k);
                return Wings(q, k);
            #elif defined(CARD_SET)
                [branch] if (s == 7) return Crystals(q, k);
                [branch] if (s == 8) return Slabs(q, k);
                [branch] if (s == 9) return Fan(q, k);
                [branch] if (s == 10) return Ghost(q, k);
                [branch] if (s == 11) return Claws(q, k);
                [branch] if (s == 12) return Crease(q, k);
                [branch] if (s == 13) return Zap(q, k);
                [branch] if (s == 14) return Streamers(q, k);
                [branch] if (s == 16) return Cloud(q, k);
                [branch] if (s == 17) return Briar(q, k);
                [branch] if (s == 18) return CardShape(q, k);
                [branch] if (s == 19) return Ice(q, k);
                return Sight(q, k);
            #else
                [branch] if (s == 0) return Flame(q, k);
                [branch] if (s == 1) return Comet(q, k);
                [branch] if (s == 2) return Burst(q, k);
                [branch] if (s == 3) return Star(q, k);
                [branch] if (s == 4) return Moon(q, k);
                [branch] if (s == 5) return Bolt(q, k);
                return Thorns(q, k);
            #endif
            }

            // Beams of light standing over a punched floor: soft, only added. They stand on the near edge of the round hole.
            float3 Shafts(float2 q)
            {
                float x = q.x / max(1, COUNT), side = saturate(1 - x * x), up = q.y / SIZE;
                float foot = up + COUNT * .50 * sqrt(side) / SIZE;
                float lines_ = 0;
                [unroll] for (int i = 0; i < 3; i++)
                    lines_ += pow(vnoise(float2(q.x / (13 + 9 * i) * (1 - .22 * saturate(up)) + SEED * 9 + i * 31, AGE * (.5 + .3 * i))), 3) * (1.2 - .25 * i);
                return _Glow.rgb * _Glow.a * lines_ * side * side * smoothstep(0, .45, foot) * pow(saturate(1 - up), 1.5) * OPEN;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 q = i.b + _Box.zw;
            #if defined(CUT_SET)
                [branch] if (_Of.x > 29.5) return fixed4(Shafts(q), 0);
            #endif
                // On the floor what looks half as deep is as long as what is wide.
                q.y /= _How.w;
                if (_Go.w != 0) q = rot(q, -_Go.w);
                int n = (int)(_How.y + .5);
                float thick = _How.z;
                float px = max(1e-3, length(float2(ddx(i.b.x), ddy(i.b.x))));

                float d[SHEETS], s[SHEETS];
                // Raised: the sheet's shadow falls down and to the right (on the heroes' road, where the lamp hangs far off on the right, to the left).
                // Cut in: the far wall of the hole, seen from the front.
            #if defined(CUT_SET)
                float2 off = float2(0, thick / _How.w);
            #else
                float2 off = float2(_PaperMid.x - i.at.x > 1500 ? .45 : -.45, .9) * thick * 1.7;
            #endif
                if (_Go.w != 0) off = rot(off, -_Go.w);
                [unroll] for (int z = 0; z < SHEETS; z++) d[z] = s[z] = -1000;
                // Each sheet twice, here and at its shadow's offset, by one and the same call.
                [loop] for (int c = 0; c < n * 2; c++)
                {
                    float v = Shape((c & 1) ? q + off : q, c >> 1);
                    if (c & 1) s[c >> 1] = v; else d[c >> 1] = v;
                }
                float w[SHEETS];
                [unroll] for (int m = 0; m < SHEETS; m++) w[m] = clamp(fwidth(d[m]), px * .6, px * 2.6);

                // Nothing may show the box it is drawn in.
                float2 side = _Box.xy * .5 - abs(i.b);
                float inBox = saturate(min(side.x, side.y) / 10);
                float3 col = 0;
                float a = 0;

            #if !defined(CUT_SET)
                {
                    [unroll] for (int j = 0; j < SHEETS; j++)
                    {
                        float cov = saturate(.5 + d[j] / w[j]);
                        // The sheet's shadow on the ones under it.
                        float under = smoothstep(-thick * 1.5, thick * .9, s[j]) * .46;
                        if (j > 0) col *= lerp(1, float3(.52, .36, .44), under);
                        float lip = 1 - smoothstep(px * .5 + .7, px * .9 + 1.5, d[j]);
                        float3 face = _Ink[j].rgb;
                        // Paler where the card is cut, and a little deeper toward the shadow side.
                        float down = saturate((s[j] - d[j]) / (thick * 3));
                        face *= 1.04 - .16 * down;
                        face = lerp(face, saturate(face * 1.25 + .20), lip * .85);
                        col = lerp(col, face, cov);
                        a = a + cov * (1 - a);
                    }
                    // How much of the place's own light it needs: 1 plain card, 0 burning by itself.
                    float3 lit = PaperLit(col, i.at, i.at, 0, 0, 1);
                    col = lerp(col, lit, _Ink[0].a);
                    col = saturate(col) * a;
                    float out_ = max(0, -d[0]), near_ = saturate(1 - out_ / 36);
                    col += _Glow.rgb * _Glow.a * near_ * near_ * exp(-out_ / 17) * (1 - a) * .42;
                    // Its shade on what it lies on (less under one that burns by itself).
                    float drop = smoothstep(-thick * 1.8, thick * .9, s[0]) * lerp(.16, .40, _Ink[0].a) * (1 - a);
                    col += float3(.10, .04, .09) * drop;
                    a += drop;
                    return fixed4(col * inBox, a * inBox);
                }
            #else
                // --- Cut in ---
                float hole = saturate(.5 + d[0] / w[0]);
                float outside = max(0, -d[0]);
                float power = _Glow.a;
                float3 light = _Glow.rgb;
                float shape = _Of.x;
                bool burnt = shape > 21.5 && shape < 22.5 || shape > 20.5 && shape < 21.5 && _More.z > 2.5;
                bool torn = shape > 23.5 && shape < 24.5 || shape > 20.5 && shape < 21.5 && _More.z > 1.5 && _More.z < 2.5;
                float open_ = saturate(OPEN * 3);
                // The light that comes out of it lies on the paper round it.
                float near = saturate(1 - outside / 54);
                float3 spill = light * power * open_ * near * (.50 * exp(-outside / 7) + .28 * near * exp(-outside / 32));
                float fall = PaperFall(i.at);
                float3 card = _Ink[0].rgb * (.40 + .75 * fall);
                if (burnt)
                {
                    // Charred round the hole, with the ember still eating at its edge.
                    float char_ = saturate(1.15 * exp(-outside / (5 + 4 * vnoise(q / 9 + 3)))) * open_;
                    col = float3(.085, .035, .03) * char_;
                    a = char_;
                    float ember = exp(-outside / 1.7) * (.55 + .75 * vnoise(q / 6 + float2(0, AGE * 5)));
                    col += float3(1, .42, .07) * ember * open_ * 1.25;
                    spill *= .75;
                }
                else
                {
                    // The cut edge: a pale lip curled up by the blade (torn: wide, ragged and white).
                    float rag = torn ? 5.5 + 4 * vnoise(q / 5 + SEED) : 2.1;
                    float lip = (1 - smoothstep(rag - px, rag + px, outside)) * open_;
                    float3 rim = lerp(card * 1.25 + .06, light, .30 * power);
                    // Its own small shadow just outside.
                    float shade = exp(-max(0, outside - rag) / 3.2) * .34 * open_;
                    col = float3(.10, .04, .08) * shade * (1 - lip) + rim * lip;
                    a = shade * (1 - lip) + lip;
                }
                col += spill * (1 - a * .4);
                // Inside: the sheets under it, each with a smaller hole, lit from below; at the bottom the light itself.
                float3 deep = 0;
                [unroll] for (int j = 1; j < SHEETS; j++)
                {
                    float into = saturate(.5 + d[j - 1] / w[j - 1]);
                    bool last = j >= n;
                    if (j <= n)
                    {
                        float3 ledge = _Ink[min(j, SHEETS - 1)].rgb;
                        float ledgeOut = max(0, -d[min(j, SHEETS - 1)]);
                        // `_More.w` 1: burnt down to coals, not through (the heroes' road).
                        float3 face = last ? (_More.w > .5 && shape > 21.5 && shape < 22.5 ? Coal(q, light * power) : lerp(light, 1, .42 + .4 * saturate(d[j - 1] / 9)) * lerp(.92, 1.12, power)) : ledge * .35 + light * ledge * (1.5 * exp(-ledgeOut / 6)) * power;
                        deep = lerp(deep, face, j == 1 ? 1 : into);
                    }
                }
                // The far side of the hole shows how thick the floor is.
                float wall = hole * saturate(.5 - s[0] / w[0]);
                float3 wallCol = lerp(_Ink[0].rgb, light, .45) * (.55 + .55 * power);
                deep = lerp(deep, burnt ? float3(.30, .10, .05) + light * .35 : wallCol, wall * .9);
                col = lerp(col, deep, hole);
                a = lerp(a, 1, hole);
                return fixed4(saturate(PaperShoulder(col)) * inBox, a * inBox);
            #endif
            }
        ENDCG
        }
    }
}
