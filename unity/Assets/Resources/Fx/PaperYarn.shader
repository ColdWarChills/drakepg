// The llama's wool (Game/Fx/RoadFxLlama.cs): the thread that runs from hat to hat, and the long knitted scarf. The mesh is made of strips. uv.x runs along one, in px of the stage; uv.y across it
// (-1 its upper edge, +1 its lower one); uv.z says how much of the colour of whoever pulls at it is in it (0 to 1; the scarf's is that and 2 more); uv.w is half its width, px. The vertex colour is that
// colour, its alpha how much there is of all of it. Everything is worked out here, nothing is a picture: a dark line along both edges as round everybody on the road, two strands wound round
// each other, blue and white, the lower half in the shade. Every edge is soft by fwidth, so no steps at any size.
Shader "Drakepg/PaperYarn"
{
    Properties
    {
        _Blue ("Blue", Color) = (0.227,0.361,1,1)
        _BlueLow ("Blue in the shade", Color) = (0.141,0.251,0.769,1)
        _White ("White", Color) = (1,0.973,0.918,1)
        _WhiteLow ("White in the shade", Color) = (0.827,0.796,0.863,1)
        _Ink ("Line", Color) = (0.102,0.075,0.133,1)
        _Line ("How wide the line is, px", Float) = 2.4
        _Pitch ("A blue and a white strand, px", Float) = 17
        _Skew ("How far they lean", Float) = 0.42
        _Band ("A blue and a white band of the scarf, px", Float) = 30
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
            #pragma target 3.0
            #include "UnityCG.cginc"

            fixed4 _Blue, _BlueLow, _White, _WhiteLow, _Ink;
            float _Line, _Pitch, _Skew, _Band;

            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float4 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            // 1 in one half of every turn, 0 in the other, soft where they meet.
            float Halves(float t, float soft)
            {
                float st = abs(frac(t) - 0.5) * 2;
                return saturate((st - 0.5) / max(soft * 2, 1e-4) + 0.5);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float s = i.uv.y, wide = max(i.uv.w, 1), aa = max(fwidth(s), 1e-4);
                float cov = saturate((1 - abs(s)) / aa + 0.5);
                float edge = 1 - min(0.6, _Line / wide);
                float ink = saturate((abs(s) - edge) / aa + 0.5);
                float low = saturate((s - 0.12) / aa + 0.5);
                float knit = step(1.5, i.uv.z), pulled = saturate(i.uv.z - 2 * knit);

                // The thread: two strands that lean against each other.
                float t = i.uv.x / _Pitch + s * _Skew, soft = fwidth(t);
                float white = Halves(t, soft);
                // The scarf: bands across it, and in each of them stitches like small arrows.
                float b = i.uv.x / _Band, bs = fwidth(b);
                float bands = Halves(b + 0.25, bs);
                float v = i.uv.x / (_Band / 3) - abs(s) * 0.42, vs = fwidth(v);
                float stitch = (1 - Halves(v, vs)) * saturate((0.52 - abs(s)) / aa + 0.5) * saturate(1.6 - vs * 2);

                white = lerp(white, bands, knit);
                fixed3 rgb = lerp(lerp(_Blue.rgb, _BlueLow.rgb, low), lerp(_White.rgb, _WhiteLow.rgb, low), white);
                rgb = lerp(rgb, lerp(_BlueLow.rgb * 0.62, _WhiteLow.rgb * 0.9, white), stitch * knit * 0.85);
                // Drawn tight: one colour, with a light heart.
                float core = saturate((0.30 - abs(s + 0.1)) / aa + 0.5);
                rgb = lerp(rgb, lerp(i.color.rgb, fixed3(1, 1, 1), core * 0.8), pulled);
                rgb = lerp(rgb, _Ink.rgb, ink);
                float a = cov * i.color.a;
                return fixed4(rgb * a, a);
            }
        ENDCG
        }
    }
}
