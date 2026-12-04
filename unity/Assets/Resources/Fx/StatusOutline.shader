// A status shown as cut paper round a fighter's own outline (Fx/FxStatusLooks.cs), drawn just behind its body picture
// with the same sprite. Mode 0: a sticker edge, the outline grown by `_Width` px in `_FillColor` with a pale rim (War
// Cry). Mode 1: flames, paper layers (red, orange, yellow, each with a pale edge) rising off every top edge of the
// outline, up to `_Reach` px, tongues re-cut every beat (Burn). Drawn in front of the body: mode 2, the paper itself
// singed (a ragged patch eaten in from a point by the feet, `_P` xy, radius `_P` z: char, a glowing ember line, toasted
// paper past it; Burn); mode 3, the body lit by a fire at its feet (`_P` x its height: warm light rising from the feet,
// the edges facing down lit bright; Burn); mode 4, holes burnt right through the paper (`_Holes`, up to four: xy the
// middle in px from the feet in the picture's own space, z the opening's radius, w a seed; each a crisp black charred
// rim, a thin ember line, flat orange light inside with a yellow heart that pulses, the rims rippling a little;
// Burn). The quad is grown `_Grow` times about the pivot so there is room round the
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
        [PerRendererData] _Mode ("0 edge, 1 flames, 2 singed, 3 lit, 4 holes", Float) = 0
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

            fixed4 OutlineFrag(v2f IN) : SV_Target
            {
                float2 uv = _PivotUv.xy + (IN.texcoord - _PivotUv.xy) * _Grow;
                float2 px = _Px.xy;
                float3 rim = _RimColor.rgb;
                float a = 0;
                float3 c = rim;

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
