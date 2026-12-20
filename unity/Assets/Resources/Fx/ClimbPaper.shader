// The mask climb's paper look (Game/Fx/MaskClimbPaper.cs): one quad drawn right after the stage (the "Stage" sorting
// layer, which the 2D renderer copies into _CameraSortingLayerTexture) and before the figures. Per pixel it chooses
// bare cream paper, a band of pencil (graphite lines of what the stage holds there, plus hatching in its darks), or
// paint: the stage's own picture run through a gold ramp, darker where the pigment pools at the edge. The reveal mask
// (_Mask, in stage space: R paint, G ink blots) says how painted each spot is; a streaky stroke noise in stage space
// breaks the edge into brush hairs. It jumps each time `_Boil` steps (the C# side steps it 8 times a second), so the
// edges and pencil re-draw like hand-drawn animation while nothing else is stepped. Every edge is soft by fwidth.
Shader "Drakepg/ClimbPaper"
{
    Properties
    {
        _Mask ("Reveal mask", 2D) = "black" {}
        _MaskRect ("Mask rect (x0, y0, w, h design px)", Vector) = (0,0,1280,720)
        _Boil ("Boil step", Float) = 0
        _Zoom ("Screen px per design px", Float) = 1
        _Paper ("Paper", Color) = (0.965,0.925,0.835,1)
        _Graphite ("Graphite", Color) = (0.27,0.25,0.24,0.62)
        _Ink ("Ink", Color) = (0.17,0.10,0.05,1)
        _Sepia ("Ramp dark", Color) = (0.34,0.20,0.08,1)
        _Ochre ("Ramp low", Color) = (0.66,0.44,0.16,1)
        _Gold ("Ramp high", Color) = (0.86,0.67,0.29,1)
        _Pale ("Ramp top", Color) = (0.93,0.79,0.47,1)
        _Lo ("Stage dark level", Float) = 0.03
        _Hi ("Stage light level", Float) = 0.24
        _Curve ("Ramp curve", Float) = 0.75
        _T ("Edge threshold", Float) = 0.5
        _EdgeNoise ("Edge noise", Float) = 0.2
        _Pool ("Wet edge width", Float) = 0.07
        _PoolDark ("Wet edge darkness", Float) = 0.8
        _WashR ("Wash depth radius (design px)", Float) = 34
        _WashEdge ("First wash strength", Float) = 0.5
        _Opacity ("Paint opacity", Float) = 0.97
        _EdgeGain ("Pencil contour gain", Float) = 12
        _BoilAmp ("Boil jitter (design px)", Float) = 3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One Zero

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _CameraSortingLayerTexture;
            float4 _CameraSortingLayerTexture_TexelSize;
            sampler2D _Mask;
            float4 _MaskRect;
            float _Boil, _Zoom;
            fixed4 _Paper, _Graphite, _Ink, _Sepia, _Ochre, _Gold, _Pale;
            float _Lo, _Hi, _Curve, _T, _EdgeNoise, _Pool, _PoolDark, _Opacity, _EdgeGain, _BoilAmp, _WashR, _WashEdge;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float4 screen : TEXCOORD0; float2 p : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                // Design px: 100 to a world unit, y down, (0,0) at the top left of the 1280 x 720 design space.
                o.p = float2(w.x * 100 + 640, 360 - w.y * 100);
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
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x),
                            lerp(hash21(i + float2(0, 1)), hash21(i + 1), u.x), u.y);
            }

            float2 rot(float2 p, float a) { float s = sin(a), c = cos(a); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }

            float Lum(float2 uv) { return dot(tex2D(_CameraSortingLayerTexture, uv).rgb, float3(0.3, 0.59, 0.11)); }

            float3 Ramp(float l)
            {
                float3 c = lerp(_Sepia.rgb, _Ochre.rgb, saturate(l / 0.35));
                c = lerp(c, _Gold.rgb, saturate((l - 0.35) / 0.35));
                return lerp(c, _Pale.rgb, saturate((l - 0.7) / 0.3));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float3 stage = tex2D(_CameraSortingLayerTexture, uv).rgb;
                float2 p = i.p;

                // The reveal mask, in stage space.
                float2 muv = float2((p.x - _MaskRect.x) / _MaskRect.z, 1 - (p.y - _MaskRect.y) / _MaskRect.w);
                float inside = step(0, muv.x) * step(muv.x, 1) * step(0, muv.y) * step(muv.y, 1);
                float4 m = tex2D(_Mask, saturate(muv)) * inside;

                // Boil: the stroke pattern jumps to a new place a few times a second.
                float b = floor(_Boil);
                float2 jit = (float2(hash21(float2(b, 3.1)), hash21(float2(7.7, b))) - 0.5) * _BoilAmp;
                float2 pj = p + jit;

                // The edge is the brush marks' own (bristles, dry ends: ClimbBrush); here only the paper's tooth
                // roughens it a little, the same in every direction.
                float n = 0.55 * vnoise(pj / 2.2) + 0.45 * vnoise(pj / 7.0 + 17.0);
                float e = m.r + (n - 0.5) * _EdgeNoise;
                float aa = max(fwidth(e) * 0.85, 1e-4);
                float painted = smoothstep(_T - aa, _T + aa, e);
                // How deep inside the paint: the mask averaged on two staggered rings. Near the edge it is the light
                // first wash, further in the deeper gold.
                float2 wr = (_WashR * 1.5 / max(0.3, _Zoom)) / _MaskRect.zw;
                float depth = 0;
                [unroll] for (int k = 0; k < 8; k++)
                {
                    float an = k * 0.785398 + 0.39;
                    float2 o = float2(cos(an), sin(an));
                    depth += tex2D(_Mask, saturate(muv + o * wr)).r + tex2D(_Mask, saturate(muv + rot(o, 0.39) * wr * 0.5)).r;
                }
                depth = saturate((depth / 16.0 - 0.35) / 0.55) * inside;

                // Paper: fine grain, a few fibres, a slow mottle.
                float grain = 0.55 * vnoise(p * 0.9) + 0.3 * vnoise(p * 0.27 + 3.0) + 0.15 * vnoise(rot(p, 0.3) * float2(0.07, 0.8));
                float mottle = vnoise(p / 260.0);
                float3 paper = _Paper.rgb * (0.95 + 0.07 * grain + 0.035 * mottle);

                // Pencil band just outside the paint: graphite contours of the stage, and hatching in its darks.
                float lum = dot(stage, float3(0.3, 0.59, 0.11));
                float lvl = saturate((lum - _Lo) / max(1e-3, _Hi - _Lo));
                float2 px = _CameraSortingLayerTexture_TexelSize.xy * 1.5;
                float gx = Lum(uv + float2(px.x, 0)) - Lum(uv - float2(px.x, 0));
                float gy = Lum(uv + float2(0, px.y)) - Lum(uv - float2(0, px.y));
                float contour = saturate(sqrt(gx * gx + gy * gy) * _EdgeGain - 0.05);
                contour *= 0.55 + 0.45 * vnoise(pj * 0.15);
                // Hatching: short, slightly wavering pencil strokes in clumps, only where the stage is darkest.
                float2 hp = pj + float2(0, vnoise(pj / 37.0) * 7.0);
                float spacing = 7.5 / max(0.35, _Zoom);
                float along = dot(hp, float2(0.70, -0.71));
                float across = dot(hp, float2(0.71, 0.70)) / spacing;
                float lane = floor(across);
                float hd = abs(frac(across + (hash21(float2(lane, 1.7)) - 0.5) * 0.25) - 0.5) * spacing;
                float hw = 0.3 / max(0.35, _Zoom);
                float hatch = 1 - smoothstep(hw, hw + max(fwidth(hd), 1e-3) * 1.2, hd);
                float dash = vnoise(float2(along / (26.0 / max(0.35, _Zoom)), lane * 3.1));
                hatch *= smoothstep(0.45, 0.6, dash);
                hatch *= smoothstep(0.32, 0.08, lvl) * smoothstep(0.45, 0.7, vnoise(pj / 31.0));
                // The pencil reaches past the paint (the mask's B: each stamp's wider, softer footprint), fading outward.
                float nb = vnoise(rot(pj, 0.9) / 23.0);
                float eb = m.b + (nb - 0.5) * 0.5;
                float baaP = max(fwidth(eb) * 0.85, 1e-4);
                float band = smoothstep(0.42 - baaP, 0.42 + baaP, eb) * (1 - painted) * (0.45 + 0.55 * saturate((m.b - 0.42) / 0.4));
                // Sketchy outlines where the painter drew first: one round the pencil, one just outside the paint.
                float s1 = abs(eb - 0.46), s2 = abs(e - (_T - 0.09));
                float sketch = max(1 - smoothstep(0.0, max(fwidth(eb), 1e-4) * 1.3, s1),
                                   1 - smoothstep(0.0, max(fwidth(e), 1e-4) * 1.3, s2));
                sketch *= smoothstep(0.32, 0.62, vnoise(pj / 11.0));
                float graphite = saturate(max(max(contour, hatch * 0.5), sketch * 0.6)) * band;

                // Paint in washes: the stage's own picture through the climb's ramp (its darks the sepia ink), laid thin
                // and light at the patch's edge and deeper inside, the paper showing through the first wash.
                float l = pow(lvl, _Curve);
                float wash = lerp(_WashEdge, 1.0, smoothstep(0.0, 0.55, depth));
                float3 tone = Ramp(saturate(l * lerp(1.08, 0.9, depth)));
                float3 paint = lerp(paper, tone, wash) * (0.96 + 0.05 * grain + 0.06 * vnoise(pj / 38.0));
                // The stage's darkest lines stay ink at full strength, even in the first wash.
                float darkLine = smoothstep(0.22, 0.04, lvl);
                paint = lerp(paint, _Sepia.rgb * (0.9 + 0.1 * grain), darkLine * (1 - wash) * 0.8);
                // A thin wet edge where the pigment dried darker: only here and there along the rim.
                float rim = 1 - smoothstep(_T, _T + _Pool, e);
                float wet = rim * smoothstep(0.55, 0.72, vnoise(pj / 70.0 + 5.0));
                paint *= lerp(1, _PoolDark, wet);

                float3 col = lerp(paper, _Graphite.rgb, graphite * _Graphite.a);
                col = lerp(col, paint, painted * _Opacity);

                // Ink where drops landed, the climb's ink, a little uneven like ink on paper.
                float bl = m.g + (vnoise(p * 0.25) - 0.5) * 0.1;
                float baa = max(fwidth(bl) * 0.85, 1e-4);
                float blot = smoothstep(0.5 - baa, 0.5 + baa, bl);
                col = lerp(col, _Ink.rgb * (0.92 + 0.16 * grain), blot * 0.88);
                return fixed4(col, 1);
            }
        ENDCG
        }
    }
}
