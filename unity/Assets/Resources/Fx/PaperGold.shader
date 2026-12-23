// The gold edge of a mask that was made stronger (Game/Fx/RoadBody.cs, Edge): its own picture once more right behind it, the
// outline pushed out and filled with one flat gold no light changes, and a soft glow round that. In a narrow gap of the figure it
// fades out.
Shader "Drakepg/PaperGold"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _Gold ("One px across and up in the texture, how wide, how much", Vector) = (.001,.001,3,1)
        _Ink ("Edge", Color) = (1,.812,.369,1)
        _Glow ("Glow", Color) = (1,.69,.165,.55)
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
            float4 _Gold, _Ink, _Glow;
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
                // Under the figure itself there is nothing to see, and far from it nothing at all.
                [branch] if (tex2Dlod(_MainTex, float4(i.uv, 0, 5.4)).a < .002 || tex2Dlod(_MainTex, float4(i.uv, 0, 0)).a > .995) return 0;
                float wide = _Gold.z, edge = 0, near = 0;
                [unroll] for (int k = 0; k < 16; k++)
                {
                    float t = k * .39269908;
                    float2 d = float2(cos(t), sin(t)) * _Gold.xy;
                    edge = max(edge, max(tex2Dgrad(_MainTex, i.uv + d * wide, gx, gy).a, tex2Dgrad(_MainTex, i.uv + d * wide * .5, gx, gy).a));
                    // How much of the figure is round this place, from the small copies of the picture: soft by itself.
                    near += tex2Dlod(_MainTex, float4(i.uv + d * (wide + 5), 0, 3.6)).a;
                }
                near /= 16;
                // Deep in a gap of the figure the edges of both its sides would run together: there it fades out.
                float open = 1 - smoothstep(.62, .84, near);
                float glow = saturate(near * 1.9);
                float haze = glow * glow * (3 - 2 * glow) * _Glow.a * open * _Gold.w, solid = edge * open * _Gold.w;
                float alpha = solid + haze * (1 - solid);
                return fixed4(_Ink.rgb * solid + _Glow.rgb * haze * (1 - solid), alpha);
            }
        ENDCG
        }
    }
}
