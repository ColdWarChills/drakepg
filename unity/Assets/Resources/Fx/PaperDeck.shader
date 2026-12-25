// The round deck in the fen, half of it (Game/Fx/RoadStageRound.cs, the picture by scripts/climb_ring.py): laid flat, moved where a blow shakes the floor and lit
// where a spell burns, by the same sums as the road (PaperRoad.shader, PaperFloor.cginc). All places are stage px (y down), like PaperLight.cginc.
Shader "Drakepg/PaperDeck"
{
    // (All of them named here: two materials that differ only in what is not would be drawn with the first one's.)
    Properties
    {
        _MainTex ("Half of the deck", 2D) = "black" {}
        _Tile ("Where it lies", Vector) = (0, 0, 1, 1)
        _TileUv ("Where in its texture", Vector) = (0, 1, 1, 0)
        _Road ("Screen px a stage px", Vector) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "PaperLight.cginc"
            #include "PaperFloor.cginc"

            sampler2D _MainTex;
            float4 _Tile;           // where its upper left corner lies, how wide and how high it is
            float4 _TileUv;         // the same of the picture in its texture: left, top, right, bottom (0 to 1, y up)
            float4 _Road;           // -; -; -; screen px a stage px

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.p = PaperStage(mul(unity_ObjectToWorld, vertex).xyz);
                return o;
            }

            fixed4 frag(v2f v) : SV_Target
            {
                float2 p = v.p, q = float2(p.x, p.y + Waves(p));
                float px = 1 / max(.2, _Road.w);
                float2 at = saturate((q - _Tile.xy) / _Tile.zw);
                float4 tex = tex2D(_MainTex, float2(lerp(_TileUv.x, _TileUv.z, at.x), lerp(_TileUv.y, _TileUv.w, at.y)));
                float3 lamps = Spells(q, px);
                tex.rgb = tex.rgb * (1 + .75 * lamps) + .06 * lamps;
                return fixed4(saturate(PaperShoulder(tex.rgb)) * tex.a, tex.a);
            }
        ENDCG
        }
    }
}
