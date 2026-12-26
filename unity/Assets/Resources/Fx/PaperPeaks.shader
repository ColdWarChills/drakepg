// What lies behind everything on the mountain (Game/Fx/RoadStage.cs), as PaperFar.shader does it for the wood and the fen: late dusk in flat bands with
// quiet wavy edges, one warm gap low down with the sun in it, long clouds, the haze the mountains stand in (they are pictures: scripts/climb_snow.py)
// and the snow between the firs. A second sheet of the same shader (_Fall) hangs before the firs and behind the road: there is nothing on it but
// snow that falls. No soft edge anywhere. All places are stage px (y down), like PaperLight.cginc.
Shader "Drakepg/PaperPeaks"
{
    Properties { }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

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
            float4 _Sky[5];         // the bands from the top down: colour; the height of their upper edge
            float4 _Glow[4];        // the warm gap, the widest ring first: colour; how far it reaches to the sides
            float4 _Sun, _SunInk;   // where it stands: so far right of the view's middle, how high; how big; how far it falls behind on the whole way. Its colour
            float4 _Cloud[2];       // the clouds: their light upper side, their under side
            float4 _Mist[2];        // the haze under the mountains, the farthest first: colour; the height of its upper edge
            float4 _Ground[2];      // the snow between the firs, the farthest first: colour; how fast it goes by (1: as the road)
            float4 _Flake;          // the colour of the falling snow, how much of it covers
            float _Fall;            // 1: nothing but the falling snow

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.p = PaperStage(mul(unity_ObjectToWorld, vertex).xyz);
                return o;
            }

            // A line that wavers slowly, about 1 px up and down.
            float Swell(float x, float seed) { return .62 * sin(x * .0041 + seed * 2.1) + .38 * sin(x * .0103 + seed * 4.7); }

            fixed4 frag(v2f v) : SV_Target
            {
                float2 p = v.p;
                float px = 1 / max(.2, _Road.w), cam = _Road.x, t = _Time.y;

                [branch] if (_Fall > 0)
                {
                    // Flat flakes that turn over as they sink, small ones far off and a few bigger ones nearer.
                    float on = 0;
                    [unroll] for (int j = 0; j < 3; j++)
                    {
                        float wide = 96 + 46 * j, by = .3 + .2 * j;
                        float2 q = float2(p.x - cam * (1 - by) + t * (7 + 5 * j) + 16 * sin(p.y * .011 + j * 2 + t * .23), p.y - t * (21 + 11 * j));
                        float2 c = floor(q / wide);
                        float h = hash11(c.x * 3.1 + c.y * 17.7 + j * 5.3), g = hash11(c.x * 7.9 + c.y * 2.3 + j * 11.1);
                        float2 o = q - (c + .2 + .6 * float2(g, frac(h * 7.3))) * wide;
                        float a = h * 6.3 + t * .5, r = (1.7 + .75 * j) * (.75 + .5 * g);
                        o = float2(o.x * cos(a) + o.y * sin(a), o.y * cos(a) - o.x * sin(a));
                        o.y /= .42 + .5 * abs(sin(t * .9 + g * 6.3));
                        on = max(on, On((r - length(o)) * .7, px) * step(.42, h) * (.62 + .19 * j));
                    }
                    on *= _Flake.a;
                    return fixed4(_Flake.rgb * on, on);
                }

                float3 col = _Sky[0].rgb;
                [unroll] for (int k = 1; k < 5; k++)
                    col = lerp(col, _Sky[k].rgb, On(p.y - _Sky[k].a - 15 * Swell(p.x - cam * (.985 - .008 * k), k * 1.7), px));

                // The warm gap: rings lying flat, drawn out to the sides in layers. The sun falls behind a little on the way and never goes out of the picture.
                float2 s = p - float2(cam + _Sun.x - _Sun.w * cam / (6000 + abs(cam)), _Sun.y);
                [unroll] for (int g = 0; g < 4; g++)
                {
                    float reach = _Glow[g].a * (1 + .075 * sin(s.y * .047 + g * 1.7 + s.x * .0023) + .035 * sin(s.y * .113 + g * 4.1 - s.x * .0031));
                    float d = reach - length(float2(s.x, s.y * 2.3));
                    col = lerp(col, _Glow[g].rgb, saturate(.5 + d / max(.001, length(float2(ddx(d), ddy(d))))));
                }
                col = lerp(col, _SunInk.rgb, On(_Sun.z - length(s), px));

                // Long evening clouds, flat below, each another one.
                [unroll] for (int n = 0; n < 5; n++)
                {
                    float wide = 1180 - 130 * n, x = p.x - cam * (.975 - .008 * n) + t * (1.5 + .35 * n) + n * 377, cell = floor(x / wide);
                    float h = hash11(cell * 3.3 + n * 9.1), e = hash11(cell * 5.9 + n * 4.3);
                    float u = (x - (cell + .5 + (h - .5) * .24) * wide) / (wide * (.19 + .17 * e)), tall = 27 - 3 * n;
                    float y = -196 + 66 * n + (e - .5) * 40, far = saturate(1 - u * u);
                    float up = tall * far * (.60 + .24 * cos(u * 4.3 + h * 9) + .16 * cos(u * 9.7 + e * 20)), low = tall * .26 * far * (1 + .5 * cos(u * 6 + h * 5));
                    float on = On(min(p.y - y + up, y + low - p.y) * .9, px) * step(.30, frac(h * 5.7)) * step(.001, far);
                    col = lerp(col, _Cloud[1].rgb, on);
                    float v2 = u + .10, lit = tall * saturate(1 - v2 * v2) * (.60 + .24 * cos(v2 * 4.3 + h * 9) + .16 * cos(v2 * 9.7 + e * 20));
                    col = lerp(col, _Cloud[0].rgb, on * On((y - lit * .34 - p.y) * .9, px));
                }

                [unroll] for (int m = 0; m < 2; m++)
                    col = lerp(col, _Mist[m].rgb, On(p.y - _Mist[m].a - 9 * Swell(p.x - cam * (.93 - .03 * m), m * 3.3 + 8), px));
                [unroll] for (int r = 0; r < 2; r++)
                {
                    float x = p.x - cam * (1 - _Ground[r].a), edge = (r ? 408 : 384) + 7 * Swell(x * 1.7, r * 5 + 3);
                    col = lerp(col, _Ground[r].rgb, On(p.y - edge, px));
                    // Shadows that lie long over the snow.
                    float wide = 260 + 90 * r, cell = floor(x / wide), h = hash11(cell * 4.1 + r * 7.7), u = (x - (cell + .5 + (h - .5) * .4) * wide) / (wide * (.24 + .2 * h));
                    col = lerp(col, _Ground[r].rgb * .88, On(2.6 * saturate(1 - u * u) - abs(p.y - edge - 11 - 7 * h - 2 * u), px));
                }
                return fixed4(col, 1);
            }
        ENDCG
        }
    }
}
