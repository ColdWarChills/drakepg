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

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 info : TEXCOORD1; float2 size : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv.xy;
                o.info = v.uv1.xyz;
                o.size = max(v.uv2.xy, 1.0);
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
                    // A stroke, laid from where the brush lands (t 0, a round loaded end) to where it lifts (t 1).
                    // Toward the lift the hairs part into separate bristle streaks, each running out at its own length,
                    // so the end thins into dry brush instead of a point. Hairs are measured in mask texels (`size`),
                    // the same few texels wide on every stroke.
                    float t = q.x * 0.5 + 0.5;
                    float cut = saturate((progress * 1.25 - t) / 0.12);
                    // A hand's stroke is never ruled: it bends a little and its sides wander.
                    float bend = (hash21(float2(seed, 4.2)) - 0.5) * 0.5;
                    q.y += bend * (q.x * q.x - 0.33);
                    q.y += (vnoise(float2(t * 3.0 + seed, seed * 0.3)) - 0.5) * 0.14;
                    float2 tx = q * i.size * 0.5;
                    float hair = 0.6 * vnoise(float2(tx.x / 70.0 + seed, tx.y / 3.2))
                               + 0.4 * vnoise(float2(tx.x / 22.0 + seed * 1.7, tx.y / 1.7 + seed));
                    // A round loaded end, as wide as the stroke whatever its length (a fraction of a long trail's
                    // length made a long sharp point).
                    float fromStart = t * i.size.x / max(0.45 * i.size.y, 1.0);
                    float cap = sqrt(saturate(1 - (1 - saturate(fromStart)) * (1 - saturate(fromStart))));
                    // Loaded and full where it lands, swelling a little, then thinning as the paint runs out.
                    float hw = 0.82 * cap * (0.9 + 0.1 * smoothstep(0.05, 0.3, t)) * (1 - 0.35 * smoothstep(0.4, 1.0, t));
                    float soft = 2.0 / (i.size.y * 0.5);
                    float across = abs(q.y) + (hair - 0.5) * 0.16;
                    float body = 1 - smoothstep(hw - soft, hw, across);
                    // The bristles: lanes about 3.5 texels apart, each with its own end and load.
                    float laneW = 3.5;
                    float lane = floor(tx.y / laneW);
                    float h1 = hash21(float2(lane, seed)), h2 = hash21(float2(seed, lane + 7.1));
                    float end = lerp(0.8, 1.0, h1);
                    float inLane = 1 - smoothstep(0.22, 0.42, abs(frac(tx.y / laneW) - 0.5));
                    float alive = 1 - smoothstep(end - 0.07, end, t);
                    float fan = 1 - smoothstep(0.96 - soft, 0.96, abs(q.y));
                    float bristle = inLane * alive * fan * step(0.22, h2);
                    float dry = smoothstep(0.6, 0.86, t);
                    cov = lerp(body, max(body * (1 - dry * 0.85), bristle), dry) * cut;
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
                    // Ink where a drop landed, x along the way it flew. Three kinds by the seed: a fine spatter, a short
                    // flick (a round head with a tail thinning back the way it came, a droplet beyond), a small blot.
                    float v = frac(i.info.y * 13.7);
                    if (v < 0.4)
                    {
                        cov = 0;
                        for (int k = 0; k < 6; k++)
                        {
                            float2 c = float2(hash21(float2(k, seed)) * 1.6 - 0.8, (hash21(float2(seed, k + 3.3)) - 0.5) * 1.0);
                            float rr = lerp(0.05, 0.13, hash21(float2(k + 9.1, seed)));
                            cov = max(cov, 1 - smoothstep(rr * 0.6, rr, length(q - c)));
                        }
                    }
                    else if (v < 0.8)
                    {
                        float hx = 0.45;
                        float w = 0.26 * smoothstep(-0.95, hx, q.x);
                        float tail = (1 - smoothstep(w * 0.7, w, abs(q.y))) * step(q.x, hx) * step(-0.95, q.x);
                        float head = 1 - smoothstep(0.2, 0.3, length(q - float2(hx, 0)));
                        float drop = 1 - smoothstep(0.05, 0.09, length(q - float2(0.86, (hash21(float2(seed, 2.0)) - 0.5) * 0.3)));
                        cov = max(max(tail, head), drop);
                    }
                    else
                    {
                        float a = atan2(q.y, q.x);
                        float r = length(q) + (vnoise(float2(a * 1.8 + seed, seed * 0.5)) - 0.5) * 0.18;
                        cov = 1 - smoothstep(0.3, 0.45, r);
                    }
                }
                return i.color * saturate(cov);
            }
        ENDCG
        }
    }
}
