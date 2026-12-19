// The mask climb's dark stage (MaskClimbLook.cs): bakes the painted room once into a darker, cooler, softer copy so the
// fighters own the picture. Used only through Graphics.Blit at the climb's start; nothing draws with it per frame.
// Blur (13 taps), then desaturate, push down to about a third of the light, cool the shadows to charcoal indigo, keep a
// warm glow where the painting had a bright saturated light (the lanterns), and close the edges with a vignette.
Shader "Hidden/Drakepg/ClimbBackdrop"
{
    Properties
    {
        _MainTex ("Room", 2D) = "white" {}
        _Radius ("Blur radius (texels)", Float) = 3
        _Bright ("Brightness", Float) = .32
        _Desat ("Desaturate", Float) = .7
        _Shadow ("Shadow colour", Color) = (.035, .04, .085, 1)
        _Cool ("Cool multiply", Color) = (.80, .86, 1.12, 1)
        _Accent ("Accent colour", Color) = (1, .62, .26, 1)
        _Vignette ("Vignette", Float) = .55
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
        CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Radius, _Bright, _Desat, _Vignette;
            float4 _Shadow, _Cool, _Accent;

            float3 tap(float2 uv) { return tex2D(_MainTex, uv).rgb; }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 r = _MainTex_TexelSize.xy * _Radius;
                float3 c = tap(uv) * .2;
                c += (tap(uv + float2(r.x, 0)) + tap(uv - float2(r.x, 0)) + tap(uv + float2(0, r.y)) + tap(uv - float2(0, r.y))) * .08;
                c += (tap(uv + r * float2(.7, .7)) + tap(uv + r * float2(-.7, .7)) + tap(uv + r * float2(.7, -.7)) + tap(uv + r * float2(-.7, -.7))) * .07;
                c += (tap(uv + float2(2 * r.x, 0)) + tap(uv - float2(2 * r.x, 0)) + tap(uv + float2(0, 2 * r.y)) + tap(uv - float2(0, 2 * r.y))) * .05;
                float3 raw = tex2D(_MainTex, uv).rgb;
                float lum = dot(c, float3(.299, .587, .114));
                float3 g = lerp(c, lum.xxx, _Desat) * _Bright * _Cool.rgb;
                // Lift the darkest values into indigo instead of black, so the room still reads as a room.
                g += _Shadow.rgb * (1 - saturate(lum * 1.6));
                // A painted light: bright and saturated in the original. Keep it as a warm ember, not as it was.
                float sat = max(raw.r, max(raw.g, raw.b)) - min(raw.r, min(raw.g, raw.b));
                float rawLum = dot(raw, float3(.299, .587, .114));
                float accent = smoothstep(.32, .55, sat) * smoothstep(.42, .7, rawLum);
                g += _Accent.rgb * accent * .55;
                float2 v = (uv - .5) * float2(1.15, 1.45);
                g *= lerp(1 - _Vignette, 1, smoothstep(.78, .18, length(v)));
                return float4(g, 1);
            }
        ENDCG
        }
    }
}
