// The shadow a standing card throws on the floor: its own shape laid down away from the light, soft where it is far from
// the feet. The renderer's place only says where it is; the shape is laid out here from _ShadeAt, _ShadeUp and _ShadeOf
// (Game/Fx/MaskClimbPlace.cs). It darkens the floor under it, it paints nothing.
Shader "Drakepg/PaperShade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _ShadeAt ("Feet x, y, how high the picture's pivot is over them, softness", Vector) = (0,0,0,10)
        [PerRendererData] _ShadeUp ("One px up and one px to the right, laid on the floor", Vector) = (0,1,1,0)
        [PerRendererData] _ShadeOf ("Design px a unit across and up, height, strength", Vector) = (100,100,100,.5)
        [PerRendererData] _ShadeBox ("The picture's own box in sprite units: x0, y0, x1, y1", Vector) = (0,0,0,0)
        [PerRendererData] _ShadeUv ("And in its texture", Vector) = (0,0,1,1)
        _ShadeTint ("Colour", Color) = (.30,.20,.30,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend Zero SrcColor

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "PaperLight.cginc"
            sampler2D _MainTex;
            float4 _ShadeAt, _ShadeUp, _ShadeOf, _ShadeTint, _ShadeBox, _ShadeUv;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; float high : TEXCOORD2; float2 step : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                // A margin round the picture, so the softness never ends on the picture's own box.
                float2 box = max(1e-4, _ShadeBox.zw - _ShadeBox.xy), t = (v.vertex.xy - _ShadeBox.xy) / box;
                float2 pad = _ShadeAt.w * 1.5 / max(1, abs(_ShadeOf.xy)) / float2(1, max(.2, length(_ShadeUp.xy)));
                t += (t - .5) * 2 * pad / box;
                float2 px = (_ShadeBox.xy + t * box) * _ShadeOf.xy;
                o.high = _ShadeAt.z + px.y;
                o.at = _ShadeAt.xy + _ShadeUp.zw * px.x + _ShadeUp.xy * o.high;
                o.pos = mul(UNITY_MATRIX_VP, PaperWorld(o.at));
                o.uv = lerp(_ShadeUv.xy, _ShadeUv.zw, t);
                o.step = 0;
                return o;
            }

            float Ink(float2 uv, float2 gx, float2 gy)
            {
                float2 in_ = step(_ShadeUv.xy, uv) * step(uv, _ShadeUv.zw);
                return tex2Dgrad(_MainTex, uv, gx, gy).a * in_.x * in_.y;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // The picture's own steps across the floor.
                float2 dx = ddx(i.uv), dy = ddy(i.uv);
                float perPx = max(1e-4, length(ddx(i.at)));
                float far = saturate(i.high / max(1, _ShadeOf.z));
                float r = lerp(1.2, _ShadeAt.w, far) / perPx;
                // Each look takes the picture's smaller copy that is as coarse as the gap to the next look: no steps to be seen.
                float gap = max(1, r * .55);
                float2 gx = dx * gap, gy = dy * gap;
                float a = Ink(i.uv, gx, gy) * 2;
                [unroll] for (int k = 0; k < 16; k++)
                {
                    float t = k * 2.39996, q = r * sqrt((k + .7) / 16.0);
                    a += Ink(i.uv + (dx * cos(t) + dy * sin(t)) * q, gx, gy);
                }
                a /= 18;
                // Gone where no light comes from the middle anyway, and thinner toward the far end; a hard one (the road's) is one flat tone.
                a *= _ShadeOf.w * (1 - .45 * far * saturate((_ShadeAt.w - 3) / 5)) * saturate(PaperFall(i.at) * 2.4);
                return fixed4(lerp(1, _ShadeTint.rgb, a), 1);
            }
        ENDCG
        }
    }
}
