// Pushing a figure's outline out evenly, for the pale border of its card (MonsterPaper.shader, passes 2 and 3).
#include "UnityCG.cginc"
sampler2D _MainTex, _Spread;
float4 _MainTex_TexelSize;
float _Grow;                    // the border's width in texels
float4 _Border;
float pushed(sampler2D from, float2 uv)
{
    float2 r = _MainTex_TexelSize.xy * _Grow * .5;
    float a = tex2D(from, uv).a;
    [unroll] for (int k = 0; k < 14; k++)
    {
        float t = k * 6.2831853 / 14;
        a = max(a, tex2D(from, uv + float2(cos(t), sin(t)) * r).a);
    }
    return a;
}
