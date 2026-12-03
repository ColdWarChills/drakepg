// The paper hero's pieces drawn into its picture (World/DollPaint.cs): premultiplied, over what is there. _Tint paints a
// piece in one colour (rgb, by a): the copies of a Sigil's glow round the weapon.
Shader "Hidden/Drakepg/DollPiece" {
Properties { _MainTex ("t", 2D) = "white" {} _Alpha ("a", Float) = 1 _Tint ("tint", Color) = (0,0,0,0) }
SubShader { Pass { ZTest Always ZWrite Off Cull Off Blend One OneMinusSrcAlpha
CGPROGRAM
#pragma vertex v
#pragma fragment f
#include "UnityCG.cginc"
sampler2D _MainTex; float _Alpha; float4 _Tint;
struct a2v { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
v2f v(a2v i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv; return o; }
float4 f(v2f i) : SV_Target { float4 c = tex2D(_MainTex, i.uv); c.rgb = lerp(c.rgb, _Tint.rgb, _Tint.a); c.a *= _Alpha; c.rgb *= c.a; return c; }
ENDCG } } }
