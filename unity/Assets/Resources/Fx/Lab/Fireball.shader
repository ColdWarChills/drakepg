// Rewritten for drakepg from octopus7/rustlab sfxlab effects/fireball/effect.wgsl (MIT, LICENSE-rustlab.txt).
// "A white-hot fireball races through a rolling wake, pulling strands of red plasma and bright flakes into its
// slipstream." (his effect.toml, scale L). Every layer of his kept: the burning body with its heat colours (a ray march
// through a box), both halos, the 156 sparks, the light on the floor and the wind streaks on it. It flies toward +x.
// Ours returns light + coverage (alpha = 1 - the body's transmittance) instead of a picture over his dark studio.
Shader "Drakepg/FxLab/Fireball"
{
    Properties
    {
        _FxT ("Time (s)", Float) = 2
        _Size ("Panel pixels (xy)", Vector) = (480, 480, 0, 0)
        _View ("View window (left, bottom, right, top)", Vector) = (-0.5, -0.5, 0.5, 0.5)
        _Yaw ("Yaw (deg)", Float) = 0
        _Pitch ("Pitch down (deg)", Float) = 12
        _Zoom ("Zoom", Float) = 1
        _Bright ("Brightness", Float) = 1
        _Floor ("Floor light", Float) = 1
        _FloorY ("Floor height (m)", Float) = 0
        _Edge ("Edge fade (uv)", Float) = 0
        _Alpha ("Opacity", Float) = 1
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
            #pragma vertex fxVert
            #pragma fragment fxFrag
            #pragma target 3.5
            #pragma editor_sync_compilation
            #include "FxLabKit.hlsl"

            // Follow the spell in flight. The core pitches and slews slightly, while
            // the plume samples its earlier trajectory at every position in the wake.
            float2 flight(float t)
            {
                return float2(0.322 + 0.068 * sin(t * 3.19), 0.051 * cos(t * 3.77));
            }

            float4 effect(float3 ro, float3 rd, float time)
            {
                float2x2 tilt = fxRotate(-0.277 + 0.115 * cos(1.94 * time));
                float2 v = mul(ro.xz, tilt);
                float2 w = mul(rd.xz, tilt);
                float3 o = float3(v.x, ro.y, v.y);
                float3 d = float3(w.x, rd.y, w.y);
                float3 core = float3(0.19, flight(time));
                float3 red = float3(1.0, 0.083, 0.006);
                float3 gold = float3(1.0, 0.632, 0.056);
                float3 white = float3(1.21, 1.17, 0.683);
                float3 col = fxFloor(ro, rd, red * 0.213, 0.383);
                float ground = fxPlane(o, d, float3(0, 1, 0), fxGround);
                if (ground > 0.0)
                {
                    float2 q = (o + d * ground).xz;
                    float wind = noise3(float3((q.x + 1.9 * time) * 8.61, q.y * 58.2, 1.7));
                    col += _Floor * red * wind * exp(-abs(q.y) * 16.0 - q.x * q.x * 7.0) * 0.47;
                }
                float2 span = boxRange(o, d, float3(-0.467, 0.021, -0.331), float3(0.431, 0.678, 0.331));
                float len = span.y - span.x;
                float depth = 8.0;
                float trans = 1.0;
                if (len > 0.0)
                {
                    float count = ceil(len / 0.0049);
                    float ds = len / count;
                    float jitter = 0.38 + 0.24 * hash21(floor(_Size.xy * rd.xy * 2.77));
                    float3 light = 0;
                    [loop] for (int j = 0; j < int(count) && trans > 0.002; j++)
                    {
                        float t = span.x + (float(j) + jitter) * ds;
                        float3 p = o + d * t;
                        float s = core.x - p.x;
                        float h = clamp(s / 0.651, 0.0, 1.0);
                        float2 center = flight(time - h * 0.49);
                        float2 q = mul(p.yz - center, fxRotate(h * 4.31 - time * 2.51));
                        float radius = length(q);
                        float3 flow = float3((p.x + 1.31 * time) * 6.47, q * 16.7);
                        float swirl = noise3(flow) - 0.5;
                        float curl = fbm3(1.93 * flow + 1.61 * swirl) - 0.5;
                        float fine = noise3(flow * 4.32 + 2.11 * curl) - 0.5;
                        float bead = length(p - core);
                        float tongue = sin(4.0 * atan2(q.y, q.x) + 2.19 * curl + 3.71 * h);
                        float field = 0.128 * swirl + 0.164 * curl + 0.063 * fine + 0.037 * tongue;
                        float plume = 0.123 - 0.127 * h - radius + field * (0.54 + 0.83 * h);
                        float surface = 0.145 - bead + field * 0.36;
                        float gas = max(surface, min(s + 0.019, plume));
                        float wind = 1.0 - smoothstep(0.71, 0.989, h);
                        float burn = smoothstep(-0.022, 0.054, gas) * wind;
                        float heat = clamp(0.147 - 0.22 * h + 6.33 * gas + 0.26 * swirl + 0.471 * exp(-bead * bead * 48.0), 0.0, 1.0);
                        float ash = smoothstep(0.011, 0.193, curl + swirl) * exp(-abs(gas) * 29.0) * h * wind;
                        float3 tint = lerp(red * 1.51, gold * 1.48, smoothstep(0.113, 0.72, heat));
                        float3 flame = lerp(tint, white * 1.41, smoothstep(0.649, 0.982, heat));
                        float density = 33.0 * burn + 12.0 * ash;
                        float opacity = 1.0 - exp(-ds * density);
                        float3 emission = 33.0 * burn * flame + 12.0 * ash * float3(0.311, 0.227, 0.237);
                        light += trans * opacity * emission / max(0.0001, density);
                        trans *= 1.0 - opacity;
                        if (trans < 0.55) depth = min(depth, t);
                    }
                    // his `col = col*trans + light` over the studio: what is behind (the fight) is dimmed by trans
                    col = col * trans + light;
                }
                float halo = fxRay(core - o, d);
                col += red * exp(-halo * halo * 23.0) * 0.34;
                col += white * exp(-halo * halo * 179.0) * 0.52;
                [loop] for (int i = 0; i < 156; i++)
                {
                    float f = float(i);
                    float seed = hash21(float2(f, 1.71));
                    float age = frac(f * 0.61803 + time * (0.87 + 0.78 * seed));
                    float arc = f * 2.157 + age * 1.67 + time * 1.47;
                    float r = 0.124 + age * (0.051 + 0.111 * seed);
                    float2 yz = flight(time - age * 0.49) + fxPolar(arc) * r;
                    float3 pt = float3(0.294 - age * 0.723, yz);
                    float3 tail = pt + float3(0.018 + 0.038 * seed, fxPolar(arc - 1.57) * 0.017);
                    float3 ln = fxTrail(o, d, pt, tail);
                    if (ln.z < depth && ln.x < 0.036)
                    {
                        float mask = smoothstep(0.0, 0.13, age) * (1.0 - smoothstep(0.52, 0.993, age));
                        float glow = fxGlow(ln.x, 0.0017 + 0.0016 * seed) * (1.0 - 0.89 * ln.y);
                        col += lerp(red, gold, seed) * glow * mask;
                    }
                }
                return float4(col, 1.0 - trans);
            }

            #include "FxLabFrag.hlsl"
        ENDCG
        }
    }
}
