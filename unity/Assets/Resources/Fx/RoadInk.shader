// What the heroes' blocks do on the road, drawn with ink (2026-12-25; Game/Fx/PaperStack.cs puts the pieces there, the shapes are in RoadInk.cginc).
// Two kinds. What is solid (rocks, ice, thorns, arrows, the boulder) has a dark line round it, flat tones, its light at the upper right. What is
// only power (fire, lightning, blows, waves) has no line: up to four hard colours from a white-hot middle to a deep edge. No gradient, no glow,
// no shadow; every edge is as soft as a px of the screen. The Old climb goes on with PaperStack.shader.
Shader "Drakepg/RoadInk"
{
    Properties
    {
        [PerRendererData] _Of ("Shape, size, age (s), progress 0-1", Vector) = (40,100,0,0)
        [PerRendererData] _Go ("Seed, count, open 0-1, turn in the floor's plane (rad)", Vector) = (0,5,1,0)
        [PerRendererData] _Box ("Box w, h, origin x, y (px)", Vector) = (100,100,0,0)
        [PerRendererData] _How ("-, -, the line's width, how flat it lies", Vector) = (0,4,3.7,1)
        [PerRendererData] _Lamp ("Where the light comes from, in the piece's own directions", Vector) = (.64,.77,0,0)
        [PerRendererData] _More ("Shape's own: a, b, c, d", Vector) = (0,0,0,0)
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #pragma editor_sync_compilation
            #pragma multi_compile_local_fragment INK_SOLID INK_POWER
            #include "UnityCG.cginc"

            float4 _Of, _Go, _Box, _How, _Lamp, _More;
            float4 _Ink[5];         // solid: its line, its shade, its colour, its light, one more; power: the deep edge first
            #define GLOBAL static
            #include "RoadInk.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 b : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.b = (v.uv - .5) * _Box.xy;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.b + _Box.zw;
                PX = max(1e-3, length(float2(ddx(i.b.x), ddy(i.b.x))));
                C = 0;
                // On the road what looks half as deep is as long as what is wide.
                q.y /= _How.w;
                // Pressed flat, an edge of a px on the screen is wider down there: round the burnt spot and the puddle by its slope, along a crack all of it.
                if (_Of.x > 52.5 && _Of.x < 54.5) { float2 e = q / max(1e-3, length(q)); PX *= length(float2(e.x, e.y / _How.w)); }
                else if (_Of.x > 54.5 && _Of.x < 55.5) PX /= _How.w;
                if (_Go.w != 0) q = turned(q, -_Go.w);
            #if defined(INK_SOLID)
                Solid(q);
            #else
                float4 d = Power(q), w = clamp(fwidth(d), PX * .6, PX * 3);
                [unroll] for (int k = 0; k < 4; k++) C = lerp(C, float4(_Ink[k].rgb, 1), saturate(.5 + d[k] / w[k]));
            #endif
                return C;
            }
        ENDCG
        }
    }
}
