// The road of the heroes (Game/Fx/RoadStage.cs) with the ground at its sides. The road itself is drawn in ink (scripts/climb_wood.py, cut_wood_road and
// cut_fen_road): one long strip that joins its own beginning, cut into three rows of one picture, 2 px a stage px; the fourth row is what lies under it
// down to the edge of the screen. This lays them one after the other without end, moves them where a blow shakes the floor, and lights them where a
// spell burns. What lies behind the trees is PaperFar.shader. All places are stage px (y down), like PaperLight.cginc.
Shader "Drakepg/PaperRoad"
{
    Properties { _MainTex ("The four strips", 2D) = "black" {} }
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
            #include "PaperLeaves.cginc"

            sampler2D _MainTex;
            float4 _Road;           // the view's middle x; the strip's top y; how long a row is; screen px a stage px
            float4 _Bank, _BankInk; // the bushes behind the road: colour, how fast they go by (1: as the road; 0: none); their line

            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.p = PaperStage(mul(unity_ObjectToWorld, vertex).xyz);
                return o;
            }

            // How far the floor is lifted where a blow has moved it, in px.
            float Waves(float2 p)
            {
                float h = 0;
                [loop] for (int i = 0; i < (int)_PaperCount.y; i++)
                {
                    float r = PaperFar(p, _PaperWaveAt[i].xy);
                    if (_PaperWaveOf[i].y < .5) { float u = (r - _PaperWaveAt[i].z) / max(1, _PaperWaveAt[i].w); h += _PaperWaveOf[i].x * exp(-u * u); }
                    else h += _PaperWaveOf[i].x * (1 - smoothstep(.35, 1, r / max(1, _PaperWaveAt[i].z)));
                }
                return h * 9;
            }

            // What a spell throws on the floor: three flat rings, the inmost the brightest; and light that runs out over it, two bands.
            float3 Spells(float2 f, float px)
            {
                float3 sum = 0;
                float flat_ = 1.4 * px / _PaperMid.w;
                [loop] for (int i = 0; i < (int)_PaperCount.x; i++)
                {
                    float reach = _PaperLampAt[i].z, d = PaperFar(f, _PaperLampAt[i].xy);
                    sum += _PaperLampCol[i].rgb * _PaperLampAt[i].w * (.34 * On(.26 * reach - d, flat_) + .26 * On(.52 * reach - d, flat_) + .18 * On(.86 * reach - d, flat_));
                }
                [loop] for (int m = 0; m < (int)_PaperCount.z; m++)
                {
                    float off = abs(PaperFar(f, _PaperRunAt[m].xy) - _PaperRunAt[m].z), wide = max(1, _PaperRunAt[m].w);
                    sum += _PaperRunCol[m].rgb * _PaperRunCol[m].w * (.14 * On(1.1 * wide - off, flat_) + .16 * On(.45 * wide - off, flat_));
                }
                return sum;
            }

            fixed4 frag(v2f v) : SV_Target
            {
                float2 p = v.p, q = float2(p.x, p.y + Waves(p));
                float px = 1 / max(.2, _Road.w);

                // The strip: every row has 8 px of its neighbours at both ends.
                float deep = step(658, q.y);
                float along = q.x / _Road.z, turn = floor(along), row = lerp(turn - 3 * floor(turn / 3), 3, deep);
                float2 at = float2(8 + (along - turn) * _Road.z * 2, clamp((q.y - _Road.y - 256 * deep) * 2, 3, 508) + 512 * row) / 2048;
                float2 gx = float2(ddx(p.x), -ddx(q.y)) / 1024, gy = float2(ddy(p.x), -ddy(q.y)) / 1024;
                float4 tex = tex2Dgrad(_MainTex, float2(at.x, 1 - at.y), gx, gy);
                tex.a *= step(_Road.y, q.y);
                float3 lamps = Spells(q, px);
                tex.rgb = tex.rgb * (1 + .75 * lamps) + .06 * lamps;

                // The bushes behind it, with a line round them.
                float4 col = 0;
                if (_Bank.a > 0)
                {
                    float d = max(Leaves(float2(p.x - _Road.x * (1 - _Bank.a), p.y), 46, 70, 436, 0, .5, .25, .10), p.y - 436);
                    col = float4(lerp(_BankInk.rgb, _Bank.rgb * (1 + .3 * lamps), On(d, px)), 1) * On(d + _BankInk.a, px);
                }
                col = lerp(col, float4(tex.rgb, 1), tex.a);
                return fixed4(saturate(PaperShoulder(col.rgb)), col.a);
            }
        ENDCG
        }
    }
}
