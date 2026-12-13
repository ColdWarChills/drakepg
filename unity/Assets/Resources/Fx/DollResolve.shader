// The paper hero's picture: premultiplied in, straight alpha out; a clear pixel takes its neighbours' colour, so no dark
// fringe shows when the picture is filtered (World/DollPaint.cs).
Shader "Hidden/Drakepg/DollResolve" {
Properties { _MainTex ("t", 2D) = "white" {} }
SubShader { Pass { ZTest Always ZWrite Off Cull Off Blend Off
CGPROGRAM
#pragma vertex v
#pragma fragment f
#include "UnityCG.cginc"
sampler2D _MainTex; float4 _MainTex_TexelSize;
struct a2v { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
v2f v(a2v i) { v2f o; o.pos = UnityObjectToClipPos(i.vertex); o.uv = i.uv; return o; }
float4 f(v2f i) : SV_Target {
  float4 c = tex2D(_MainTex, i.uv);
  if (c.a > 0.02) return float4(c.rgb / c.a, c.a);
  float4 s = c;
  [unroll] for (int y = -2; y <= 2; y++) [unroll] for (int x = -2; x <= 2; x++)
    s += tex2D(_MainTex, i.uv + float2(x, y) * 2 * _MainTex_TexelSize.xy);
  return s.a > 0.0001 ? float4(s.rgb / s.a, c.a) : float4(0, 0, 0, 0);
}
ENDCG } } }
