// The same ink, scars and burned edges as the upright paper. The back is unprinted ochre stock.
Shader "Drakepg/BlockStock"
{
    Properties
    {
        _MainTex ("Print", 2D) = "white" {}
        _StockLight ("Room light", Color) = (1,1,1,1)
        _StockOpacity ("Opacity", Range(0,1)) = 1
        _PaperRect ("Rect", Vector) = (0,0,1,1)
        _PaperInfo ("Paper", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off
        ZWrite On
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Paper.cginc"
            sampler2D _MainTex;
            float4 _StockLight;
            float _StockOpacity;
            struct V { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 face : TEXCOORD1; };
            struct O { float4 proj : SV_POSITION; float2 uv : TEXCOORD0; float2 face : TEXCOORD1; };
            O Vert(V v)
            {
                O o;
                o.proj=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.face=v.face;
                return o;
            }
            fixed4 Frag(O o) : SV_Target
            {
                float2 pt=PaperSheet(o.uv);
                float px=clamp(length(fwidth(pt)),.00025,.04);
                float4 print=tex2D(_MainTex,o.uv);
                float4 c=PaperWet(float4(PaperCreased(print.rgb,pt,px),print.a),pt,px);
                c=PaperSnapped(PaperRipped(PaperDamaged(c,pt,px),pt,px),pt,px);
                clip(c.a-.18);
                if(o.face.y<0)
                {
                    float2 p=pt-float2(.5*_PaperInfo.x,.5);
                    float2 d=abs(frac(float2(p.x+p.y,p.x-p.y)*5.5)-.5);
                    float border=1.-smoothstep(.0,.04,abs(max(d.x,d.y)-.412));
                    float stamp=1.-smoothstep(.082,.14,d.x+d.y);
                    c.rgb=lerp(float3(1.,.865,.63),print.rgb,.15);
                    c.rgb=lerp(c.rgb,float3(.60,.24,.055),max(border*.15,stamp*.26));
                }
                float alpha=c.a*_StockOpacity;
                return fixed4(c.rgb*_StockLight.rgb*o.face.x*alpha,alpha);
            }
            ENDCG
        }
    }
}