// Brush stamps for the paper look of the mask climb (Game/Fx/MaskClimbPaper.cs). Drawn with GL quads into the reveal
// mask, Max blend, so a spot only ever gets more painted. Per quad: uv0 runs -1..1 (x along the stroke, y across it),
// uv1 = (progress, seed, kind), the vertex colour picks the channel and strength (R paint, G ink blots).
// Kinds: 0 a brush stroke that sweeps from its tail to its head as `progress` goes 0 to 1, with bristle streaks and a
// dry-brush tail; 1 a round dab with a ragged rim; 2 an ink blot with a few droplets beside it.
Shader "Drakepg/ClimbBrush"
{
    Properties { }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One One
        BlendOp Max

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 info : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv.xy;
                o.info = v.uv1.xyz;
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

            fixed4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv;
                float progress = i.info.x, seed = i.info.y * 97.0, kind = i.info.z;
                float cov;
                if (kind < 0.5)
                {
                    // A stroke: wide where the brush lands, tapering into a dry, split tail.
                    float t = q.x * 0.5 + 0.5;
                    float head = progress * 1.25;
                    float cut = saturate((head - t) / 0.12);
                    float hw = 0.92 * smoothstep(0.0, 0.16, t) * (1 - 0.45 * smoothstep(0.55, 1.0, t)) + 0.06;
                    float hair = 0.6 * vnoise(float2(q.x * 1.6 + seed, q.y * 9.0 + seed * 0.37))
                               + 0.4 * vnoise(float2(q.x * 4.0 + seed * 1.7, q.y * 21.0));
                    float across = abs(q.y) + (hair - 0.5) * 0.32;
                    float body = 1 - smoothstep(hw * 0.62, hw, across);
                    // Dry brush: toward the tail the hairs part and the paper shows through in streaks.
                    float dry = smoothstep(0.55, 1.0, t);
                    body *= lerp(1, smoothstep(0.25, 0.55, hair), dry);
                    cov = body * cut;
                }
                else if (kind < 1.5)
                {
                    float a = atan2(q.y, q.x);
                    float r = length(q) + (vnoise(float2(a * 2.2 + seed, seed)) - 0.5) * 0.34
                            + (vnoise(float2(a * 7.0 + seed * 3.1, 1.3)) - 0.5) * 0.12;
                    cov = 1 - smoothstep(0.5, 0.98, r);
                }
                else
                {
                    // An ink blot: a lumpy round drop, and a couple of small droplets thrown beside it.
                    float a = atan2(q.y, q.x);
                    float r = length(q) * 1.6 + (vnoise(float2(a * 1.8 + seed, seed * 0.5)) - 0.5) * 0.45;
                    cov = 1 - smoothstep(0.62, 0.9, r);
                    float2 d1 = q - float2(cos(seed), sin(seed)) * 0.78;
                    float2 d2 = q - float2(cos(seed * 1.7 + 2.0), sin(seed * 1.7 + 2.0)) * 0.62;
                    cov = max(cov, 1 - smoothstep(0.08, 0.16, length(d1)));
                    cov = max(cov, 1 - smoothstep(0.05, 0.11, length(d2)));
                }
                return i.color * saturate(cov);
            }
        ENDCG
        }
    }
}
