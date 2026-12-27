// The edge of a hero (Game/Fx/RoadBody.cs, Edge): gold in a menu or when he was made stronger, in a fight in his own colour as his block is pressed. Its own picture
// once more right behind it, the outline pushed out and filled with one flat colour no light changes, a hard edge and no glow; `_Rim` px more of it are dark ink, so that
// the band is one line also before a crowd or a road as light as itself. In a narrow gap of the figure it fades out.
Shader "Drakepg/PaperGold"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _Gold ("One px across and up in the texture, how wide, how much", Vector) = (.001,.001,3,1)
        _Ink ("Edge", Color) = (1,.812,.369,1)
        [PerRendererData] _Rim ("Dark line round it, px", Float) = 0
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
            sampler2D _MainTex;
            float4 _Gold, _Ink;
            float _Rim;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 gx = ddx(i.uv), gy = ddy(i.uv);
                // Under the figure itself there is nothing to see, and far from it nothing at all. That is looked for all round, as far as the band goes: the tip of a feather is next
                // to nothing in the small copies of the picture, and with one look at them its band was cut off straight.
                float any = tex2Dlod(_MainTex, float4(i.uv, 0, 5)).a;
                float2 reach = _Gold.xy * (_Gold.z + _Rim) * .7;
                [unroll] for (int j = 0; j < 8; j++) any += tex2Dlod(_MainTex, float4(i.uv + float2(cos(j * .78539816), sin(j * .78539816)) * reach, 0, 5)).a;
                [branch] if (any <= 0 || tex2Dlod(_MainTex, float4(i.uv, 0, 0)).a > .995) return 0;
                float edge = 0, far = 0, near = 0;
                [unroll] for (int k = 0; k < 16; k++)
                {
                    float t = k * .39269908;
                    float2 d = float2(cos(t), sin(t)) * _Gold.xy;
                    edge = max(edge, max(tex2Dgrad(_MainTex, i.uv + d * _Gold.z, gx, gy).a, tex2Dgrad(_MainTex, i.uv + d * _Gold.z * .5, gx, gy).a));
                    // (A wide band needs one more ring, or it has holes beside whatever is thin: a bowstring, a chain.)
                    [branch] if (_Rim > 0)
                    {
                        edge = max(edge, tex2Dgrad(_MainTex, i.uv + d * _Gold.z * .75, gx, gy).a);
                        far = max(far, tex2Dgrad(_MainTex, i.uv + d * (_Gold.z + _Rim), gx, gy).a);
                    }
                    // How much of the figure is round this place, from the small copies of the picture.
                    near += tex2Dlod(_MainTex, float4(i.uv + d * (_Gold.z + 5), 0, 3.6)).a;
                }
                // Deep in a gap of the figure the edges of both its sides would run together: there it fades out.
                float a = max(edge, far) * (1 - smoothstep(.62, .84, near / 16)) * _Gold.w;
                float3 ink = _Rim > 0 ? lerp(float3(.075, .055, .11), _Ink.rgb, edge) : _Ink.rgb;
                return fixed4(ink * a, a);
            }
        ENDCG
        }
    }
}
