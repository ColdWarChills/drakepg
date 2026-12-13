// A monster's own picture, cut (Game/Fx/BlockKill.cs): mode 0 keeps the side of a line (_Line: a point xy and its normal
// zw, in the sprite's object space) with a slightly ragged edge, mode 1 keeps a torn box (_Box: middle xy, half size zw)
// with a ragged edge all round: a scrap of the picture. Where the cut runs through the picture it shows the paper's pale
// edge (_RimColor, _RimWidth wide), like cut or torn paper. `_Back` 1 draws the scrap's plain back instead (a fluttering
// piece turned over). Soft edges by fwidth; premultiplied output.
Shader "Drakepg/BlockCut"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _Mode ("Mode", Float) = 0
        [PerRendererData] _Line ("Line", Vector) = (0,0,0,1)
        [PerRendererData] _Box ("Box", Vector) = (0,0,1,1)
        [PerRendererData] _Jag ("Ragged", Float) = 0.02
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _RimWidth ("Rim width", Float) = 0.03
        [PerRendererData] _RimColor ("Rim", Color) = (0.97,0.94,0.86,1)
        [PerRendererData] _Back ("Back", Float) = 0
        [PerRendererData] _BackColor ("Back colour", Color) = (0.9,0.86,0.76,1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnitySprites.cginc"

            float _Mode, _Jag, _Seed, _RimWidth, _Back;
            float4 _Line, _Box;
            fixed4 _RimColor, _BackColor;

            struct v2o
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 obj : TEXCOORD1;
            };

            v2o vert(appdata_t IN)
            {
                v2o o;
                o.pos = UnityObjectToClipPos(IN.vertex);
                o.uv = IN.texcoord;
                o.color = IN.color * _Color * _RendererColor;
                o.obj = IN.vertex.xy;
                return o;
            }

            float hash(float n) { return frac(sin(n * 12.9898 + _Seed * 78.233) * 43758.5453); }

            // A ragged line: straight between points hashed every `step` along it.
            float ragged(float along, float step)
            {
                float k = along / step, f = frac(k), i = floor(k);
                return lerp(hash(i), hash(i + 1), f) - 0.5;
            }

            fixed4 frag(v2o IN) : SV_Target
            {
                float s;
                if (_Mode < 0.5)
                {
                    float2 n = normalize(_Line.zw), p = IN.obj - _Line.xy;
                    s = dot(p, n) + _Jag * ragged(dot(p, float2(-n.y, n.x)), _Jag * 3);
                }
                else
                {
                    float2 q = abs(IN.obj - _Box.xy) - _Box.zw;
                    float along = (IN.obj.x - _Box.x) * 1.7 + (IN.obj.y - _Box.y) * 2.3;
                    s = -max(q.x, q.y) + _Jag * ragged(along, _Jag * 2.5);
                }
                float aa = max(fwidth(s), 1e-5);
                float keep = saturate(s / aa + 0.5);
                float rim = saturate((_RimWidth - s) / aa + 0.5);
                fixed4 tex = SampleSpriteTexture(IN.uv);
                fixed3 rgb = tex.rgb * IN.color.rgb;
                rgb = lerp(rgb, _RimColor.rgb * lerp(1, IN.color.rgb, 0.4), rim);
                rgb = lerp(rgb, _BackColor.rgb * lerp(1, IN.color.rgb, 0.5), _Back);
                float a = tex.a * keep * IN.color.a;
                return fixed4(rgb * a, a);
            }
        ENDCG
        }
    }
}
