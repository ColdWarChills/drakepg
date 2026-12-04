// War Cry's shout (Fx/FxStatusLooks.cs): red paper blades bursting out of the fighter's mouth toward its foe, in beats.
// Drawn on a plain quad `_Size` design px big, its left middle at the mouth, x running toward the foe. Every 2 s: five long
// blades fan out of the mouth (0.15 s), hold there fluttering a little each paper beat (`_Beat`), then fly off forward,
// thinning and fading, and are gone until the next shout. Each blade is two reds (a fold along it), widening away from
// the mouth to a swallowtail end; thin pale streaks fly between them. `_T` the look's own clock (seconds), `_Seed` so two
// shouts don't look alike. Premultiplied output.
Shader "Drakepg/StatusShout"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _Size ("Size px", Vector) = (300,300,0,0)
        [PerRendererData] _T ("Clock", Float) = 0
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _Beat ("Paper beat", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment ShoutFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"

            float4 _Size;
            float _T;
            float _Seed;
            float _Beat;

            float Hash1(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            fixed4 ShoutFrag(v2f IN) : SV_Target
            {
                float L = _Size.x;
                float2 p = float2(IN.texcoord.x * L, (IN.texcoord.y - 0.5) * _Size.y);
                const float cycle = 2.0;
                float shout = floor(_T / cycle) + _Seed * 13.0;
                float ph = _T - floor(_T / cycle) * cycle;
                // How far the blades reach when out (px), and their back and front ends now.
                float full = L * 0.6;
                float back = full * 0.03, front = full, thin = 1, fade = 1;
                if (ph < 0.15)
                {
                    float e = 1 - pow(1 - ph / 0.15, 3);
                    front = max(back + 1, full * e);
                }
                else if (ph < 0.6) front = full * (1 + 0.06 * (ph - 0.15) / 0.45);
                else if (ph < 1.1)
                {
                    float u = (ph - 0.6) / 0.5;
                    front = full * 1.06 + (L - full * 1.06) * pow(u, 1.2);
                    back = full * 0.03 + full * 0.95 * pow(u, 0.9);
                    thin = 1 - u;
                    fade = 1 - smoothstep(0.8, 1.0, u);
                }
                else return 0;

                float r = length(p);
                float phi = atan2(p.y, p.x);
                float len = max(1, front - back);
                float s = (r - back) / len;
                float3 c = 0;
                float a = 0;

                // Pale streaks between the blades, from a third of the way out, flying with them.
                if (ph > 0.06)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        float ang = radians(-21 + j * 14.5 + (Hash1(shout * 3.1 + j) - 0.5) * 6);
                        float s0 = 0.4 + 0.12 * Hash1(shout * 5.7 + j * 2.3);
                        float t = (s - s0) / 0.26;
                        if (t <= 0 || t >= 1) continue;
                        float hw = 1.0 * sin(t * 3.14159) * thin;
                        float off = abs(r * sin(phi - ang));
                        float k = saturate(hw - off + 0.5);
                        a = max(a, k);
                        c = float3(0.96, 0.91, 0.76);
                    }
                }

                if (s > 0 && s < 1.02)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        // Each shout fans the blades a little differently; each paper beat they flutter a notch.
                        float base = -28 + i * 14.2 + (Hash1(shout * 1.7 + i * 3.3) - 0.5) * 6;
                        base += (Hash1(_Beat * 5.1 + i * 1.3) - 0.5) * 3;
                        // The outer blades curve away a little toward their ends.
                        float bend = sign(base) * 8 * s * s;
                        float ang = radians(base + bend);
                        float perp = r * sin(phi - ang);
                        float wide = full * 0.09 * (0.8 + 0.4 * Hash1(shout * 2.9 + i * 7.1)) * thin;
                        float hw = wide * pow(saturate(s), 0.65);
                        float side = abs(perp) / max(hw, 1e-3);
                        if (side > 1.2) continue;
                        // A swallowtail end: cut back deepest along the blade's middle.
                        float notch = 0.16;
                        float endIn = (1 - notch * (1 - saturate(side)) - s) * len;
                        float k = saturate(min(hw - abs(perp), endIn) + 0.5) * step(0, s);
                        if (k <= 0) continue;
                        float3 bc = perp > 0 ? float3(0.86, 0.15, 0.13) : float3(0.66, 0.07, 0.09);
                        c = lerp(c, bc, k);
                        a = max(a, k);
                    }
                }

                a *= fade * IN.color.a;
                return fixed4(c * a, a);
            }
        ENDCG
        }
    }

    Fallback Off
}
