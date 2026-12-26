// A stack of cutouts painted into one live sprite. Keep alpha for the existing damage and death shaders.
Shader "Hidden/Drakepg/MonsterPaper"
{
    Properties { _MainTex ("Print", 2D) = "white" {} }
    SubShader
    {
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 pos : POSITION; float4 tint : COLOR; float2 uv : TEXCOORD0; };
            struct F { float4 pos : SV_POSITION; float4 tint : COLOR; float2 uv : TEXCOORD0; };
            F vert(V a)
            {
                F o;
                o.pos = UnityObjectToClipPos(a.pos);
                o.uv = a.uv;
                o.tint = a.tint;
                return o;
            }
            float4 frag(F i) : SV_Target
            {
                float4 col = i.uv.x < 0 ? i.tint : tex2D(_MainTex, i.uv) * i.tint;
                return float4(col.rgb * col.a, col.a);
            }
            ENDCG
        }
        Pass
        {
            Blend Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment paper
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float pulp(float2 p)
            {
                float3 v = frac(float3(p.xyx) * float3(.1031,.1030,.0973));
                v += dot(v, v.yzx + 33.33);
                return frac((v.x+v.y)*v.z) - .5;
            }
            float4 paper(v2f_img i) : SV_Target
            {
                float2 d = abs(_MainTex_TexelSize.xy) * 2.15;
                float4 c = tex2D(_MainTex, i.uv);
                float4 n = tex2D(_MainTex, i.uv + float2(0,d.y));
                float4 w = tex2D(_MainTex, i.uv - float2(d.x,0));
                float4 s = tex2D(_MainTex, i.uv - float2(0,d.y));
                float4 e = tex2D(_MainTex, i.uv + float2(d.x,0));
                float4 sum = n+w+s+e;
                if (c.a + sum.a < .001) return 0;
                float3 ink = c.a > .035 ? c.rgb / c.a : sum.rgb / max(.001, sum.a);
                // Warm reflected light in the shadows, a sunlit cut edge and the same stock across species.
                float3 grist = float3(.98,.85,.61);
                float value = dot(ink,float3(.26,.62,.12));
                ink = lerp(ink,value.xxx,.09) * float3(.93,.90,.86) + float3(.085,.062,.047);
                float2 p = i.uv*_MainTex_TexelSize.zw;
                float grain = pulp(floor(p*.68))*.093 + pulp(floor(p*float2(.21,.5)))*.060;
                ink += grain * (.44 + .65*value);
                float lip = saturate(1-min(w.a,n.a));
                float under = saturate(1-min(e.a,s.a));
                ink = lerp(ink, float3(.20,.105,.065),under*.6);
                ink = lerp(ink, grist, lip*.82);
                return float4(ink, max(c.a,.24*max(n.a,w.a)));
            }
            ENDCG
        }
        // The climb's cut card (2026-12-22): the jointed figure lies on one even pale border, no grain. Spread (pass 2) and
        // Card (pass 3) each push its outline out by half the border.
        Pass
        {
            Blend Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment spread
            #include "MonsterCard.cginc"
            float4 spread(v2f_img i) : SV_Target { return pushed(_MainTex, i.uv); }
            ENDCG
        }
        Pass
        {
            Blend Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment card
            #include "MonsterCard.cginc"
            float4 card(v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                float a = pushed(_Spread, i.uv);
                // The figure lies on its border: a soft line of shade under it.
                float2 d = _MainTex_TexelSize.xy;
                float over = max(tex2D(_MainTex, i.uv + d * float2(-.6, 2.4)).a, tex2D(_MainTex, i.uv + d * float2(.6, 1.3)).a);
                float3 rim = _Border.rgb * (1 - .30 * over);
                return float4(c.rgb + rim * (1 - c.a), a);
            }
            ENDCG
        }
        // The road's ink (2026-12-25): one flat dark copy of a piece, laid only on what is painted already: the shadow an arm throws on the body
        // under it. Its edge is as hard as the piece's own.
        Pass
        {
            Blend DstAlpha OneMinusSrcAlpha, Zero One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            F vert(V a)
            {
                F o;
                o.pos = UnityObjectToClipPos(a.pos);
                o.uv = a.uv;
                return o;
            }
            float4 frag(F i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a * .40;
                return float4(float3(.10, .06, .16) * a, a);
            }
            ENDCG
        }
        // What is not his yet (RoadShape): all of it in one dark colour, whatever its own colours are; what is painted on it is only guessed.
        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 pos : POSITION; float4 tint : COLOR; float2 uv : TEXCOORD0; };
            struct F { float4 pos : SV_POSITION; float4 tint : COLOR; float2 uv : TEXCOORD0; };
            F vert(V a)
            {
                F o;
                o.pos = UnityObjectToClipPos(a.pos);
                o.uv = a.uv;
                o.tint = a.tint;
                return o;
            }
            float4 frag(F i) : SV_Target
            {
                float4 art = tex2D(_MainTex, i.uv);
                float a = art.a * i.tint.a;
                return float4(i.tint.rgb * (.82 + .45 * dot(art.rgb, float3(.30, .59, .11))) * a, a);
            }
            ENDCG
        }
        // The Mammoth's trunk (PaperMonster.Trunk.cs), and the shadow it throws on what lies under it.
        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex trunkVert
            #pragma fragment frag
            #include "MonsterTrunk.cginc"
            float4 frag(F i) : SV_Target
            {
                float a = covered(i);
                return float4((i.ex.z > .5 ? _TrunkInk.rgb : skinned(i)) * a, a);
            }
            ENDCG
        }
        Pass
        {
            Blend DstAlpha OneMinusSrcAlpha, Zero One
            CGPROGRAM
            #pragma vertex trunkVert
            #pragma fragment frag
            #include "MonsterTrunk.cginc"
            float4 frag(F i) : SV_Target
            {
                float a = covered(i) * .40;
                return float4(float3(.10, .06, .16) * a, a);
            }
            ENDCG
        }
    }
}
