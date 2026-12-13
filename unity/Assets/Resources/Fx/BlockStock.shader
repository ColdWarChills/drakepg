// The same ink, scars and burned edges as the upright paper (PaperSprite: its soft alpha). The back
// is unprinted ochre stock. Drawn back to front flap by flap (PaperImpactMesh sorts them) with the depth buffer kept for
// where that order is wrong; only fully clear pixels are dropped, so the picture's outline is as soft as the upright
// one's (no holes, no stair steps), and a crease that has become an outline (its flap folded back over) is softened over
// one screen pixel (UV2: each corner's distance to up to four creases, UV3: how much each of them is an outline).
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
            struct V { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 face : TEXCOORD1; float4 edge : TEXCOORD2; float4 rim : TEXCOORD3; };
            struct O { float4 proj : SV_POSITION; float2 uv : TEXCOORD0; float2 face : TEXCOORD1; float4 edge : TEXCOORD2; nointerpolation float4 rim : TEXCOORD3; };
            O Vert(V v)
            {
                O o;
                o.proj=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.face=v.face;
                o.edge=v.edge;
                o.rim=v.rim;
                return o;
            }
            // 0 on the crease, 1 a screen pixel in from it.
            float Rim(float d, float w)
            {
                float f = fwidth(d);
                return lerp(1, saturate(d / max(f, 1e-6)), w);
            }
            fixed4 Frag(O o) : SV_Target
            {
                float2 pt=PaperSheet(o.uv);
                float px=clamp(length(fwidth(pt)),.00025,.04);
                float4 print=tex2D(_MainTex,o.uv);
                float4 c=PaperWet(float4(PaperCreased(print.rgb,pt,px),print.a),pt,px);
                c=PaperSnapped(PaperRipped(PaperDamaged(c,pt,px),pt,px),pt,px);
                if(o.face.y<0)
                {
                    float2 p=pt-float2(.5*_PaperInfo.x,.5);
                    float2 d=abs(frac(float2(p.x+p.y,p.x-p.y)*5.5)-.5);
                    float border=1.-smoothstep(.0,.04,abs(max(d.x,d.y)-.412));
                    float stamp=1.-smoothstep(.082,.14,d.x+d.y);
                    c.rgb=lerp(float3(1.,.865,.63),print.rgb,.15);
                    c.rgb=lerp(c.rgb,float3(.60,.24,.055),max(border*.15,stamp*.26));
                }
                float rim=Rim(o.edge.x,o.rim.x)*Rim(o.edge.y,o.rim.y)*Rim(o.edge.z,o.rim.z)*Rim(o.edge.w,o.rim.w);
                float alpha=c.a*_StockOpacity*rim;
                clip(alpha-.004);
                float3 rgb=c.rgb*_StockLight.rgb*o.face.x;
                return fixed4(rgb*alpha,alpha);
            }
            ENDCG
        }
    }
}
