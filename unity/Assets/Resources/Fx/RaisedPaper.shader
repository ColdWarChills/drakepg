Shader "Drakepg/RaisedPaper"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        // Soft-bone bend (Bend.cginc), set per renderer by World/Bend.cs. Declared so a renderer without a bend draws with
        // these zeros: undeclared, the last bent figure's values leaked into the next sprites drawn and warped them.
        [PerRendererData] _BendXf ("Bend object to figure", Vector) = (0,0,0,0)
        [PerRendererData] _BendJ ("Bend joints", Vector) = (0,0,0,0)
        [PerRendererData] _BendA0 ("Bend legs", Vector) = (1,0,0,1)
        [PerRendererData] _BendA1 ("Bend body", Vector) = (1,0,0,1)
        [PerRendererData] _BendA2 ("Bend head", Vector) = (1,0,0,1)
        [PerRendererData] _BendT01 ("Bend t01", Vector) = (0,0,0,0)
        [PerRendererData] _BendT2 ("Bend t2", Vector) = (0,0,0,0)
        [PerRendererData] _BendWave ("Bend wave", Vector) = (0,0,0,1)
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
            #pragma vertex BendSpriteVert
            #pragma fragment FxFrag
            #pragma target 2.0
            #include "UnitySprites.cginc"
            #include "Bend.cginc"

            v2f BendSpriteVert(appdata_t IN)
            {
                IN.vertex = BendVertex(IN.vertex);
                return SpriteVert(IN);
            }

            float4 _MainTex_TexelSize;
            // Keep the original ink, shading and paper grain. Print the lights in mint
            // and pick up a fine edge inside the moving silhouette, including the limbs.
            fixed4 FxFrag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                fixed4 ink = SampleSpriteTexture(uv);
                float2 d = _MainTex_TexelSize.xy * 3;
                half edge = min(min(tex2D(_MainTex, uv + float2(d.x,0)).a, tex2D(_MainTex, uv - float2(d.x,0)).a),
                                min(tex2D(_MainTex, uv + float2(0,d.y)).a, tex2D(_MainTex, uv - float2(0,d.y)).a));
                half light = dot(ink.rgb, half3(.28,.59,.13));
                half3 jade = lerp(half3(.035,.07,.15), half3(.22,.96,.78), saturate(light * 1.35));
                jade = lerp(jade, half3(1,.99,.78), smoothstep(.62,1,light));
                jade = lerp(jade, half3(.76,1,.84), saturate(ink.a - edge));
                half a = ink.a * IN.color.a;
                return half4(jade * IN.color.rgb * a, a);
            }
        ENDCG
        }
    }

    Fallback "Sprites/Default"
}
