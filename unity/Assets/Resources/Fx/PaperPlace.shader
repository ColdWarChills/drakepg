// The climb's paper places (Game/Fx/MaskClimbPlace.cs, 2026-12-22): the floor of a fight is a relief of cut paper sheets,
// lit from the middle where the masks hang.
//   Pass 0 (Bake): the relief itself, once a floor, into an RG 32-bit float texture in stage space: R the height in
//   sheets (/16; half floats are too coarse, the edges would step), G the distance to the nearest hole punched in the
//   paper (.5 = its edge, 80 px to 1).
//   Pass 1 (Draw): every pixel finds the sheet it lies on (the whole part of the height) and from the slope how far the
//   edge below and the next sheet above are: the card's pale cut side, the bright lip, the shadow the next sheet throws
//   away from the light. Because the edges are only the height's whole numbers, anything added to the height moves them:
//   a wave runs through the sheets, a blow presses a pit, and a spell's light catches every edge or runs out under them
//   (all of it from PaperLight.cginc, set once a frame by Game/Fx/PaperLight.cs).
// No grain anywhere; every edge is soft by the pixel's own size.
Shader "Drakepg/PaperPlace"
{
    Properties
    {
        _Relief ("Relief", 2D) = "black" {}
        _Rect ("Relief rect (x0, y0, w, h design px)", Vector) = (-573,-490,2746,1580)
        _Mid ("Middle of the ring (x, y), squash, level sheet", Vector) = (800,330,0.55,8)
        _Style ("Place: 0 wood, 1 fen, 2 storm, 3 frost, 4 yard", Float) = 0
        _Seed ("Seed", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend One Zero

        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Rect, _Mid;
        float _Style, _Seed;

        float hash21(float2 p)
        {
            p = p - 289.0 * floor(p / 289.0);
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }
        float2 hash22(float2 p) { float n = hash21(p); return float2(n, hash21(p + n * 17.3 + 3.7)); }

        float vnoise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            float2 u = f * f * f * (f * (f * 6 - 15) + 10);
            return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x),
                        lerp(hash21(i + float2(0, 1)), hash21(i + 1), u.x), u.y);
        }
        ENDCG

        Pass
        {
            Name "Bake"
            // Its own tag, so the renderer never draws it: only Graphics.Blit asks for it, by its number.
            Tags { "LightMode"="PaperBake" }
        CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bake
            #pragma target 4.0

            float2 rot(float2 p, float a) { float s = sin(a), c = cos(a); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }

            float fbm(float2 p)
            {
                float a = 0, w = .5;
                [unroll] for (int i = 0; i < 4; i++) { a += w * (vnoise(p) - .5); p = rot(p, .73) * 2.03 + 11.7; w *= .5; }
                return a;
            }

            // The same with two turns only: long clean cuts, no crumbs.
            float slow2(float2 p) { return .62 * (vnoise(p) - .5) + .3 * (vnoise(rot(p, .73) * 2.03 + 11.7) - .5); }

            // Flat-sided ground: heights on a grid of triangles with straight slopes between them, so every cut through it is a
            // straight snip with a corner where it meets the next one, and nothing ever jumps.
            float facet(float2 p)
            {
                float2 t = p + (p.x + p.y) * .366025404;
                float2 i = floor(t), f = t - i;
                bool right = f.x > f.y;
                float a = hash21(i), b = hash21(i + (right ? float2(1, 0) : float2(0, 1))), c = hash21(i + 1);
                return (right ? a * (1 - f.x) + b * (f.x - f.y) + c * f.y : a * (1 - f.y) + b * (f.y - f.x) + c * f.x) - .5;
            }

            // A pointed leaf from the origin along +x: length l, half width w.
            float leaf(float2 p, float l, float w)
            {
                float t = saturate(p.x / l);
                float half_ = w * sin(3.14159 * pow(t, .8)) ;
                float over = max(-p.x, p.x - l);
                return max(over, (abs(p.y) - half_) * .8);
            }

            // How far a spot lies above the lit sheet, in sheets, before any edge is cut: behind the ring the ground
            // climbs, at the sides and in front it falls away, and between the two a level way leads out.
            float Ground(float2 q, out float steps)
            {
                float2 s = float2(_Seed * 13.7, _Seed * 5.3);
                float2 bend = float2(fbm(q / 700 + s), fbm(q / 700 + s + 31.4)) * 2;
                float2 w = q + bend * float2(120, 90) * smoothstep(120, 700, length(q));
                float r = length(w * float2(.80, 1)), turn = degrees(atan2(w.y, w.x));   // -90 is behind
                float back = 1 - smoothstep(38, 64, abs(turn + 90));
                float down = smoothstep(56, 84, abs(turn + 90));
                // The lit sheet reaches a little past the front line; then sheet after sheet, each a little wider.
                float first = lerp(350, 360, back), wide = lerp(66, 78, back);
                float o = max(0, r - first) / wide;
                steps = o - .021 * o * o * step(o, 14);
                return (back - down) * (steps + .5 * smoothstep(-.6, .0, (r - first) / wide));
            }

            // How sheet k's own edge wavers, in sheets: the cut of the place.
            float Cut(float2 q, float k)
            {
                float2 s = float2(k * 7.31 + _Seed * 2.7, k * 3.17 + _Seed * 9.1);
                float slow = slow2(q / 330 + s) * .95;
                if (_Style < .5)
                {
                    // Wood: long hand-cut waves, some sheets with rounded lobes and sharp nicks between them.
                    float lobes = frac(k * .37 + .2) < .55 ? 1 : 0;
                    float t = q.x / 150 + q.y / 210 + fbm(q / 260 + s + 5) * 1.6 + k * .37;
                    float lobe = sqrt(saturate(1 - pow(abs(frac(t) * 2 - 1), 2.2)));
                    return slow + slow2(q / 120 + s + 17) * .20 + lobes * (lobe - .7) * .30;
                }
                if (_Style < 1.5) return slow * .8 + slow2(q / 150 + s + 17) * .22;
                if (_Style < 2.5)
                    // Storm: long hard zigzags, a big snip and a small one.
                    return slow * .35 + facet(rot(q, .5 + k * .9) / float2(150, 105) + s) * 1.25 + facet(rot(q, 1.3 - k) / float2(64, 48) + s + 9) * .30;
                if (_Style < 3.5)
                    // Frost: many small facets, like broken ice.
                    return slow * .45 + facet(rot(q, -.35 - k) / float2(98, 78) + s) * .95 + facet(rot(q, .5 + k) / float2(40, 34) + s + 9) * .26;
                return slow * .5 + fbm(q / 90 + s) * .12;
            }

            float2 Hole(float2 q)
            {
                float hole = 40;
                float r = length(q), turn = atan2(q.y, q.x), ring = 298;
                float n = _Style < .5 ? 30 : _Style < 1.5 ? 36 : _Style < 2.5 ? 40 : _Style < 3.5 ? 48 : 40;
                float a = turn / 6.2831853 * n;
                float cell = floor(a);
                float2 m = float2((a - cell - .5) * 6.2831853 / n * ring, r - ring);
                float flip = fmod(abs(cell), 2) < .5 ? 1 : -1;
                if (_Style < .5) hole = leaf(rot(float2(m.x + 13, m.y * flip), .5), 28, 5.6);
                else if (_Style < 1.5) hole = abs(length(m) - 8) - 2.2;
                else if (_Style < 2.5) { float2 l = rot(m, flip * .5); hole = max(abs(l.x) - 17, abs(l.y) - 3); }
                else if (_Style < 3.5) hole = (abs(m.x) + abs(m.y) * (flip > 0 ? .62 : 1.25) - 11) * .75;
                else hole = max(abs(m.x) - 14, abs(m.y) - 2.4);
                return hole;
            }

            float4 bake(v2f_img i) : SV_Target
            {
                // Texture up is stage up; design px run down.
                float2 p = float2(_Rect.x + i.uv.x * _Rect.z, _Rect.y + (1 - i.uv.y) * _Rect.w);
                float2 q = float2(p.x - _Mid.x, (p.y - _Mid.y) / _Mid.z);
                float steps;
                float ground = _Mid.w + .5 + Ground(q, steps);
                float calm = saturate(steps * 1.5);          // the lit sheet itself is never cut
                // The highest sheet whose own cut still covers this spot, and how far its edge and the next one's are.
                float k = floor(ground) + 2, sheet = k - 5, below = 1, above = 1, last = 1;
                [unroll] for (int n = 0; n < 5; n++)
                {
                    float own = ground + Cut(q, k) * calm - k;
                    if (own > 0) { sheet = k; below = own; above = last; break; }
                    last = max(-own, 1e-4);
                    k -= 1;
                }
                float h = sheet + below / (below + above);
                h = clamp(h, .2, 15.8);
                return float4(h / 16, saturate(.5 + Hole(q).x / 80), 0, 1);
            }
        ENDCG
        }

        Pass
        {
            Name "Draw"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.0
            #include "PaperLight.cginc"

            sampler2D _Relief;
            float4 _Relief_TexelSize;
            float _Zoom;                 // screen px per design px
            // Sheets by how far they are from the lit one: colour of the face.
            float4 _Sheets[10];
            float4 _Edge;                // the card's cut side
            float4 _Dark;                // what the shadows and the far corners sink to
            float4 _Look;                // card thickness, shadow length, shadow depth, lip strength
            float4 _Under;               // the light under the paper (rgb), strength

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.p = float2(w.x * 100 + 640, 360 - w.y * 100);
                return o;
            }

            float2 UV(float2 p) { return float2((p.x - _Rect.x) / _Rect.z, 1 - (p.y - _Rect.y) / _Rect.w); }

            float Waves(float2 p)
            {
                float h = 0;
                [loop] for (int i = 0; i < (int)_PaperCount.y; i++)
                {
                    float r = PaperFar(p, _PaperWaveAt[i].xy);
                    if (_PaperWaveOf[i].y < .5)
                    {
                        // A ring running out.
                        float u = (r - _PaperWaveAt[i].z) / max(1, _PaperWaveAt[i].w);
                        h += _PaperWaveOf[i].x * exp(-u * u);
                    }
                    else
                    {
                        // A pit pressed in, or a heap pushed up, with a soft rim.
                        float u = r / max(1, _PaperWaveAt[i].z);
                        h += _PaperWaveOf[i].x * (1 - smoothstep(.35, 1, u));
                    }
                }
                return h;
            }

            float Fast(float2 p) { return tex2Dlod(_Relief, float4(UV(p), 0, 0)).r * 16 + Waves(p); }

            // Four taps weighted as a cubic: the edges stay smooth curves when the texture is drawn larger than it is.
            float Smooth(float2 p)
            {
                float2 uv = UV(p) * _Relief_TexelSize.zw - .5;
                float2 f = frac(uv); uv -= f;
                float2 w0 = (1 - f) * (1 - f) * (1 - f) / 6;
                float2 w1 = (4 - 6 * f * f + 3 * f * f * f) / 6;
                float2 w3 = f * f * f / 6;
                float2 w2 = 1 - w0 - w1 - w3;
                float2 s0 = w0 + w1, s1 = w2 + w3;
                float2 t0 = (uv - .5 + w1 / s0) * _Relief_TexelSize.xy, t1 = (uv + 1.5 + w3 / s1) * _Relief_TexelSize.xy;
                float a = tex2Dlod(_Relief, float4(t0.x, t0.y, 0, 0)).r * s0.x + tex2Dlod(_Relief, float4(t1.x, t0.y, 0, 0)).r * s1.x;
                float b = tex2Dlod(_Relief, float4(t0.x, t1.y, 0, 0)).r * s0.x + tex2Dlod(_Relief, float4(t1.x, t1.y, 0, 0)).r * s1.x;
                return (a * s0.y + b * s1.y) * 16 + Waves(p);
            }

            float3 Face(float sheet, float tint, float fall)
            {
                float far = min(9, abs(sheet - _Mid.w));
                int k = (int)far;
                // Far from the light a pale sheet is a deeper card, not a grey one.
                float3 c = lerp(_Sheets[k].rgb, _Sheets[min(9, k + 3)].rgb, .75 * (1 - saturate(fall * 1.7)));
                // Neighbouring sheets are never the same card.
                float odd = hash21(float2(sheet * 3.1, _Seed)) - .5;
                return c * (1 + .07 * odd + .10 * (tint - .5));
            }

            // The floor at one spot; `edge`: how far the nearest cut edge is, in px.
            float3 Look(float2 p, float px, out float edge)
            {
                float2 raw = tex2Dlod(_Relief, float4(UV(p), 0, 0)).rg;
                float tint = vnoise(p / 310 + _Seed * 3.1);
                float H = Smooth(p);
                float e = 2.2;
                float2 g = float2(Smooth(p + float2(e, 0)) - Smooth(p - float2(e, 0)), Smooth(p + float2(0, e)) - Smooth(p - float2(0, e))) / (2 * e);
                float len = max(length(g), 1e-4);
                float2 up = g / len;                            // toward the higher sheet
                float sheet = floor(H), f = H - sheet;
                float below = f / len, above = (1 - f) / len;   // px to this sheet's own edge, and to the next sheet's
                edge = min(below, above);

                // The light in the middle, and the way to it on the floor.
                float2 to = _PaperMid.xy - p;
                float dist = length(to / float2(1, _Mid.z));
                float2 dir = to / max(1, length(to));
                float fall = PaperFall(p);

                float3 face = Face(sheet, tint, fall);
                float3 next = Face(sheet + 1, tint, fall);
                float bright = saturate(fall * 1.6);

                // How much light reaches this spot: the shadow a higher sheet throws outward, away from the light. Its
                // length is where the way to the light first meets that sheet, found between two looks.
                float shade = 0, was = H - sheet - 1, at = 0;
                [unroll] for (int k = 1; k <= 10; k++)
                {
                    float d = _Look.y * k / 10.0;
                    float over = Fast(p + dir * d) - sheet - 1;
                    if (over > 0)
                    {
                        float hit = lerp(at, d, saturate(-was / max(1e-4, over - was)));
                        shade = 1 - smoothstep(.12, 1, hit / _Look.y);
                        break;
                    }
                    was = over; at = d;
                }
                // And the soft dark at the foot of any higher sheet.
                float foot = exp(-above / 9) * .5;
                float dark = saturate(1 - _Look.z * shade) * (1 - foot);

                float3 lit = _PaperSun.rgb * (_PaperSun.w * fall);
                float3 amb = _Dark.rgb;
                float3 lamps = 0;
                float edgeLamp = 0;
                float3 edgeCol = 0;
                [loop] for (int n = 0; n < (int)_PaperCount.x; n++)
                {
                    float2 lt = _PaperLampAt[n].xy - p;
                    float power = PaperLampPower(n, p);
                    lamps += _PaperLampCol[n].rgb * power;
                    float2 l = lt / max(1, length(lt));
                    edgeCol += _PaperLampCol[n].rgb * power * (.35 + .65 * saturate(dot(-up, l)));
                }
                // Light running out under the sheets: it leaks from under every edge it passes.
                float3 leak = 0;
                [loop] for (int m = 0; m < (int)_PaperCount.z; m++)
                {
                    float u = (PaperFar(p, _PaperRunAt[m].xy) - _PaperRunAt[m].z) / max(1, _PaperRunAt[m].w);
                    leak += _PaperRunCol[m].rgb * _PaperRunCol[m].w * exp(-u * u);
                }
                float3 col = face * (amb + lit * dark);
                // Paper lets a little of the light through: warmer and clearer near the middle, palest right under the masks.
                float core = exp(-dist * dist / 62000.0) * dark;
                col += face * face * _PaperSun.rgb * (.20 * fall * fall + .34 * core);
                col = lerp(col, _Edge.rgb * 1.08, .22 * core);
                // It stays calm even in the middle, so a spell's light has room over it.
                float peak = max(col.r, max(col.g, col.b));
                col *= (peak < .56 ? peak : .56 + .25 * (1 - exp(-(peak - .56) / .25))) / max(peak, 1e-4);
                col += face * lamps * (.35 + .65 * dark);
                col += (face * .5 + .5) * leak * (exp(-above / 13) * 1.05 + .10);

                // The lip: this sheet's own edge catches the light along the rim.
                float lipW = 1.3 + .5 * px;
                float lip = 1 - smoothstep(lipW - .7 * px, lipW + .7 * px, below);
                float toward = saturate(dot(-up, dir) * .5 + .5);
                float3 lipCol = lerp(face * 1.5 + .03, _Edge.rgb, .12 + .6 * bright) * (amb * 1.25 + lit * lerp(.55, 1.15, toward) + edgeCol * 1.2 + leak * .9);
                col = lerp(col, lipCol, lip * _Look.w);

                // The card's cut side, seen where the next sheet stands behind (higher on the screen).
                float seen = saturate(-up.y * 1.25) * _Look.x;
                float side = 1 - smoothstep(seen - .7 * px, seen + .7 * px, above);
                side *= step(.35, seen);
                float faceLight = saturate(dot(-up, dir));
                float3 sideCol = lerp(next * 1.3 + .02, _Edge.rgb, .14 + .5 * bright) * (amb * .85 + lit * (.12 + 1.05 * faceLight) + edgeCol * 1.35 + leak * .8);
                // Two plies: a thin darker seam halfway down the card.
                float seam = 1 - smoothstep(.35 * px, 1.1 * px, abs(above - seen * .55));
                sideCol *= 1 - .22 * seam;
                col = lerp(col, sideCol, side);

                // Holes punched through to the light under the floor.
                float hole = (raw.g - .5) * 80;
                float inHole = 1 - smoothstep(-.7 * px, .7 * px, hole);
                float lipH = 1 - smoothstep(.8 * px, 2.2 * px, abs(hole - 1.2));
                float wall = 1 - smoothstep(0, 3.2, (tex2Dlod(_Relief, float4(UV(p - float2(0, 2.6)), 0, 0)).g - .5) * -80);
                float3 underCol = _Under.rgb * _Under.w + leak * 1.4;
                col += underCol * exp(-max(0, hole) / 9) * .10;
                col = lerp(col, underCol * lerp(1, .62, wall), inHole);
                col = lerp(col, _Edge.rgb * (.55 + .75 * fall), lipH * .55 * (1 - inHole));

                // A soft shoulder: the middle glows without bleaching to one flat yellow.
                float top = max(col.r, max(col.g, col.b));
                float eased = top < .72 ? top : .72 + .28 * (1 - exp(-(top - .72) / .28));
                col = lerp(col * (eased / max(top, 1e-4)), eased.xxx, .16 * saturate((top - .9) * 1.2));
                return saturate(col);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float px = 1 / max(.2, _Zoom);                 // one screen pixel in design px
                float edge;
                float3 col = Look(i.p, px, edge);
                // Only a pixel a cut edge runs through is looked at again, at four corners of itself: soft edges everywhere
                // for the price of a few of them.
                [branch] if (edge < px * 1.15)
                {
                    float3 sum = 0;
                    [loop] for (int n = 0; n < 4; n++)
                    {
                        float2 o = n == 0 ? float2(-.375, -.125) : n == 1 ? float2(.125, -.375) : n == 2 ? float2(.375, .125) : float2(-.125, .375);
                        float e2;
                        sum += Look(i.p + o * px, px, e2);
                    }
                    col = sum * .25;
                }
                return fixed4(col, 1);
            }
        ENDCG
        }
    }
}
