// The mask climb's glows on the paper look (Game/Fx/MaskClimbPaper.cs, `GlowMaterial`). On the dark stage a glow is
// light added (FxSprite, Blend One One); on cream paper added light only ever reads as white, so here a glow is paint:
// alpha-blended, a coloured core where the sprite is dense, a darker halo (the climb's `_Halo`) where it thins out.
// The halo follows the sprite's own alpha only; the renderer's alpha scales the whole mark, so a fade-out fades, it
// never turns into a dark ring. A white or pale tint becomes the climb's warm `_Core`, a strong colour keeps its hue.
Shader "Drakepg/ClimbInkGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _Halo ("Halo", Color) = (0.66,0.43,0.14,1)
        _Core ("Core for pale tints", Color) = (0.97,0.76,0.32,1)
        _Strength ("Opacity", Float) = 0.85
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment InkFrag
            #pragma target 2.0
            #include "UnitySprites.cginc"

            fixed4 _Halo, _Core;
            float _Strength;

            fixed4 InkFrag(v2f IN) : SV_Target
            {
                fixed4 tex = SampleSpriteTexture(IN.texcoord);
                float a = tex.a;
                float3 tint = tex.rgb * IN.color.rgb;
                float hi = max(max(tint.r, tint.g), tint.b), lo = min(min(tint.r, tint.g), tint.b);
                float pale = lo / max(hi, 1e-3);
                // Pale and white tints take the climb's core colour; strong ones keep their hue, a little deeper.
                float3 core = lerp(tint * 0.86, _Core.rgb * (0.75 + 0.25 * tint), pale * pale);
                float dense = smoothstep(0.3, 0.85, a);
                float3 col = lerp(_Halo.rgb, core, dense);
                float o = saturate(a * 1.2) * lerp(0.5, 1.0, dense) * IN.color.a * _Strength;
                return fixed4(col * o, o);
            }
        ENDCG
        }
    }
}
