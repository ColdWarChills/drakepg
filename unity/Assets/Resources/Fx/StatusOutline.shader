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
// Skin, Bark Hide, Iron Skin, Expose's torn flap, Marked, Spores). The quad is grown `_Grow` times about the pivot so there is room round the
// picture; samples outside the sprite's own rect are empty. Premultiplied output; `_T` the look's own clock (seconds).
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
        [PerRendererData] _Mode ("0 edge, 1 flames, 2 singed, 3 lit, 4 holes, 5+ painted on the body", Float) = 0
        [PerRendererData] _Width ("Edge width px", Float) = 8
        [PerRendererData] _Reach ("Flame reach px", Float) = 40
        [PerRendererData] _Beat ("Beat", Float) = 0
        [PerRendererData] _FillColor ("Fill", Color) = (1,0.5,0.2,1)
        [PerRendererData] _RimColor ("Rim", Color) = (1,0.95,0.86,1)
        [PerRendererData] _T ("Clock", Float) = 0
        [PerRendererData] _P ("Mode numbers", Vector) = (0,0,0,0)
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
            float _Mode;
            float _Width;
            float _Reach;
            float _Beat;
            fixed4 _FillColor;
            fixed4 _RimColor;
            float _T;
            float4 _P;
            float4 _Holes[4];

            v2f OutlineVert(appdata_t IN)
            {
                // Grown first, then bent: a texel lands where the body's own copy of it does.
                IN.vertex.xy *= _Grow;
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

            // How far inside the body a point is (design px, up to `most`): the nearest outside point on 12 rays, in steps
            // of a design px or so.
            float Inside(float2 uv, float2 px, float most)
            {
                for (int k = 1; k <= 12; k++)
                {
                    float d = most * k / 12;
                    for (int j = 0; j < 12; j++)
                    {
                        float ang = j * 0.5235988 + k * 0.26;
                        if (A(uv + float2(cos(ang), sin(ang)) * d * px) < 0.5) return d - most / 24;
                    }
                }
                return most;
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

            // The looks painted on the paper body (modes 5 and up; Fx/FxStatusLooks.cs): `pos` design px from the feet in
            // the picture's own space, H the body's height (`_P` x), spots in `_Holes` (xy, radius, seed). Straight colour
            // and alpha out, before the body's own alpha.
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
                        if (d > R) continue;
                        float3 nc = float3(0.42, 0.72, 0.12);
                        float na = 0.78;
                        if (d > R - max(1.5, R * 0.14)) { nc = float3(0.16, 0.34, 0.06); na = 1; }
                        else if (d < R * (0.3 + 0.12 * VNoise(dir * 1.7 + s.w * 3.1))) { nc = float3(0.74, 0.92, 0.32); na = 0.85; }
                        Over(c, a, nc, na);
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
                        if (abs(t) < 1)
                        {
                            float w = s.z * 0.42 * (1 - t * t) * (0.6 + 0.8 * VNoise(float2(u * 0.35 + s.w * 9.1, 2.3)));
                            if (abs(v) < w)
                            {
                                Over(c, a, abs(v) > w - 1.1 ? float3(0.78, 0.07, 0.09) : float3(0.4, 0.02, 0.05), 1);
                                continue;
                            }
                            if (v > w && v < w + 1.3) Over(c, a, float3(1, 0.95, 0.86), 0.9);
                        }
                        // The drop: from the cut's low end, down the body.
                        float2 end = s.xy + ax * L * 0.8;
                        float k = frac(_T / 1.6 + s.w);
                        float2 dp = end - float2(0, k * s.z * 6);
                        float2 dq = pos - dp;
                        dq.y *= dq.y > 0 ? 0.6 : 1;
                        if (length(dq) < s.z * 0.33) Over(c, a, float3(0.72, 0.06, 0.08), 1);
                    }
                }
                else if (mode == 7)
                {
                    // Shadow Rot: purple-black rot eating in from the outline, its ragged front creeping, an ember line of
                    // violet along it.
                    float grow = 1 - pow(1 - saturate(_T / 1.4), 3);
                    float e = Inside(uv, px, 18);
                    float front = grow * (5.5 + 7.5 * VNoise(pos / 9 + float2(0, -_T * 0.15)) + 2 * VNoise(pos / 5));
                    if (e < front - 2) Over(c, a, float3(0.14, 0.06, 0.18), 0.95);
                    else if (e < front) Over(c, a, float3(0.58, 0.28, 0.72), 1);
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
                    if (e < front - 1.2) Over(c, a, float3(0.9, 0.97, 1.0), 0.92);
                    else if (e < front) Over(c, a, float3(0.55, 0.8, 1.0), 0.95);
                }
                else if (mode == 9)
                {
                    // Freeze: frozen in a block of ice: tinted ice blue, white angular facet lines, some facets catching
                    // the light.
                    float3 cell = Cells(pos / (H * 0.12) + 0.37);
                    float3 ice = cell.z > 0.72 ? float3(0.82, 0.95, 1.0) : float3(0.6, 0.83, 1.0);
                    Over(c, a, ice, cell.z > 0.72 ? 0.62 : 0.5);
                    if (cell.y < 0.055) Over(c, a, float3(0.96, 1, 1), 0.92);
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
                        float y0 = baseY + (Hash(xi * 1.7 + beat * 3.1 + k * 11.0) - 0.5) * 15;
                        float y1 = baseY + (Hash((xi + 1) * 1.7 + beat * 3.1 + k * 11.0) - 0.5) * 15;
                        float yl = lerp(y0, y1, frac(pos.x / seg));
                        float slope = abs(y1 - y0) / seg;
                        float d = abs(pos.y - yl) / sqrt(1 + slope * slope);
                        float x0 = (Hash(beat * 2.9 + k * 5.0) - 0.75) * H * 0.4, x1 = x0 + H * (0.35 + 0.3 * Hash(beat * 4.1 + k));
                        if (pos.x < x0 || pos.x > x1) continue;
                        if (d < 1.4) Over(c, a, float3(1, 1, 0.9), 1);
                        else if (d < 3.2) Over(c, a, float3(1, 0.8, 0.15), 1);
                        else if (d < 4.4) Over(c, a, float3(0.25, 0.16, 0.05), 0.8);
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
                        if (abs(sd) < 1.3) Over(c, a, sd > 0 ? float3(0.12, 0.1, 0.1) : float3(1, 1, 1), 0.8);
                        else if (sd > 0 && sd < 12) Over(c, a, float3(0.1, 0.08, 0.1), 0.28 * (1 - sd / 12));
                    }
                }
                else if (mode == 12)
                {
                    // Stone Skin: grey stone plates over the body, cracked between.
                    float3 cell = Cells(pos / (H * 0.085) + 1.7);
                    float shade = 0.5 + 0.12 * (cell.z - 0.5);
                    Over(c, a, float3(shade, shade * 0.97, shade * 0.92), 0.6);
                    if (cell.y < 0.05) Over(c, a, float3(0.16, 0.15, 0.14), 0.92);
                    else if (cell.y < 0.1) Over(c, a, float3(0.88, 0.85, 0.78), 0.85);
                }
                else if (mode == 13)
                {
                    // Bark Hide: the body's edge turned to bark: a thick rind of long brown plates split by dark grooves, a
                    // pale paper edge on its inner side. It grows in, then creaks a notch thicker and back each beat.
                    float grow = 1 - pow(1 - saturate(_T / 0.6), 3);
                    float e = Inside(uv, px, 20);
                    float w = grow * (6 + 3.5 * VNoise(pos / 14 + 2.3) + (fmod(beat, 2) < 0.5 ? 0 : 1));
                    if (e > w + 1.4) return;
                    if (e > w) { Over(c, a, float3(0.95, 0.9, 0.78), 1); return; }
                    float wob = 7 * VNoise(float2(pos.y / 22, 1.7)) + 3 * VNoise(float2(pos.y / 7, 4.1));
                    float u = (pos.x + wob) / 9;
                    float col = floor(u), fu = frac(u);
                    float v = (pos.y + Hash(col * 1.3) * 40) / 26;
                    float fv = frac(v);
                    Over(c, a, lerp(float3(0.4, 0.25, 0.12), float3(0.56, 0.37, 0.19), Hash(col * 2.1 + floor(v) * 5.3)), 1);
                    if (fu < 0.2 || fv < 0.08) Over(c, a, float3(0.19, 0.1, 0.05), 1);
                    else if (fu < 0.32) Over(c, a, float3(0.7, 0.52, 0.31), 0.8);
                }
                else if (mode == 14)
                {
                    // Iron Skin: a cool steel tint with polished edges, and a shine band stepping across the body in three beats
                    // every 1.6 s.
                    // Steel: pale at the top, dark at the bottom, so it reads as metal between the shines.
                    Over(c, a, lerp(float3(0.36, 0.42, 0.52), float3(0.86, 0.9, 0.97), saturate(pos.y / H)), 0.48);
                    // Polished: a bright edge on the sides facing up, a dark one facing down.
                    if (A(uv + float2(0, 2.5) * px) < 0.5) Over(c, a, float3(0.95, 0.98, 1), 0.95);
                    else if (A(uv - float2(0, 2.5) * px) < 0.5) Over(c, a, float3(0.2, 0.24, 0.3), 0.85);
                    float t = floor(frac(_T / 1.6) / 0.5 * 3) / 3;
                    if (t < 1)
                    {
                        float sw = (pos.x * 0.8 + pos.y * 0.6) / H;
                        float d = abs(sw - lerp(-0.25, 1.1, t + 0.17));
                        if (d < 0.05) Over(c, a, float3(1, 1, 1), 0.8);
                        else if (d < 0.1) Over(c, a, float3(0.88, 0.92, 0.98), 0.45);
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
                    // The gap: a triangle on the +v side of the fold, its torn edges ragged.
                    float rag = 1.3 * (VNoise(q * 0.55 + s.w * 4.0) - 0.5);
                    float gapHalf = L * 0.62 * (1 - v / (L * 0.8));
                    // The gap shows the body's own colours, deep in shadow, so it sits in the picture.
                    float3 own = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                    if (v > 0 && v < L * 0.8 + rag && abs(u) < gapHalf + rag) Over(c, a, own * 0.22 + float3(0.05, 0.02, 0.03), 1);
                    // The flap: the gap's mirror past the fold, shorter as it curls; its shadow first, down and right.
                    float fl = L * 0.72 * open;
                    for (int k = 0; k < 2; k++)
                    {
                        float2 qq = q - (k == 0 ? float2(1.8, -1.8) : float2(0, 0));
                        float uu = dot(qq, fd), vv = -dot(qq, nrm);
                        float t = vv / max(fl, 1e-3);
                        float hf = L * 0.62 * (1 - t) * (1 + 0.35 * t);
                        if (vv < 0 || vv > fl || abs(uu) > hf) continue;
                        if (k == 0) { Over(c, a, float3(0.08, 0.05, 0.05), 0.45); continue; }
                        float3 paper = vv < 1.3 ? float3(0.68, 0.63, 0.55) : lerp(float3(0.97, 0.94, 0.86), float3(0.85, 0.8, 0.7), vv / fl);
                        Over(c, a, abs(uu) > hf - 1.1 ? float3(0.75, 0.7, 0.6) : paper, 1);
                    }
                }
                else if (mode == 16)
                {
                    // Marked: a red and white paper bullseye stuck on the chest, beating.
                    float4 s = _Holes[0];
                    if (s.z < 0.5) return;
                    float R = s.z * 2.1 * (fmod(beat, 2) < 0.5 ? 1 : 1.08) * (1 - pow(1 - saturate(_T / 0.25), 3));
                    float d = length(pos - s.xy);
                    if (d > R + 1.3) return;
                    if (d > R) { Over(c, a, float3(1, 0.95, 0.86), 1); return; }
                    float ring = floor(d / R * 5);
                    Over(c, a, fmod(ring, 2) < 0.5 ? float3(0.84, 0.12, 0.12) : float3(0.98, 0.95, 0.88), 1);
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
                            if (q.y < -r * 0.22 || d > r + 1.1) continue;
                            float3 col = d > r ? float3(0.97, 0.92, 0.78) : q.y < r * 0.12 ? float3(0.38, 0.22, 0.1) : float3(0.82, 0.6, 0.24);
                            if (d <= r && q.y >= r * 0.12 && abs(frac(d / r * 3) - 0.5) < 0.08) col = float3(0.64, 0.44, 0.16);
                            Over(c, a, col, 1);
                        }
                    }
                }
            }

            fixed4 OutlineFrag(v2f IN) : SV_Target
            {
                float2 uv = _PivotUv.xy + (IN.texcoord - _PivotUv.xy) * _Grow;
                float2 px = _Px.xy;
                float3 rim = _RimColor.rgb;
                float a = 0;
                float3 c = rim;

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
