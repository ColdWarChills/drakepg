// The city between two fights (2026-12-24, his "a better menu, maybe a city like we used to"; Game/Fx/RoadTownStage.cs). Two
// quads: the painted city (_Part 0) and in front of it the road with its ten fights (_Part 1), worked out here so that its
// light can run along it. Two pictures of the city lie on each other, one with every light on and its dark twin
// (scripts/climb_town.py, night): between them is only light, and every fight he wins drives the dark farther out from the
// square, house by house. All places are design px, y down.
Shader "Drakepg/RoadTown"
{
    Properties
    {
        _MainTex ("With every light on", 2D) = "black" {}
        _Card ("Its card, its windows and their glow", 2D) = "black" {}
        _Part ("0: the city, 1: the road", Float) = 0
    }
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
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Card;
            float _Part;
            float4 _TownHero[7];    // a round card somebody stands on: x, y, the light on it just now (under 0: how dark it lies), its size (0: none)
            float4 _TownPlace[2];   // the inn's terrace and the smith's: the middle, how much of it is there, how dark it lies
            float4 _TownDusk;       // somebody's page is open: where he stands, and how far the rest sinks into the dusk
            float4 _TownWay;        // fights won, 0 to 10; the clock; how far the road is lit (x); where the wood's sheet ends (x)
            float4 _TownLamp[10];   // a lantern's light: its middle, how strong, how far it reaches
            float4 _TownSign;       // the sign: its middle, half its size
            float _TownGlow;        // how much light it throws

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                float3 w = mul(unity_ObjectToWorld, vertex).xyz;
                o.p = float2(w.x * 100 + 640, 360 - w.y * 100);
                return o;
            }

            // Inside (1) where d is under 0, with an edge as soft as one px of the screen.
            float On(float d, float px) { return saturate(.5 - d / (1.3 * px)); }
            float RoadY(float x) { float u = (x - 640) / 640; return 692 - 34 * u * u; }
            float Oval(float2 q, float2 r) { float2 u = q / r; float f = length(u) + 1e-5; return (f - 1) * f / (length(u / r) + 1e-5); }
            float Wave(float2 p) { return sin(p.x + 1.7 * sin(p.y * .73)) * sin(p.y * 1.13 + 1.3 * sin(p.x * .61 + 2)); }

            float Hash(float2 p)
            {
                float3 q = frac(p.xyx * .1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Patch(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            // How much light lies on the road here: all of it up to the next fight, none beyond.
            float Lit(float x) { return 1 - smoothstep(_TownWay.z, _TownWay.z + 80, x); }

            // The lanterns' light and the sign's, on whatever lies behind them.
            float3 Burn(float3 col, float2 p)
            {
                float g = 0;
                [unroll] for (int i = 0; i < 10; i++)
                {
                    float2 q = (p - _TownLamp[i].xy) / max(1, _TownLamp[i].w);
                    g += _TownLamp[i].z * exp(-dot(q, q));
                }
                col = 1 - (1 - col) * (1 - .42 * saturate(g) * float3(1, .79, .54));
                float d = length(max(abs(p - _TownSign.xy) - _TownSign.zw, 0)) / 44;
                return 1 - (1 - col) * (1 - saturate(.34 * _TownGlow * exp(-d * d)) * float3(1, .75, .37));
            }

            float3 City(float2 p, float px)
            {
                float2 uv = float2(p.x / 1280, 1 - p.y / 720);
                float3 day = tex2D(_MainTex, uv).rgb, card = tex2D(_Card, uv).rgb;
                float won = _TownWay.x, all = saturate(won / 10), clock = _TownWay.y;

                // The lit part: the square and the houses round it, and with every fight won a ring of houses more.
                float grain = Patch(p * .055) * .6 + Patch(p * .13 + 17) * .4 - .5;
                float far = length((p - float2(628, 392)) / float2(1, .66));
                float reach = 405 + 60 * won, m = smoothstep(reach + 46, reach - 46, far + grain * 170);
                float tower = length(p - float2(638, 120)) / 175;
                m = max(m, smoothstep(1.6, .2, tower) * (.55 + .45 * all));
                m = max(m, .05 + .20 * all);

                // Bare card in the night: ink, slate, moonlight; and here and there somebody is awake.
                float t = card.r * 1.9;
                float3 night = float3(.034, .032, .115);
                night += (float3(.150, .165, .345) - night) * saturate(t);
                night += (float3(.440, .510, .745) - float3(.150, .165, .345)) * saturate(t - 1);
                float3 col = night * (1 - m) + day * m * (1 + .10 * all);
                float burn = smoothstep(0, .07, Patch(p * .034 + 5.3) - .60) * (1 - m);
                burn *= .9 + .1 * sin(clock * 1.7 + 40 * Patch(p * .1));
                col += (float3(1, .74, .36) * card.g + float3(1, .52, .20) * card.b * .42) * burn;

                // The houses right behind the road sink into the dusk, so that what stands on it is read first.
                float up = (RoadY(p.x) - 24 - p.y) / 150, s = max(abs(p.x - 628) - 60, 0) / 70;
                col *= 1 - (1 - smoothstep(0, 1, up)) * (.62 - .22 * Lit(p.x)) * (1 - .6 * exp(-s * s)) * (1 - float3(.051, .047, .2));
                // Under the count at the top left.
                col *= 1 - .55 * exp(-pow(p.x / 230, 2) - pow(p.y / 90, 2)) * (1 - float3(.02, .024, .1));

                col = Burn(saturate(col), p);

                // A page is open: what it is not about sinks back, all but the light round him.
                float2 eye = (p - _TownDusk.xy + float2(0, 60)) / float2(130, 170);
                float dusk = _TownDusk.z * (1 - .72 * exp(-dot(eye, eye))) * (1 - smoothstep(520, 640, p.y));
                col *= 1 - dusk * float3(.60, .59, .46);

                // The inn and the smith's stall stand on a terrace of their own over the roofs: a sheet of card, paved in the light of its house.
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float4 a = _TownPlace[k];
                    if (a.z < .01 || abs(p.x - a.x) > 230 || abs(p.y - a.y) > 90) continue;
                    float2 R = float2(177, 45) * a.z;
                    const float Step = 9;
                    float2 q = p - a.xy;
                    float shade = 1 - smoothstep(-14, 26, Oval(q - float2(0, Step + 9), R + float2(12, 6)));
                    col *= 1 - .66 * shade * (1 - float3(.20, .13, .22));
                    float3 dim = 1 - a.w * float3(.58, .57, .44);
                    float3 far_ = k == 0 ? float3(.352, .250, .392) : float3(.418, .262, .282), near_ = k == 0 ? float3(.792, .600, .604) : float3(.868, .634, .430);
                    float side = max(max(abs(q.x) - R.x, -q.y), q.y - Step);
                    side = min(side, Oval(q - float2(0, Step), R));
                    col = lerp(col, dim * far_ * float3(.62, .56, .66), On(side, px));
                    float d = Oval(q, R), in_ = On(d, px);
                    float2 door = (q - (k == 0 ? float2(0, -8) : float2(-34, -8))) / float2(118, 30);
                    float3 face = lerp(far_, near_, exp(-dot(door, door)));
                    // Rings of paving stones.
                    float ring = length(q / R), row = ring * 5, bow = atan2(q.y / R.y, q.x / R.x);
                    float seam = min(abs(frac(row) - .5) * -1 + .5, abs(frac(bow * (3 + 3 * floor(row)) / 3.14159) - .5) * -1 + .5);
                    face *= 1 - .13 * smoothstep(.09, .02, seam) * step(.2, ring);
                    // Under the house itself it is dark.
                    float2 under = (q - (k == 0 ? float2(1, -21) : float2(-42, -25))) / float2(92, 11);
                    face *= 1 - .50 * exp(-dot(under, under)) * (1 - float3(.25, .15, .2));
                    col = lerp(col, dim * face, in_);
                    col = lerp(col, dim * saturate(face * 1.25 + .14), exp(-pow((d + 1.3) / 1.1, 2)) * .7 * in_);
                }

                // Whoever stands here stands on a round card.
                [unroll] for (int h = 0; h < 7; h++)
                {
                    float3 a = _TownHero[h].xyz;
                    float s = _TownHero[h].w;
                    if (s < .01 || abs(p.x - a.x) > 110 * s || abs(p.y - a.y) > 60 * s) continue;
                    float2 R = float2(68, 21) * s;
                    float Thick = 6 * s;
                    float2 q = p - float2(a.x, a.y + 3 * s);
                    float shade = 1 - smoothstep(-8 * s, 14 * s, Oval(q - float2(0, Thick + 4 * s), R + float2(7, 4) * s));
                    col *= 1 - .5 * shade * (1 - float3(.353, .188, .157));
                    float3 dim = 1 + min(a.z, 0) * float3(.56, .55, .42);
                    float side = max(max(abs(q.x) - R.x, -q.y), q.y - Thick);
                    side = min(side, Oval(q - float2(0, Thick), R));
                    col = lerp(col, dim * float3(.663, .525, .345) * (1 - .30 * smoothstep(.2, 1, abs(q.x) / R.x)), On(side, px));
                    float d = Oval(q, R), in_ = On(d, px);
                    float3 face = lerp(float3(1, .933, .805), float3(.925, .788, .584), saturate((q.y + R.y) / (2 * R.y))) + float3(.12, .10, .05) * max(a.z, 0);
                    // His own shade lies on it, right under his soles.
                    face *= 1 - .42 * (1 - smoothstep(-6 * s, 12 * s, Oval(q - float2(2 * s, 0), float2(44, 11) * s))) * (1 - float3(.29, .15, .13));
                    col = lerp(col, dim * face, in_);
                    col = lerp(col, dim * float3(1, .976, .918), exp(-pow((d + 1.1) / .9, 2)) * .6 * in_);
                }
                return col;
            }

            // What lies over what: colour already times its cover.
            void Over(inout float4 c, float3 ink, float a) { c.rgb = c.rgb * (1 - a) + ink * a; c.a = c.a * (1 - a) + a; }
            void Dim(inout float4 c, float3 ink, float a) { c.rgb *= 1 - a * (1 - ink); }

            float4 Road(float2 p, float px)
            {
                float yc = RoadY(p.x), back = yc - 24, front = yc + 25;
                const float Thick = 9;
                float l = Lit(p.x);
                float4 c = 0;
                // Its shadow on the houses behind.
                Over(c, float3(.02, .024, .1), .55 * (1 - smoothstep(0, 24, back - p.y)) * step(p.y, back));
                // Two sheets, as in the fight: the wood's orange, and the fen's green behind the first giant.
                float cut = _TownWay.w - .42 * (p.y - yc), wood = On(p.x - cut, px * 1.1);
                float3 lit = lerp(float3(.408, .671, .490), float3(.890, .573, .314), wood), dark = lerp(float3(.118, .243, .286), float3(.298, .204, .227), wood);
                float3 col = lerp(dark, lit, l) * (1 + .05 * Wave(p / float2(76, 21)) + .03 * Wave(p / float2(23, 9) + 5));
                col += float3(.09, .07, .03) * l * exp(-pow((p.x - _TownWay.z + 130) / 170, 2));
                // Two steps down into the dark.
                [unroll] for (int i = 0; i < 2; i++)
                {
                    float y0 = front + Thick + i * 12;
                    Over(c, lerp(float3(.043, .043, .15), lerp(float3(.075, .072, .2), float3(.18, .13, .24), l), 1 - .5 * i), On(y0 - p.y, px));
                    Dim(c, float3(.024, .024, .11), On(y0 - p.y, px) * exp(-max(p.y - y0, 0) / 5) * .6);
                }
                // Its own cut side, then its face.
                Over(c, col * float3(.60, .52, .58), On(front - .5 - p.y, px) * On(p.y - front - Thick, px));
                float top = On(back - p.y, px) * On(p.y - front, px);
                Over(c, col, top);
                Dim(c, float3(.04, .04, .125), top * exp(-max(p.x - cut, 0) / 6) * step(cut, p.x) * .5);
                Over(c, col + .16, top * exp(-pow((p.x - cut + 1) / .9, 2)) * .5);
                // Its cut edges catch the light.
                float e = saturate(exp(-pow((p.y - front + 1) / 1.1, 2)) + .7 * exp(-pow((p.y - back - 1) / 1, 2)));
                Over(c, saturate(col * 1.25 + .14), e * (.25 + .5 * l) * top);
                // Far under the picture there is only the dark (the view sinks to the road when they go).
                Over(c, float3(.02, .022, .075), smoothstep(front + 30, front + 60, p.y));
                c.rgb = Burn(saturate(c.rgb / max(c.a, 1e-3)), p) * c.a;
                return c;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float px = max(1e-3, abs(ddx(i.p.x)) + abs(ddy(i.p.x)));
                if (_Part > .5) return saturate(Road(i.p, px));
                return fixed4(saturate(City(i.p, px)), 1);
            }
        ENDCG
        }
    }
    Fallback Off
}
