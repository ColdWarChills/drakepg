// The town between two fights (2026-12-24; Game/Fx/RoadTownStage.cs). Two quads: the painted village (_Part 0) and in front of
// it the road the three set out on (_Part 1), worked out here. Two pictures of the village lie
// on each other, one with every light on and its dark twin (scripts/climb_town.py): between them is only light, and it comes
// from the great tree: the more it has grown, the farther it reaches, ring by ring of the sky and house by house. All places
// are design px, y down.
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
            float4 _TownWay;        // how far the tree has grown, 0 to 1; the clock; where the wood's sheet ends on the road (x)
            float _TownBeat;        // light that runs once through the rings of the sky, 1 to 0
            float4 _TownSign;       // what is gold just now: its middle, half its size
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
            float RoadY(float x) { float u = (x - 640) / 640; return 660 - 34 * u * u; }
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

            // The light of the one gold thing, on whatever lies behind it.
            float3 Burn(float3 col, float2 p)
            {
                float d = length(max(abs(p - _TownSign.xy) - _TownSign.zw, 0)) / 44;
                return 1 - (1 - col) * (1 - saturate(.34 * _TownGlow * exp(-d * d)) * float3(1, .75, .37));
            }

            float3 City(float2 at, float px)
            {
                // Right of the trunk the square rises to the tree's long root, or the houses behind would show their feet below it: the floor in front
                // of them is drawn up like a sheet, as far as the house behind the root's end, which stands before it with its whole wall.
                const float Lies = 404, Ends = 1056.6;
                float foot = 391 + 46 * saturate((at.x - 780) / 230), lift = 8 * smoothstep(836, 900, at.x);
                float2 q = float2(at.x, foot + lift + (at.y - Lies) * (48 - lift) / (foot + 48 - Lies));
                q.y = lerp(q.y, at.y, smoothstep(1016, Ends, at.x) * smoothstep(432, 446, at.y));
                float sheet = smoothstep(828, 846, at.x) * On(at.x - Ends, px) * On(Lies - at.y, px) * step(at.y, foot + 48);
                float2 p = lerp(at, q, sheet);
                float3 day = lerp(tex2D(_MainTex, float2(at.x / 1280, 1 - at.y / 720)).rgb, tex2D(_MainTex, float2(q.x / 1280, 1 - q.y / 720)).rgb, sheet);
                float3 card = lerp(tex2D(_Card, float2(at.x / 1280, 1 - at.y / 720)).rgb, tex2D(_Card, float2(q.x / 1280, 1 - q.y / 720)).rgb, sheet);
                float grown = saturate(_TownWay.x), clock = _TownWay.y;

                // The light comes from the tree: over the houses round it, farther with every leaf, its edge wide and soft and not quite even (the
                // grain). Its crown and the square under it are never quite dark.
                float grain = Patch(p * .055) * .6 + Patch(p * .13 + 17) * .4 - .5;
                float rim = min(p.x, 1280 - p.x), off = abs(p.x - 660), front = 391 + 46 * saturate((off - 120) / 230);
                float house = smoothstep(-12, 12, p.y - (128 + .2 * rim + .0004 * rim * rim)) * (1 - smoothstep(-4, 4, p.y - front)) * smoothstep(90, 140, off);
                float far = length((p - float2(740, 400)) / float2(1, .66)), soft = lerp(200, 150, house);
                float m = 1 - smoothstep(-1, 1, (far + grain * 90 * house - (190 + 860 * grown)) / soft);
                float sky = length(p - float2(740, 165));
                m = max(m, (1 - smoothstep(.2, 1.6, sky / 175)) * (.55 + .45 * grown));
                m = max(m, (1 - smoothstep(.45, 1.15, length((p - float2(640, 480)) / float2(560, 130)))) * (.50 + .40 * grown));
                m = max(m, .06 + .20 * grown);
                // The blossom opens: light runs out through all of it once.
                float run = (1 - _TownBeat) * 1150;
                float wave = _TownBeat * exp(-pow((sky - run) / 90, 2));
                m = saturate(m + .7 * wave);

                // Bare card in the night: ink, slate, moonlight; and here and there somebody is awake.
                float t = card.r * 1.9;
                float3 night = float3(.034, .032, .115);
                night += (float3(.150, .165, .345) - night) * saturate(t);
                night += (float3(.440, .510, .745) - float3(.150, .165, .345)) * saturate(t - 1);
                float3 col = night * (1 - m) + day * m * (1 + .10 * grown + .35 * wave);
                float burn = smoothstep(0, .07, Patch(p * .034 + 5.3) - .60) * (1 - m);
                burn *= .9 + .1 * sin(clock * 1.7 + 40 * Patch(p * .1));
                col += (float3(1, .74, .36) * card.g + float3(1, .52, .20) * card.b * .42) * burn;

                // The tree's own light: behind its crown, and on the square under it.
                float g = 1 - saturate(length((p - float2(740, 150)) / float2(500, 250)));
                float s1 = pow(g, 1.5) * (.05 + .62 * grown);
                g = 1 - saturate(length((p - float2(740, 440)) / float2(620, 120)));
                s1 += pow(g, 1.5) * .20 * grown;
                col = 1 - (1 - saturate(col)) * (1 - saturate(s1) * float3(1, .62, .20));

                // The houses right behind the road sink into the dusk, so that what stands on it is read first.
                float up = (RoadY(p.x) - 24 - p.y) / 110;
                col *= 1 - (1 - smoothstep(0, 1, up)) * .33 * (1 - float3(.051, .047, .2));
                // Under the count at the top left.
                col *= 1 - .55 * exp(-pow(p.x / 230, 2) - pow(p.y / 90, 2)) * (1 - float3(.02, .024, .1));

                // That house's shade on the drawn up floor.
                col *= 1 - .4 * sheet * exp(min(at.x - Ends, 0) / 7) * (1 - smoothstep(432, 446, at.y));

                return Burn(saturate(col), at);
            }

            // What lies over what: colour already times its cover.
            void Over(inout float4 c, float3 ink, float a) { c.rgb = c.rgb * (1 - a) + ink * a; c.a = c.a * (1 - a) + a; }
            void Dim(inout float4 c, float3 ink, float a) { c.rgb *= 1 - a * (1 - ink); }

            float4 Road(float2 p, float px)
            {
                float yc = RoadY(p.x), back = yc - 24, front = yc + 25;
                const float Thick = 9;
                float4 c = 0;
                // Its shadow on the houses behind.
                Over(c, float3(.02, .024, .1), .55 * (1 - smoothstep(0, 24, back - p.y)) * step(p.y, back));
                // Two sheets, as in the fight: the wood's orange, and the fen's green behind the first giant.
                float cut = _TownWay.z - .42 * (p.y - yc), wood = On(p.x - cut, px * 1.1);
                float3 col = lerp(float3(.408, .671, .490), float3(.890, .573, .314), wood) * (1 + .05 * Wave(p / float2(76, 21)) + .03 * Wave(p / float2(23, 9) + 5));
                // Two steps down into the dark.
                [unroll] for (int i = 0; i < 2; i++)
                {
                    float y0 = front + Thick + i * 12;
                    Over(c, lerp(float3(.043, .043, .15), float3(.18, .13, .24), 1 - .5 * i), On(y0 - p.y, px));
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
                Over(c, saturate(col * 1.25 + .14), e * .75 * top);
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
