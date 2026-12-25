// What lies behind the trees of the heroes' road (Game/Fx/RoadStage.cs): the night's light far back in the wood, seen through three rows of leaves that
// hang down at the top and at both sides, moonlight that falls through them in a few hard bars, and the ground behind; in the fen it is water. No soft
// edge anywhere. One quad down to the road, all of it worked out here. All places are stage px (y down), like PaperLight.cginc.
Shader "Drakepg/PaperFar"
{
    Properties { }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One Zero

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "PaperLight.cginc"
            #include "PaperLeaves.cginc"

            float4 _Road;           // the view's middle x; -; -; screen px a stage px
            float4 _Sky[4];         // the light far back, then the leaves before it, the farthest first: colour; how fast they go by (1: as the road)
            float4 _Arch[4];        // (for the leaves) their line: the height of its middle, how it comes down at the sides, from where on; how wide a crown is
            float4 _Ground[2];      // the ground behind, the farthest first: colour; how fast it goes by
            float4 _GroundInk;      // the line on the nearer one; how wide (0: it is water)
            float4 _Shine;          // the light on the water
            float _Up;              // all of it is seen so many px higher up (the round deck: its far bank)

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.p = PaperStage(mul(unity_ObjectToWorld, vertex).xyz);
                o.p.y += _Up;
                return o;
            }

            float Bar(float u, float from, float to, float px) { return On(u - from, px) * On(to - u, px); }

            fixed4 frag(v2f v) : SV_Target
            {
                float2 p = v.p;
                float px = 1 / max(.2, _Road.w), cam = _Road.x;
                float3 col = _Sky[0].rgb;

                [unroll] for (int k = 1; k < 4; k++)
                {
                    float by = _Sky[k].a, x = p.x - cam * (1 - by);
                    float d = max(LeavesOn(float2(x, p.y), _Arch[k].w, k * 11 - 8, _Arch[k].xyz, cam * by, .62, .34, .10), Arch(x - cam * by, _Arch[k].xyz) - p.y);
                    col = lerp(col, _Sky[k].rgb, On(d, px));
                    if (k == 2)
                    {
                        // The moon's light, from the upper right as everywhere: behind the last leaves, before the others.
                        float u = p.x - cam + p.y * .55, w = 1.2 * px;
                        col *= 1 + _Sky[0].a * (Bar(u, 60, 150, w) + Bar(u, 200, 235, w) + Bar(u, 330, 470, w) + Bar(u, -190, -140, w));
                    }
                }

                [unroll] for (int g = 0; g < 2; g++)
                {
                    float2 q = float2(p.x - cam * (1 - _Ground[g].a), p.y);
                    float edge = g ? 410 : 392, wide = g ? 60 : 80;
                    float d = g && _GroundInk.a <= 0 ? p.y - 374 : max(Leaves(q, wide, g * 5 + 60, edge, 0, .5, .25, .09), p.y - edge);
                    if (g && _GroundInk.a > 0) col = lerp(col, _GroundInk.rgb, On(d + _GroundInk.a, px));
                    col = lerp(col, _Ground[g].rgb, On(d, px));
                }

                [branch] if (_GroundInk.a <= 0 && p.y > 374)
                    // Light on the water: short flat strokes, longer and quicker the nearer they lie.
                    [unroll] for (int j = 0; j < 9; j++)
                    {
                        float y = 381 + j * j * .8 + j * 2.6, wide = 150 + j * 16, x = p.x - cam * (.64 - .05 * j), cell = floor(x / wide), h = hash11(cell * 3.1 + j * 7.7);
                        float d = min((wide * (.10 + .20 * h) - abs(x - (cell + .5 + (h - .5) * .4) * wide)) * .12, 1.0 + j * .12 - abs(p.y - y));
                        col = lerp(col, _Shine.rgb, On(d, px) * step(.3, h));
                    }
                return fixed4(col, 1);
            }
        ENDCG
        }
    }
}
