// The climb's paper field (Game/Fx/PaperField.cs, 2026-12-22, his "maybe even an isometric view"): the fight seen from above
// at an angle. One road, two or three (Game/Fx/FieldPlan.cs) come from far gates, round a deep cut with the light in it, to
// the landing where the masks hang. Everything is cut sheets lying on each other: every sheet is a shape of its own on
// the floor, lifted by its height, so its cut side shows wherever it faces the eye.
//   Pass 0 (Bake): once a floor, three textures in floor space (stage px): for each of the ten sheets how far the nearest
//   edge is, in stage px (over 0: card, under 0: none), the same for the slots cut along the roads, and where the cut is.
//   Pass 1 (Draw): each pixel goes down through the sheets from the highest until one is there: its face, its cut side,
//   or the dark between it and the next. Light, waves and what spells do come from PaperLight.cginc.
// No grain; every edge is soft by one pixel's own size.
Shader "Drakepg/PaperField"
{
    Properties
    {
        _Style ("Place: 0 wood, 1 fen, 2 storm, 3 frost", Float) = 0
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
        float4 _Rect;        // the part of the stage baked: x0, y0, w, h
        float4 _Field;       // the masks' floor x, y; the side of the square the roads run round (one or three roads: how far
                             // out the road turns away); how flat the floor lies
        float4 _Way;         // road width, corner radius, landing radius, how bright the landing is
        float4 _Plan;        // how many roads; one or three: how far behind the gates stand, round the bend and straight ahead;
                             // how wide the light burns at the bottom
        float4 _Oval;        // one or three: the cut behind the front road, its middle and half its sizes
        float4 _More;        // how deep that cut goes (1: as the square one); how wide the road straight ahead is
        float _Style, _Seed;

        #define SHEETS 10
        #define ROAD 6

        float hash21(float2 p)
        {
            p = p - 289.0 * floor(p / 289.0);
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float vnoise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            float2 u = f * f * f * (f * (f * 6 - 15) + 10);
            return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x),
                        lerp(hash21(i + float2(0, 1)), hash21(i + 1), u.x), u.y);
        }

        float smin(float a, float b, float k) { float h = max(k - abs(a - b), 0) / k; return min(a, b) - h * h * k * .25; }

        // Stage px to the floor, from the masks: x to the right, y toward the eye.
        float2 OnFloor(float2 p) { return float2(p.x - _Field.x, (p.y - _Field.y) / _Field.w); }

        // The square's own ways: u up the right road, v up the left one.
        float2 Ways(float2 f) { return float2(f.x - f.y, -f.x - f.y) * .70710678; }

        // How far out from the middle line of the roads (under 0: toward the cut), and which way out points (under 0: up).
        float Off(float2 w, out float faces)
        {
            float r = _Way.y;
            float2 p = w - _Field.z * .5, q = abs(p) - (_Field.z * .5 - r), s = float2(p.x < 0 ? -1 : 1, p.y < 0 ? -1 : 1);
            float2 n = max(q, 0);
            float l = length(n);
            n = l > 1e-3 ? n / l : (q.x > q.y ? float2(1, 0) : float2(0, 1));
            n *= s;
            faces = -(n.x + n.y) * .70710678;
            return l + min(max(q.x, q.y), 0) - r;
        }

        // --- One road or three: along the front, round a bend and straight away to a gate; three: the same on the other side,
        // and one straight ahead from the landing. ---
        #define SQUARE (_Plan.x > 1.5 && _Plan.x < 2.5)
        #define THREE (_Plan.x > 2.5)

        float Fold(float2 f) { return THREE ? abs(f.x) : f.x; }

        // How far out past the middle line of the front road (under 0: behind it, where the cut is).
        float Bend(float2 f)
        {
            float2 p = float2(Fold(f) - _Field.z, f.y) + _Way.y;
            return length(max(p, 0)) + min(max(p.x, p.y), 0) - _Way.y;
        }

        // How far from the edge of the nearest road (under 0: on it).
        float Beside(float2 f)
        {
            float r = _Way.y, x = Fold(f);
            float2 p = float2(x - _Field.z, f.y) + r;
            float d = min(length(float2(x - clamp(x, 0, _Field.z - r), f.y)), length(float2(x - _Field.z, f.y - clamp(f.y, -_Plan.y, -r))));
            if (p.x > 0 && p.y > 0) d = min(d, abs(length(p) - r));
            d -= _Way.x * .5;
            if (THREE) d = min(d, length(float2(f.x, f.y - clamp(f.y, -_Plan.z, 0))) - _More.y * .5);
            return d;
        }

        // How far inside the oval the cut lies in.
        float Oval(float2 f) { return (1 - length((float2(Fold(f), f.y) - _Oval.xy) / _Oval.zw)) * min(_Oval.z, _Oval.w); }

        // How far into the cut (under 0: not in it): behind the front road, inside the oval, off every road; no sharp corners.
        float Hollow(float2 f, float beside) { return smin(min(beside, -Bend(f) - _Way.x * .5), Oval(f), 150); }
        ENDCG

        Pass
        {
            Name "Bake"
            Tags { "LightMode"="PaperBake" }
        CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bake
            #pragma target 4.0
            float _Which;
            float4 _PaperOut;    // where the light ends (PaperLight.cginc); w: how far up the roads, 0 nowhere
            float4 _PaperWays;   // z: how far up the road straight ahead

            float2 rot(float2 p, float a) { float s = sin(a), c = cos(a); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }
            float slow2(float2 p) { return .62 * (vnoise(p) - .5) + .3 * (vnoise(rot(p, .73) * 2.03 + 11.7) - .5); }

            float facet(float2 p)
            {
                float2 t = p + (p.x + p.y) * .366025404;
                float2 i = floor(t), f = t - i;
                bool right = f.x > f.y;
                float a = hash21(i), b = hash21(i + (right ? float2(1, 0) : float2(0, 1))), c = hash21(i + 1);
                return (right ? a * (1 - f.x) + b * (f.x - f.y) + c * f.y : a * (1 - f.y) + b * (f.y - f.x) + c * f.x) - .5;
            }

            // How a sheet's edge wavers from the line it follows, in floor px: the cut of the place.
            float Cut(float2 f, float k)
            {
                float2 s = float2(k * 7.31 + _Seed * 2.7, k * 3.17 + _Seed * 9.1);
                float slow = slow2(f / 300 + s) * 74;
                if (_Style < .5)
                {
                    // Wood: long hand-cut waves; every other sheet with round lobes and a nick between them.
                    float lobes = fmod(k, 2) < .5 ? 1 : 0;
                    float t = f.x / 118 + f.y / 164;
                    // Round an oval cut the lobes go round it: along an edge they would tear it into long thin slivers.
                    if (!SQUARE) t = atan2((f.y - _Oval.y) / _Oval.w, (Fold(f) - _Oval.x) / _Oval.z) * 4.7746483;
                    t += slow2(f / 240 + s + 5) * 1.5 + k * .37;
                    float lobe = sqrt(saturate(1 - pow(abs(frac(t) * 2 - 1), 2.2)));
                    return slow + slow2(f / 110 + s + 17) * 20 + lobes * (lobe - .7) * 26;
                }
                if (_Style < 1.5) return slow * .9 + slow2(f / 150 + s + 17) * 24;
                if (_Style < 2.5) return slow * .3 + facet(rot(f, .5 + k * .9) / float2(150, 105) + s) * 84 + facet(rot(f, 1.3 - k) / float2(64, 48) + s + 9) * 20;
                return slow * .4 + facet(rot(f, -.35 - k) / float2(98, 78) + s) * 66 + facet(rot(f, .5 + k) / float2(40, 34) + s + 9) * 18;
            }

            static const float Deep[7] = { 0, 318, 250, 184, 120, 58, 0 };         // how far into the cut sheets 1 to 6 reach
            static const float Drop[7] = { 0, 610, 470, 340, 222, 112, 14 };       // how far out in front
            static const float Hill[11] = { 0, 0, 0, 0, 0, 0, 0, 16, 128, 262, 420 }; // where sheets 7 to 10 begin behind

            static const float Rim[11] = { 0, 0, 0, 0, 0, 0, 0, -30, 92, 214, 362 }; // and behind an oval cut

            // The way off the roads points here: 1 toward the eye, 0 to the side, -1 away.
            float Faces(float2 f)
            {
                float r = _Way.y, x = Fold(f);
                float2 p = float2(x - _Field.z, f.y) + r, l = f - float2(0, 6), n;
                if (p.y > 0) n = p.x > 0 ? (length(p) < r ? -p : p) : float2(0, f.y);   // along the front, and round the bend
                else n = float2(x - _Field.z, min(f.y + _Plan.y, 0));                   // beside the road away, and behind its gate
                // Round the landing: from its middle.
                return lerp(l.y / max(1, length(l)), n.y / max(1, length(n)), smoothstep(-90, 90, length(l) - _Way.z - Beside(f)));
            }

            // Sheet k where there is one road, or three.
            float SheetBent(float2 f, int k)
            {
                float land = length(f - float2(0, 6)) - _Way.z, beside = Beside(f), own = Cut(f, k), e = Bend(f);
                float past = smin(beside, land, 120), faces = Faces(f), round_ = max(past, 0) + _Way.z;
                if (k > ROAD)
                {
                    // Hills stand on the far side of everything: beside and behind the roads, but never in front, and past the cut.
                    float side = max((.30 - (k - 7) * .13 - faces) * round_ + own * .8, -e - 20);
                    float back = max(-Oval(f) - Rim[k] + own * .6, e - 20);
                    return min(past - Hill[k] + own * lerp(.55, 1, saturate((k - 7) / 2.0)), min(side, back));
                }
                float inside = Deep[k] * _More.x - Hollow(f, smin(beside, land, 90)) + own * (k == ROAD ? .16 : .62);
                float outside = max(Drop[k] - past + own * (k == ROAD ? .2 : 1), max((.02 - faces) * round_, -e - 20));
                return min(inside, outside);
            }

            // Sheet k at a floor spot: over 0 inside the card, in floor px (not yet a true distance).
            float Sheet(float2 f, int k)
            {
                if (!SQUARE) return SheetBent(f, k);
                float faces, e = Off(Ways(f), faces);
                float land = length(f - float2(0, 6)) - _Way.z;
                float cut = smin(-e - _Way.x * .5, land, 90);           // into the cut
                float past = smin(e - _Way.x * .5, land, 120);          // out past the roads
                float own = Cut(f, k), round_ = max(e + _Way.y, 60);    // how far out from the corner's middle
                // The hills stand behind and come round to the sides, each higher one less far.
                if (k > ROAD) return min(past - Hill[k] + own * lerp(.55, 1, saturate((k - 7) / 2.0)), (.30 - (k - 7) * .13 - faces) * round_ + own * .8);
                float inside = Deep[k] - cut + own * (k == ROAD ? .16 : .62);
                // In front the ground falls away; behind, everything lies under the hills.
                float outside = max(Drop[k] - past + own * (k == ROAD ? .2 : 1), (.02 - faces) * round_);
                return min(inside, outside);
            }

            float leaf(float2 p, float l, float w)
            {
                float t = saturate(p.x / l);
                return max(max(-p.x, p.x - l), (abs(p.y) - w * sin(3.14159 * pow(t, .8))) * .8);
            }

            // Half a lightning bolt: from its far tip to past the middle, where the other half begins.
            float spike(float2 q)
            {
                float t = saturate((q.x + 31) / 38);
                return max(max(-31 - q.x, q.x - 7), (abs(q.y - lerp(5, -4, t)) - 6.4 * t) * .95);
            }

            // One slot, `m` from its middle (x along the road, y across it).
            float OneSlot(float2 m, float even)
            {
                if (_Style < .5) return leaf(rot(float2(m.x + 24, m.y * even), .30), 50, 8.5);
                if (_Style < 1.5) return length(m * float2(.62, 1)) - 7.5;
                if (_Style < 2.5) return min(spike(float2(m.x, m.y * even)), spike(float2(-m.x, -m.y * even)));
                return (abs(m.x) * (even > 0 ? .42 : 1) + abs(m.y) - 11) * .8;
            }

            // The same slots where there is one road, or three: along the straight parts of each.
            float SlotBent(float2 f)
            {
                float r = _Way.y, x = Fold(f);
                // How far along this road, across it, where its slots begin and stop, and where its light ends.
                float along, across, lo, hi, end;
                float wide = _Way.x;
                if (THREE && abs(f.x) < _More.y * .5 + 40 && f.y < 0) { along = -f.y; across = f.x; lo = _Way.z + 60; hi = _Plan.z - 70; end = _PaperWays.z; wide = _More.y; }
                else if (f.y > -_Way.x && x < _Field.z - r + 20) { along = x; across = f.y; lo = _Way.z + 60; hi = _Field.z - r - 6; end = -9999; }
                else if (x > _Field.z - _Way.x && f.y < -r + 20) { along = -f.y; across = x - _Field.z; lo = r + 6; hi = _Plan.y - 70; end = _PaperOut.w; }
                else return -26;
                float period = _Style < .5 ? 92 : _Style < 1.5 ? 74 : _Style < 2.5 ? 86 : 78, cell = floor(along / period), d = 400, in_ = wide * .5 - 25;
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float c = cell + i, at = (c + .5) * period;
                    if (at - 30 < lo || at + 30 > hi || (_PaperOut.w > 0 && abs(at - end) < 64)) continue;
                    d = min(d, OneSlot(float2(along - at, abs(across) - in_), fmod(abs(c), 2) < .5 ? 1 : -1));
                }
                if (_PaperOut.w > 0 && end > 0)
                {
                    float2 o = float2(across, along - end);
                    float gap = (wide - 34) / 3;
                    o.x -= clamp(round(o.x / gap), -1, 1) * gap;
                    d = min(d, length(max(abs(o) - float2(gap * .5 - 11, 1.5), 0)) - 4);
                }
                return max(-d, -26);
            }

            // The slots along both edges of the roads: the light under the floor shows through them. Over 0: in a slot.
            float Slot(float2 f)
            {
                if (!SQUARE) return SlotBent(f);
                float2 w = Ways(f), p = w - _Field.z * .5;
                bool steep = abs(p.x) > abs(p.y);
                float across = (steep ? abs(p.x) : abs(p.y)) - _Field.z * .5, along = steep ? p.y : p.x, in_ = _Way.x * .5 - 25;
                float leg = (steep ? p.x : p.y) < 0 ? -1 : 1, side = across > 0 ? 1 : -1;
                float period = _Style < .5 ? 92 : _Style < 1.5 ? 74 : _Style < 2.5 ? 86 : 78;
                float cell = floor(along / period), d = 400;
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float c = cell + i, at = (c + .5) * period, off = leg * (_Field.z * .5 + side * in_);
                    // Whole ones only: none at the corners, on the landing or by its rim.
                    float2 wc = (steep ? float2(off, at) : float2(at, off)) + _Field.z * .5;
                    float2 fc = float2(wc.x - wc.y, -wc.x - wc.y) * .70710678;
                    if (abs(at) + 30 > _Field.z * .5 - _Way.y || length(fc - float2(0, 6)) - _Way.z < 66) continue;
                    // And none where the light ends: that line stands alone.
                    if (_PaperOut.w > 0 && leg > 0 && abs(at + _Field.z * .5 - _PaperOut.w) < 64) continue;
                    d = min(d, OneSlot(float2(along - at, abs(across) - in_), fmod(abs(c), 2) < .5 ? 1 : -1));
                }
                if (_PaperOut.w > 0)
                {
                    // The end of the light: three dashes across each road.
                    float2 o = w.x > w.y ? float2(w.x - _Field.z, w.y - _PaperOut.w) : float2(w.y - _Field.z, w.x - _PaperOut.w);
                    float gap = (_Way.x - 34) / 3;
                    o.x -= clamp(round(o.x / gap), -1, 1) * gap;
                    d = min(d, length(max(abs(o) - float2(gap * .5 - 11, 1.5), 0)) - 4);
                }
                // No farther than its glow goes: where one cell's slots end and the next one's begin there is no jump.
                return max(-d, -26);
            }

            // How far over the cut, in floor px (the last channel; under 0: beside it).
            float Over(float2 f)
            {
                float faces;
                return SQUARE ? -Off(Ways(f), faces) - _Way.x * .5 : Hollow(f, min(Beside(f), length(f - float2(0, 6)) - _Way.z));
            }

            float Any(float2 p, int k) { float2 f = OnFloor(p); return k > SHEETS ? Slot(f) : Sheet(f, k); }

            // For each of this texture's four a true distance in stage px near the edge: the value over its own slope. Loops, not
            // twenty copies of all of it: those took the compiler minutes.
            float4 bake(v2f_img i) : SV_Target
            {
                float2 p = float2(_Rect.x + i.uv.x * _Rect.z, _Rect.y + (1 - i.uv.y) * _Rect.w);
                int first = (int)_Which * 4 + 1;
                float4 far = 0;
                [loop] for (int c = 0; c < 4; c++)
                {
                    int k = first + c;
                    float d;
                    if (k > SHEETS + 1) d = Over(OnFloor(p));
                    else
                    {
                        float v = 0;
                        float2 g = 0;
                        [loop] for (int n = 0; n < 5; n++)
                        {
                            float2 way = n == 0 ? float2(0, 0) : n < 3 ? float2(n == 1 ? 1 : -1, 0) : float2(0, n == 3 ? 1 : -1);
                            float a = Any(p + way * .75, k);
                            if (n == 0) v = a;
                            g += way * a / 1.5;
                        }
                        float s = length(g);
                        d = v / max(s, .35);
                        // Where a sheet is only pushed out of the way its value climbs like a wall: near its edge that is the way
                        // to the edge, farther off there is no edge at all.
                        d = lerp(d, v / 2.5, smoothstep(2, 10, abs(d)) * smoothstep(3.5, 7, s));
                    }
                    far += clamp(d, -90, 90) * float4(c == 0, c == 1, c == 2, c == 3);
                }
                return far;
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

            sampler2D _SheetsA, _SheetsB, _SheetsC;     // sheets 1 to 4, 5 to 8, 9, 10, the slots and how far over the cut
            float _Zoom;                                // screen px per stage px
            float4 _Deep[7], _Drop[7], _Hill[11];       // colours: in the cut, out in front, behind; [6] the road
            float _Lift[11];                            // how high each sheet lies over the road, in stage px
            float4 _Edge, _Dark, _Under;                // the cut side; the shade; the light under it all (a: strength)
            float4 _Look;                               // card thickness, shadow length, shadow depth, lip

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = PaperStage(mul(unity_ObjectToWorld, v.vertex).xyz);
                return o;
            }

            float4 Uv(float2 p) { return float4((p.x - _Rect.x) / _Rect.z, 1 - (p.y - _Rect.y) / _Rect.w, 0, 0); }

            float D(int k, float2 p)
            {
                if (k < 5) { float4 a = tex2Dlod(_SheetsA, Uv(p)); return k == 1 ? a.x : k == 2 ? a.y : k == 3 ? a.z : a.w; }
                if (k < 9) { float4 b = tex2Dlod(_SheetsB, Uv(p)); return k == 5 ? b.x : k == 6 ? b.y : k == 7 ? b.z : b.w; }
                float4 c = tex2Dlod(_SheetsC, Uv(p));
                return k == 9 ? c.x : k == 10 ? c.y : c.z;
            }

            // The floor moving under a blow, in stage px of lift.
            float Waves(float2 p)
            {
                float h = 0;
                [loop] for (int i = 0; i < (int)_PaperCount.y; i++)
                {
                    float r = PaperFar(p, _PaperWaveAt[i].xy);
                    if (_PaperWaveOf[i].y < .5)
                    {
                        float u = (r - _PaperWaveAt[i].z) / max(1, _PaperWaveAt[i].w);
                        h += _PaperWaveOf[i].x * exp(-u * u);
                    }
                    else h += _PaperWaveOf[i].x * (1 - smoothstep(.35, 1, r / max(1, _PaperWaveAt[i].z)));
                }
                return h * 13;
            }

            struct Lit { float3 sun, lamps, edge, leak; float fall, cut, dark; float2 to; };

            // The light at a floor spot.
            Lit LightAt(float2 p)
            {
                Lit l;
                l.cut = tex2Dlod(_SheetsC, Uv(p)).w;               // over 0: over the cut
                l.fall = PaperFall(p);
                float2 pool = (p - _Field.xy) / float2(1, _Field.w) / (_Way.z * 1.7);
                l.sun = _PaperSun.rgb * (_PaperSun.w * max(l.fall, _Way.w * exp(-dot(pool, pool))));
                // Behind the end of the light: only what comes from under the floor goes on there.
                l.dark = smoothstep(-7, 7, PaperBehind(p)) * smoothstep(8, -8, l.cut);
                l.sun *= lerp(1, _PaperShaded.w, l.dark);
                float2 to = _PaperMid.xy - p;
                l.to = to / max(1, length(to));
                l.lamps = 0; l.edge = 0; l.leak = 0;
                [loop] for (int n = 0; n < (int)_PaperCount.x; n++)
                {
                    float power = PaperLampPower(n, p);
                    l.lamps += _PaperLampCol[n].rgb * power;
                }
                [loop] for (int m = 0; m < (int)_PaperCount.z; m++)
                {
                    float u = (PaperFar(p, _PaperRunAt[m].xy) - _PaperRunAt[m].z) / max(1, _PaperRunAt[m].w);
                    l.leak += _PaperRunCol[m].rgb * _PaperRunCol[m].w * exp(-u * u);
                }
                return l;
            }

            float3 Card(int k, float cut)
            {
                if (k > ROAD) return _Hill[k].rgb;
                if (k == ROAD) return _Deep[6].rgb;
                return cut > -20 ? _Deep[k].rgb : _Drop[k].rgb;
            }

            // The light under everything, deepest and brightest in the middle of the cut.
            float3 Bottom(float2 p)
            {
                float2 f = (p - _PaperMid.xy + float2(0, _Lift[0])) / float2(1, _Field.w);
                float r = saturate(length(f) / _Plan.w);
                float3 hot = lerp(_Under.rgb, 1, .62), rim = _Under.rgb * lerp(_Deep[1].rgb, 1, .35);
                return lerp(hot * 1.16, rim * 1.0, smoothstep(.05, 1, r)) * _Under.a;
            }

            float3 Shoulder(float3 col)
            {
                float top = max(col.r, max(col.g, col.b));
                float eased = top < .74 ? top : .74 + .26 * (1 - exp(-(top - .74) / .26));
                return lerp(col * (eased / max(top, 1e-4)), eased.xxx, .14 * saturate((top - .9) * 1.2));
            }

            float3 Field(float2 p, float px)
            {
                float zoom = 1 / px, left = 1;
                float3 col = 0;
                float wave = Waves(p);
                [unroll] for (int k = SHEETS; k >= 1; k--)
                {
                    float lift = _Lift[k] + wave, down = _Lift[k] - _Lift[k - 1], thick = min(_Look.x, down);
                    float2 q = p + float2(0, lift);
                    float face = D(k, q);
                    // Its side: the same shape a little lower, card first and then the dark under it.
                    float card = max(face, max(D(k, q - float2(0, thick * .5)), D(k, q - float2(0, thick))));
                    float under = max(card, max(D(k, q - float2(0, lerp(thick, down, .5))), D(k, q - float2(0, down))));
                    float aFace = saturate(.5 + face * zoom), aCard = saturate(.5 + card * zoom), aUnder = saturate(.5 + under * zoom);
                    [branch] if (left * aUnder > .003)
                    {
                        Lit l = LightAt(q);
                        bool inCut = k <= ROAD && l.cut > -26;
                        float3 base = Card(k, l.cut);
                        float tint = vnoise(q / 260 + k * 3.7 + _Seed) - .5;
                        base *= 1 + .10 * tint;

                        // --- The face ---
                        float3 top = 0;
                        [branch] if (aFace > .003)
                        {
                            float shade = 0;
                            if (k < SHEETS)
                            {
                                // The next sheet up throws its shade away from the light, and the foot of it is always a little dark.
                                float d1 = D(k + 1, q + l.to * _Look.y), d2 = D(k + 1, q);
                                shade = max(smoothstep(-_Look.y * .55, _Look.y * .75, d1) * _Look.z, exp(min(0, d2) / 9) * .42);
                            }
                            float3 lit = _Dark.rgb + l.sun * (1 - shade);
                            top = base * lit * (1 - .30 * shade);
                            // In the cut the light comes through the card from under it: the deeper, the brighter.
                            if (inCut && k < ROAD) top += base * _Under.rgb * (.50 - .075 * k) * (1 - .5 * shade);
                            top += base * l.lamps * (.55 + .45 * (1 - shade)) + (base * .5 + .5) * l.leak * .16;
                            // Its own edge catches the light: a fine pale line.
                            float lipW = 1.1 + .6 * px;
                            float lip = 1 - smoothstep(lipW - .7 * px, lipW + .7 * px, face);
                            float3 lipCol = lerp(base * 1.5 + .04, _Edge.rgb, inCut ? .62 : .30) * (_Dark.rgb * 1.1 + l.sun * 1.05 + l.lamps * 1.1 + l.leak);
                            top = lerp(top, lipCol, lip * _Look.w);
                            if (k == ROAD)
                            {
                                // The slots along the roads: the light under the floor, with the card's thickness on their far side.
                                float slot = D(11, q);
                                float in_ = saturate(.5 + slot * zoom);
                                float3 through = _Under.rgb * _Under.a * lerp(.92, .40, l.dark) + l.leak * 1.2;
                                float wall = 1 - saturate(.5 + (D(11, q - float2(0, 3.6))) * zoom);
                                float halo = saturate(1 + slot / 19);
                                top += _Under.rgb * halo * halo * .13 * (1 - in_) * (1 - .5 * l.dark);
                                top = lerp(top, lerp(through, base * 1.4 * _Under.rgb, wall * .75), in_);
                            }
                        }

                        // --- The cut side ---
                        float open = saturate(dot(l.to, float2(0, 1)) * .5 + .5);       // does it face the light
                        float3 sideLight = _Dark.rgb * 1.15 + l.sun * (inCut ? 1.55 : .42) + l.lamps * 1.25 + l.leak * 1.2;
                        float3 side = lerp(base * 1.35 + .03, _Edge.rgb, inCut ? .72 : .40) * sideLight;
                        // Two plies: a thin seam halfway down.
                        // --- The dark under it: in the cut light leaks out between the sheets ---
                        float3 dark = inCut ? base * _Under.rgb * .46 + base * l.sun * .22 : _Dark.rgb * base * .55;
                        dark += (base * .4 + .6) * l.leak * 1.15 + base * l.lamps * .5;

                        float3 mix = top * aFace + side * (aCard - aFace) + dark * (aUnder - aCard);
                        col += left * mix;
                        left *= 1 - aUnder;
                    }
                }
                [branch] if (left > .003)
                {
                    float2 q = p + float2(0, _Lift[0]);
                    Lit l = LightAt(q);
                    float3 ground = l.cut > 0 ? Bottom(p) + l.lamps * .3 : _Drop[0].rgb * (_Dark.rgb + l.sun);
                    if (l.cut > 0)
                    {
                        float d = D(1, q);
                        ground *= 1 - .20 * exp(min(0, d) / 16);
                    }
                    col += left * ground;
                }
                // The light hangs in the air over the cut.
                float2 a = (p - _PaperMid.xy - float2(0, 40)) / float2(1, .62) / (_Plan.w * .917);
                col += _Under.rgb * _PaperSun.rgb * .10 * exp(-dot(a, a));
                return saturate(Shoulder(col));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(Field(i.p, 1 / max(.2, _Zoom)), 1);
            }
        ENDCG
        }
    }
}
