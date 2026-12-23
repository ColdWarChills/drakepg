// The road of the heroes (2026-12-23, his "followed crusaders quest and build from it"; Game/Fx/RoadStage.cs): seen from the
// side, sheets of cut paper one behind the other, and the light goes along with the team. One quad over the whole view, all
// of it worked out here, so it never ends and never shows a seam: the far sheets go by slower than the road. All places are
// stage px (y down), like PaperLight.cginc.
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
            float4 _Back[4];        // the sheets behind, the farthest first: colour; how fast it goes by (1: as the road)
            float4 _BackAt[4];      // its edge's y; how much the edge wavers; how long its waves are; round lobes 0 to 1
            float4 _Sky, _Glow;     // behind them all: the dark over it, the light low down
            float4 _Face, _Edge, _Dark, _Under;     // the road's colour, the cut's, the shade's, the light under it
            float4 _Front[3];       // the sheets that fall away in front, the nearest to the road first

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = PaperStage(mul(unity_ObjectToWorld, v.vertex).xyz);
                return o;
            }

            float hash11(float p) { p = frac(p * .1031); p *= p + 33.33; p *= p + p; return frac(p); }
            float hash21(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float wave1(float x) { float i = floor(x), f = x - i; f = f * f * f * (f * (f * 6 - 15) + 10); return lerp(hash11(i), hash11(i + 1), f) - .5; }
            float wave2(float2 p)
            {
                float2 i = floor(p), f = p - i; f = f * f * f * (f * (f * 6 - 15) + 10);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x), lerp(hash21(i + float2(0, 1)), hash21(i + 1), f.x), f.y) - .5;
            }

            // How far a sheet's edge wavers from its line: long hand-cut waves, and round lobes with a nick between them.
            float Cut(float x, float seed, float high, float wide, float lobes)
            {
                float s = seed * 71.3;
                float h = wave1(x / wide + s) * 1.5 + wave1(x / (wide * .37) + s + 9) * .42;
                float t = x / (wide * .42) + wave1(x / (wide * .8) + s + 5) * 1.4;
                float lobe = sqrt(saturate(1 - pow(abs(frac(t) * 2 - 1), 2.2)));
                return (h + lobes * (lobe - .7) * .62) * high;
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

            struct Lit { float3 sun, lamps, leak; };

            Lit LightAt(float2 f)
            {
                Lit l;
                l.sun = _PaperSun.rgb * (_PaperSun.w * PaperFall(f));
                l.lamps = 0;
                l.leak = 0;
                [loop] for (int i = 0; i < (int)_PaperCount.x; i++) l.lamps += _PaperLampCol[i].rgb * PaperLampPower(i, f);
                [loop] for (int m = 0; m < (int)_PaperCount.z; m++)
                {
                    float u = (PaperFar(f, _PaperRunAt[m].xy) - _PaperRunAt[m].z) / max(1, _PaperRunAt[m].w);
                    l.leak += _PaperRunCol[m].rgb * _PaperRunCol[m].w * exp(-u * u);
                }
                return l;
            }

            // How much of a pixel lies past an edge that is `d` px away.
            float On(float d, float px) { return saturate(.5 + d / px); }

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

            float3 Shoulder(float3 col)
            {
                float top = max(col.r, max(col.g, col.b));
                float eased = top < .74 ? top : .74 + .26 * (1 - exp(-(top - .74) / .26));
                return lerp(col * (eased / max(top, 1e-4)), eased.xxx, .14 * saturate((top - .9) * 1.2));
            }

            // One sheet lying on what is already drawn: its face, the pale line along its cut, and the shade it throws. `d`: px
            // inside its cut, `down`: px straight below it (the soft shade goes by that: a nick in the edge throws no line up).
            void Lay(inout float3 col, float3 face, float d, float down, float px, float3 lip, float shade, float soft, float lipWide)
            {
                col *= 1 - shade * exp(min(0, down) / soft) * step(down, 0);
                float a = On(d, px);
                float l = (1 - smoothstep(lipWide - .6 * px, lipWide + .8 * px, d)) * a;
                col = lerp(col, face, a);
                col = lerp(col, lip, l);
            }

            fixed4 frag(v2f v) : SV_Target
            {
                float2 p = v.p;
                float px = 1 / max(.2, _Road.w), cam = _Road.x;
                float2 mid = _PaperMid.xy;

                // Behind everything: dark over the wood, the light standing low behind the trees.
                float up = saturate((_Road.y - p.y) / 560), off = (p.x - mid.x) / (_PaperMid.z * 1.25);
                float3 col = lerp(_Glow.rgb, _Sky.rgb, saturate(pow(up, .62) + off * off * .55));

                // --- The sheets behind, from the farthest ---
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float by = _Back[k].a, x = p.x - cam * (1 - by);
                    float4 at = _BackAt[k];
                    float edge = at.x + Cut(x, k + 1.7, at.y, at.z, at.w);
                    // Its cut side: the same edge a few px lower.
                    float down = p.y - edge, d = down;
                    float slope = clamp(ddx(edge) / max(abs(ddx(p.x)), 1e-4), -4, 4);
                    d /= sqrt(1 + slope * slope);
                    // The nearer it is, the more of the team's light it takes.
                    float near_ = (k + 1) / 4.0;
                    Lit l = LightAt(float2(lerp(mid.x, p.x, .72 + .28 * near_), _Road.y - (1 - near_) * 120));
                    float3 base = _Back[k].rgb * (1 + .14 * wave2(float2(x, p.y) / float2(230, 150) + k * 7.3));
                    float deep = saturate(down / 210);
                    float3 face = base * (_Dark.rgb * .95 + l.sun * (.42 + .50 * near_) + l.lamps * (.25 + .45 * near_)) * (1.10 - .38 * deep);
                    float3 lip = lerp(base * 1.7 + .03, _Edge.rgb, .16 + .16 * near_) * (_Dark.rgb * 1.05 + l.sun * (.55 + .4 * near_) + l.lamps * .8 + l.leak * .7);
                    Lay(col, face, d, down, px, lip, .34, 15 + 6 * k, 1.5 + .5 * near_);
                }

                // Under the road there is nothing but dark.
                col = lerp(col, _Sky.rgb * .42, smoothstep(_Road.z + 10, _Road.z + 120, p.y));

                // --- The sheets that fall away in front, from the lowest, and the road over them ---
                float wave = Waves(p);
                float2 q = float2(p.x, p.y + wave);
                Lit l0 = LightAt(q);
                [unroll] for (int n = 2; n >= 0; n--)
                {
                    float edge = _Road.z + 27 + n * 24 + Cut(q.x * (1 + .03 * n), n + 21.3, 11, 260, n == 1 ? 1 : 0);
                    float d = edge - q.y;
                    float top = q.y - (_Road.y + 40);
                    float3 base = _Front[n].rgb * (1 + .10 * wave2(q / 240 + n * 3.1));
                    float over = edge - 24 - q.y;                     // how far under the next sheet up
                    float3 face = base * (_Dark.rgb + l0.sun * (1 - .5 * exp(min(0, -over) / 16)) + l0.lamps * .85) + (base * .5 + .5) * l0.leak * .14;
                    float3 lip = lerp(base * 1.4 + .03, _Edge.rgb, .34) * (_Dark.rgb * 1.1 + l0.sun * .8 + l0.lamps + l0.leak);
                    float a = On(min(d, top), px);
                    col = lerp(col, face, a);
                    col = lerp(col, lip, a * (1 - smoothstep(1.5 - .6 * px, 1.5 + .8 * px, d)));
                }

                float back = _Road.y + Cut(q.x, 31.7, 8, 300, 0), front = _Road.z + Cut(q.x, 41.9, 9, 330, 0);
                float dBack = q.y - back, dFront = front - q.y, thick = 8;
                float road = min(dBack, dFront);
                // The road's own cut side and the dark under it.
                float side = min(dBack, dFront + thick);
                col *= 1 - .46 * exp(min(0, dFront + thick) / 13) * step(dFront + thick, 0) * step(0, dBack);
                float3 ground = _Face.rgb * (1 + .13 * wave2(q / float2(340, 120) + 2.7) + .05 * wave2(q / float2(70, 26) + 11));
                float3 cut = lerp(ground * 1.25 + .03, _Edge.rgb, .42) * (_Dark.rgb * 1.1 + l0.sun * .55 + l0.lamps * 1.1 + l0.leak * 1.2);
                col = lerp(col, cut, On(side, px));
                // Its face: a little darker at the back, where the wood stands on it.
                float3 lit = _Dark.rgb + l0.sun;
                float3 top = ground * lit * (1 - .34 * exp(-max(0, dBack) / 20)) + ground * l0.lamps * .95 + (ground * .5 + .5) * l0.leak * .16;
                float slot = max(Slots(q, _Road.z - 21, 118, 3), Slots(q, _Road.y + 24, 171, 8));
                float in_ = On(slot, px), glow = saturate(1 + slot / 17);
                float3 through = _Under.rgb * (.30 + .75 * PaperFall(q)) + l0.leak * 1.1;
                top += _Under.rgb * glow * glow * .11 * (1 - in_) * PaperFall(q);
                top = lerp(top, through, in_);
                float3 rim = lerp(ground * 1.5 + .04, _Edge.rgb, .40) * (_Dark.rgb * 1.1 + l0.sun * 1.05 + l0.lamps * 1.1 + l0.leak);
                top = lerp(top, rim, (1 - smoothstep(1.7 - .6 * px, 1.7 + .8 * px, road)) * .9);
                col = lerp(col, top, On(road, px));
                return fixed4(saturate(Shoulder(col)), 1);
            }
        ENDCG
        }
    }
}
