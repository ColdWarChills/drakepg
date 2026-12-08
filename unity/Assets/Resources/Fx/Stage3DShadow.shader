// The paper theatre test's cast shadow (World/Stage3DShadow.cs): a figure's picture laid flat on the ground plane
// (world y = _Stage3DGround) along the light (_Stage3DLight, the way it travels), so it follows the figure's real shape
// and motion: a turn narrows it, a tilt back stretches it, a jump lifts it off the feet. Soft by height: each point's
// height above the ground widens the blur and fades it, the feet stay crisp but never hard (a pixel of blur at least,
// from fwidth). One stencil value per figure: its twins (body, weapon) draw each pixel once. Bends with the soft bones
// (Bend.cginc) like the picture it copies. Unlit, no LightMode tag (the 2D renderer draws it as SRPDefaultUnlit).
Shader "Drakepg/Stage3DShadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _ShadowColor ("Shadow", Color) = (0.06, 0.05, 0.09, 0.75)
        _StencilRef ("Stencil", Float) = 1
        [PerRendererData] _UvPerUnit ("UV per world unit", Float) = 0.1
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Stencil
        {
            Ref [_StencilRef]
            Comp NotEqual
            Pass Replace
        }

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Bend.cginc"

            sampler2D _MainTex;
            float4 _ShadowColor;
            float _UvPerUnit;
            float _Stage3DGround;
            float4 _Stage3DLight;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float h : TEXCOORD1; float a : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                float4 p = BendVertex(v.vertex);
                float3 w = mul(unity_ObjectToWorld, p).xyz;
                float h = max(0, w.y - _Stage3DGround);
                float3 l = normalize(_Stage3DLight.xyz);
                // Along the light down to the ground.
                w += l * (h / max(0.05, -l.y));
                w.y = _Stage3DGround;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.uv = v.uv;
                o.h = h;
                o.a = v.color.a;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Blur radius: about 3 design px at the feet, growing with height (world units: 1 = 100 design px).
                float r = (0.02 + i.h * 0.03) * _UvPerUnit;
                float2 px = fwidth(i.uv);
                r = max(r, max(px.x, px.y) * 1.5);
                static const float2 taps[12] = {
                    float2(-0.326, -0.406), float2(-0.840, -0.074), float2(-0.696, 0.457), float2(-0.203, 0.621),
                    float2(0.962, -0.195), float2(0.473, -0.480), float2(0.519, 0.767), float2(0.185, -0.893),
                    float2(0.507, 0.064), float2(0.896, 0.412), float2(-0.322, -0.933), float2(-0.792, -0.598) };
                float a = tex2D(_MainTex, i.uv).a;
                [unroll] for (int k = 0; k < 12; k++) a += tex2D(_MainTex, i.uv + taps[k] * r).a;
                a /= 13;
                // Fainter the higher the point casting it (a jump's shadow pales).
                a *= _ShadowColor.a * lerp(1, 0.7, saturate(i.h / 3.0)) * i.a;
                clip(a - 0.003);
                return fixed4(_ShadowColor.rgb, a);
            }
        ENDCG
        }
    }
}
