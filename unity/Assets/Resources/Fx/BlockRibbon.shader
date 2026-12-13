// A cut-paper ribbon for the block fight (Game/Fx/BlockHits.cs): a sword's arc, a bolt's or a knife's trail. The mesh is a
// strip: uv.x runs along it (0 tail, 1 head), uv.y across it (-1 inner edge, +1 outer edge). Flat tones only: the fill
// (_ColorA), a band inside it (_ColorB, between _CoreLo and _CoreHi) and a pale rim on the outer edge (_ColorC, the
// last _Rim of the width; both edges when _Sym is 1). Every edge is soft by fwidth, so no stair-steps at any size.
Shader "Drakepg/BlockRibbon"
{
    Properties
    {
        _ColorA ("Fill", Color) = (1,0.8,0.3,1)
        _ColorB ("Band", Color) = (1,1,1,1)
        _ColorC ("Rim", Color) = (1,0.97,0.9,1)
        _CoreLo ("Band from", Float) = -0.7
        _CoreHi ("Band to", Float) = -0.1
        _Rim ("Rim width", Float) = 0.28
        _Sym ("Rim on both edges", Float) = 0
        _Alpha ("Alpha", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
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
            #include "UnityCG.cginc"

            fixed4 _ColorA, _ColorB, _ColorC;
            float _CoreLo, _CoreHi, _Rim, _Sym, _Alpha;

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
                float s = i.uv.y;
                float aa = max(fwidth(s), 1e-4);
                // inside the strip
                float cov = saturate((1 - abs(s)) / aa + 0.5);
                float r = _Sym > 0.5 ? abs(s) : s;
                float rim = saturate((r - (1 - _Rim)) / aa + 0.5);
                float band = saturate((s - _CoreLo) / aa + 0.5) * saturate((_CoreHi - s) / aa + 0.5);
                fixed3 rgb = lerp(_ColorA.rgb, _ColorB.rgb, band);
                rgb = lerp(rgb, _ColorC.rgb, rim);
                float a = cov * _Alpha;
                return fixed4(rgb * a, a);
            }
        ENDCG
        }
    }
}
