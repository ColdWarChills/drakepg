// Fire for the Burn status (Fx/FxStatusLooks.cs), drawn on a plain quad (uv 0-1, the bottom on the ground) `_Size` design
// px big. Mode 0: a bed of flames the fighter stands in: flat toon tongues side by side, tallest in the middle, each a red
// teardrop flame round an orange one round a yellow one, their tips curling and swaying, rising and falling smoothly, now
// and then a blob breaking off a tip; their roots on a ring's near or far edge (`_Curve`). Mode 1: a pool of embers on the ground (an ellipse filling the quad): red, orange, a yellow heart, its edge
// ragged and breathing. `_T` the look's own clock (seconds), `_Seed` so two beds don't move alike. Premultiplied output.
Shader "Drakepg/StatusFire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _Size ("Size px", Vector) = (100,100,0,0)
        [PerRendererData] _T ("Clock", Float) = 0
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _Mode ("0 bed, 1 pool", Float) = 0
        [PerRendererData] _Curve ("Ground: 1 near edge, -1 far edge", Float) = 1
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
            #pragma vertex SpriteVert
            #pragma fragment FireFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"

            float4 _Size;
            float _T;
            float _Seed;
            float _Mode;
            float _Curve;

            float Hash1(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            float Noise1(float x)
            {
                float i = floor(x), f = frac(x);
                float u = f * f * (3 - 2 * f);
                return lerp(Hash1(i), Hash1(i + 1), u);
            }

            float Hash2(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float VNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), u.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), u.x), u.y);
            }

            // The ground under a bed of flames: a ring's near edge (`_Curve` 1: lowest in the middle) or far edge (-1:
            // highest in the middle), `depth` px from end to middle.
            float Ground(float x, float w, float depth)
            {
                float e = sqrt(saturate(1 - pow(x / w * 2 - 1, 2)));
                return _Curve > 0 ? depth * (1 - e) : depth * e;
            }

            // How much of point p (px) a bed of flame tongues covers (0-1, smooth over a px): tongues `cell` px apart, each
            // a teardrop (round low down, a point on top) its own width and height, rising and falling, its tip curling
            // with a sway that grows toward it; `scale` < 1 draws the inner flames, the same tongues smaller.
            float Bed(float2 p, float w, float h, float cell, float scale, float t)
            {
                float u = p.x / cell + _Seed * 3.7;
                float i = floor(u);
                float cover = 0;
                for (int k = -2; k <= 2; k++)
                {
                    float c = i + k;
                    float mid = c + 0.5 + (Hash1(c * 1.31 + _Seed) - 0.5) * 0.5;
                    float cx = (mid - _Seed * 3.7) * cell;
                    float env = saturate(1 - pow(abs(cx / w * 2 - 1), 2.2));
                    float th = h * env * lerp(0.42, 1.0, Noise1(c * 2.17 + t * 1.3 + _Seed * 5.0)) * scale;
                    float bw = cell * lerp(0.55, 0.85, Hash1(c * 3.3 + _Seed * 2.0)) * scale;
                    float y0 = Ground(cx, w, h * 0.12);
                    float tt = (p.y - y0) / max(1, th);
                    if (tt < -0.02 || tt > 1) continue;
                    tt = saturate(tt);
                    // The tip curls: a lean that grows with height, swaying over time, and an S-bend.
                    float lean = (Noise1(c * 4.7 + t * 0.9 + _Seed) - 0.5) * 0.55 * th;
                    float curl = lean * tt * tt + sin(tt * 4.0 + t * 2.3 + c) * 0.06 * th * tt;
                    // A teardrop: full at the root, swelling a little, then narrowing to the point.
                    float hw = bw * pow(1 - tt, 0.75) * (0.85 + 0.3 * sin(saturate(tt * 1.6) * 3.14159));
                    float d = hw - abs(p.x - cx - curl);
                    cover = max(cover, saturate(d + 0.5) * saturate((p.y - y0) + 0.5));
                }
                return cover;
            }

            fixed4 FireFrag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float2 size = max(_Size.xy, 1);
                float2 p = uv * size;
                float t = _T;
                float a = 0;
                float3 c = 0;
                if (_Mode < 0.5)
                {
                    float cell = max(14, size.x / 7.0);
                    float h = size.y * 0.9;
                    float outer = Bed(p, size.x, h, cell, 1, t);
                    float mid = Bed(p, size.x, h, cell, 0.64, t);
                    float core = Bed(p, size.x, h, cell, 0.36, t);
                    // A blob breaking off a tip now and then, rising and shrinking.
                    float blob = 0;
                    float u = p.x / cell + _Seed * 3.7;
                    float ci = floor(u);
                    for (int k = -1; k <= 1; k++)
                    {
                        float cc = ci + k;
                        float cx = (cc + 0.5 - _Seed * 3.7) * cell;
                        float env = saturate(1 - pow(abs(cx / size.x * 2 - 1), 2.2));
                        float ph = frac(t * 0.6 + Hash1(cc * 4.1 + _Seed));
                        float by = h * env * (0.6 + 0.6 * ph);
                        float r = cell * 0.22 * (1 - ph) * env * step(0.45, Hash1(cc * 7.7 + floor(t * 0.6 + Hash1(cc * 4.1 + _Seed))));
                        float2 dq = float2(p.x - cx - (ph - 0.5) * cell * 0.3, p.y - by);
                        blob = max(blob, saturate(r - length(dq) + 0.5));
                    }
                    a = max(outer, blob);
                    c = float3(0.86, 0.25, 0.13);
                    c = lerp(c, float3(0.97, 0.53, 0.16), mid);
                    c = lerp(c, float3(1.0, 0.85, 0.36), core);
                }
                else
                {
                    // An ellipse of embers: ragged edge, breathing bands.
                    float2 q = uv * 2 - 1;
                    float ang = atan2(q.y, q.x);
                    float r = length(q) + (VNoise(float2(ang * 2.2 + _Seed, t * 0.8)) - 0.5) * 0.18;
                    float breathe = 0.04 * sin(t * 3.1 + _Seed);
                    float px = 2 / size.x;
                    a = saturate((1 - r) / px + 0.5);
                    c = float3(0.6, 0.14, 0.08);
                    c = lerp(c, float3(0.95, 0.4, 0.12), saturate((0.72 + breathe - r) / px + 0.5));
                    c = lerp(c, float3(1.0, 0.8, 0.34), saturate((0.4 + breathe - r) / px + 0.5));
                }
                a *= IN.color.a;
                return fixed4(c * a, a);
            }
        ENDCG
        }
    }

    Fallback Off
}
