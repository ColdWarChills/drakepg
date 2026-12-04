// A status shown as cut paper round a fighter's own outline (Fx/FxStatusLooks.cs), drawn just behind its body picture
// with the same sprite. Mode 0: a sticker edge, the outline grown by `_Width` px in `_FillColor` with a pale rim (War
// Cry). Mode 1: flames, paper layers (red, orange, yellow, each with a pale edge) rising off every top edge of the
// outline, up to `_Reach` px, tongues re-cut every beat (Burn). The quad is grown `_Grow` times about the pivot so
// there is room round the picture; samples outside the sprite's own rect are empty. Premultiplied output.
// Bend.cginc and its properties as in FxSprite.shader, so the outline bends with the body.
Shader "Drakepg/StatusOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _BendXf ("Bend object to figure", Vector) = (0,0,0,0)
        [PerRendererData] _BendJ ("Bend joints", Vector) = (0,0,0,0)
        [PerRendererData] _BendA0 ("Bend legs", Vector) = (1,0,0,1)
        [PerRendererData] _BendA1 ("Bend body", Vector) = (1,0,0,1)
        [PerRendererData] _BendA2 ("Bend head", Vector) = (1,0,0,1)
        [PerRendererData] _BendT01 ("Bend t01", Vector) = (0,0,0,0)
        [PerRendererData] _BendT2 ("Bend t2", Vector) = (0,0,0,0)
        [PerRendererData] _BendWave ("Bend wave", Vector) = (0,0,0,1)
        [PerRendererData] _UvRect ("Sprite rect in uv", Vector) = (0,0,1,1)
        [PerRendererData] _PivotUv ("Pivot in uv", Vector) = (0.5,0,0,0)
        [PerRendererData] _Px ("One design px in uv", Vector) = (0.004,0.004,0,0)
        [PerRendererData] _Grow ("Quad grown by", Float) = 1.2
        [PerRendererData] _Mode ("0 edge, 1 flames", Float) = 0
        [PerRendererData] _Width ("Edge width px", Float) = 8
        [PerRendererData] _Reach ("Flame reach px", Float) = 40
        [PerRendererData] _Beat ("Beat", Float) = 0
        [PerRendererData] _FillColor ("Fill", Color) = (1,0.5,0.2,1)
        [PerRendererData] _RimColor ("Rim", Color) = (1,0.95,0.86,1)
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
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"
            #include "Bend.cginc"

            float4 _UvRect;
            float4 _PivotUv;
            float4 _Px;
            float _Grow;
            float _Mode;
            float _Width;
            float _Reach;
            float _Beat;
            fixed4 _FillColor;
            fixed4 _RimColor;

            v2f OutlineVert(appdata_t IN)
            {
                // Grown first, then bent: a texel lands where the body's own copy of it does.
                IN.vertex.xy *= _Grow;
                IN.vertex = BendVertex(IN.vertex);
                return SpriteVert(IN);
            }

            float A(float2 uv)
            {
                if (uv.x < _UvRect.x || uv.y < _UvRect.y || uv.x > _UvRect.z || uv.y > _UvRect.w) return 0;
                return tex2Dlod(_MainTex, float4(uv, 0, 0)).a;
            }

            float Hash(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            // How far flames reach above x (design px): pointed tongues, one per cell, each its own height, re-cut per beat.
            float Tongues(float x, float seed, float cell)
            {
                float u = x / cell + Hash(seed) * 7.0;
                float i = floor(u);
                float f = frac(u);
                // A fat tongue with a point: steep near the tip, broad at the root.
                float tri = 1 - abs(f * 2 - 1);
                float h = lerp(0.45, 1.0, Hash(i * 1.37 + seed * 3.1));
                return pow(tri, 0.7) * h;
            }

            fixed4 OutlineFrag(v2f IN) : SV_Target
            {
                float2 uv = _PivotUv.xy + (IN.texcoord - _PivotUv.xy) * _Grow;
                float2 px = _Px.xy;
                float3 rim = _RimColor.rgb;
                float a = 0;
                float3 c = rim;

                if (_Mode < 0.5)
                {
                    // A sticker edge: the body grown by _Width px, a pale rim on its outer 2 px.
                    float rimPx = 2.2;
                    float inner = A(uv), outer = inner;
                    for (int i = 0; i < 16; i++)
                    {
                        float ang = i * 0.39269908;
                        float2 d = float2(cos(ang), sin(ang)) * px;
                        inner = max(inner, A(uv + d * (_Width - rimPx)));
                        inner = max(inner, A(uv + d * (_Width - rimPx) * 0.5));
                        outer = max(outer, A(uv + d * _Width));
                        outer = max(outer, A(uv + d * (_Width - rimPx * 0.5)));
                    }
                    a = smoothstep(0.25, 0.6, outer);
                    c = lerp(rim, _FillColor.rgb, smoothstep(0.25, 0.6, inner));
                }
                else
                {
                    // Flames: how far above (or up and to a side of) the body this point is.
                    float dist = 1000;
                    const int N = 24;
                    float stepPx = _Reach / N;
                    for (int k = 1; k <= N; k++)
                    {
                        float d = k * stepPx;
                        float hit = max(A(uv - float2(0, d) * px), max(A(uv + float2(-0.55, -0.83) * d * px), A(uv + float2(0.55, -0.83) * d * px)));
                        if (hit > 0.5)
                        {
                            dist = d;
                            break;
                        }
                    }
                    if (dist > 999) return 0;
                    float x = (uv.x - _PivotUv.x) / px.x;
                    // Four cut frames in turn (stop motion), not a new shape every beat.
                    float b = fmod(floor(_Beat), 4.0);
                    // Tall over the head and shoulders, low round the legs.
                    float up = saturate((uv.y - _UvRect.y) / max(1e-5, _UvRect.w - _UvRect.y));
                    float reach = _Reach * lerp(0.12, 1.0, smoothstep(0.25, 0.85, up));
                    float lr = reach * (0.3 + 0.7 * Tongues(x, b * 1.7 + 1, 26));
                    float lo = reach * 0.6 * (0.3 + 0.7 * Tongues(x, b * 2.3 + 5, 21));
                    float ly = reach * 0.32 * (0.35 + 0.65 * Tongues(x, b * 2.9 + 9, 17));
                    if (dist >= lr) return 0;
                    a = saturate((lr - dist) / 1.2);
                    // Red, orange inside it, yellow at the root; a pale paper edge round the outside only.
                    c = float3(0.85, 0.26, 0.16);
                    if (dist < lo) c = float3(0.96, 0.54, 0.17);
                    if (dist < ly) c = float3(1.0, 0.83, 0.32);
                    c = lerp(c, rim, step(lr - 1.8, dist));
                }

                a *= IN.color.a;
                return fixed4(c * a, a);
            }
        ENDCG
        }
    }

    Fallback Off
}
