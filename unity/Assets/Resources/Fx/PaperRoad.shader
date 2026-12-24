// The road of the heroes (2026-12-23, his "followed crusaders quest and build from it"; Game/Fx/RoadStage.cs), seen from the side: sheets of
// flat card one behind the other. Since 2026-12-24 (his "looks a bit AI ish") every sheet has one colour and a hard edge, there is one lamp far
// up on the right, and light comes in rings, never as a glow; the trees and plants that stand between the sheets are cut the same way
// (scripts/climb_wood.py). One quad over the whole view, all of it worked out here, so it never ends and never shows a seam: the far sheets go
// by slower than the road. All places are stage px (y down), like PaperLight.cginc.
Shader "Drakepg/PaperRoad"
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

            float4 _Road;           // the view's middle x; the road's far edge y, its near edge y; screen px a stage px
            float4 _Sky[6];         // the night's rings, the outermost first: colour, how wide
            float4 _Back[3];        // the sheets behind, the farthest first: colour; how fast it goes by (1: as the road)
            float4 _BackAt[3];      // its edge's y; how much the edge wavers; how long its waves are
            float4 _Face, _Side;    // the road and its cut side
            float4 _Front[3];       // the sheets that fall away in front, the nearest to the road first
            float4 _Deep, _Edge;    // what lies under them all; what a cut edge shows where the lamp reaches it

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.p = PaperStage(mul(unity_ObjectToWorld, vertex).xyz);
                return o;
            }

            float hash11(float p) { p = frac(p * .1031); p *= p + 33.33; p *= p + p; return frac(p); }
            float wave1(float x) { float i = floor(x), f = x - i; f = f * f * f * (f * (f * 6 - 15) + 10); return lerp(hash11(i), hash11(i + 1), f) - .5; }

            // How far a sheet's edge wavers from its line: long waves, cut by hand.
            float Cut(float x, float seed, float high, float wide)
            {
                float s = seed * 71.3;
                return (wave1(x / wide + s) * 1.5 + wave1(x / (wide * .37) + s + 9) * .42) * high;
            }

            // The sheets' lift where a blow has moved the floor, in px.
            float Waves(float2 p)
            {
                float h = 0;
                [loop] for (int i = 0; i < (int)_PaperCount.y; i++)
                {
                    float r = PaperFar(p, _PaperWaveAt[i].xy);
                    if (_PaperWaveOf[i].y < .5) { float u = (r - _PaperWaveAt[i].z) / max(1, _PaperWaveAt[i].w); h += _PaperWaveOf[i].x * exp(-u * u); }
                    else h += _PaperWaveOf[i].x * (1 - smoothstep(.35, 1, r / max(1, _PaperWaveAt[i].z)));
                }
                return h * 9;
            }

            // How much of a pixel lies past an edge that is `d` px away.
            float On(float d, float px) { return saturate(.5 + d / px); }

            // What a spell throws on the floor: three flat rings, the inmost the brightest; and light that runs out under the sheets, two bands.
            float3 Spells(float2 f, float px)
            {
                float3 sum = 0;
                float flat_ = 1.4 * px / _PaperMid.w;
                [loop] for (int i = 0; i < (int)_PaperCount.x; i++)
                {
                    float reach = _PaperLampAt[i].z, d = PaperFar(f, _PaperLampAt[i].xy);
                    sum += _PaperLampCol[i].rgb * _PaperLampAt[i].w * (.34 * On(.26 * reach - d, flat_) + .26 * On(.52 * reach - d, flat_) + .18 * On(.86 * reach - d, flat_));
                }
                [loop] for (int m = 0; m < (int)_PaperCount.z; m++)
                {
                    float off = abs(PaperFar(f, _PaperRunAt[m].xy) - _PaperRunAt[m].z), wide = max(1, _PaperRunAt[m].w);
                    sum += _PaperRunCol[m].rgb * _PaperRunCol[m].w * (.14 * On(1.1 * wide - off, flat_) + .16 * On(.45 * wide - off, flat_));
                }
                return sum;
            }

            // A slot cut into the road like a leaf, `m` px from its middle: under 0 inside.
            float Leaf(float2 m, float turn)
            {
                float s = sin(turn), c = cos(turn);
                m = float2(c * m.x - s * m.y, s * m.x + c * m.y);
                float t = saturate((m.x + 25) / 50);
                return max(abs(m.x) - 25, (abs(m.y) - 7.5 * sin(3.14159 * pow(t, .8))) * .8);
            }

            float Slots(float2 p, float y, float period, float seed)
            {
                float cell = floor(p.x / period), d = 400;
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float c = cell + i, h = hash11(c * 3.7 + seed);
                    if (h < .16) continue;
                    d = min(d, Leaf(float2(p.x - (c + .5 + (h - .5) * .3) * period, (p.y - y) * 1.9), (fmod(abs(c), 2) < .5 ? .34 : -.30)));
                }
                return -d;
            }

            // One sheet over what lies there already, `d` px inside its edge; `lip`: how much of the lamp that edge catches.
            void Lay(inout float3 col, float3 ink, float d, float px, float lip)
            {
                col = lerp(col, lerp(ink, _Edge.rgb, lip * (1 - On(d - 1.9, px))), On(d, px));
            }

            fixed4 frag(v2f v) : SV_Target
            {
                float2 p = v.p;
                float px = 1 / max(.2, _Road.w), cam = _Road.x;

                // --- The night: rings of card round a light low behind the trees; they stand still ---
                float2 m = float2(p.x - cam + 200, (p.y - _Road.y + 33) / .86);
                float r = max(1, length(m));
                float3 col = _Sky[0].rgb;
                [unroll] for (int s = 1; s < 6; s++) Lay(col, _Sky[s].rgb, _Sky[s].w - r, px, .10 * saturate(.35 + dot(m / r, float2(.7, -.7))));

                // --- The sheets behind, from the farthest ---
                [unroll] for (int k = 0; k < 3; k++)
                    Lay(col, _Back[k].rgb, p.y - _BackAt[k].x - Cut(p.x - cam * (1 - _Back[k].a), k + 1.7, _BackAt[k].y, _BackAt[k].z), px, .16);

                // --- What falls away in front, from the lowest sheet up; each throws its hard shade on the next ---
                float2 q = float2(p.x, p.y + Waves(p));
                float3 lamps = Spells(q, px);
                float under = On(q.y - _Road.y - 40, px);
                float3 low = _Deep.rgb;
                [unroll] for (int n = 2; n >= 0; n--)
                {
                    float d = _Road.z + 27 + n * 24 + Cut(q.x * (1 + .03 * n), n + 21.3, 11, 260) - q.y;
                    low *= 1 - .36 * On(d + 6, 2.5 * px);
                    Lay(low, _Front[n].rgb * (1 + .5 * lamps) + .05 * lamps, d, px, 0);
                }

                // --- The road: its side, its face, leaves cut out of it ---
                float back = q.y - _Road.y - Cut(q.x, 31.7, 8, 300), front = _Road.z + Cut(q.x, 41.9, 9, 330) - q.y;
                low *= 1 - .40 * On(front + 15, 2.5 * px);
                col = lerp(col, low, under);
                Lay(col, _Side.rgb * (1 + .6 * lamps), min(back, front + 8), px, 0);
                float slot = max(Slots(q, _Road.z - 21, 118, 3), Slots(q, _Road.y + 24, 171, 8));
                float3 face = lerp(_Face.rgb, _Side.rgb, .24 * On(slot, px));
                Lay(col, face * (1 + .75 * lamps) + .06 * lamps, min(back, front), px, .30);
                return fixed4(saturate(PaperShoulder(col)), 1);
            }
        ENDCG
        }
    }
}
