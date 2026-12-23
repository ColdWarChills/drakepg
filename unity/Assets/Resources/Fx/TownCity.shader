// The city under the tower (Fx/MaskClimbRoomTown.cs). Two pictures of it lie on each other: one with every light on, and one
// of the same city as bare card (red: how light its card is, green: where a window is, blue: that window's glow). Between them
// is only light: a place that is lit lights the small houses round it, patch by patch; the square and the tower glow by
// themselves; and here and there a window burns in the dark part, more of them with every place lit. The whole turns a little
// about the row of masks as he looks round, the far part against the near one.
Shader "Drakepg/TownCity"
{
    Properties
    {
        [PerRendererData] _MainTex ("With every light on", 2D) = "black" {}
        _Card ("Its card, its windows and their glow", 2D) = "black" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One Zero

        Pass
        {
        CGPROGRAM
            #pragma vertex CityVert
            #pragma fragment CityFrag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #define PLACES 17
            sampler2D _MainTex, _Card;
            // A place: the middle of its court (design px on the painting), how far its light reaches now, how lit it is.
            float4 _TownPlace[PLACES];
            // Its court: half its width, how far it is out of the dark, the pointer on it, a flash.
            float4 _TownCourt[PLACES];
            // The share of places lit; the clock; how far the city has come up; the light on the tower's gate.
            float4 _TownAll;
            // The look round: how far across and down, its zoom, and the depth (y) it turns about.
            float4 _TownEye;
            // The next light's ring: 1 warm (he can pay for it), 0 pale.
            float _TownWarm;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };

            v2f CityVert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                float3 w = mul(unity_ObjectToWorld, vertex).xyz;
                o.at = float2(w.x * 100 + 640, 360 - w.y * 100);
                return o;
            }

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

            fixed4 CityFrag(v2f i) : SV_Target
            {
                float2 about = float2(640, _TownEye.w);
                float2 p = about + (i.at - _TownEye.xy * clamp((i.at.y - _TownEye.w) / 414, -1, .6) - about) / _TownEye.z;
                float2 uv = float2(p.x / 1280, 1 - p.y / 720);
                float3 day = tex2D(_MainTex, uv).rgb, card = tex2D(_Card, uv).rgb;
                float all = _TownAll.x, clock = _TownAll.y;

                float grain = Patch(p * .045) * .65 + Patch(p * .11 + 17) * .35 - .5;
                float dark = 1, dim = 1, ring = 0, court = 0;
                [unroll] for (int k = 0; k < PLACES; k++)
                {
                    float2 d = p - _TownPlace[k].xy;
                    float far = length(d * float2(1, 1.45) + float2(0, 14)) / max(1, _TownPlace[k].z) + grain * .42;
                    dark *= 1 - .97 * _TownPlace[k].w * smoothstep(1, .22, far);
                    // Its own round of card: dark while nobody knows it, a ring of light round the next one.
                    float2 o = d / float2(_TownCourt[k].x, _TownCourt[k].x * .44);
                    float r = length(o);
                    float on = smoothstep(1.06, .98, r);
                    dim -= on * (1 - _TownCourt[k].y) * .62;
                    court += on * _TownCourt[k].w;
                    ring += _TownCourt[k].z * (smoothstep(.80, .97, r) * smoothstep(1.30, 1.0, r));
                }
                float m = 1 - dark;
                float square = length((p - float2(628, 415)) * float2(1, 2)) / 290 + grain * .10;
                m = max(m, smoothstep(1.55, .90, square) * (.74 + .26 * all));
                float tower = length(p - float2(638, 120)) / 170;
                m = max(m, smoothstep(1.6, .2, tower) * (.36 + .64 * all));
                m = saturate(max(m, .06 + .26 * all)) * _TownAll.z;

                // Bare card in the night: ink, slate, moonlight.
                float t = card.r * .94 * dim * 2;
                float3 night = float3(.030, .028, .105);
                night += (float3(.150, .165, .345) - night) * saturate(t);
                night += (float3(.440, .510, .745) - float3(.150, .165, .345)) * saturate(t - 1);
                float3 c = night * (1 - m) + day * m * (1 + .16 * all);

                float burn = smoothstep(0, .07, Patch(p * .034 + 5.3) - lerp(.76, .46, all)) * (1 - m) * _TownAll.z;
                burn *= .9 + .1 * sin(clock * 1.7 + 40 * Patch(p * .1));
                c += (float3(1, .74, .36) * card.g + float3(1, .52, .20) * card.b * .42) * burn;

                c += lerp(float3(.72, .80, 1), float3(1, .80, .46), _TownWarm) * ring * .5 + float3(1, .82, .52) * court * .35;
                // The gate, when the pointer is on it.
                float gate = length((p - float2(637, 184)) / float2(20, 27));
                c += float3(1, .78, .42) * smoothstep(1.9, .4, gate) * _TownAll.w * .55;
                return fixed4(saturate(c), 1);
            }
        ENDCG
        }
    }
    Fallback "Sprites/Default"
}
