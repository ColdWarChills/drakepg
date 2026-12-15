// Rewritten for drakepg from octopus7/rustlab sfxlab src/starter.wgsl (MIT, LICENSE-rustlab.txt).
// The template for a new lab effect (copy this file, see HOWTO.md) and the kit's camera check: an orange ball of radius
// 0.16 m (pulsing by 0.025) at (0.08, 0.30, 0), lit from (1, 2, 1); at yaw 0, pitch 12 its centre lands at p = (0.08, 0).
Shader "Drakepg/FxLab/Starter"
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

            // ---- his effect, rewritten (see the rules at the top of FxLabKit.hlsl) ----
            float4 effect(float3 ro, float3 rd, float time)
            {
                float3 center = float3(0.08, 0.3, 0.0);
                float3 relative = ro - center;
                float radius = 0.16 + 0.025 * sin(time * 2.5);
                float b = dot(rd, relative);
                float discriminant = b * b - dot(relative, relative) + radius * radius;
                // a miss: his studio, which for us is nothing (alpha 0)
                if (discriminant <= 0.0) return float4(studio(rd), 0);
                float3 normal = normalize(relative + rd * (-b - sqrt(discriminant)));
                float light = max(0.0, dot(normal, normalize(float3(1, 2, 1))));
                // a solid body: covers what is behind it (alpha 1)
                return float4(float3(1.0, 0.36, 0.08) * (0.15 + 0.86 * light), 1);
            }

            #include "FxLabFrag.hlsl"
        ENDCG
        }
    }
}
