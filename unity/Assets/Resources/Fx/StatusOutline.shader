// A status shown as cut paper round a fighter's own outline (Fx/FxStatusLooks.cs), drawn just behind its body picture
// with the same sprite. Mode 0: a sticker edge, the outline grown by `_Width` px in `_FillColor` with a pale rim (War
// Cry). Mode 1: flames, paper layers (red, orange, yellow, each with a pale edge) rising off every top edge of the
// outline, up to `_Reach` px, tongues re-cut every beat (Burn). Drawn in front of the body: mode 2, the paper itself
// singed (a ragged patch eaten in from a point by the feet, `_P` xy, radius `_P` z: char, a glowing ember line, toasted
// paper past it; Burn); mode 3, the body lit by a fire at its feet (`_P` x its height: warm light rising from the feet,
// the edges facing down lit bright; Burn); mode 4, holes burnt right through the paper (`_Holes`, up to four: xy the
// middle in px from the feet in the picture's own space, z the opening's radius, w a seed; each a crisp black charred
// rim, a thin ember line, flat orange light inside with a yellow heart that pulses, the rims rippling a little;
// Burn); modes 5-17 painted on the body (BodyLook: Poison, Bleed, Shadow Rot, Chill, Freeze, Shock, Weaken, Stone
// Skin, Bark Hide, Iron Skin, Expose's torn flap, Marked, Spores); modes 18-21 follow the body's own forms through its
// shape map (`_Shape`, Fx/FxBodyShape.cs): Iron Skin, Stone Skin, Freeze, Bark Hide; 22-27 Chill, Shadow Rot, Shock,
// Weaken, Poison, Bleed. The quad is grown `_Grow` times about `_GrowAt` (the pivot when unset; the picture's middle for
// the hits, so there is room on every side) so there is room round the picture; samples outside the sprite's own rect are
// empty. Premultiplied output; `_T` the look's own clock (seconds).
// Bend.cginc and its properties as in FxSprite.shader, so the outline bends with the body.
Shader "Drakepg/StatusOutline"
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
        [PerRendererData] _Grow ("Quad grown by", Float) = 1.2
        [PerRendererData] _GrowAt ("Grown about: object xy, uv zw (0 the pivot)", Vector) = (0,0,0,0)
        [PerRendererData] _Mode ("0 edge, 1 flames, 2 singed, 3 lit, 4 holes, 5+ painted on the body", Float) = 0
        [PerRendererData] _Width ("Edge width px", Float) = 8
        [PerRendererData] _Reach ("Flame reach px", Float) = 40
        [PerRendererData] _Beat ("Beat", Float) = 0
        [PerRendererData] _FillColor ("Fill", Color) = (1,0.5,0.2,1)
        [PerRendererData] _RimColor ("Rim", Color) = (1,0.95,0.86,1)
        [PerRendererData] _T ("Clock", Float) = 0
        [PerRendererData] _P ("Mode numbers", Vector) = (0,0,0,0)
        [PerRendererData] _Shape ("Shape map (Fx/FxBodyShape.cs)", 2D) = "black" {}
        [PerRendererData] _Hit ("Hit: where, how far on, power", Vector) = (0,0,0,1)
        [PerRendererData] _ShapeInfo ("Shape map px, flip, texel", Vector) = (1,1,0.002,0.002)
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
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"
            #include "Bend.cginc"

            float4 _UvRect;
            float4 _PivotUv;
            float4 _Px;
            float _Grow;
            float4 _GrowAt;
            float _Mode;
            float _Width;
            float _Reach;
            float _Beat;
            fixed4 _FillColor;
            fixed4 _RimColor;
            float _T;
            float4 _P;
            float4 _Holes[4];

            // Design px per screen pixel, for the painted looks' smooth edges: set at the top of OutlineFrag, as gradients
            // can't be taken inside the looks' loops and branches.
            static float gAA = 0.5;

            // How much of a screen pixel is inside an edge x design px away (x above 0 inside): a smooth edge, not a cut.
            float Cov(float x)
            {
                return saturate(x / gAA + 0.5);
            }

            v2f OutlineVert(appdata_t IN)
            {
                // Grown first, then bent: a texel lands where the body's own copy of it does.
                IN.vertex.xy = _GrowAt.xy + (IN.vertex.xy - _GrowAt.xy) * _Grow;
                IN.vertex = BendVertex(IN.vertex);
                return SpriteVert(IN);
            }

            float A(float2 uv)
            {
                if (uv.x < _UvRect.x || uv.y < _UvRect.y || uv.x > _UvRect.z || uv.y > _UvRect.w) return 0;
                return tex2Dlod(_MainTex, float4(uv, 0, 0)).a;
            }

            float Hash(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            // How far flames reach above x (design px): pointed tongues, one per cell, each its own height, re-cut per beat.
            float Tongues(float x, float seed, float cell)
            {
                float u = x / cell + Hash(seed) * 7.0;
                float i = floor(u);
                float f = frac(u);
                // A fat tongue with a point: steep near the tip, broad at the root.
                float tri = 1 - abs(f * 2 - 1);
                float h = lerp(0.45, 1.0, Hash(i * 1.37 + seed * 3.1));
                return pow(tri, 0.7) * h;
            }

            float Hash2(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // Smooth value noise, 0-1.
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), u.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), u.x), u.y);
            }

            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // Cells of a cracked plate: x the distance to the nearest cell's middle, y how far from the edge to the next
            // cell (small on a crack); z a number for the cell.
            float3 Cells(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float d1 = 8, d2 = 8, id = 0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 o = float2(x, y);
                        float2 r = o + Hash22(i + o) - f;
                        float d = dot(r, r);
                        if (d < d1) { d2 = d1; d1 = d; id = Hash2(i + o); }
                        else if (d < d2) d2 = d;
                    }
                return float3(sqrt(d1), sqrt(d2) - sqrt(d1), id);
            }

            // How far inside the body a point is (design px, up to `most`): the nearest outside point on 12 rays. Steps of
            // most/12 find the first ring that reaches outside (the same 12 ways every ring, so it never jumps between them);
            // each ray outside there is then halved in three times, so the distance is smooth, not in steps.
            float Inside(float2 uv, float2 px, float most)
            {
                float stepD = most / 12;
                int hit = 0;
                for (int k = 1; k <= 12; k++)
                {
                    float d = stepD * k;
                    for (int j = 0; j < 12; j++)
                    {
                        float ang = j * 0.5235988 + 0.26;
                        if (A(uv + float2(cos(ang), sin(ang)) * d * px) < 0.5) { hit = k; break; }
                    }
                    if (hit > 0) break;
                }
                if (hit == 0) return most;
                float dk = stepD * hit;
                float best = most;
                for (int r = 0; r < 12; r++)
                {
                    float ang = r * 0.5235988 + 0.26;
                    float2 dir = float2(cos(ang), sin(ang)) * px;
                    if (A(uv + dir * dk) >= 0.5) continue;
                    float lo = dk - stepD, hi = dk;
                    for (int b = 0; b < 3; b++)
                    {
                        float mid = 0.5 * (lo + hi);
                        if (A(uv + dir * mid) < 0.5) hi = mid;
                        else lo = mid;
                    }
                    best = min(best, 0.5 * (lo + hi));
                }
                return best;
            }

            // A five-point star's edge (its distance from the middle) at angle `a`, points `ro` out, notches `ri`.
            float StarEdge(float a, float ro, float ri)
            {
                float a2 = fmod(a + 62.831853, 1.2566371);
                float m = 0.6283185 - abs(a2 - 0.6283185);
                float2 p0 = float2(ro, 0), p1 = ri * float2(0.809017, 0.587785);
                float2 e = p1 - p0;
                float2 dir = float2(cos(m), sin(m));
                return (p0.x * e.y - p0.y * e.x) / (dir.x * e.y - dir.y * e.x);
            }

            // Over `c`/`a` (straight colour, alpha), paint `nc` at alpha `na`.
            void Over(inout float3 c, inout float a, float3 nc, float na)
            {
                float o = na + a * (1 - na);
                c = o > 1e-4 ? (nc * na + c * a * (1 - na)) / o : nc;
                a = o;
            }

            // How much of a screen pixel at uv is outside the body (alpha under a half): the alpha's own slope across one
            // screen pixel turns the half-alpha line into a smooth edge, however big the picture's texels are on screen.
            float OutCov(float2 uv, float2 px)
            {
                float2 ox = float2(0.5 * gAA * px.x, 0), oy = float2(0, 0.5 * gAA * px.y);
                float a0 = A(uv), ax0 = A(uv - ox), ax1 = A(uv + ox), ay0 = A(uv - oy), ay1 = A(uv + oy);
                float g = length(float2(ax1 - ax0, ay1 - ay0));
                float mean = (a0 + ax0 + ax1 + ay0 + ay1) / 5;
                return saturate((0.5 - mean) / max(g, 0.02) + 0.5);
            }

            // The body's shape map (Fx/FxBodyShape.cs) for the looks that follow its forms (modes 18 and up): r signed map
            // texels inside the outline, gb the nearest outline point, a the half thickness. `_ShapeInfo` x design px per map
            // texel, y which way the picture's x runs on screen (+1/-1), zw one map texel in uv.
            sampler2D _Shape;
            float4 _ShapeInfo;

            float4 ShapeRaw(float2 su)
            {
                return tex2Dlod(_Shape, float4(su, 0, 0));
            }

            // The shape at uv: d design px inside the outline (minus outside), n the way out (unit, in the picture's own
            // space), T the half thickness there (design px): a limb's half width on a limb, the body's on the body.
            void ShapeAt(float2 uv, out float d, out float2 n, out float T)
            {
                float2 su = (uv - _UvRect.xy) / (_UvRect.zw - _UvRect.xy);
                float2 tx = _ShapeInfo.zw;
                float4 m = ShapeRaw(su);
                float2 g = float2(ShapeRaw(su + float2(tx.x, 0)).r - ShapeRaw(su - float2(tx.x, 0)).r,
                    ShapeRaw(su + float2(0, tx.y)).r - ShapeRaw(su - float2(0, tx.y)).r);
                float gl = length(g);
                // Out is down the slope; on the ridge (no slope), away from the nearest outline point's far side.
                float2 toE = (m.gb - su) / tx;
                n = gl > 0.15 ? -g / gl : (length(toE) > 1e-3 ? normalize(toE) : float2(0, 1));
                d = m.r * _ShapeInfo.x;
                T = max(m.a * _ShapeInfo.x, 1);
            }

            // The body puffed up like a cushion round its own outline: a 3D normal flat on the ridge, turned out toward the
            // edges (`round` how much); x as on screen, so a light from the upper left is lit there whichever way it faces.
            float3 Puff(float d, float2 n, float T, float round)
            {
                float s = saturate(d / T);
                float h = sqrt(saturate(1 - (1 - s) * (1 - s)));
                float slope = (1 - s) / max(h, 0.12) * round;
                return normalize(float3(n.x * _ShapeInfo.y * slope, n.y * slope, 1));
            }

            // Cells as Cells(), and `rel` from p to the nearest cell's point (cell units).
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

            // Shock's zigzag: its height at joint i, and a point's distance from one straight piece of it.
            float ShockY(float i, float baseY, float beat, float k)
            {
                return baseY + (Hash(i * 1.7 + beat * 3.1 + k * 11.0) - 0.5) * 15;
            }

            float SegDist(float2 p, float2 p0, float2 p1)
            {
                float2 ab = p1 - p0, ap = p - p0;
                return length(ap - ab * saturate(dot(ap, ab) / max(dot(ab, ab), 1e-4)));
            }

            // Bark Hide's plate: a point in the plate's own turned frame, and how far inside its ragged oval it is (px).
            float2 PlateQ(float2 p, float seed)
            {
                float th = (Hash(seed) - 0.5) * 0.6;
                float cs = cos(th), sn = sin(th);
                return float2(cs * p.x + sn * p.y, cs * p.y - sn * p.x);
            }

            float PlateSd(float2 q, float R, float seed)
            {
                // A chip of bark cut with scissors: six straight sides at uneven turns and reaches, tall and narrow (0.75 R
                // across, 1.3 R up and down), so no two plates match and none reads as a round sticker.
                float2 s = q / float2(0.75, 1.3);
                float d = 1e5;
                for (int i = 0; i < 6; i++)
                {
                    float ang = (i + 0.4 * (Hash(seed * 7.1 + i * 2.3) - 0.5)) * 1.0472;
                    float r = R * (0.8 + 0.3 * Hash(seed * 3.9 + i * 1.3));
                    d = min(d, r - dot(s, float2(cos(ang), sin(ang))));
                }
                // Back to px (about), and the cut a little torn.
                return d * 0.9 + R * 0.06 * (VNoise(q / (R * 0.3) + seed * 4.1) - 0.5);
            }

            // The looks painted on the paper body (modes 5 and up; Fx/FxStatusLooks.cs): `pos` design px from the feet in
            // the picture's own space, H the body's height (`_P` x), spots in `_Holes` (xy, radius, seed). Straight colour
            // and alpha out, before the body's own alpha. Every edge is a coverage (Cov) a screen pixel wide, not a cut.
            void BodyLook(int mode, float2 uv, float2 px, float2 pos, inout float3 c, inout float a)
            {
                float H = max(40, _P.x);
                float beat = floor(_Beat);
                float pulse = 0.5 + 0.5 * sin(_T * 3.14159);
                if (mode == 5)
                {
                    // Poison: acid-green ink soaking into the paper at the spots, a dark tide line round each, a pale heart;
                    // they swell a little every 2 s.
                    for (int h = 0; h < 4; h++)
                    {
                        float4 s = _Holes[h];
                        if (s.z < 0.5) continue;
                        float2 q = pos - s.xy;
                        float d = length(q);
                        float2 dir = q / max(d, 1e-4);
                        float R = s.z * (1 + 0.1 * pulse) * (0.78 + 0.4 * VNoise(dir * 2.2 + float2(s.w * 7.3, _T * 0.12)));
                        if (d > R + gAA) continue;
                        // The pale heart, then the tide line over it.
                        float k = Cov(R * (0.3 + 0.12 * VNoise(dir * 1.7 + s.w * 3.1)) - d);
                        float3 nc = lerp(float3(0.42, 0.72, 0.12), float3(0.74, 0.92, 0.32), k);
                        float na = lerp(0.78, 0.85, k);
                        k = Cov(d - (R - max(1.5, R * 0.14)));
                        nc = lerp(nc, float3(0.16, 0.34, 0.06), k);
                        na = lerp(na, 1, k);
                        Over(c, a, nc, na * Cov(R - d));
                    }
                }
                else if (mode == 6)
                {
                    // Bleed: a jagged cut through the paper at the spots, dark red inside, a pale lip on its upper side, and a
                    // drop running down from its low end every 1.6 s.
                    for (int h = 0; h < 4; h++)
                    {
                        float4 s = _Holes[h];
                        if (s.z < 0.5) continue;
                        float ang = -0.65 + (Hash(s.w * 3.7) - 0.5) * 0.5;
                        float2 ax = float2(cos(ang), sin(ang)), ay = float2(-ax.y, ax.x);
                        float2 q = pos - s.xy;
                        float u = dot(q, ax), v = dot(q, ay);
                        float L = s.z * 2.4;
                        float t = u / L;
                        float w = s.z * 0.42 * (1 - t * t) * (0.6 + 0.8 * VNoise(float2(u * 0.35 + s.w * 9.1, 2.3)));
                        float ends = Cov(L - abs(u));
                        // The lip from the cut's middle line up; the cut covers its lower part.
                        Over(c, a, float3(1, 0.95, 0.86), 0.9 * Cov(v) * Cov(w + 1.3 - v) * ends);
                        // The drop: from the cut's low end, down the body; the cut is painted over it, so never under it.
                        float2 end = s.xy + ax * L * 0.8;
                        float k = frac(_T / 1.6 + s.w);
                        float2 dp = end - float2(0, k * s.z * 6);
                        float2 dq = pos - dp;
                        dq.y *= dq.y > 0 ? 0.6 : 1;
                        Over(c, a, float3(0.72, 0.06, 0.08), Cov(s.z * 0.33 - length(dq)));
                        float cut = Cov(w - abs(v)) * ends;
                        Over(c, a, lerp(float3(0.4, 0.02, 0.05), float3(0.78, 0.07, 0.09), Cov(abs(v) - (w - 1.1))), cut);
                    }
                }
                else if (mode == 7)
                {
                    // Shadow Rot: purple-black rot eating in from the outline, its ragged front creeping, an ember line of
                    // violet along it.
                    float grow = 1 - pow(1 - saturate(_T / 1.4), 3);
                    float e = Inside(uv, px, 18);
                    float front = grow * (5.5 + 7.5 * VNoise(pos / 9 + float2(0, -_T * 0.15)) + 2 * VNoise(pos / 5));
                    float k = Cov(front - 2 - e);
                    Over(c, a, lerp(float3(0.58, 0.28, 0.72), float3(0.14, 0.06, 0.18), k), lerp(1, 0.95, k) * Cov(front - e));
                }
                else if (mode == 8)
                {
                    // Chill: white-blue frost along the outline (thicker on the edges facing up), crystals spiking in from
                    // it, the body a little cold.
                    Over(c, a, float3(0.62, 0.84, 1.0), 0.16);
                    float grow = 1 - pow(1 - saturate(_T / 1.0), 3);
                    float up = 1 - A(uv + float2(0, 6) * px);
                    float e = Inside(uv, px, 11);
                    float spike = pow(VNoise(pos / 2.2 + float2(3.1, 0)), 3);
                    float front = grow * (2.2 + 2.5 * VNoise(pos / 6) + 6 * spike) * (1 + 0.7 * up);
                    float k = Cov(front - 1.2 - e);
                    Over(c, a, lerp(float3(0.55, 0.8, 1.0), float3(0.9, 0.97, 1.0), k), lerp(0.95, 0.92, k) * Cov(front - e));
                }
                else if (mode == 9)
                {
                    // Freeze: frozen in a block of ice: tinted ice blue, white angular facet lines, some facets catching
                    // the light. (cell.y grows about 2 per cell across an edge, so half a cell per unit in px.)
                    float cellPx = H * 0.12;
                    float3 cell = Cells(pos / cellPx + 0.37);
                    float3 ice = cell.z > 0.72 ? float3(0.82, 0.95, 1.0) : float3(0.6, 0.83, 1.0);
                    Over(c, a, ice, cell.z > 0.72 ? 0.62 : 0.5);
                    Over(c, a, float3(0.96, 1, 1), 0.92 * Cov((0.055 - cell.y) * cellPx * 0.5));
                }
                else if (mode == 10)
                {
                    // Shock: zigzag lightning across the body with a dark paper edge, re-cut each beat, the body a little
                    // yellow; every seventh beat it flashes.
                    Over(c, a, float3(1, 0.93, 0.45), fmod(beat, 7) < 0.5 ? 0.6 : 0.1);
                    for (int k = 0; k < 3; k++)
                    {
                        float baseY = H * (0.32 + 0.21 * k) + (Hash(beat * 1.3 + k) - 0.5) * H * 0.08;
                        float seg = 8;
                        float xi = floor(pos.x / seg);
                        float x0 = (Hash(beat * 2.9 + k * 5.0) - 0.75) * H * 0.4, x1 = x0 + H * (0.35 + 0.3 * Hash(beat * 4.1 + k));
                        if (pos.x < x0 - gAA || pos.x > x1 + gAA) continue;
                        // Distance from the zigzag: the piece here and the pieces either side, so the joints are clean.
                        float jx = (xi - 1) * seg;
                        float y0 = ShockY(xi - 1, baseY, beat, k), y1 = ShockY(xi, baseY, beat, k);
                        float y2 = ShockY(xi + 1, baseY, beat, k), y3 = ShockY(xi + 2, baseY, beat, k);
                        float d = min(SegDist(pos, float2(jx, y0), float2(jx + seg, y1)),
                            min(SegDist(pos, float2(jx + seg, y1), float2(jx + seg * 2, y2)), SegDist(pos, float2(jx + seg * 2, y2), float2(jx + seg * 3, y3))));
                        float ends = Cov(pos.x - x0) * Cov(x1 - pos.x);
                        Over(c, a, float3(0.25, 0.16, 0.05), 0.8 * Cov(4.4 - d) * ends);
                        Over(c, a, float3(1, 0.8, 0.15), Cov(3.2 - d) * ends);
                        Over(c, a, float3(1, 1, 0.9), Cov(1.4 - d) * ends);
                    }
                }
                else if (mode == 11)
                {
                    // Weaken: the paper creased and faded: its colours washed out, three folds across it, each a dark and a
                    // light line with a soft shade on one side.
                    float3 own = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                    float g = dot(own, float3(0.3, 0.59, 0.11));
                    Over(c, a, lerp(own, g * 0.8 + 0.16, 0.6), 0.85);
                    for (int k = 0; k < 3; k++)
                    {
                        float ang = 0.35 + k * 0.9 + Hash(k * 3.3) * 0.4;
                        float2 n = float2(cos(ang), sin(ang));
                        float2 p0 = float2((Hash(k * 7.1) - 0.5) * H * 0.18, H * (0.3 + 0.22 * k));
                        float sd = dot(pos - p0, n);
                        Over(c, a, float3(0.1, 0.08, 0.1), 0.28 * saturate(1 - sd / 12) * Cov(sd - 1.3));
                        Over(c, a, lerp(float3(1, 1, 1), float3(0.12, 0.1, 0.1), Cov(sd)), 0.8 * Cov(1.3 - abs(sd)));
                    }
                }
                else if (mode == 12)
                {
                    // Stone Skin: grey stone plates over the body, cracked between (a dark crack, a pale edge either side).
                    float cellPx = H * 0.085;
                    float3 cell = Cells(pos / cellPx + 1.7);
                    float shade = 0.5 + 0.12 * (cell.z - 0.5);
                    Over(c, a, float3(shade, shade * 0.97, shade * 0.92), 0.6);
                    float k = Cov((0.05 - cell.y) * cellPx * 0.5);
                    Over(c, a, lerp(float3(0.88, 0.85, 0.78), float3(0.16, 0.15, 0.14), k), lerp(0.85, 0.92, k) * Cov((0.1 - cell.y) * cellPx * 0.5));
                }
                else if (mode == 13)
                {
                    // Bark Hide: bark plates stuck on the paper body at the spots like armour patches: ragged ovals of ridged
                    // bark with a pale cut-paper edge and a soft shadow under each, darker toward the bottom.
                    for (int h = 0; h < 4; h++)
                    {
                        float4 s = _Holes[h];
                        if (s.z < 0.5) continue;
                        float sd = PlateSd(PlateQ(pos - s.xy - float2(1.5, -2.5), s.w), s.z, s.w);
                        Over(c, a, float3(0.08, 0.05, 0.03), 0.4 * saturate(sd / max(1.5, gAA) + 0.5));
                    }
                    for (int p = 0; p < 4; p++)
                    {
                        float4 s = _Holes[p];
                        if (s.z < 0.5) continue;
                        float R = s.z;
                        float seed = s.w;
                        float2 q = PlateQ(pos - s.xy, seed);
                        float sd = PlateSd(q, R, seed);
                        if (sd < -gAA) continue;
                        // Upright ridges split by dark fissures that wander each their own way (noise on the plate, not one wave
                        // for all), pinching shut and opening wide along their length; a lit side just after each.
                        float W = R * 0.3;
                        float wob = R * 0.5 * (VNoise(float2(q.x / (R * 0.55), q.y / (R * 0.8)) + seed * 3.7) - 0.5)
                            + R * 0.15 * (VNoise(q / (R * 0.25) + seed * 1.9) - 0.5);
                        float ridgeU = (q.x + wob) / W;
                        // Each ridge's own brown, switching in the middle of a fissure so the change never shows.
                        float ri = floor(ridgeU);
                        float fr = frac(ridgeU);
                        float fd = abs(frac(ridgeU + 0.5) - 0.5);
                        float fw = 0.06 + 0.13 * VNoise(float2(ri * 1.7 + seed * 2.3, q.y / (R * 0.45)));
                        float3 bark = lerp(float3(0.36, 0.25, 0.15), float3(0.47, 0.33, 0.2), Hash(ri * 2.1 + seed * 5.3));
                        bark *= 0.92 + 0.16 * VNoise(float2(ridgeU * 3.0, q.y / (R * 0.3)));
                        bark = lerp(bark, float3(0.6, 0.46, 0.3), Cov((0.06 - abs(fr - (fw + 0.06))) * W));
                        bark = lerp(bark, float3(0.15, 0.09, 0.05), Cov((fw - fd) * W));
                        // Now and then a short crack across a ridge.
                        float cv = (q.y + Hash(ri * 1.37 + seed * 3.1) * R) / (R * 1.1);
                        float crack = Cov((0.03 - abs(frac(cv + 0.5) - 0.5)) * R * 1.1) * step(0.55, Hash(ri * 3.3 + seed * 1.1));
                        bark = lerp(bark, float3(0.15, 0.09, 0.05), crack * Cov((0.75 - fr) * W) * Cov((fr - fw) * W));
                        // The pale paper edge, and the plate darker toward its lower edge so it reads as round.
                        float3 col = lerp(bark, float3(1, 0.95, 0.86), Cov(1.2 - sd)) * lerp(1.0, 0.8, saturate(-q.y / R));
                        Over(c, a, col, Cov(sd));
                    }
                }
                else if (mode == 14)
                {
                    // Iron Skin: a cool steel tint with polished edges, and a shine band stepping across the body in three beats
                    // every 1.6 s.
                    // Steel: pale at the top, dark at the bottom, so it reads as metal between the shines.
                    Over(c, a, lerp(float3(0.36, 0.42, 0.52), float3(0.86, 0.9, 0.97), saturate(pos.y / H)), 0.48);
                    // Polished: a bright edge on the sides facing up, a dark one facing down.
                    float upOut = OutCov(uv + float2(0, 2.5) * px, px);
                    float downOut = OutCov(uv - float2(0, 2.5) * px, px);
                    Over(c, a, float3(0.2, 0.24, 0.3), 0.85 * downOut * (1 - upOut));
                    Over(c, a, float3(0.95, 0.98, 1), 0.95 * upOut);
                    float t = floor(frac(_T / 1.6) / 0.5 * 3) / 3;
                    if (t < 1)
                    {
                        // px from the band's middle (the sweep runs along a unit direction, in units of H).
                        float sw = (pos.x * 0.8 + pos.y * 0.6) / H;
                        float d = abs(sw - lerp(-0.25, 1.1, t + 0.17)) * H;
                        float k = Cov(0.05 * H - d);
                        Over(c, a, lerp(float3(0.88, 0.92, 0.98), float3(1, 1, 1), k), lerp(0.45, 0.8, k) * Cov(0.1 * H - d));
                    }
                }
                else if (mode == 18)
                {
                    // Iron Skin, following the forms: the fighter turned to steel, shaded round its own shape (every limb
                    // and the body lit from above and in front, dark on the sides turned away) in three flat tones like cut
                    // paper, its own drawing showing through; a hot white shine on each rounded part that jumps across in
                    // three beats every 1.6 s; a dark polished line inside the outline.
                    float d, T;
                    float2 n;
                    ShapeAt(uv, d, n, T);
                    float3 N = Puff(d, n, T, 0.9);
                    float dif = dot(N, normalize(float3(-0.35, 0.75, 0.55)));
                    float3 own = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                    float lum = dot(own, float3(0.3, 0.59, 0.11));
                    // Tone edges about a screen pixel wide (dif runs about 1 from the outline to the ridge).
                    float w = max(T, 6) * 0.9;
                    float3 steel = float3(0.27, 0.31, 0.39);
                    steel = lerp(steel, float3(0.52, 0.58, 0.68), Cov((dif - 0.42) * w));
                    steel = lerp(steel, float3(0.8, 0.85, 0.93), Cov((dif - 0.8) * w));
                    steel *= 0.42 + 0.9 * lum;
                    Over(c, a, steel, 0.82);
                    float t = floor(frac(_T / 1.6) / 0.5 * 3) / 3;
                    if (t < 1)
                    {
                        float3 Ls = normalize(float3(lerp(0.9, -0.9, t + 0.17), 0.55, 0.6));
                        float spec = dot(N, normalize(Ls + float3(0, 0, 1)));
                        // A small spot whatever the part's size (the cushion's slope is the same on a troll as on an arm).
                        Over(c, a, float3(0.93, 0.96, 1), 0.85 * Cov((spec - 1 + 0.035 * saturate(40 / max(T, 40))) * w * 3));
                    }
                    Over(c, a, float3(0.12, 0.14, 0.2), 0.75 * Cov(1.8 - d));
                }
                else if (mode == 19)
                {
                    // Stone Skin, following the forms: stone plates sized to the part they sit on (small on a thin limb, big
                    // on the body, a crack where they change), each plate one flat tone from how its middle faces the light,
                    // so the shell reads round like a statue; dark cracks with a pale lip; a dark edge inside the outline.
                    float d, T;
                    float2 n;
                    ShapeAt(uv, d, n, T);
                    float split = H * 0.1;
                    float cellPx = T < split ? H * 0.065 : H * 0.12;
                    float2 rel;
                    float3 cell = CellsRel(pos / cellPx + (T < split ? 5.3 : 1.7), rel);
                    float dm, Tm;
                    float2 nm;
                    ShapeAt(uv + rel * cellPx * px, dm, nm, Tm);
                    float dif = dot(Puff(dm, nm, Tm, 0.9), normalize(float3(-0.35, 0.75, 0.55))) + 0.12 * (cell.z - 0.5);
                    float3 stone = dif < 0.45 ? float3(0.36, 0.35, 0.33) : dif < 0.8 ? float3(0.55, 0.53, 0.5) : float3(0.72, 0.7, 0.66);
                    float3 own = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                    stone *= 0.5 + 0.8 * dot(own, float3(0.3, 0.59, 0.11));
                    Over(c, a, stone, 0.84);
                    float k = Cov((0.05 - cell.y) * cellPx * 0.5);
                    Over(c, a, lerp(float3(0.86, 0.83, 0.76), float3(0.15, 0.14, 0.13), k), lerp(0.85, 0.95, k) * Cov((0.1 - cell.y) * cellPx * 0.5));
                    // Where the plates change size, a crack.
                    Over(c, a, float3(0.15, 0.14, 0.13), 0.9 * Cov(1.1 - abs(T - split)));
                    Over(c, a, float3(0.2, 0.19, 0.18), 0.8 * Cov(1.6 - d));
                }
                else if (mode == 20)
                {
                    // Freeze, following the forms: ice that hugs the body: a frost crust growing in from every edge in sharp
                    // spikes pointing straight in (a thin arm frosts nearly through, the body only round its rim), the ice
                    // inside shaded round the body's own shape in two blues with a white glint high on each part, and a few
                    // long facet lines.
                    float d, T;
                    float2 n;
                    ShapeAt(uv, d, n, T);
                    float3 N = Puff(d, n, T, 0.8);
                    float dif = dot(N, normalize(float3(-0.35, 0.75, 0.55)));
                    float w = max(T, 6) * 0.9;
                    Over(c, a, lerp(float3(0.42, 0.68, 0.95), float3(0.7, 0.88, 1.0), Cov((dif - 0.55) * w)), 0.58);
                    // Facet lines.
                    float cellPx = H * 0.16;
                    float3 cell = Cells(pos / cellPx + 0.37);
                    Over(c, a, float3(0.95, 1, 1), 0.75 * Cov((0.04 - cell.y) * cellPx * 0.5));
                    // The crust: its depth read at the outline point this pixel's spike grows from, so each spike runs
                    // straight in; cone-shaped (one per frost cell), each its own length.
                    float grow = 1 - pow(1 - saturate(_T / 0.9), 3);
                    float2 edgeP = pos + n * d;
                    float2 sr;
                    float3 sc = CellsRel(edgeP / 7 + 2.1, sr);
                    float spike = pow(saturate(1 - sc.x * 1.6), 1.5) * (0.5 + 0.8 * sc.z);
                    float depth = grow * (2 + min(T * 0.5, 4 + 22 * spike));
                    float kk = Cov(depth - 2.2 - d);
                    Over(c, a, lerp(float3(0.62, 0.84, 1.0), float3(0.94, 0.98, 1.0), kk), 0.95 * Cov(depth - d));
                    float spec = dot(N, normalize(normalize(float3(-0.5, 0.7, 0.5)) + float3(0, 0, 1)));
                    Over(c, a, float3(1, 1, 1), 0.9 * Cov((spec - 0.985) * w * 4));
                }
                else if (mode == 21)
                {
                    // Bark Hide, following the forms: bark chips at the spots turned to run along the part they sit on (a
                    // limb's length, the body's grain), as wide as the part so they wrap round it and end at its outline,
                    // ridged along their length, shaded round the body (darker toward the outline, lit on the upper side).
                    float d, T;
                    float2 n;
                    ShapeAt(uv, d, n, T);
                    float wrap = lerp(0.6, 1.08, smoothstep(0, 0.75, saturate(d / T)));
                    wrap *= 0.92 + 0.16 * saturate(dot(Puff(d, n, T, 0.9), normalize(float3(-0.35, 0.75, 0.55))));
                    for (int p = 0; p < 4; p++)
                    {
                        float4 s = _Holes[p];
                        if (s.z < 0.5) continue;
                        float dc, Tc;
                        float2 nc;
                        ShapeAt(_PivotUv.xy + s.xy * px, dc, nc, Tc);
                        // Across the part (the way out at the chip's middle) and along it, turned a little each.
                        float tilt = (Hash(s.w * 5.1) - 0.5) * 0.35;
                        float2 ac = float2(nc.x * cos(tilt) - nc.y * sin(tilt), nc.x * sin(tilt) + nc.y * cos(tilt));
                        float2 al = float2(-ac.y, ac.x);
                        float R = min(s.z * 1.25, max(Tc, 4) * 1.35);
                        float2 rel = pos - s.xy;
                        float2 q = float2(dot(rel, ac), dot(rel, al));
                        float sd = PlateSd(q, R, s.w);
                        Over(c, a, float3(0.08, 0.05, 0.03), 0.35 * saturate((sd + 2) / max(1.5, gAA) + 0.5));
                        if (sd < -gAA) continue;
                        float W = R * 0.3;
                        float wob = R * 0.5 * (VNoise(float2(q.x / (R * 0.55), q.y / (R * 0.8)) + s.w * 3.7) - 0.5)
                            + R * 0.15 * (VNoise(q / (R * 0.25) + s.w * 1.9) - 0.5);
                        float ridgeU = (q.x + wob) / W;
                        float ri = floor(ridgeU);
                        float fr = frac(ridgeU);
                        float fd = abs(frac(ridgeU + 0.5) - 0.5);
                        float fw = 0.06 + 0.13 * VNoise(float2(ri * 1.7 + s.w * 2.3, q.y / (R * 0.45)));
                        float3 bark = lerp(float3(0.36, 0.25, 0.15), float3(0.47, 0.33, 0.2), Hash(ri * 2.1 + s.w * 5.3));
                        bark *= 0.92 + 0.16 * VNoise(float2(ridgeU * 3.0, q.y / (R * 0.3)));
                        bark = lerp(bark, float3(0.6, 0.46, 0.3), Cov((0.06 - abs(fr - (fw + 0.06))) * W));
                        bark = lerp(bark, float3(0.15, 0.09, 0.05), Cov((fw - fd) * W));
                        float cv = (q.y + Hash(ri * 1.37 + s.w * 3.1) * R) / (R * 1.1);
                        float crack = Cov((0.03 - abs(frac(cv + 0.5) - 0.5)) * R * 1.1) * step(0.55, Hash(ri * 3.3 + s.w * 1.1));
                        bark = lerp(bark, float3(0.15, 0.09, 0.05), crack * Cov((0.75 - fr) * W) * Cov((fr - fw) * W));
                        float3 col = lerp(bark * wrap, float3(1, 0.95, 0.86), Cov(1.2 - sd));
                        Over(c, a, col, Cov(sd));
                    }
                }
                else if (mode >= 22 && mode <= 27)
                {
                    // The looks of modes 5-11 following the forms (Fx.ShapeLooks); `_P` y a number of the look's own, so no
                    // two fighters (or two goes of it) look the same.
                    float seed = _P.y;
                    float d, T;
                    float2 n;
                    ShapeAt(uv, d, n, T);
                    // The outline point this pixel lies straight in from: what is read there runs straight in from the edge.
                    float2 edgeP = pos + n * d;
                    if (mode == 22)
                    {
                        // Chill: the body a little cold, white-blue frost creeping in from every edge in short spikes, thicker
                        // on the edges facing up (where frost settles); thin parts frost further in.
                        Over(c, a, float3(0.62, 0.84, 1.0), 0.16);
                        float grow = 1 - pow(1 - saturate(_T / 1.0), 3);
                        float2 sr;
                        float3 sc = CellsRel(edgeP / 4.5 + seed, sr);
                        float spike = pow(saturate(1 - sc.x * 1.6), 1.5) * (0.4 + 0.8 * sc.z);
                        float depth = grow * (1.8 + min(T * 0.4, (2 + 9 * spike) * (1 + 0.9 * saturate(n.y * 1.2))));
                        float k = Cov(depth - 1.2 - d);
                        Over(c, a, lerp(float3(0.55, 0.8, 1.0), float3(0.92, 0.97, 1.0), k), 0.93 * Cov(depth - d));
                    }
                    else if (mode == 23)
                    {
                        // Shadow Rot: purple-black rot eating in from every edge, its ragged front creeping; thin parts rot
                        // right through, the body only round its rim; a violet line along the front.
                        float grow = 1 - pow(1 - saturate(_T / 1.4), 3);
                        float rag = VNoise(edgeP / 9 + float2(seed, -_T * 0.15)) + 0.45 * VNoise(edgeP / 3.5 + seed * 2.1);
                        float front = grow * (4 + min(T * (0.45 + 0.3 * rag), 5 + 12 * rag) + 2.5 * VNoise(pos / 4 + seed));
                        float k = Cov(front - 2.2 - d);
                        Over(c, a, lerp(float3(0.58, 0.28, 0.72), float3(0.14, 0.06, 0.18), k), lerp(1, 0.95, k) * Cov(front - d));
                    }
                    else if (mode == 24)
                    {
                        // Shock: bolts crawling along every part (half way between its edge and its middle, so down each limb
                        // and round the body), jagged and re-cut each beat, only some stretches lit; a dark paper edge, yellow,
                        // a white heart; the body a little yellow, flashing every seventh beat.
                        Over(c, a, float3(1, 0.93, 0.45), fmod(beat, 7) < 0.5 ? 0.6 : 0.1);
                        float wig = (VNoise(edgeP / 7 + beat * 3.7 + seed) - 0.5) * 2;
                        float jag = (VNoise(edgeP / 2.2 + beat * 5.3 + seed * 1.7) - 0.5) * 2;
                        float target = T * (0.5 + 0.2 * wig) + min(T * 0.22, 4) * jag;
                        float dist = abs(d - target);
                        float lit = Cov((VNoise(edgeP / 24 + beat * 1.9 + seed * 3.3) - 0.42) * 30);
                        Over(c, a, float3(0.25, 0.16, 0.05), 0.8 * Cov(3.6 - dist) * lit);
                        Over(c, a, float3(1, 0.8, 0.15), Cov(2.6 - dist) * lit);
                        Over(c, a, float3(1, 1, 0.9), Cov(1.1 - dist) * lit);
                    }
                    else if (mode == 25)
                    {
                        // Weaken: the paper washed out and creased down the middle of every part, like a paper figure folded
                        // lengthwise: the half turned away from the light darker, a dark line on the fold, a pale one beside.
                        float3 own = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                        float g = dot(own, float3(0.3, 0.59, 0.11));
                        Over(c, a, lerp(own, g * 0.8 + 0.16, 0.6), 0.85);
                        float2 su = (uv - _UvRect.xy) / (_UvRect.zw - _UvRect.xy);
                        float2 tx = _ShapeInfo.zw;
                        // The slope of the distance: about 1 a texel, falling to 0 on the middle line (the fold).
                        float r = 0.5 * length(float2(ShapeRaw(su + float2(tx.x, 0)).r - ShapeRaw(su - float2(tx.x, 0)).r,
                            ShapeRaw(su + float2(0, tx.y)).r - ShapeRaw(su - float2(0, tx.y)).r));
                        float big = Cov(T - 5);
                        float side = n.x * _ShapeInfo.y - 0.25 * n.y;
                        Over(c, a, float3(0.12, 0.09, 0.12), 0.26 * big * Cov(side * T * 0.5));
                        float fold = Cov((0.55 - r) * _ShapeInfo.x * 1.5);
                        Over(c, a, float3(0.14, 0.1, 0.12), 0.75 * big * fold);
                        Over(c, a, float3(1, 0.98, 0.94), 0.6 * big * (1 - fold) * Cov((0.8 - r) * _ShapeInfo.x * 1.5) * Cov(-side * T));
                    }
                    else
                    {
                        // Poison (26) and Bleed (27) at the spots, fitted to the part each sits on: turned along it and no
                        // wider than it.
                        for (int h = 0; h < 4; h++)
                        {
                            float4 s = _Holes[h];
                            if (s.z < 0.5) continue;
                            float dc, Tc;
                            float2 nc;
                            ShapeAt(_PivotUv.xy + s.xy * px, dc, nc, Tc);
                            float2 rel = pos - s.xy;
                            if (mode == 26)
                            {
                                // Poison: acid-green ink soaking in, long along the part, a dark tide line, a pale heart; it
                                // swells a little every 2 s.
                                float2 al = float2(-nc.y, nc.x);
                                float Rs = min(s.z, max(Tc, 4) * 0.95);
                                float2 q = float2(dot(rel, nc), dot(rel, al) / 1.45);
                                float dd = length(q);
                                float2 dir = q / max(dd, 1e-4);
                                float R = Rs * (1 + 0.1 * pulse) * (0.78 + 0.4 * VNoise(dir * 2.2 + float2(s.w * 7.3, _T * 0.12)));
                                if (dd > R + gAA) continue;
                                float k = Cov(R * (0.3 + 0.12 * VNoise(dir * 1.7 + s.w * 3.1)) - dd);
                                float3 nc2 = lerp(float3(0.42, 0.72, 0.12), float3(0.74, 0.92, 0.32), k);
                                float na = lerp(0.78, 0.85, k);
                                k = Cov(dd - (R - max(1.5, R * 0.14)));
                                Over(c, a, lerp(nc2, float3(0.16, 0.34, 0.06), k), lerp(na, 1, k) * Cov(R - dd));
                            }
                            else
                            {
                                // Bleed: a jagged cut across the part (never longer than it is wide), dark red inside, a pale
                                // lip, and a drop running down from its low end every 1.6 s.
                                float tilt = (Hash(s.w * 3.7) - 0.5) * 0.6;
                                float2 ax = float2(nc.x * cos(tilt) - nc.y * sin(tilt), nc.x * sin(tilt) + nc.y * cos(tilt));
                                if (ax.y > 0) ax = -ax;
                                float2 ay = float2(-ax.y, ax.x);
                                float u = dot(rel, ax), v = dot(rel, ay);
                                float L = min(s.z * 2.4, max(Tc, 4) * 1.05);
                                float t = u / L;
                                float w = min(s.z, L * 0.45) * 0.42 * (1 - t * t) * (0.6 + 0.8 * VNoise(float2(u * 0.35 + s.w * 9.1, 2.3)));
                                float ends = Cov(L - abs(u));
                                Over(c, a, float3(1, 0.95, 0.86), 0.9 * Cov(v) * Cov(w + 1.3 - v) * ends);
                                float2 end = s.xy + ax * L * 0.8;
                                float kd = frac(_T / 1.6 + s.w);
                                float2 dq = pos - (end - float2(0, kd * s.z * 6));
                                dq.y *= dq.y > 0 ? 0.6 : 1;
                                Over(c, a, float3(0.72, 0.06, 0.08), Cov(min(s.z, L * 0.5) * 0.33 - length(dq)));
                                Over(c, a, lerp(float3(0.4, 0.02, 0.05), float3(0.78, 0.07, 0.09), Cov(abs(v) - (w - 1.1))), Cov(w - abs(v)) * ends);
                            }
                        }
                    }
                }
                else if (mode == 15)
                {
                    // Expose: the paper torn open on the chest and its flap folded back: a dark ragged gap, the pale back of
                    // the flap past the fold (curled, so a little smaller) casting a shadow, twitching each beat.
                    float4 s = _Holes[0];
                    if (s.z < 0.5) return;
                    float open = (1 - pow(1 - saturate(_T / 0.4), 3)) * (fmod(beat, 2) < 0.5 ? 1 : 0.88);
                    float L = s.z * 4;
                    float2 fd = normalize(float2(1, 1));
                    float2 nrm = float2(-fd.y, fd.x);
                    float2 q = pos - s.xy;
                    float u = dot(q, fd), v = dot(q, nrm);
                    // The gap: a triangle on the +v side of the fold, its torn edges ragged (its sides lean 0.62 across per
                    // 0.8 along, so px from them is 0.79 of the distance in u).
                    float rag = 1.3 * (VNoise(q * 0.55 + s.w * 4.0) - 0.5);
                    float gapHalf = L * 0.62 * (1 - v / (L * 0.8));
                    // The gap shows the body's own colours, deep in shadow, so it sits in the picture.
                    float3 own = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                    // Its base reaches a pixel under the flap, so the flap's soft edge lies on the gap, not the body.
                    float gap = Cov(v + gAA) * Cov(L * 0.8 + rag - v) * Cov((gapHalf + rag - abs(u)) * 0.79);
                    Over(c, a, own * 0.22 + float3(0.05, 0.02, 0.03), gap);
                    // The flap: the gap's mirror past the fold, shorter as it curls; its shadow first, down and right.
                    float fl = L * 0.72 * open;
                    if (fl < 0.05) return;
                    for (int k = 0; k < 2; k++)
                    {
                        float2 qq = q - (k == 0 ? float2(1.8, -1.8) : float2(0, 0));
                        float uu = dot(qq, fd), vv = -dot(qq, nrm);
                        float t = vv / fl;
                        float hf = L * 0.62 * (1 - t) * (1 + 0.35 * t);
                        // Px from the flap's leaning sides: its half width shrinks this fast along it.
                        float lean = L * 0.62 / fl * (0.65 + 0.7 * t);
                        float nf = rsqrt(1 + lean * lean);
                        float su = hf - abs(uu);
                        float inFlap = Cov(vv) * Cov(fl - vv) * Cov(su * nf);
                        if (inFlap <= 0) continue;
                        if (k == 0) { Over(c, a, float3(0.08, 0.05, 0.05), 0.45 * inFlap); continue; }
                        float3 paper = lerp(float3(0.68, 0.63, 0.55), lerp(float3(0.97, 0.94, 0.86), float3(0.85, 0.8, 0.7), t), Cov(vv - 1.3));
                        Over(c, a, lerp(paper, float3(0.75, 0.7, 0.6), Cov((1.1 - su) * nf)), inFlap);
                    }
                }
                else if (mode == 16)
                {
                    // Marked: a red and white paper bullseye stuck on the chest, beating.
                    float4 s = _Holes[0];
                    if (s.z < 0.5) return;
                    float R = s.z * 2.1 * (fmod(beat, 2) < 0.5 ? 1 : 1.08) * (1 - pow(1 - saturate(_T / 0.25), 3));
                    float d = length(pos - s.xy);
                    if (d > R + 1.3 + gAA) return;
                    // Five rings, red where sin is above 0 (the middle and every other ring); sin over pi is px from the
                    // nearest ring edge in fifths of R. Held at the middle so the centre stays red.
                    float f = max(d / max(R, 1e-3) * 5, 0.5);
                    float3 col = lerp(float3(0.98, 0.95, 0.88), float3(0.84, 0.12, 0.12), Cov(sin(3.14159 * f) * R / (5 * 3.14159)));
                    col = lerp(col, float3(1, 0.95, 0.86), Cov(d - R));
                    Over(c, a, col, Cov(R + 1.3 - d));
                }
                else if (mode == 17)
                {
                    // Spores: shelf fungus growing out of the paper at the spots: three caps a spot, ochre with a brown
                    // underside and a pale rim, swelling one after another on the beats.
                    for (int h = 0; h < 4; h++)
                    {
                        float4 s = _Holes[h];
                        if (s.z < 0.5) continue;
                        for (int i = 0; i < 3; i++)
                        {
                            float hs = s.w * 13.0 + i * 3.7;
                            float2 ctr = s.xy + float2((Hash(hs) - 0.5) * s.z * 1.6, (i - 1) * s.z * 0.75);
                            float r = s.z * (0.55 + 0.3 * Hash(hs + 1.3)) * (fmod(beat + i, 3) < 0.5 ? 1.15 : 1);
                            r *= 1 - pow(1 - saturate((_T - i * 0.12) / 0.3), 3);
                            float2 q = pos - ctr;
                            q.y /= 0.62;
                            float d = length(q);
                            if (q.y < -r * 0.22 - 2 * gAA || d > r + 1.1 + 2 * gAA) continue;
                            // d is squashed up and down (q.y / 0.62), so a px there is more of it: gd per px.
                            float gd = max(length(float2(q.x, q.y / 0.62)), 1e-4) / max(d, 1e-4);
                            float rr = max(r, 1e-3);
                            float3 col = float3(0.82, 0.6, 0.24);
                            col = lerp(col, float3(0.64, 0.44, 0.16), Cov((0.08 - abs(frac(d / rr * 3) - 0.5)) * rr / 3 / gd));
                            col = lerp(col, float3(0.38, 0.22, 0.1), Cov((r * 0.12 - q.y) * 0.62));
                            col = lerp(col, float3(0.97, 0.92, 0.78), Cov((d - r) / gd));
                            Over(c, a, col, Cov((r + 1.1 - d) / gd) * Cov((q.y + r * 0.22) * 0.62));
                        }
                    }
                }
            }

            // A hit spreading over the body it lands on (modes 28-35, the elements in Fx/PaperBurst.shader's order; Fx/
            // FxBodySplash.cs): `_Hit` xy where it landed (design px from the feet in the picture's own space), z how far on
            // (0-1, in held poses), w its power; `_P` x the body's height, y a number of its own. Drawn over the body and a
            // little past its outline, following its shape map.
            float4 _Hit;
            // Light added on top (not laid over), for looks that brighten what's under them; HitLook sets it.
            static float3 gAdd = 0;

            void HitLook(int el, float2 uv, float2 pos, inout float3 c, inout float a)
            {
                gAdd = 0;
                float H = max(40, _P.x);
                float seed = _P.y;
                float t = _Hit.z;
                float d, T;
                float2 n;
                ShapeAt(uv, d, n, T);
                float2 su = (uv - _UvRect.xy) / (_UvRect.zw - _UvRect.xy);
                if (any(su != saturate(su)))
                {
                    // Past the picture's own rect: measured to the nearest outline point at its border, so a look carries
                    // on out there as it does inside (not cut at the rect).
                    float2 e = (lerp(_UvRect.xy, _UvRect.zw, ShapeRaw(saturate(su)).gb) - _PivotUv.xy) / _Px.xy;
                    float2 v = pos - e;
                    float l = length(v);
                    d = -l;
                    n = l > 1e-3 ? v / l : float2(0, 1);
                }
                float2 edgeP = pos + n * d;
                // How far the hit has to travel to get here: nearer along the outline than through the middle, so the
                // front runs round the body's own shape first, and ragged, not a circle.
                float r = length(pos - _Hit.xy) * lerp(0.6, 1, saturate(d / max(T, 1))) * (0.85 + 0.3 * VNoise(pos / 16 + seed));
                float reach = H * 0.5 * (0.6 + 0.5 * _Hit.w) * (1 - pow(1 - saturate(t * 1.4), 2));
                float fade = 1 - smoothstep(0.65, 1, t);
                float on = Cov(reach - r) * fade;
                float inBody = Cov(d);
                if (on <= 0.001) return;
                if (el == 0)
                {
                    // Fire: flames licking out along the outline from the hit (red, orange, yellow layers, each tongue its
                    // own height, re-cut each pose), the paper scorched orange behind the spreading front.
                    float tongue = pow(saturate(1 - CellsRel(edgeP / 9 + seed + floor(t * 7) * 3.1, n).x * 1.3), 1.4) * (8 + 16 * _Hit.w);
                    float out1 = -d;
                    Over(c, a, float3(0.95, 0.45, 0.1), 0.35 * inBody * Cov(r - reach + 14) * on);
                    Over(c, a, float3(0.85, 0.2, 0.1), Cov(tongue - out1) * Cov(out1 + 2) * on);
                    Over(c, a, float3(1, 0.55, 0.12), Cov(tongue * 0.66 - out1) * Cov(out1 + 3) * on);
                    Over(c, a, float3(1, 0.88, 0.3), Cov(tongue * 0.33 - out1) * Cov(out1 + 4) * on);
                }
                else if (el == 1)
                {
                    // Ice: shards growing out of the outline round the hit, hugging the body (each a cone straight out from
                    // the edge, two-toned, a pale rim), and a frost crust just inside.
                    float2 sr;
                    float3 sc = CellsRel(edgeP / 8 + seed, sr);
                    float len = pow(saturate(1 - sc.x * 1.5), 1.2) * (10 + 22 * _Hit.w) * (0.6 + 0.6 * sc.z);
                    float shard = Cov(len - (-d)) * Cov(-d + 3);
                    float side = Cov(dot(pos - edgeP, float2(-n.y, n.x)) * 0.5);
                    Over(c, a, lerp(float3(0.55, 0.8, 1.0), float3(0.85, 0.95, 1.0), side), shard * on);
                    Over(c, a, float3(0.95, 1, 1), 0.9 * Cov(1.2 - abs(-d - len + 1)) * Cov(-d) * on);
                    Over(c, a, float3(0.88, 0.96, 1.0), 0.85 * inBody * Cov(4 + 4 * sc.z - d) * on);
                }
                else if (el == 2)
                {
                    // Water: the body wet where it spreads (a blue film, two ripples following the front, a shine along
                    // its upper edges) and drops hanging from its lower edges, falling as it goes on.
                    Over(c, a, float3(0.35, 0.6, 0.95), 0.3 * inBody * on);
                    for (int k = 0; k < 2; k++)
                        Over(c, a, float3(0.85, 0.95, 1), 0.7 * inBody * Cov(1.4 - abs(r - reach * (0.55 + 0.4 * k))) * fade);
                    Over(c, a, float3(0.93, 0.98, 1), 0.85 * inBody * Cov(1.5 - abs(d - 3.5)) * smoothstep(0.25, 0.75, n.y) * on);
                    float2 sr;
                    float3 sc = CellsRel(edgeP / 11 + seed, sr);
                    float fall = (3 + 12 * sc.z) * saturate(t * 1.6);
                    float2 q = pos - (edgeP + sr * 11 - float2(0, fall));
                    q.y *= q.y > 0 ? 0.5 : 1;
                    float drop = Cov(2.6 + 2.2 * sc.z - length(q)) * step(0.35, sc.z) * smoothstep(-0.2, -0.7, n.y);
                    Over(c, a, float3(0.3, 0.55, 0.95), drop * on);
                    Over(c, a, float3(0.92, 0.97, 1), drop * Cov(1.2 - length(q - float2(-1, 1.2))) * on);
                }
                else if (el == 3)
                {
                    // Wind: gust lines wrapping round the body, parallel to its outline just outside it, sweeping away from
                    // the hit in a band that travels.
                    float band = Cov(r - reach * 0.55) * on;
                    for (int k = 0; k < 3; k++)
                    {
                        float at = 3 + k * 7 + 2 * VNoise(edgeP / 30 + k * 3.3 + seed);
                        float gap = step(0.35, VNoise(edgeP / 18 + k * 7.1 + seed + floor(t * 7) * 1.7));
                        Over(c, a, float3(0.9, 0.98, 0.95), band * gap * Cov(1.6 - abs(-d - at)));
                    }
                }
                else if (el == 4)
                {
                    // Earth: cracks running out across the body from the hit, a dark crack with a pale lip either side,
                    // and the paper a little dusty behind them.
                    float3 cell = Cells(pos / 16 + seed);
                    Over(c, a, float3(0.62, 0.5, 0.35), 0.25 * inBody * on);
                    float k = Cov((0.05 - cell.y) * 8);
                    Over(c, a, lerp(float3(0.9, 0.84, 0.7), float3(0.2, 0.14, 0.08), k), inBody * lerp(0.8, 1, k) * Cov((0.1 - cell.y) * 8) * on);
                }
                else if (el == 5)
                {
                    // Energy: bolts crawling out from the hit along every part it reaches (half way in, as Shock), re-cut
                    // each pose; dark paper edge, yellow, white heart.
                    float pose = floor(t * 7);
                    float wig = (VNoise(edgeP / 7 + pose * 3.7 + seed) - 0.5) * 2;
                    float jag = (VNoise(edgeP / 2.2 + pose * 5.3 + seed * 1.7) - 0.5) * 2;
                    float dist = abs(d - (T * (0.5 + 0.2 * wig) + min(T * 0.22, 4) * jag));
                    Over(c, a, float3(0.25, 0.16, 0.05), 0.8 * Cov(3.8 - dist) * on);
                    Over(c, a, float3(1, 0.85, 0.2), Cov(2.7 - dist) * on);
                    Over(c, a, float3(1, 1, 0.9), Cov(1.1 - dist) * on);
                }
                else if (el == 6)
                {
                    // Light: the body lit warm from the hit (light added, so the drawing stays, brightest near the
                    // outline), a soft glow just outside it, and the outline lit bright where the front passes.
                    float3 warm = float3(1, 0.86, 0.55);
                    float rimK = 1 - saturate(d / max(T * 0.7, 6));
                    gAdd += warm * 0.42 * inBody * on * (0.3 + 0.7 * rimK);
                    gAdd += warm * 0.35 * Cov(-d) * (1 - saturate(-d / 12)) * on;
                    float front = Cov(r - reach + 40) * on;
                    Over(c, a, float3(1, 1, 0.92), front * Cov(3 - abs(d - 1)));
                }
                else
                {
                    // Dark: ink soaking in from the outline (a ragged band, so thin parts fill first and a big body keeps
                    // its middle), a blot where it landed, a violet line at every edge of it.
                    float depth = (4 + 7 * _Hit.w + 0.18 * T) * (0.7 + 0.6 * VNoise(edgeP / 10 + seed));
                    float e = max(min(depth - d, reach - r), reach * 0.35 - r);
                    Over(c, a, lerp(float3(0.5, 0.28, 0.72), float3(0.11, 0.05, 0.15), Cov(e - 2.5)), lerp(0.95, 0.78, Cov(e - 2.5)) * inBody * Cov(e) * fade);
                }
            }

            fixed4 OutlineFrag(v2f IN) : SV_Target
            {
                float2 at = _GrowAt.z + _GrowAt.w > 0 ? _GrowAt.zw : _PivotUv.xy;
                float2 uv = at + (IN.texcoord - at) * _Grow;
                // Taken here, before any branch or early return (see gAA).
                float2 pos0 = (uv - _PivotUv.xy) / _Px.xy;
                gAA = max(max(fwidth(pos0.x), fwidth(pos0.y)), 0.05);
                float2 px = _Px.xy;
                float3 rim = _RimColor.rgb;
                float a = 0;
                float3 c = rim;

                if (_Mode > 27.5)
                {
                    // A hit spreading over the body and a little past it: see HitLook.
                    float3 hc = 0;
                    float ha = 0;
                    HitLook((int)round(_Mode) - 28, uv, (uv - _PivotUv.xy) / px, hc, ha);
                    // Faded out toward the quad's own border, so nothing ever ends in a straight cut there.
                    float2 q = (IN.texcoord - _UvRect.xy) / (_UvRect.zw - _UvRect.xy);
                    float k = IN.color.a * smoothstep(0, 0.07, min(min(q.x, 1 - q.x), min(q.y, 1 - q.y)));
                    ha *= k;
                    return fixed4(hc * ha + gAdd * k, ha);
                }
                if (_Mode > 4.5)
                {
                    // Painted on the paper body: see BodyLook.
                    float body = A(uv);
                    if (body < 0.02) return 0;
                    float3 bc = 0;
                    float ba = 0;
                    BodyLook((int)round(_Mode), uv, px, (uv - _PivotUv.xy) / px, bc, ba);
                    ba *= body * IN.color.a;
                    return fixed4(bc * ba, ba);
                }
                if (_Mode > 3.5)
                {
                    // Burnt holes. Each: the opening (its edge rippling), a thin ember line round it, then the char out to
                    // a spiky ragged edge. Noise is read on the direction (not the angle), so there is no seam.
                    float body = A(uv);
                    if (body < 0.02) return 0;
                    float2 pos = (uv - _PivotUv.xy) / px;
                    float3 col = 0;
                    for (int h = 0; h < 4; h++)
                    {
                        float4 hole = _Holes[h];
                        float R = hole.z;
                        if (R < 0.5) continue;
                        float2 q = pos - hole.xy;
                        float d = length(q);
                        if (d > R * 2.8) continue;
                        float2 dir = q / max(d, 1e-4);
                        float sd = hole.w * 7.31;
                        float wob = VNoise(dir * 1.6 + float2(sd, _T * 0.45));
                        float jag = VNoise(dir * 3.5 + float2(sd * 1.7, -_T * 0.3));
                        float spike = VNoise(dir * 6.0 + float2(sd * 2.9, 1.3));
                        float open = R * (0.86 + 0.3 * VNoise(dir * 3.1 + float2(sd * 2.3, _T * 0.6)));
                        float charR = R * (1.5 + 0.3 * wob + 0.32 * jag + 0.75 * spike * spike * spike);
                        float lineW = max(1.1, R * 0.16);
                        float aa = 0.6;
                        float inChar = smoothstep(charR + aa, charR - aa, d);
                        if (inChar <= 0) continue;
                        // Inside: flat orange, a yellow heart breathing in and out with its own wobbly shape.
                        float pulse = 0.5 + 0.5 * sin(_T * 3.3 + hole.w * 5.0);
                        float heart = open * (0.36 + 0.2 * pulse) * (0.85 + 0.3 * VNoise(dir * 2.0 + float2(sd * 4.1, _T * 0.9)));
                        float3 inside = lerp(float3(0.98, 0.5, 0.1), float3(1.0, 0.88, 0.42), smoothstep(heart + aa, heart - aa, d));
                        float3 ember = float3(0.93, 0.26, 0.07);
                        float3 charC = float3(0.07, 0.045, 0.035);
                        float3 hc = lerp(charC, ember, smoothstep(open + aa, open - aa, d));
                        hc = lerp(hc, inside, smoothstep(open - lineW + aa, open - lineW - aa, d));
                        col = lerp(col, hc, inChar);
                        a = max(a, inChar);
                    }
                    if (a <= 0) return 0;
                    c = col / max(a, 1e-4);
                    a *= body;
                }
                else if (_Mode < 0.5)
                {
                    // A sticker edge: the body grown by _Width px, a pale rim on its outer 2 px.
                    float rimPx = 2.2;
                    float inner = A(uv), outer = inner;
                    for (int i = 0; i < 16; i++)
                    {
                        float ang = i * 0.39269908;
                        float2 d = float2(cos(ang), sin(ang)) * px;
                        inner = max(inner, A(uv + d * (_Width - rimPx)));
                        inner = max(inner, A(uv + d * (_Width - rimPx) * 0.5));
                        outer = max(outer, A(uv + d * _Width));
                        outer = max(outer, A(uv + d * (_Width - rimPx * 0.5)));
                    }
                    a = smoothstep(0.25, 0.6, outer);
                    c = lerp(rim, _FillColor.rgb, smoothstep(0.25, 0.6, inner));
                }
                else if (_Mode > 2.5)
                {
                    // Lit by a fire at the feet: warm light rising from them, the edges facing down lit bright. Added
                    // (alpha 0), so it brightens the paint under it.
                    float body = A(uv);
                    if (body < 0.02) return 0;
                    float2 pos = (uv - _PivotUv.xy) / px;
                    float H = max(1, _P.x);
                    float flick = 0.78 + 0.22 * VNoise(float2(_T * 6.0, 3.7)) + 0.1 * VNoise(float2(_T * 13.0, 9.1));
                    float k = saturate(1 - pos.y / (H * 0.6));
                    k = k * k;
                    float below = A(uv - float2(0, 3) * px);
                    float rim = (1 - below) * saturate(1 - pos.y / (H * 0.85));
                    float add = (0.5 * k + 0.85 * rim) * flick * body * IN.color.a;
                    return fixed4(float3(1.0, 0.5, 0.14) * add, 0);
                }
                else if (_Mode > 1.5)
                {
                    // Singed paper: a ragged patch eaten in from a point by the feet. Char inside, a glowing ember line at
                    // its front, toasted paper just past it.
                    float body = A(uv);
                    if (body < 0.02) return 0;
                    float2 pos = (uv - _PivotUv.xy) / px;
                    float2 q = pos - _P.xy;
                    float R = max(4, _P.z);
                    float ang = atan2(q.y, q.x);
                    float n = VNoise(float2(ang * 2.6 + _P.w, _T * 0.3)) * 0.65 + VNoise(pos / 7 + float2(_P.w, -_T * 0.5)) * 0.35;
                    float f = (length(q) + (n - 0.5) * R * 0.42) / R;
                    float lineW = 2.4 / R, hot = 6 / R, toast = 7 / R;
                    float al = 0;
                    if (f < 1 - lineW - hot)
                    {
                        c = float3(0.13, 0.08, 0.055);
                        al = 0.96;
                    }
                    else if (f < 1 - lineW)
                    {
                        // Char still hot near the front: a deep red-brown.
                        c = float3(0.32, 0.1, 0.05);
                        al = 0.96;
                    }
                    else if (f < 1)
                    {
                        float fl = VNoise(pos / 5 + float2(_T * 3.0, _P.w));
                        c = lerp(float3(1.0, 0.42, 0.1), float3(1.0, 0.86, 0.38), fl);
                        al = 1;
                    }
                    else if (f < 1 + toast)
                    {
                        c = float3(0.45, 0.25, 0.1);
                        al = 0.4;
                    }
                    else return 0;
                    a = al * body;
                }
                else
                {
                    // Flames: how far above (or up and to a side of) the body this point is.
                    float dist = 1000;
                    const int N = 24;
                    float stepPx = _Reach / N;
                    for (int k = 1; k <= N; k++)
                    {
                        float d = k * stepPx;
                        float hit = max(A(uv - float2(0, d) * px), max(A(uv + float2(-0.55, -0.83) * d * px), A(uv + float2(0.55, -0.83) * d * px)));
                        if (hit > 0.5)
                        {
                            dist = d;
                            break;
                        }
                    }
                    if (dist > 999) return 0;
                    float x = (uv.x - _PivotUv.x) / px.x;
                    // Four cut frames in turn (stop motion), not a new shape every beat.
                    float b = fmod(floor(_Beat), 4.0);
                    // Tall over the head and shoulders, low round the legs.
                    float up = saturate((uv.y - _UvRect.y) / max(1e-5, _UvRect.w - _UvRect.y));
                    float reach = _Reach * lerp(0.12, 1.0, smoothstep(0.25, 0.85, up));
                    float lr = reach * (0.3 + 0.7 * Tongues(x, b * 1.7 + 1, 26));
                    float lo = reach * 0.6 * (0.3 + 0.7 * Tongues(x, b * 2.3 + 5, 21));
                    float ly = reach * 0.32 * (0.35 + 0.65 * Tongues(x, b * 2.9 + 9, 17));
                    if (dist >= lr) return 0;
                    a = saturate((lr - dist) / 1.2);
                    // Red, orange inside it, yellow at the root; a pale paper edge round the outside only.
                    c = float3(0.85, 0.26, 0.16);
                    if (dist < lo) c = float3(0.96, 0.54, 0.17);
                    if (dist < ly) c = float3(1.0, 0.83, 0.32);
                    c = lerp(c, rim, step(lr - 1.8, dist));
                }

                a *= IN.color.a;
                return fixed4(c * a, a);
            }
        ENDCG
        }
    }

    Fallback Off
}
