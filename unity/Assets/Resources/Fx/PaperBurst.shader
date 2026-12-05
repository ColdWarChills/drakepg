// A hit's element as cut-paper shapes (Fx/FxPaperHits.cs, in place of ElementBurst's particles when the Paper hits
// option is on): drawn on a plain quad `_Size` design px big centred where the blow lands, in stop-motion (12 poses a
// second) over `_Dur` s. First a paper star pops in the element's palest colour, then: 0 fire tongues of flame (red,
// orange, yellow layers) bursting up; 1 ice shards flying out, two-toned like folded paper; 2 water drops thrown up and
// falling; 3 wind three crescent blades whirling round; 4 earth rocks thrown out, tumbling and falling; 5 energy
// zigzag bolts re-cut each pose; 6 light rays flying out from a ring; 7 dark an ink splat that bursts into drops.
// Every shape has the pale paper edge. Colours `_C0`-`_C3` the element's palette, bright to dark. Premultiplied output.
Shader "Drakepg/PaperBurst"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _Size ("Size px", Vector) = (300,300,0,0)
        [PerRendererData] _T ("Clock", Float) = 0
        [PerRendererData] _Dur ("Length s", Float) = 0.55
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _Mode ("Element 0-7", Float) = 0
        [PerRendererData] _C0 ("Palette 0", Color) = (1,1,1,1)
        [PerRendererData] _C1 ("Palette 1", Color) = (1,1,1,1)
        [PerRendererData] _C2 ("Palette 2", Color) = (1,1,1,1)
        [PerRendererData] _C3 ("Palette 3", Color) = (1,1,1,1)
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
            #pragma vertex SpriteVert
            #pragma fragment BurstFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"

            float4 _Size;
            float _T;
            float _Dur;
            float _Seed;
            float _Mode;
            float4 _C0, _C1, _C2, _C3;

            // Design px per screen pixel, set first thing in the fragment (edges are smoothed over one screen pixel).
            static float gAA = 0.5;

            // How much of a pixel lies inside a shape `x` px deep (negative outside).
            float Cov(float x)
            {
                return saturate(x / gAA + 0.5);
            }

            float Hash1(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            void Over(inout float3 c, inout float a, float3 nc, float na)
            {
                float o = na + a * (1 - na);
                c = o > 1e-4 ? (nc * na + c * a * (1 - na)) / o : nc;
                a = o;
            }

            // A shape with the pale paper edge: inside by `inside` px (negative outside).
            void Cut(inout float3 c, inout float a, float inside, float3 fill)
            {
                float outer = Cov(inside);
                if (outer <= 0) return;
                Over(c, a, float3(1, 0.95, 0.86), outer);
                Over(c, a, fill, Cov(inside - 1.3));
            }

            // An n-point star's edge (its distance from the middle) at angle `a`, points `ro` out, notches `ri`.
            float StarEdge(float a, float ro, float ri, float n)
            {
                float sector = 6.2831853 / n;
                float a2 = fmod(a + 62.831853, sector);
                float m = sector / 2 - abs(a2 - sector / 2);
                float2 p0 = float2(ro, 0), p1 = ri * float2(cos(sector / 2), sin(sector / 2));
                float2 e = p1 - p0;
                float2 dir = float2(cos(m), sin(m));
                return (p0.x * e.y - p0.y * e.x) / (dir.x * e.y - dir.y * e.x);
            }

            // A flame tongue or a drop: a round foot of radius R with a point reaching 2.3 R along `ax`.
            float Tongue(float2 q, float2 ax, float R)
            {
                float along = dot(q, ax), across = dot(q, float2(-ax.y, ax.x));
                float L = R * 2.3;
                float foot = R - length(q);
                float cone = along >= 0 ? min(R * (1 - along / L) - abs(across), L - along) : -1e3;
                return max(foot, cone);
            }

            float Seg(float2 g, float2 a, float2 b)
            {
                float2 ab = b - a;
                float t = saturate(dot(g - a, ab) / dot(ab, ab));
                return length(g - a - ab * t);
            }

            float2 Rot(float2 v, float r)
            {
                float cs = cos(r), sn = sin(r);
                return float2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
            }

            fixed4 BurstFrag(v2f IN) : SV_Target
            {
                float2 p = (IN.texcoord - 0.5) * _Size.xy;
                gAA = max(max(fwidth(p.x), fwidth(p.y)), 0.05);
                float S = _Size.x;
                float k = S / 300;
                float pose = floor(_T * 12);
                float t = pose / 12;
                float u = saturate(t / max(_Dur, 0.05));
                float eo = 1 - (1 - u) * (1 - u);
                float3 c = 0;
                float a = 0;
                int mode = (int)round(_Mode);

                // The pop where it lands: a paper star, two poses.
                if (u < 0.2)
                {
                    float R = S * 0.17 * (pose < 0.5 ? 0.7 : 1);
                    float e = StarEdge(atan2(p.y, p.x) + _Seed * 6, R, R * 0.5, 8);
                    Cut(c, a, e - length(p), _C0.rgb);
                }

                if (mode == 0)
                {
                    // Fire: five tongues of flame bursting up and out, each three layers, growing then dying away.
                    for (int i = 0; i < 5; i++)
                    {
                        float h = Hash1(i * 1.7 + _Seed * 13);
                        float ang = 1.5708 + (i - 2) * 0.42 + (h - 0.5) * 0.25;
                        float2 dir = float2(cos(ang), sin(ang));
                        float2 ctr = dir * k * (10 + (70 + 60 * h) * eo) + float2(0, k * 50 * u * u);
                        float R = k * (17 + 8 * h) * saturate(min(u / 0.15, (1 - u) / 0.55));
                        if (R < 0.5) continue;
                        float2 ax = normalize(dir + float2(0, 1.4));
                        float2 q = p - ctr;
                        Cut(c, a, Tongue(q, ax, R), _C2.rgb);
                        Over(c, a, _C1.rgb, Cov(Tongue(q + ax * R * 0.12, ax, R * 0.64)));
                        Over(c, a, _C0.rgb, Cov(Tongue(q + ax * R * 0.22, ax, R * 0.32)));
                    }
                }
                else if (mode == 1)
                {
                    // Ice: seven shards flying out all round, falling a little, each two-toned like folded paper.
                    for (int i = 0; i < 7; i++)
                    {
                        float h = Hash1(i * 1.7 + _Seed * 13);
                        float ang = i * 0.8976 + h * 0.5 + _Seed * 6;
                        float2 dir = float2(cos(ang), sin(ang));
                        float2 ctr = dir * k * (14 + (95 + 50 * h) * eo) - float2(0, k * 60 * u * u);
                        float Lh = k * (30 + 12 * h) * (1 - 0.5 * u), Wh = Lh * 0.34;
                        float2 ax = Rot(dir, (h - 0.5) * 2.4 * u);
                        float2 q = p - ctr;
                        float along = dot(q, ax), across = dot(q, float2(-ax.y, ax.x));
                        float inside = (Wh * (1 - abs(along) / Lh) - abs(across)) * 0.92;
                        Cut(c, a, inside, across > 0 ? _C0.rgb : _C1.rgb);
                    }
                }
                else if (mode == 2)
                {
                    // Water: seven drops thrown up in a fan and falling back, a pale shine on each.
                    for (int i = 0; i < 7; i++)
                    {
                        float h = Hash1(i * 1.7 + _Seed * 13);
                        float ang = lerp(0.45, 2.7, (i + 0.5) / 7) + (h - 0.5) * 0.2;
                        float2 dir = float2(cos(ang), sin(ang));
                        float sp = k * (230 + 110 * h);
                        float2 pos = dir * sp * t - float2(0, k * 700 * t * t);
                        float2 vel = dir * sp - float2(0, k * 1400 * t);
                        float R = k * (11 + 5 * h) * (1 - 0.45 * u);
                        float2 ax = -normalize(vel + float2(0, 1e-3));
                        float2 q = p - pos;
                        Cut(c, a, Tongue(q, ax, R), _C2.rgb);
                        Over(c, a, _C0.rgb, Cov(R * 0.3 - length(q - float2(-ax.y, ax.x) * R * 0.35 + ax * R * 0.1)));
                    }
                }
                else if (mode == 3)
                {
                    // Wind: three crescent blades whirling round the spot, widening as they go.
                    float len = length(p);
                    for (int i = 0; i < 3; i++)
                    {
                        float r = k * (32 + 24 * i + 36 * eo);
                        float rot = _Seed * 6 + i * 2.094 + u * 3.6;
                        float ang = atan2(p.y, p.x) - rot;
                        ang = ang - 6.2831853 * floor((ang + 3.14159) / 6.2831853);
                        float s = ang / 0.85;
                        if (abs(s) >= 1) continue;
                        float w = k * 10 * (1 - s * s) * (1 - 0.55 * u);
                        Cut(c, a, w - abs(len - r), i == 1 ? _C0.rgb : _C1.rgb);
                    }
                }
                else if (mode == 4)
                {
                    // Earth: six rocks thrown up and out, tumbling a notch each pose and falling, a dark face on each.
                    for (int i = 0; i < 6; i++)
                    {
                        float h = Hash1(i * 1.7 + _Seed * 13);
                        float ang = lerp(0.35, 2.8, (i + 0.5) / 6) + (h - 0.5) * 0.3;
                        float2 dir = float2(cos(ang), sin(ang));
                        float sp = k * (200 + 90 * h);
                        float2 pos = dir * sp * t - float2(0, k * 800 * t * t);
                        float R = k * (13 + 8 * h);
                        float2 q = Rot(p - pos, pose * 0.45 * (h - 0.5) * 2);
                        float inside = 1e3;
                        for (int j = 0; j < 6; j++)
                        {
                            float na = (j + 0.5) * 1.0472 + (Hash1(j * 3.1 + i * 7.0 + _Seed) - 0.5) * 0.4;
                            float2 n = float2(cos(na), sin(na));
                            inside = min(inside, R * (0.78 + 0.3 * Hash1(j * 5.3 + i * 2.0 + _Seed * 3)) - dot(q, n));
                        }
                        Cut(c, a, inside, _C1.rgb);
                        Over(c, a, _C2.rgb, Cov(inside - 1.3) * Cov(-(q.x + q.y) * 0.7071));
                    }
                }
                else if (mode == 5)
                {
                    // Energy: four zigzag bolts reaching out from the spot, cut again each pose, a pale core.
                    if (u < 0.85)
                    {
                        float d = 1e3, dc = 1e3;
                        for (int i = 0; i < 4; i++)
                        {
                            float ang = i * 1.5708 + _Seed * 6 + (Hash1(pose * 3.3 + i) - 0.5) * 0.7;
                            float2 dir = float2(cos(ang), sin(ang)), perp = float2(-dir.y, dir.x);
                            float len = k * (70 + 50 * Hash1(i * 1.7 + _Seed * 13)) * min(1, u / 0.25 + 0.4);
                            float2 prev = 0;
                            for (int j = 1; j <= 4; j++)
                            {
                                float2 nxt = dir * len * j / 4 + perp * (j < 4 ? (Hash1(pose * 7.1 + i * 3.0 + j) - 0.5) * k * 34 : 0);
                                d = min(d, Seg(p, prev, nxt));
                                prev = nxt;
                            }
                        }
                        float w = k * 9 * (1 - 0.4 * u);
                        Cut(c, a, w - d, _C2.rgb);
                        Over(c, a, _C0.rgb, Cov(w * 0.28 - d));
                    }
                }
                else if (mode == 6)
                {
                    // Light: a ring and ten rays flying out from it, long and short, narrowing to points.
                    float len = length(p);
                    if (u < 0.6) Cut(c, a, k * 6 * (1 - u / 0.6) + 1.3 - abs(len - k * (30 + 110 * eo)), _C0.rgb);
                    float ang = atan2(p.y, p.x) - _Seed * 6;
                    float sec = 0.6283185;
                    float idx = floor(ang / sec + 0.5);
                    float rel = ang - idx * sec;
                    bool lng = fmod(abs(idx), 2) < 0.5;
                    float inner = k * (22 + 120 * eo);
                    float outer = inner + k * (lng ? 70 : 42) * (1 - 0.7 * u);
                    float half0 = k * (lng ? 11 : 8) * (1 - 0.4 * u);
                    float along = len * cos(rel), across = len * sin(rel);
                    float hw = half0 * (1 - (along - inner) / max(outer - inner, 1));
                    Cut(c, a, min(hw - abs(across), along - inner), lng ? _C1.rgb : _C0.rgb);
                }
                else
                {
                    // Dark: an ink splat with a spiky edge that bursts into drops flying out.
                    float len = length(p);
                    float ang = atan2(p.y, p.x);
                    if (u < 0.55)
                    {
                        float R = k * (38 + 16 * (u < 0.12 ? 0 : 1)) * (u < 0.36 ? 1 : 1 - (u - 0.36) / 0.19);
                        float r = R * (0.85 + 0.13 * sin(ang * 7 + _Seed * 20) + 0.1 * sin(ang * 13 + _Seed * 7));
                        float inside = r - len;
                        Cut(c, a, inside, _C3.rgb);
                        Over(c, a, _C2.rgb, Cov(inside - 1.3) * Cov(k * 6 - inside));
                    }
                    if (u > 0.25)
                    {
                        float v = (u - 0.25) / 0.75;
                        for (int i = 0; i < 7; i++)
                        {
                            float h = Hash1(i * 1.7 + _Seed * 13);
                            float da = i * 0.8976 + h * 0.6 + _Seed * 3;
                            float2 pos = float2(cos(da), sin(da)) * k * (40 + (90 + 40 * h) * (1 - (1 - v) * (1 - v)));
                            float R = k * (9 + 5 * h) * (1 - 0.8 * v);
                            float inside = R - length(p - pos);
                            Cut(c, a, inside, _C3.rgb);
                            Over(c, a, _C2.rgb, Cov(inside - R * 0.55));
                        }
                    }
                }
                a *= IN.color.a;
                return fixed4(c * a, a);
            }
        ENDCG
        }
    }

    Fallback Off
}
