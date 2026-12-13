// Cut-paper marks for statuses (Fx/FxStatusLooks.cs), drawn on a plain quad `_Size` design px big, centred on a spot of
// the fighter (its head, eye or chest). Mode 0 (Stun): three yellow paper stars circling over the head, spinning a notch
// each beat. Mode 1 (Blind): a black pen scribble over the eyes, scribbled again each beat. Mode 2 (Focus): a white
// four-point glint at the eye, flashing big every 2 s. Mode 3 (Regen): a green paper cross on the chest beating like a
// heart. Mode 4 (a Ward): a paper shield in the element's colour (`_Color`) behind the shoulder, stepping each beat.
// Mode 5 (Bark Hide): two green paper leaves growing out of the head, swaying a notch each beat.
// Every shape has the pale paper edge. `_T` the look's own clock (s),
// `_Beat` the paper beat, `_Seed`, `_Flip` -1 when the fighter faces left. Premultiplied output.
Shader "Drakepg/StatusMark"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [PerRendererData] _Size ("Size px", Vector) = (100,100,0,0)
        [PerRendererData] _T ("Clock", Float) = 0
        [PerRendererData] _Seed ("Seed", Float) = 0
        [PerRendererData] _Beat ("Paper beat", Float) = 0
        [PerRendererData] _Mode ("0 stars, 1 scribble, 2 glint, 3 cross, 4 shield, 5 leaves", Float) = 0
        [PerRendererData] _Glyph ("A ward's element 0-7, -1 none", Float) = -1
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
            #pragma fragment MarkFrag
            #pragma target 3.0
            #include "UnitySprites.cginc"

            float4 _Size;
            float _T;
            float _Seed;
            float _Beat;
            float _Mode;
            float _Glyph;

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

            float StarEdge(float a, float ro, float ri)
            {
                float a2 = fmod(a + 62.831853, 1.2566371);
                float m = 0.6283185 - abs(a2 - 0.6283185);
                float2 p0 = float2(ro, 0), p1 = ri * float2(0.809017, 0.587785);
                float2 e = p1 - p0;
                float2 dir = float2(cos(m), sin(m));
                return (p0.x * e.y - p0.y * e.x) / (dir.x * e.y - dir.y * e.x);
            }

            float Seg(float2 g, float2 a, float2 b)
            {
                float2 ab = b - a;
                float t = saturate(dot(g - a, ab) / dot(ab, ab));
                return length(g - a - ab * t);
            }

            // A ward's element as a flat shape, `g` in its own units (1 = its size): how far inside, in those units
            // (negative outside). In the elements' order: 0 fire a flame, 1 water two waves, 2 ice a snowflake, 3 wind a
            // curl, 4 earth two peaks, 5 energy a bolt, 6 light a sun, 7 dark a crescent moon.
            float Glyph(int e, float2 g)
            {
                float len = length(g);
                if (e == 0)
                {
                    // A round foot rising to a point, leaning a little, a smaller tongue on its left, its heart cut out.
                    float2 h = float2(g.x - 0.12 * (g.y + 0.3), g.y);
                    float foot = 0.5 - length(h - float2(0, -0.3));
                    float cone = h.y >= -0.3 ? min(0.5 * (0.95 - h.y) / 1.25 - abs(h.x), 0.95 - h.y) : -1;
                    float side = h.y >= -0.4 ? min(0.22 * (0.35 - h.y) / 0.75 - abs(h.x + 0.42), 0.35 - h.y) : -1;
                    float hole = length(h - float2(0, -0.36)) - 0.17;
                    return min(max(max(foot, cone), side), hole);
                }
                if (e == 1)
                {
                    float w1 = 0.13 - abs(g.y - 0.3 - 0.17 * sin(g.x * 4.4));
                    float w2 = 0.13 - abs(g.y + 0.3 - 0.17 * sin(g.x * 4.4));
                    return min(max(w1, w2), 0.85 - abs(g.x));
                }
                if (e == 2)
                {
                    float f = -1;
                    for (int k = 0; k < 3; k++)
                    {
                        float an = k * 1.0472 + 1.5708;
                        float2 n = float2(cos(an), sin(an)), tt = float2(-n.y, n.x);
                        float along = dot(g, n);
                        f = max(f, min(0.11 - abs(dot(g, tt)), 0.92 - abs(along)));
                        // A V of barbs near each end.
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float2 at = n * 0.55 * s;
                            f = max(f, 0.08 - Seg(g, at, at + (n * s * 0.22 + tt * 0.22)));
                            f = max(f, 0.08 - Seg(g, at, at + (n * s * 0.22 - tt * 0.22)));
                        }
                    }
                    return f;
                }
                if (e == 3)
                {
                    float2 c = float2(0.22, 0.2);
                    float ring = 0.11 - abs(length(g - c) - 0.36);
                    float an = atan2(g.y - c.y, g.x - c.x);
                    if (an < -1.5708) ring = -1;
                    float tail = min(0.11 - abs(g.y - (c.y - 0.36)), min(g.x + 0.88, c.x + 0.02 - g.x));
                    float low = min(0.11 - abs(g.y + 0.55), min(g.x + 0.62, 0.5 - g.x));
                    return max(max(ring, tail), low);
                }
                if (e == 4)
                {
                    float big = min(g.y + 0.6, ((0.75 - g.y) * 0.56 - abs(g.x + 0.16)) * 0.87);
                    float small = min(g.y + 0.6, ((0.2 - g.y) * 0.56 - abs(g.x - 0.5)) * 0.87);
                    return max(big, small);
                }
                if (e == 5)
                {
                    float d = min(min(Seg(g, float2(0.3, 0.92), float2(-0.22, 0.02)), Seg(g, float2(-0.22, 0.02), float2(0.22, 0.02))),
                        Seg(g, float2(0.22, 0.02), float2(-0.28, -0.92)));
                    return 0.14 - d;
                }
                if (e == 6)
                {
                    float sec = frac(atan2(g.y, g.x) / 6.2831853 * 8 + 0.5) - 0.5;
                    float ad = abs(sec) * 0.785398 * len;
                    float hwR = 0.12 * saturate((0.95 - len) / 0.4) + 0.015;
                    float ray = min(min(0.95 - len, len - 0.5), hwR - ad);
                    return max(0.4 - len, ray);
                }
                return min(0.72 - len, length(g - float2(0.34, 0.2)) - 0.6);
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
                Over(c, a, fill, Cov(inside - 1.2));
            }

            fixed4 MarkFrag(v2f IN) : SV_Target
            {
                float2 p = (IN.texcoord - 0.5) * _Size.xy;
                gAA = max(max(fwidth(p.x), fwidth(p.y)), 0.05);
                float W = _Size.x, Hh = _Size.y;
                float beat = floor(_Beat);
                float3 c = 0;
                float a = 0;
                int mode = (int)round(_Mode);
                if (mode == 0)
                {
                    // Three stars round a tilted ring, the back ones smaller and drawn first.
                    float rx = W * 0.36, ry = Hh * 0.22;
                    for (int layer = 0; layer < 2; layer++)
                        for (int i = 0; i < 3; i++)
                        {
                            float th = _T * 3.0 + i * 2.0944;
                            float back = sin(th) > 0 ? 1 : 0;
                            if ((layer == 0) != (back > 0.5)) continue;
                            float2 ctr = float2(cos(th) * rx, sin(th) * ry);
                            float s = lerp(1.1, 0.72, (sin(th) + 1) / 2);
                            float R = Hh * 0.26 * s;
                            float2 q = p - ctr;
                            float ang = atan2(q.y, q.x) + beat * 0.6 + i;
                            float edge = StarEdge(ang, R, R * 0.48);
                            Cut(c, a, edge - length(q), back > 0.5 ? float3(0.93, 0.74, 0.2) : float3(1, 0.86, 0.26));
                        }
                }
                else if (mode == 1)
                {
                    // Loops of black ink scribbled over the eyes, a new scribble each beat.
                    for (int i = 0; i < 7; i++)
                    {
                        float hs = beat * 7.3 + i * 1.91 + _Seed * 3.0;
                        float2 ctr = float2((Hash1(hs) - 0.5) * W * 0.62, (Hash1(hs + 0.37) - 0.5) * Hh * 0.45);
                        float2 r = float2(W * (0.09 + 0.08 * Hash1(hs + 0.71)), Hh * (0.18 + 0.14 * Hash1(hs + 0.93)));
                        float2 q = (p - ctr) / r;
                        float d = abs(length(q) - 1) * min(r.x, r.y);
                        Over(c, a, float3(0.08, 0.07, 0.1), Cov(0.95 - d));
                    }
                    // A zigzag stroke through them.
                    float zx = p.x / (W * 0.08);
                    float zy = (abs(frac(zx) * 2 - 1) - 0.5) * Hh * 0.5 + (Hash1(beat * 2.1 + _Seed) - 0.5) * Hh * 0.2;
                    Over(c, a, float3(0.08, 0.07, 0.1), Cov(1.0 - abs(p.y - zy)) * Cov(W * 0.42 - abs(p.x)));
                }
                else if (mode == 2)
                {
                    // A four-point glint, always there, turning a notch each beat and flashing big in the first 0.4 s of
                    // every 2 s; a smaller one beside it.
                    float ph = frac(_T / 2) * 2;
                    {
                        float k = (0.62 + 0.08 * fmod(beat, 2)) + (ph < 0.4 ? 0.38 * sin(ph / 0.4 * 3.14159) : 0);
                        float tw = fmod(beat, 2) * 0.785398 * 0.25;
                        p = float2(p.x * cos(tw) - p.y * sin(tw), p.x * sin(tw) + p.y * cos(tw));
                        for (int i = 0; i < 2; i++)
                        {
                            float R = (i == 0 ? Hh * 0.46 : Hh * 0.22) * k;
                            float2 q = p - (i == 0 ? float2(0, 0) : float2(W * 0.22, Hh * 0.22));
                            // An astroid: pointed on the axes.
                            float v = pow(abs(q.x) / max(R, 1e-3), 0.5) + pow(abs(q.y) / max(R, 1e-3), 0.5);
                            float inside = (1 - v) * R * 0.5;
                            Cut(c, a, inside, float3(1, 1, 0.9));
                        }
                    }
                }
                else if (mode == 3)
                {
                    // A green paper cross on the chest, beating like a heart (two quick beats, then a rest).
                    float ph = frac(_T / 1.4) * 1.4;
                    float s = 1 + 0.16 * (exp(-pow((ph - 0.08) / 0.06, 2)) + 0.75 * exp(-pow((ph - 0.3) / 0.06, 2)));
                    s *= 1 - pow(1 - saturate(_T / 0.25), 3);
                    float R = Hh * 0.42 * s;
                    float2 q = abs(p);
                    float inside = max(min(R - q.x, R * 0.36 - q.y), min(R * 0.36 - q.x, R - q.y));
                    Cut(c, a, inside, float3(0.3, 0.76, 0.36));
                    Over(c, a, float3(0.55, 0.9, 0.55), Cov(inside - 1.2) * Cov(2.4 - inside) * Cov(p.y));
                }
                else if (mode == 4)
                {
                    // A ward: a paper shield in the element's colour (`_Color`) with the element's shape on it (`_Glyph`; else a pale round boss), stepping between two
                    // sizes each beat.
                    float s = (fmod(beat, 2) < 0.5 ? 1 : 1.06) * (1 - pow(1 - saturate(_T / 0.25), 3));
                    float2 q = p / max(s, 1e-3);
                    float hw = W * 0.42, top = Hh * 0.42, bot = -Hh * 0.46;
                    // Straight sides down to the middle, then curving in to a point at the bottom.
                    float halfAt = q.y > 0 ? hw : hw * saturate(1 - pow(q.y / bot, 2));
                    float inside = min(min(halfAt - abs(q.x), top - q.y), q.y - bot) * s;
                    Cut(c, a, inside, _Color.rgb);
                    int e = (int)round(_Glyph);
                    if (e < 0)
                    {
                        Over(c, a, float3(1, 0.95, 0.86), Cov(inside - 1.2) * Cov(hw * 0.32 - length(q - float2(0, Hh * 0.05))));
                    }
                    else
                    {
                        // The element's shape on it, cream with a dark edge; on a pale shield, a dark shade of its colour.
                        float r = hw * 0.64;
                        float g = Glyph(e, (q - float2(0, Hh * 0.02)) / r) * r * s;
                        bool pale = dot(_Color.rgb, float3(0.3, 0.59, 0.11)) > 0.78;
                        float onShield = Cov(inside - 1.2);
                        Over(c, a, _Color.rgb * (pale ? 0.3 : 0.42), Cov(g) * onShield);
                        Over(c, a, pale ? _Color.rgb * 0.5 : float3(1, 0.95, 0.86), Cov(g - 1.0) * onShield);
                    }
                }
                else if (mode == 5)
                {
                    // Bark Hide's sprig: two green paper leaves growing up out of the head in a V, each with a dark midrib
                    // and a lighter half, swaying a notch one way and back each beat.
                    float s = 1 - pow(1 - saturate(_T / 0.35), 3);
                    float2 base = float2(0, -Hh * 0.42);
                    float L = Hh * 0.8 * s;
                    float sway = fmod(beat, 2) < 0.5 ? 0.08 : -0.08;
                    for (int i = 0; i < 2; i++)
                    {
                        float ang = (i == 0 ? -0.62 : 0.5) + sway;
                        float len = L * (i == 0 ? 1 : 0.82);
                        float2 ax = float2(sin(ang), cos(ang)), ay = float2(-ax.y, ax.x);
                        float2 q = p - base;
                        float u = dot(q, ax), v = dot(q, ay);
                        if (u < 0 || u > len) continue;
                        float hw = len * 0.27 * pow(sin(3.14159 * u / max(len, 1e-3)), 0.8);
                        float inside = hw - abs(v);
                        Cut(c, a, inside, v > 0 ? float3(0.46, 0.76, 0.3) : float3(0.33, 0.62, 0.22));
                        Over(c, a, float3(0.18, 0.38, 0.12), Cov(inside - 1.2) * Cov(0.8 - abs(v)) * Cov(u - len * 0.08) * Cov(len * 0.85 - u));
                    }
                }
                else
                {
                    // Pluses popping out of the body one after another, rising and shrinking.
                    for (int i = 0; i < 5; i++)
                    {
                        float cyc = floor((_T - i * 0.38) / 1.9);
                        float u = (_T - i * 0.38) - cyc * 1.9;
                        if (_T < i * 0.38 || u > 0.9) continue;
                        float hs = cyc * 5.7 + i * 2.3 + _Seed;
                        float2 ctr = float2((Hash1(hs) - 0.5) * W * 0.7, (Hash1(hs + 0.5) - 0.5) * Hh * 0.6 + u * Hh * 0.16);
                        float s = u < 0.12 ? lerp(0.2, 1.15, u / 0.12) : u < 0.2 ? lerp(1.15, 1, (u - 0.12) / 0.08) : u > 0.65 ? lerp(1, 0, (u - 0.65) / 0.25) : 1;
                        float R = Hh * 0.075 * s;
                        float2 q = abs(p - ctr);
                        float inside = max(min(R - q.x, R * 0.36 - q.y), min(R * 0.36 - q.x, R - q.y));
                        Cut(c, a, inside, float3(0.32, 0.78, 0.36));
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
