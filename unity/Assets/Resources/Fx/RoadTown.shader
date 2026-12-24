// The town between two fights (2026-12-24; Game/Fx/RoadTownStage.cs). Two quads: the village (_Part 0) and in front of it the road the three set out
// on (_Part 1), worked out here. The village is cut from flat card (scripts/climb_village.py): one picture with every light on, and one that says of
// every sheet how it looks by night, whether somebody is awake behind it, and how far the great tree must have grown for its light to reach it. So the
// light goes on sheet by sheet with a hard edge, ring by ring of the sky and house by house, and nothing glows. All places are design px, y down.
Shader "Drakepg/RoadTown"
{
    Properties
    {
        _MainTex ("With every light on", 2D) = "black" {}
        _Card ("Of every sheet: its tone by night, who is awake, how far the light must reach", 2D) = "black" {}
        _Part ("0: the village, 1: the road", Float) = 0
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
            float _TownBeat;        // light that runs once out through all of it, 1 to 0

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                float3 w = mul(unity_ObjectToWorld, vertex).xyz;
                o.p = float2(w.x * 100 + 640, 360 - w.y * 100);
                return o;
            }

            // Inside (1) where d is over 0, with an edge as soft as one px of the screen.
            float On(float d, float px) { return saturate(.5 + d / px); }
            float RoadY(float x) { float u = (x - 640) / 640; return 660 - 34 * u * u; }

            // The same as lit() in scripts/climb_village.py.
            float3 Village(float2 at)
            {
                float2 uv = float2(at.x / 1280, 1 - at.y / 720);
                float3 day = tex2D(_MainTex, uv).rgb, card = tex2D(_Card, uv).rgb;
                float grown = saturate(_TownWay.x);
                float m = max(smoothstep(-.025, .025, .10 + grown - card.b), .05 + .16 * grown);
                // The blossom opens: light runs out through all of it once.
                float wave = _TownBeat * exp(-pow((card.b - (1 - _TownBeat) * 1.2) / .09, 2));
                m = saturate(m + .7 * wave);
                // By night: ink, slate, moonlight; and here and there somebody is awake.
                float tone = card.r * 1.9;
                float3 night = lerp(float3(.034, .032, .115), float3(.150, .165, .345), saturate(tone));
                night += (float3(.440, .510, .745) - float3(.150, .165, .345)) * saturate(tone - 1);
                float3 col = night * (1 - m) + day * m * (1 + .10 * grown + .35 * wave);
                float awake = saturate((card.g - .6) / .3) * (1 - m);
                return lerp(col, float3(.93, .66, .34), awake * (.92 + .08 * sin(_TownWay.y * 1.7 + floor(at.x / 40))));
            }

            // What lies over what: colour already times its cover.
            void Over(inout float4 c, float3 ink, float a) { c.rgb = c.rgb * (1 - a) + ink * a; c.a = c.a * (1 - a) + a; }

            float4 Road(float2 p, float px)
            {
                float yc = RoadY(p.x), back = p.y - yc + 24, front = yc + 25 - p.y;
                const float Thick = 9;
                // Two sheets, as in the fight: the wood's orange, and the fen's green behind the first giant.
                float cut = _TownWay.z - .42 * (p.y - yc) - p.x, wood = On(cut, px);
                float3 face = lerp(float3(.424, .667, .494), float3(.863, .553, .306), wood), side = lerp(float3(.247, .478, .408), float3(.612, .353, .271), wood);
                float4 c = 0;
                // From the lowest up: the dark, two steps, the road's cut side, its face; each throws a hard shade on the one under it.
                float in_ = On(back, px);
                Over(c, float3(.043, .043, .118), in_);
                [unroll] for (int i = 1; i >= 0; i--)
                {
                    float d = front + Thick + 13 + i * 12;
                    c.rgb *= 1 - .36 * On(d + 5, 2 * px);
                    Over(c, i ? float3(.137, .102, .231) : float3(.196, .145, .302), On(d, px) * in_);
                }
                c.rgb *= 1 - .40 * On(front + Thick + 6, 2 * px);
                Over(c, side, On(front + Thick, px) * in_);
                float top = On(min(back, front), px);
                Over(c, face, top);
                // Its edges catch the lamp: the far one, the front one, and the wood's sheet where it ends.
                float3 lip = lerp(face, float3(.984, .945, .863), .34);
                Over(c, lip, top * saturate((1 - On(min(back, front) - 1.5, px)) + wood * (1 - On(cut - 1.5, px))));
                return c;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float px = max(1e-3, abs(ddx(i.p.x)) + abs(ddy(i.p.x)));
                if (_Part > .5) return saturate(Road(i.p, px));
                return fixed4(saturate(Village(i.p)), 1);
            }
        ENDCG
        }
    }
    Fallback Off
}
