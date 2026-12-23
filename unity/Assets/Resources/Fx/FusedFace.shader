Shader "Drakepg/FusedFace"
{
    // Two masks as one picture (Fx/FusedFace.cs bakes it once a pair): the left half of the first, the right half of the
    // second, a thin gold crack running down between them.
    Properties
    {
        _MainTex ("First", 2D) = "black" {}
        _Other ("Second", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #pragma editor_sync_compilation
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Other;
            // Where each picture lies on its texture, and where on the canvas (offset, size; 0 to 1).
            float4 _First, _Second, _FitFirst, _FitSecond;
            // The canvas in px.
            float4 _Canvas;

            float4 Mask(sampler2D tex, float4 at, float4 fit, float2 p)
            {
                float2 q = (p - fit.xy) / fit.zw;
                float4 c = tex2Dlod(tex, float4(at.xy + saturate(q) * at.zw, 0, 0));
                float2 within = step(0, q) * step(q, 1);
                return float4(c.rgb, c.a * within.x * within.y);
            }

            // How far the crack is from the middle at `t` (0 the top, 1 the bottom): a few straight breaks.
            float Crack(float t)
            {
                const float at[8] = { 0, .18, .3, .47, .6, .78, .9, 1 }, off[8] = { 0, .5, -.6, .55, -.35, .6, -.4, 0 };
                float x = 0;
                for (int i = 0; i < 7; i++)
                    if (t >= at[i]) x = lerp(off[i], off[i + 1], saturate((t - at[i]) / (at[i + 1] - at[i])));
                return x;
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = i.uv;
                float high = _Canvas.y, d = (p.x - .5) * _Canvas.x - Crack(1 - p.y) * high * .0167;
                float4 a = Mask(_MainTex, _First, _FitFirst, p), b = Mask(_Other, _Second, _FitSecond, p);
                float4 c = lerp(a, b, saturate(d * .5 + .5));
                float seam = high * .0085;
                float gold = saturate((seam - abs(d)) * .5 + .5), dark = saturate((seam + high * .006 - abs(d)) * .25 + .5);
                c.rgb = lerp(c.rgb, c.rgb * .4, dark);
                c.rgb = lerp(c.rgb, float3(1, .886, .549), gold);
                // The crack is whole wherever one of the two is behind it.
                c.a = max(c.a, max(a.a, b.a) * gold);
                return c;
            }
            ENDCG
        }
    }
}
