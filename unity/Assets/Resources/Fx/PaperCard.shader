// A figure, a mask or a standing cut-out as a piece of card in the climb's light (PaperLight.cginc): its edge toward the
// light catches it, its edge away goes dark, its foot shows the card's thickness, and a spell near it lights the side it
// burns on. Same renderer properties as FxSprite (tint, bend), so tints, flashes and bends go on working.
Shader "Drakepg/PaperCard"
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
        // Where it stands on the floor (x, y); the card's thickness and how wide its lit edge is, in design px.
        [PerRendererData] _CardAt ("Stands at", Vector) = (0,0,3,5)
        // How much of the stage's light it takes (0: only its own colours), how far it sinks into the dark (scenery), and
        // whether the light reaches it from under it (the masks hang right over it); how little it cares where the light ends.
        [PerRendererData] _CardIn ("Light, dusk", Vector) = (1,0,0,0)
        // A figure that is going (PaperGone.cginc); 0: it is whole.
        [PerRendererData] _CardGone ("How it goes", Vector) = (0,0,0,0)
        [PerRendererData] _CardMid ("Its middle, px a unit, height", Vector) = (0,0,100,180)
        // It is in water (RoadFoeRound.cs): 1, the stage y down to which one sees it, seed; how wide the pale line is there, px. 0: it is not.
        [PerRendererData] _CardWet ("In water", Vector) = (0,0,0,0)
        // A hero's block has hit it, or is about to (RoadFoe.cs): that hero's colour over the whole of it, flat, its ink and its eyes stay dark; w: how much of it.
        [PerRendererData] _CardHue ("Whose block hits it", Vector) = (0,0,0,0)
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
            #pragma vertex CardVert
            #pragma fragment CardFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"
            #include "Bend.cginc"
            #include "PaperLight.cginc"
            #include "PaperGone.cginc"
            float4 _CardAt, _CardIn, _CardWet, _CardHue;

            struct card { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; float2 own : TEXCOORD2; };

            card CardVert(appdata_t IN)
            {
                card o;
                float4 v = UnityFlipSprite(BendVertex(IN.vertex).xyz, _Flip);
                o.pos = UnityObjectToClipPos(v);
                o.at = PaperStage(mul(unity_ObjectToWorld, v).xyz);
                o.uv = IN.texcoord;
                o.own = v.xy;
                o.color = IN.color * _Color * _RendererColor;
                return o;
            }

            fixed4 CardFrag(card i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, i.uv);
                // The picture's step for one design px across and one down the screen, however it is turned or flipped.
                float2 ux = ddx(i.uv) / ddx(i.at).x, uy = ddy(i.uv) / ddy(i.at).y;
                float a = tex.a;
                if (a < .004) return 0;
                float r = _CardAt.w;
                float2 n = float2(tex2D(_MainTex, i.uv - ux * r).a - tex2D(_MainTex, i.uv + ux * r).a,
                                  tex2D(_MainTex, i.uv - uy * r).a - tex2D(_MainTex, i.uv + uy * r).a);
                float slope = length(n);
                n *= saturate(slope) / max(slope, 1e-3);
                float3 ink = tex.rgb * i.color.rgb;
                // The card's cut side, seen along its foot: two plies.
                float foot = saturate(a - tex2D(_MainTex, i.uv + uy * _CardAt.z).a);
                float ply = saturate(a - tex2D(_MainTex, i.uv + uy * _CardAt.z * .45).a);
                float3 side = lerp(ink, float3(.80, .66, .47) * i.color.rgb, .8) * lerp(.74, .56, ply);
                ink = lerp(ink, side, foot);
                float3 glow = 0;
                float2 q = (i.own - _CardMid.xy) * _CardMid.z;
                float qx = max(.2, length(float2(ddx(q.x), ddy(q.x))));
                [branch] if (_CardGone.x != 0) a *= PaperLeft(q, qx, ink, glow);
                [branch] if (_CardWet.x != 0)
                {
                    float deep = _CardWet.y + 1.3 * sin(i.at.x * .16 + _CardWet.z) - i.at.y, fine = max(.2, length(float2(ddx(i.at.x), ddy(i.at.x))));
                    ink = lerp(ink, float3(.80, .90, .76), saturate(.5 + (_CardWet.w - deep) / fine));
                    a *= saturate(.5 + deep / fine);
                }
                float3 col = lerp(ink, PaperLit(ink, i.at, _CardAt.xy, n, _CardIn.z, _CardIn.w), _CardIn.x);
                [branch] if (_CardHue.w > 0) col = lerp(col, _CardHue.rgb * smoothstep(.09, .27, dot(tex.rgb, float3(.30, .59, .11))), _CardHue.w);
                col = col * (1 - _CardIn.y) + glow;
                a *= i.color.a;
                return fixed4(saturate(PaperShoulder(col)) * a, a);
            }
        ENDCG
        }
    }
    Fallback "Sprites/Default"
}
