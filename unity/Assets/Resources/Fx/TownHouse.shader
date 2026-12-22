// A place of the city (Fx/MaskClimbTownHouse.cs): its sheet has it alive on the left and as the uncoloured paper model it is
// before it is lit on the right. Colour climbs it from the foot to the roof, a line of light at its edge.
Shader "Drakepg/TownHouse"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sheet", 2D) = "white" {}
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        // How far the colour has climbed (0 to 1), how far it is out of the dark, a flash, the pointer on it.
        [PerRendererData] _House ("Colour, seen, flash, pointer", Vector) = (1,1,0,0)
        // On the sheet: the step to its blank half, its foot and its height.
        [PerRendererData] _Sheet ("Step, foot, height", Vector) = (0,0,1,0)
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
            #pragma vertex HouseVert
            #pragma fragment HouseFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"
            float4 _House, _Sheet;

            v2f HouseVert(appdata_t IN)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(UnityFlipSprite(IN.vertex.xyz, _Flip));
                o.texcoord = IN.texcoord;
                o.color = IN.color * _RendererColor;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                return o;
            }

            fixed4 HouseFrag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                float4 live = tex2D(_MainTex, uv), blank = tex2D(_MainTex, uv + float2(_Sheet.x, 0));
                float3 own = live.rgb;
                live.rgb *= live.a;
                blank.rgb *= blank.a;
                blank.rgb *= lerp(.42, 1, _House.y);
                float v = (uv.y - _Sheet.y) / _Sheet.z;
                float edge = _House.x * 1.36 - .18;
                float4 c = lerp(blank, live, smoothstep(edge + .10, edge - .06, v));
                float line1 = (v - edge) / .055;
                c.rgb += float3(1, .86, .55) * exp(-line1 * line1) * saturate(_House.x * 12) * saturate((1 - _House.x) * 12) * c.a * .9;
                c.rgb += own * live.a * float3(1, .94, .80) * _House.z * .85;
                c.rgb += c.rgb * _House.w * .20 + float3(.05, .045, .04) * _House.w * c.a;
                return saturate(c) * i.color.a;
            }
        ENDCG
        }
    }
    Fallback "Sprites/Default"
}
