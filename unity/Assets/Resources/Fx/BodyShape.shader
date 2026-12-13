// The shape map of a body picture (Fx/FxBodyShape.cs), built on the GPU by jump flooding: for every texel, how far it is
// from the picture's outline, the nearest outline point, and how thick the body is there. Painted looks read it to follow
// the fighter's own forms (Fx/StatusOutline.shader, modes 18 and up).
// Pass 0 seeds: the outline points, found between texels whose alpha falls on either side of a half (placed where the
// alpha crosses it, so the outline is smooth, not in texel steps): xy the point (shape uv), z 1 for a seed. With a parts
// map (`_UseParts`; the paper hero's, which piece is on top at each texel) where two pieces meet is an outline too, so an
// arm across the chest is its own shape.
// Pass 1 a jump: each texel keeps the nearest seed of its own and eight others `_Step` texels away.
// Pass 2 the distance: r signed texels to the outline (+ inside), gb the nearest outline point (shape uv).
// Pass 3 the thickness: a the half thickness (texels): the furthest from the outline a walk inward from the nearest outline
// point gets, so a limb's every texel knows the limb's width and the body's its own.
Shader "Hidden/Drakepg/BodyShape"
{
    Properties
    {
        _MainTex ("Body or map", 2D) = "white" {}
        _Body ("Body", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend Off

        CGINCLUDE
        #include "UnityCG.cginc"

        sampler2D _MainTex;
        sampler2D _Body;
        sampler2D _Parts;
        float _UseParts;
        float4 _SrcRect;   // the body picture's rect in its texture (uv: xMin, yMin, xMax, yMax)
        float4 _Texel;     // 1/W, 1/H, W, H of the map
        float _Step;       // the jump (texels)

        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

        v2f Vert(appdata_img v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord;
            return o;
        }

        // The body's alpha at a point of the map (shape uv); nothing outside the picture's own rect.
        float BodyA(float2 su)
        {
            if (su.x < 0 || su.y < 0 || su.x > 1 || su.y > 1) return 0;
            return tex2Dlod(_Body, float4(lerp(_SrcRect.xy, _SrcRect.zw, su), 0, 0)).a;
        }

        // The piece on top at a point of the map (0 none), when there is a parts map.
        float PartAt(float2 su)
        {
            if (su.x < 0 || su.y < 0 || su.x > 1 || su.y > 1) return 0;
            return floor(tex2Dlod(_Parts, float4(lerp(_SrcRect.xy, _SrcRect.zw, su), 0, 0)).r * 255 + 0.5);
        }

        float Dist2(float2 a, float2 b)
        {
            float2 d = (a - b) * _Texel.zw;
            return dot(d, d);
        }
        ENDCG

        // 0: seeds
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float a0 = BodyA(p);
                float bestT = 2;
                float2 best = 0;
                float2 ways[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
                float id0 = _UseParts > 0.5 ? PartAt(p) : 0;
                for (int k = 0; k < 4; k++)
                {
                    float2 q = p + ways[k] * _Texel.xy;
                    float ak = BodyA(q);
                    if (_UseParts > 0.5 && a0 >= 0.5 && ak >= 0.5)
                    {
                        // Two pieces meeting, both solid: the seam half way.
                        float idk = PartAt(q);
                        if (id0 > 0.5 && idk > 0.5 && idk != id0 && 0.5 < bestT) { bestT = 0.5; best = lerp(p, q, 0.5); }
                        continue;
                    }
                    if ((a0 >= 0.5) == (ak >= 0.5)) continue;
                    // Where the alpha crosses a half between the two texels.
                    float t = saturate((a0 - 0.5) / (a0 - ak));
                    if (t < bestT) { bestT = t; best = lerp(p, q, t); }
                }
                return bestT < 1.5 ? float4(best, 1, 1) : float4(-10, -10, 0, 0);
            }
            ENDCG
        }

        // 1: a jump
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float4 best = tex2Dlod(_MainTex, float4(p, 0, 0));
                float bd = best.z > 0.5 ? Dist2(p, best.xy) : 1e10;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        if (x == 0 && y == 0) continue;
                        float2 q = p + float2(x, y) * _Step * _Texel.xy;
                        if (q.x < 0 || q.y < 0 || q.x > 1 || q.y > 1) continue;
                        float4 s = tex2Dlod(_MainTex, float4(q, 0, 0));
                        if (s.z < 0.5) continue;
                        float d = Dist2(p, s.xy);
                        if (d < bd) { bd = d; best = s; }
                    }
                return best;
            }
            ENDCG
        }

        // 2: the distance
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float4 s = tex2Dlod(_MainTex, float4(p, 0, 0));
                if (s.z < 0.5) return float4(-1000, p, 0);
                float d = sqrt(Dist2(p, s.xy));
                return float4(BodyA(p) >= 0.5 ? d : -d, s.xy, 0);
            }
            ENDCG
        }

        // 3: the thickness
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float4 m = tex2Dlod(_MainTex, float4(p, 0, 0));
                if (m.r <= 0) return float4(m.rgb, 0);
                // Inward: away from the nearest outline point, in steps growing by a quarter each.
                float2 dir = (p - m.gb) * _Texel.zw;
                float len = length(dir);
                dir = len > 1e-4 ? dir / len : float2(0, 1);
                float most = m.r;
                float t = max(0.75, m.r * 0.35);
                for (int k = 0; k < 28; k++)
                {
                    float2 q = p + dir * t * _Texel.xy;
                    if (q.x < 0 || q.y < 0 || q.x > 1 || q.y > 1) break;
                    float dq = tex2Dlod(_MainTex, float4(q, 0, 0)).r;
                    if (dq < most * 0.8) break;
                    most = max(most, dq);
                    t *= 1.25;
                }
                return float4(m.rgb, most);
            }
            ENDCG
        }
    }
}
