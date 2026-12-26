// The shapes of Resources/Fx/RoadInk.shader. Written in what HLSL and GLSL have in common, so that they can be looked at outside of Unity too:
// every number with its point, no loop with a gradient in it. All sizes are stage px, y up, a distance is how far inside the edge a spot lies.
#ifndef ROAD_INK_INCLUDED
#define ROAD_INK_INCLUDED

#define TAU 6.2831853
#define SHAPE _Of.x
#define SIZE _Of.y
#define AGE _Of.z
#define U _Of.w
#define SEED _Go.x
#define COUNT _Go.y
#define OPEN _Go.z
#define LAMP _Lamp.xy
#define LINE _How.z

GLOBAL float PX;        // stage px in one px of the screen
GLOBAL float4 C;        // what is painted so far, its colour times its cover

float hash1(float2 p)
{
    p = p - 289.0 * floor(p / 289.0);
    p = frac(p * float2(123.34, 456.21));
    p += float2(1.0, 1.0) * dot(p, p + float2(45.32, 45.32));
    return frac(p.x * p.y);
}
float noise1(float2 p)
{
    float2 i = floor(p), f = frac(p), u = f * f * (float2(3.0, 3.0) - 2.0 * f);
    return lerp(lerp(hash1(i), hash1(i + float2(1.0, 0.0)), u.x), lerp(hash1(i + float2(0.0, 1.0)), hash1(i + float2(1.0, 1.0)), u.x), u.y);
}
float wob(float x, float row) { return noise1(float2(x, row * 7.13 + SEED * 3.7)) * 2.0 - 1.0; }
float2 turned(float2 p, float a) { float s = sin(a), c = cos(a); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }
float wrapped(float c, float n) { return c - n * floor(c / n); }
// A new picture so many times a second: only for lightning, which jumps. What burns flows with AGE.
float Boil(float rate) { return floor(AGE * rate) / rate; }

// How far to the right of the way from a to b.
float Beside(float2 p, float2 a, float2 b) { float2 d = normalize(b - a); return (p.x - a.x) * d.y - (p.y - a.y) * d.x; }
float Seg(float2 p, float2 a, float2 b)
{
    float2 d = b - a;
    return length(p - a - d * saturate(dot(p - a, d) / max(0.001, dot(d, d))));
}
// A leaf from the origin along +x: two arcs, a point at both ends.
float LeafAt(float2 p, float l, float w)
{
    float r = (l * l * 0.25 + w * w) / (2.0 * max(0.1, w));
    return r - length(float2(p.x - l * 0.5, abs(p.y) + r - w));
}

// --- Paint ---

float Cov(float d) { return saturate(0.5 + d / PX); }
void Lay(float3 ink, float d) { C = lerp(C, float4(ink, 1.0), Cov(d)); }
void Veil(float3 ink, float much, float d) { C = lerp(C, float4(ink, 1.0), Cov(d) * much); }
// A solid thing: its line, its colour, its side in the shade and its side in the light.
void Body(float d, float dark, float lit)
{
    Lay(_Ink[0].rgb, d + LINE);
    Lay(_Ink[2].rgb, d);
    Lay(_Ink[1].rgb, min(d, dark));
    Lay(_Ink[3].rgb, min(d, lit));
}
void Thin(float d, float wide) { Lay(_Ink[0].rgb, min(d, wide)); }

#if defined(INK_SOLID)

// The i-th of n that stand in a row, the outer ones first: so the middle one stands in front.
float InRow(float i, float n) { return (wrapped(i, 2.0) < 0.5 ? -1.0 : 1.0) * ((n - 1.0) * 0.5 - floor(i * 0.5)); }

// One crystal on its foot, l high and w to both sides.
void Crystal(float2 p, float floor_, float l, float w, float lean)
{
    float2 tip = float2(lean * w, l), a = float2(-w * 0.70, 0.0), b = float2(-w, l * 0.56), c = float2(w, l * 0.48), d = float2(w * 0.74, 0.0);
    float in_ = min(min(Beside(p, a, b), Beside(p, b, tip)), min(Beside(p, tip, c), Beside(p, c, d)));
    in_ = min(in_, floor_);
    float2 foot = float2(-w * 0.18, 0.0);
    float ridge = Beside(p, foot, tip);
    Body(in_, -ridge, min(ridge - w * 0.52, p.y - l * 0.10));
}

void Spikes(float2 q)
{
    float n = clamp(floor(COUNT + 0.5), 1.0, 7.0);
    for (int i = 0; i < 7; i++)
    {
        if (float(i) >= n) break;
        float m = InRow(float(i), n), h = hash1(float2(float(i) + 3.0, SEED)), g = hash1(float2(float(i) + 13.0, SEED));
        float l = SIZE * (1.0 - 0.17 * abs(m)) * (0.74 + 0.34 * h), up = saturate(OPEN * 1.2 - 0.1 * h);
        if (l * up < 7.0) continue;
        float2 p = turned(q - float2(m * SIZE * 0.215, 0.0), m * 0.19 + (h - 0.5) * 0.12);
        Crystal(p + float2(0.0, l * (1.0 - up)), q.y, l, SIZE * (0.105 + 0.035 * g), (h - 0.5) * 0.7);
    }
}

// Slabs of rock shoved up out of the road. _More.x 1: they run out in points.
void Rocks(float2 q)
{
    float n = clamp(floor(COUNT + 0.5), 1.0, 5.0);
    for (int i = 0; i < 5; i++)
    {
        if (float(i) >= n) break;
        float m = InRow(float(i), n), h = hash1(float2(float(i) + 5.0, SEED)), g = hash1(float2(float(i) + 17.0, SEED));
        float l = SIZE * (1.0 - 0.19 * abs(m)) * (0.66 + 0.36 * h), up = saturate(OPEN * 1.2 - 0.1 * h);
        if (l * up < 7.0) continue;
        float2 p = turned(q - float2(m * SIZE * 0.25, 0.0), m * 0.10 + (h - 0.5) * 0.14) + float2(0.0, l * (1.0 - up));
        float w = SIZE * (0.185 + 0.045 * g), top = l + p.x * (h - 0.5) * 0.45, taper = (1.0 - p.y / l) * w * 0.16;
        float c = w * 0.55, d, lit;
        if (_More.x > 0.5)
        {
            float2 tip = float2((h - 0.35) * w * 0.8, l * 1.12);
            d = min(Beside(p, float2(-w, l * 0.42), tip), Beside(p, tip, float2(w, l * 0.52)));
            d = min(d, min(w + taper - abs(p.x), q.y));
            lit = min(Beside(p, float2(w * 0.25, 0.0), tip), p.y - l * 0.22);
        }
        else
        {
            d = min(min(w + taper - abs(p.x), top - p.y), min((w - abs(p.x) + top - p.y - c) * 0.7071, q.y));
            lit = max(p.y - top + SIZE * 0.085, min(p.x - w * 0.62, p.y - l * 0.35));
        }
        float jag = 5.0 * (abs(frac(p.y / 34.0 + g) - 0.5) * 2.0 - 0.5);
        Body(d, -(p.x + w * 0.42 + jag), lit);
        // A crack in from one edge, never twice at the same place; moss on one of them.
        float flip = g > 0.5 ? 1.0 : -1.0;
        float2 k = float2((p.x * flip + w * 0.98) / w, (p.y - l * (0.30 + 0.45 * hash1(float2(float(i) + 29.0, SEED)))) / w);
        float crack = min(Seg(k, float2(0.0, 0.10), float2(0.46, -0.06)), Seg(k, float2(0.46, -0.06), float2(0.66, -0.44)));
        if (h > 0.45) crack = min(crack, Seg(k, float2(0.46, -0.06), float2(0.88, 0.14)));
        Thin(d, 1.5 - crack * w);
        if (_More.x < 0.5 && g > 0.62) Lay(_Ink[4].rgb, min(d, p.y - top + SIZE * (0.05 + 0.045 * abs(frac(p.x / (w * 0.62) + g) * 2.0 - 1.0))));
    }
}

void Leaf(float2 p, float l, float w)
{
    float d = LeafAt(p, l, w);
    Lay(_Ink[0].rgb, d + LINE * 0.85);
    Lay(_Ink[2].rgb, d);
    // The half away from the light is darker.
    float side = p.y * (LAMP.y - LAMP.x * 0.2 > 0.0 ? 1.0 : -1.0);
    Lay(_Ink[1].rgb, min(d, -side));
    Lay(_Ink[3].rgb, min(d - w * 0.30, side - w * 0.18));
}

// Thorns out of the road, bent, a leaf on every other one.
void Horns(float2 q)
{
    float n = clamp(floor(COUNT + 0.5), 1.0, 7.0);
    for (int i = 0; i < 7; i++)
    {
        if (float(i) >= n) break;
        float m = InRow(float(i), n), h = hash1(float2(float(i), SEED)), up = saturate(OPEN * 1.25 - 0.12 * h);
        float l = SIZE * (1.0 - 0.15 * abs(m)) * (0.78 + 0.30 * h);
        if (l * up < 7.0) continue;
        float2 p = turned(q - float2(m * SIZE * 0.20, 0.0), m * 0.24 + (h - 0.5) * 0.22) + float2(0.0, l * (1.0 - up));
        float way = h > 0.5 ? 1.0 : -1.0, y = saturate(p.y / l), mid = way * SIZE * 0.20 * y * y, w = SIZE * (0.125 + 0.03 * h) * pow(max(0.0, 1.0 - y), 0.85);
        // Past its end it goes on thinner than nothing: so its line runs out in a point too.
        if (p.y > l) { mid = way * SIZE * (0.20 + 0.40 * (p.y / l - 1.0)); w = (l - p.y) * 0.30; }
        float x = p.x - mid, d = min((w - abs(x)) * 0.90, q.y);
        // A prickle on its outer side.
        float2 k = p - float2(way * SIZE * 0.20 * 0.30 - way * w * 0.55, l * 0.52);
        k.x *= -way;
        d = max(d, min(min(Beside(k, float2(0.0, SIZE * 0.085), float2(SIZE * 0.135, SIZE * 0.10)), Beside(k, float2(SIZE * 0.135, SIZE * 0.10), float2(0.0, -SIZE * 0.05))), k.x + 2.0));
        if (h > 0.35) Leaf(turned(p - float2(way * SIZE * 0.05, l * 0.40), -(way > 0.0 ? 2.45 : 0.70)), SIZE * 0.30, SIZE * 0.075);
        Body(d, -(x + w * 0.10), x - w * 0.42);
    }
}

// A tangle of briars: arches out of the road, thorns along them, leaves.
void Bramble(float2 q)
{
    for (int i = 0; i < 4; i++)
    {
        float h = hash1(float2(float(i) + 7.0, SEED)), r0 = SIZE * (0.34 + 0.17 * h) * saturate(OPEN * 1.15 - 0.1 * h);
        if (r0 < 6.0) continue;
        float2 p = q - float2((float(i) - 1.5) * SIZE * 0.25, (h - 0.75) * SIZE * 0.16);
        p.x *= 1.18 - 0.3 * h;
        float r = length(p), a = atan2(p.y, p.x), f = abs(frac(a * (9.0 + float(i)) / TAU + h) * 2.0 - 1.0);
        float w = SIZE * (0.040 + 0.095 * saturate(1.0 - f * 2.4)), off = r - r0;
        float d = min((w - abs(off)) * 0.75, q.y);
        Body(d, -off - SIZE * 0.006, min(off - SIZE * 0.010, SIZE * 0.038 - off));
    }
    for (int j = 0; j < 2; j++)
    {
        float h = hash1(float2(float(j) + 27.0, SEED)), l = SIZE * 0.24 * saturate(OPEN * 1.4 - 0.4);
        if (l < 6.0) continue;
        float2 at = float2((float(j) - 0.5) * SIZE * 0.52 + (h - 0.5) * SIZE * 0.1, SIZE * (0.22 + 0.20 * h));
        Leaf(turned(q - at, -(0.35 + 2.3 * h)), l, l * 0.27);
    }
}

// A boulder seen from the side it rolls on.
void Boulder(float2 q)
{
    float n = 9.0, a = atan2(q.y, q.x) / TAU * n, c = floor(a), S = SIZE * lerp(0.6, 1.0, OPEN);
    float r0 = S * (0.86 + 0.14 * hash1(float2(wrapped(c, n), SEED))), r1 = S * (0.86 + 0.14 * hash1(float2(wrapped(c + 1.0, n), SEED)));
    float2 e0 = float2(cos(c / n * TAU), sin(c / n * TAU)), e1 = float2(cos((c + 1.0) / n * TAU), sin((c + 1.0) / n * TAU));
    float d = -Beside(q, e0 * r0, e1 * r1), in_ = -Beside(q, e0 * r0 * 0.60, e1 * r1 * 0.60);
    float2 mid = normalize(e0 + e1);
    float face = dot(mid, LAMP);
    Lay(_Ink[0].rgb, d + LINE);
    Lay(face > 0.45 ? _Ink[3].rgb : face < -0.15 ? _Ink[1].rgb : _Ink[2].rgb, d);
    Lay(_Ink[1].rgb, min(d, 1.3 - min(abs(Beside(q, e0 * r0 * 0.60, e0 * r0)), abs(Beside(q, e1 * r1 * 0.60, e1 * r1)))));
    Lay(_Ink[2].rgb, in_);
    Lay(_Ink[3].rgb, min(in_, dot(q, LAMP) - S * 0.18));
    Lay(_Ink[1].rgb, min(in_, -dot(q, LAMP) - S * 0.26));
    float2 k = q / S;
    float crack = min(Seg(k, float2(-0.55, 0.62), float2(-0.16, 0.26)), min(Seg(k, float2(-0.16, 0.26), float2(-0.20, -0.10)), min(Seg(k, float2(-0.16, 0.26), float2(0.22, 0.20)), Seg(k, float2(0.42, -0.70), float2(0.16, -0.40))))) * S;
    Thin(d, 1.9 - crack);
}

// Splinters that fly out of one spot, SIZE px far: COUNT long ones and as many short ones.
void Shards(float2 q)
{
    float n = clamp(floor(COUNT), 4.0, 9.0), go = 1.0 - pow(1.0 - saturate(U * 1.15 + 0.10), 3.0), left = 1.0 - smoothstep(0.45, 1.0, U);
    if (left < 0.06) return;
    for (int i = 0; i < 18; i++)
    {
        if (float(i) >= 2.0 * n) break;
        float far_ = float(i) >= n ? 1.0 : 0.0, c = float(i) - far_ * n, h = hash1(float2(c, SEED + 5.3 * far_)), g = hash1(float2(c + 11.0, SEED + 2.1 + 5.0 * far_));
        float a = (c + 0.5 * far_ + (h - 0.5) * 0.45) / n * TAU, l = SIZE * lerp(0.24 + 0.10 * g, 0.40 + 0.16 * g, far_) * left;
        float tip = SIZE * go * lerp(0.52 + 0.18 * h, 0.86 + 0.14 * h, far_), w = SIZE * lerp(0.060, 0.090, far_) * (0.8 + 0.4 * g) * left;
        float2 p = turned(q, -a) - float2(tip - l * 0.60, 0.0);
        float2 A = float2(l * 0.60, 0.0), B = float2(-l * 0.40, 0.0);
        float d = min(Beside(float2(p.x, abs(p.y)), float2(0.0, w), A), Beside(float2(p.x, abs(p.y)), B, float2(0.0, w)));
        float2 up = turned(LAMP, -a);
        float side = p.y * (up.y > 0.0 ? 1.0 : -1.0);
        Body(d, -side, side - w * 0.38);
    }
}

// A block of the row as a card, its corners cut off: SIZE px high, COUNT wide, _More.x of that while it turns over.
void Card(float2 q)
{
    float over = max(0.05, abs(_More.x));
    float2 h = float2(COUNT, SIZE) * 0.5 - float2(LINE, LINE), p = abs(float2(q.x / over, q.y));
    float d = min(min((h.x - p.x) * over, h.y - p.y), (h.x + h.y - 10.0 - p.x - p.y) * 0.7071 * over);
    Body(d, min(7.0 - d, -(q.x / over + q.y)), min(5.0 - d, q.x / over + q.y));
}

// How far the ice reaches at this place of its edge, 0 to 1: straight cuts between corners.
float Rim(float x, float apart, float row)
{
    float c = floor(x / apart);
    return lerp(hash1(float2(c, row + SEED)), hash1(float2(c + 1.0, row + SEED)), x / apart - c);
}
float Crack(float2 p)
{
    float2 g = p / float2(62.0, 31.0) + float2(SEED, SEED), c = floor(g), f = g - c, r = float2(0.0, 0.0);
    float near_ = 9.0, best = 9.0;
    for (int i = 0; i < 9; i++)
    {
        float2 b = float2(wrapped(float(i), 3.0), floor(float(i) / 3.0)) - float2(1.0, 1.0);
        float2 o = b + float2(0.12, 0.12) + 0.76 * float2(hash1(c + b), hash1(c + b + float2(57.0, 57.0))) - f;
        float d = dot(o, o);
        if (d < near_) { near_ = d; r = o; }
    }
    for (int j = 0; j < 9; j++)
    {
        float2 b = float2(wrapped(float(j), 3.0), floor(float(j) / 3.0)) - float2(1.0, 1.0);
        float2 o = b + float2(0.12, 0.12) + 0.76 * float2(hash1(c + b), hash1(c + b + float2(57.0, 57.0))) - f, e = o - r;
        if (dot(e, e) > 0.0001) best = min(best, dot(0.5 * (r + o), normalize(e)));
    }
    return best * 36.0;
}
// A sheet of ice on the road, from the side: SIZE px to both sides, COUNT px deep. _More: how far it has run out from its left end, how wide its
// cracks are and how far its pieces have shrunk, where a glint is on it.
void Sheet(float2 q)
{
    float2 p = float2(q.x, q.y * _How.w);
    float H = COUNT, e = min(p.x + SIZE, min(SIZE, (2.0 * SIZE + 20.0) * _More.x - SIZE) - p.x);
    float far_ = min(H * (0.72 + 0.28 * Rim(p.x, 58.0, 3.0)), H * 0.10 + max(0.0, e) * 0.60), near_ = min(H * (0.74 + 0.26 * Rim(p.x, 47.0, 9.0)), H * 0.16 + max(0.0, e) * 0.85);
    float whole = min(min(far_ - p.y, p.y + near_), e * 0.8), d = whole, c = 99.0;
    if (_More.y + _More.z > 0.01) { c = Crack(p); d = min(d, c - _More.z); }
    // Its cut side toward us.
    Lay(_Ink[0].rgb, min(min(far_ - p.y, p.y + near_ + 8.0), e * 0.8) + LINE);
    Lay(_Ink[1].rgb, min(min(far_ - p.y, p.y + near_ + 8.0), e * 0.8));
    Lay(_Ink[2].rgb, d);
    float s = p.x + p.y * 1.5, k = floor(s / 92.0), h = hash1(float2(k, SEED)), g = hash1(float2(k, SEED + 4.0));
    float streak = min(2.0 + 9.0 * h - abs(s - (k + 0.3 + 0.4 * g) * 92.0), H * (0.22 + 0.34 * g) - abs(p.y - H * (h - 0.5) * 0.9));
    float glint = max(17.0 - abs(s - _More.w), 4.5 - abs(s - _More.w - 34.0));
    Lay(_Ink[3].rgb, min(d - 3.0, max(streak, glint) * 0.6));
    if (_More.y > 0.01) Lay(_Ink[0].rgb, min(d, _More.y - c));
}

// Somebody stands in this: a block of ice SIZE px high and COUNT wide one sees through, crystals at its foot.
void IceBlock(float2 q)
{
    float H = SIZE * (0.55 + 0.45 * OPEN), w = COUNT * 0.5;
    float2 p = float2(q.x / w, q.y / H), k = float2(w, H);
    float g = hash1(float2(SEED, 2.0)) * 0.10;
    float2 a = float2(-0.93, 0.0) * k, b = float2(-1.0, 0.46 + g) * k, c = float2(-0.76, 0.90) * k, t = float2(0.05 - g, 1.0) * k, e = float2(0.78, 0.93 - g) * k, f = float2(1.0, 0.50) * k, z = float2(0.92, 0.0) * k;
    float d = min(min(Beside(q, a, b), Beside(q, b, c)), min(Beside(q, c, t), Beside(q, t, e)));
    d = min(d, min(min(Beside(q, e, f), Beside(q, f, z)), q.y));
    // The line only round it: one sees through the rest.
    Veil(lerp(_Ink[1].rgb, _Ink[2].rgb, 0.35), 0.56, d);
    float slant = p.x * 0.75 + p.y * 0.5;
    Veil(_Ink[3].rgb, 0.34, min(d, min(Beside(q, float2(-0.30, 0.0) * k, c), 999.0) * -1.0));
    Veil(_Ink[3].rgb, 0.30, min(d, Beside(q, float2(0.42, 0.0) * k, e)));
    float shine = min(2.6 - abs((slant - 0.10) * w * 0.8), 0.14 * H - abs(q.y - H * 0.74));
    shine = max(shine, min(2.6 - abs((slant - 0.28) * w * 0.8), 0.20 * H - abs(q.y - H * 0.64)));
    Lay(_Ink[4].rgb, min(d - 4.0, shine));
    Lay(_Ink[0].rgb, min(d + LINE, -d));
    float n = clamp(floor(w / 10.5), 3.0, 6.0);
    for (int i = 0; i < 6; i++)
    {
        if (float(i) >= n) break;
        float m = InRow(float(i), n) / ((n - 1.0) * 0.5), h = hash1(float2(float(i) + 3.0, SEED));
        float l = SIZE * (0.15 + 0.10 * h + 0.15 * abs(m)) * saturate(OPEN * 1.3 - 0.3);
        if (l < 6.0) continue;
        Crystal(turned(q - float2(m * w * 0.92, -5.0), m * 0.20), q.y + 5.0, l, max(5.5, l * 0.20), (h - 0.5) * 0.7);
    }
}

// A ring SIZE px round, _More.y half its width.
void Ring(float2 q)
{
    float r = length(q), d = _More.y - abs(r - SIZE), face = dot(q / max(1.0, r), LAMP);
    Body(d, -(face + 0.25) * SIZE * 0.5, min(r - SIZE, (face - 0.15) * SIZE * 0.5));
}

// What flies: SIZE px long, its point toward +x, its middle the origin. _More.x: 0 an arrow, 1 a bolt, 2 a thorn, 3 a splinter of ice, 4 a seed.
void Dart(float2 q)
{
    float L = SIZE, up = LAMP.y >= 0.0 ? 1.0 : -1.0, kind = _More.x, y = abs(q.y), side = q.y * up;
    if (kind > 1.5)
    {
        if (kind < 2.5)
        {
            // A thorn, thick behind, a little bent.
            float x = saturate(q.x / L + 0.5), w = L * 0.11 * pow(1.0 - x, 0.75), m = q.y - L * 0.10 * (x - x * x) * 2.0;
            if (q.x > L * 0.5) w = (L * 0.5 - q.x) * 0.30;
            float d = (w - abs(m)) * 0.92;
            Body(min(d, q.x + L * 0.5), -m * up - w * 0.05, m * up - w * 0.35);
            return;
        }
        if (kind < 3.5)
        {
            float w = L * 0.17;
            float d = min(Beside(float2(q.x, y), float2(-L * 0.12, w), float2(L * 0.5, 0.0)), Beside(float2(q.x, y), float2(-L * 0.5, 0.0), float2(-L * 0.12, w)));
            Body(d, -side, side - w * 0.35);
            return;
        }
        float u = saturate((q.x + L * 0.20) / (L * 0.70));
        float s = lerp(L * 0.25, L * 0.02, u) - length(float2(q.x + L * 0.20 - L * 0.66 * u, q.y));
        Body(s * 0.95, -side - L * 0.04, min(side - L * 0.05, s - L * 0.05));
        return;
    }
    float short_ = kind > 0.5 ? 1.0 : 0.0, thick = max(1.9, L * lerp(0.022, 0.040, short_)), headL = L * lerp(0.23, 0.30, short_), headW = L * lerp(0.095, 0.13, short_);
    float shaft = min(thick - y, min(q.x + L * 0.5, L * 0.5 - headL * 0.6 - q.x));
    Lay(_Ink[0].rgb, shaft + LINE * 0.9);
    // The feathers: two vanes swept back.
    float fl = L * 0.27, fw = L * lerp(0.115, 0.10, short_);
    float vane = min(min(q.x + L * 0.52 - (fw - y) * 0.0 + y * 0.45, L * -0.52 + fl - q.x + (fw - y) * 0.9 - fw * 0.55), fw - y) * 0.86;
    vane = min(vane, fl);
    Lay(_Ink[0].rgb, vane + LINE * 0.9);
    Lay(_Ink[2].rgb, vane);
    Lay(_Ink[1].rgb, min(vane, -side));
    Lay(_Ink[3].rgb, min(vane, min(side - thick, L * -0.52 + fl * 0.45 - q.x)));
    Lay(float3(0.545, 0.337, 0.188), shaft);
    Lay(float3(0.827, 0.573, 0.333), min(shaft, side));
    // Its head.
    float2 tip = float2(L * 0.5, 0.0), back = float2(L * 0.5 - headL, headW);
    float head = min(Beside(float2(q.x, y), back, tip), Beside(float2(q.x, y), float2(L * 0.5 - headL * 0.72, 0.0), back));
    Lay(_Ink[0].rgb, head + LINE);
    Lay(float3(0.612, 0.651, 0.749), head);
    Lay(float3(0.914, 0.945, 0.98), min(head, side));
}

// Leaves that run out in a ring, COUNT of them.
void Wreath(float2 q)
{
    float n = clamp(floor(COUNT), 4.0, 12.0), go = 1.0 - pow(1.0 - U, 2.2), left = 1.0 - smoothstep(0.55, 1.0, U), R = SIZE * (0.35 + 0.65 * go);
    float l = SIZE * 0.42 * left * (0.5 + 0.5 * saturate(U * 6.0));
    if (l < 5.0) return;
    for (int i = 0; i < 12; i++)
    {
        if (float(i) >= n) break;
        float h = hash1(float2(float(i), SEED)), a = (float(i) + 0.3 * h) / n * TAU + go * 1.2;
        float2 at = float2(cos(a), sin(a)) * R * (0.86 + 0.24 * h);
        Leaf(turned(q - at, -(a + 0.9)), l * (0.8 + 0.4 * h), l * 0.24);
    }
}

// --- Dust, and what lies on the road: no ink round it ---

float PuffAt(float2 q)
{
    float go = 1.0 - pow(1.0 - U, 2.4), best = -100.0;
    for (int i = 0; i < 6; i++)
    {
        float m = (float(i) - 2.5) / 2.5, h = hash1(float2(float(i), SEED));
        float r = SIZE * (0.34 - 0.15 * m * m + 0.06 * h) * (1.0 - smoothstep(0.30 + 0.25 * h, 1.0, U)) * (0.55 + 0.45 * saturate(U * 7.0));
        if (r > 2.5) best = max(best, r - length(q - float2(m * SIZE * (0.46 + 0.42 * go), SIZE * (0.10 - 0.10 * m * m + 0.10 * h + 0.16 * go * h))));
    }
    return best;
}
void Puff(float2 q)
{
    float d = PuffAt(q), t = SIZE * 0.13;
    if (d < -4.0) return;
    Lay(_Ink[1].rgb, d);
    Lay(_Ink[2].rgb, min(d, PuffAt(q - LAMP * t)));
    Lay(_Ink[3].rgb, min(d, PuffAt(q - LAMP * t * 2.6)));
}

// The Mammoth's sneeze: a cloud of lumps that tumble over each other along +x, SIZE px far, COUNT of them. _More: how far its front has come and its end after it (0 to 1),
// half its height where it comes out and out there.
void Gale(float2 q)
{
    float n = clamp(floor(COUNT + 0.5), 6.0, 20.0), W = _More.w, end = min(_More.y, _More.x), fast = saturate((_More.x - end) * 1.6 - 0.1);
    float2 one = LAMP * 0.22, two = LAMP * 0.60;
    // What holds them together while they are still in a hurry: one blast, thin where it comes out.
    float along = q.x / SIZE, wide = lerp(_More.z, W * 0.62, sqrt(saturate(along))) * fast * saturate(OPEN * 2.0 - 1.0);
    wide *= smoothstep(end - 0.02, end + 0.20, along) * (0.86 + 0.14 * sin(along * 38.0 - AGE * 30.0 + SEED));
    // (Where it is thinner than its own line there is nothing of it.)
    float d = min(wide - abs(q.y) - 2.0 * LINE * (1.0 - saturate(wide / (2.0 * LINE))), (_More.x * SIZE - W * 1.05 - q.x) * 0.8);
    float dc = min(d, wide * 0.84 - abs(q.y - LAMP.y * wide * 0.22)), dl = min(d, wide * 0.42 - abs(q.y - LAMP.y * wide * 0.40)), fold = -1000.0;
    for (int i = 0; i < 20; i++)
    {
        if (float(i) >= n) break;
        float h = hash1(float2(float(i), SEED)), g = hash1(float2(float(i) + 31.0, SEED)), k = (float(i) + 0.5) / n;
        // The front is one round brow; behind it they lie to both sides, smaller and smaller.
        float f = lerp(end, _More.x, k), w = lerp(_More.z, W, sqrt(saturate(f))), roll = AGE * (10.0 + 6.0 * g) + float(i) * 2.4;
        float r = w * (0.36 + 0.20 * h + 0.14 * k) * lerp(0.5, 1.0, smoothstep(0.0, 0.45, k)) * saturate(OPEN * 1.7 - 0.7 * h);
        if (r < 3.0) continue;
        float2 at = float2(f * SIZE - r, w * 0.60 * sin(float(i) * 2.4 + SEED) * (1.0 - 0.55 * k * k * k)) + float2(cos(roll), sin(roll)) * w * 0.10;
        float2 p = q - at;
        float l = length(p), in_ = r - l;
        d = max(d, in_);
        dc = max(dc, min(in_, r - length(p - one * r)));
        dl = max(dl, min(in_, r * 0.90 - length(p - two * r)));
        // A stroke along some of them, on the side they roll to.
        if (g > 0.45) fold = max(fold, min(1.9 - abs(l - r * 0.70), r * 0.55 * (dot(p, float2(cos(roll), sin(roll))) / max(l, 0.001) - 0.30)));
    }
    if (d < -LINE - 2.0) return;
    Lay(_Ink[0].rgb, d + LINE);
    Lay(_Ink[1].rgb, d);
    Lay(_Ink[2].rgb, min(d, dc));
    Lay(_Ink[3].rgb, min(d, dl));
    Lay(_Ink[1].rgb, min(d - 9.0, fold));
}

// Burnt road: dark, a few embers in it that go out.
void Scorch(float2 q)
{
    // Its rim is noise along a circle, not along the angle: there it would not meet its own beginning.
    float r = length(q), S = SIZE * OPEN;
    float2 e = q / max(r, 0.001);
    float one = noise1(e * 2.2 + float2(9.0, 7.13 + SEED * 3.7)) * 2.0 - 1.0, two = noise1(e * 6.0 + float2(30.0, 14.26 + SEED * 3.7)) * 2.0 - 1.0;
    float d = (S * (0.90 + 0.13 * one + 0.07 * two) - r) * 0.9;
    Lay(_Ink[0].rgb, d);
    Lay(_Ink[1].rgb, d - S * 0.16);
    float n = noise1(q / 26.0 + float2(SEED, SEED)) + 0.5 * noise1(q / 13.0 + float2(SEED + 7.0, 3.0));
    float vein = (0.085 * (1.0 - smoothstep(0.25, 0.95, U)) - abs(n - 0.75)) * 20.0;
    Lay(_Ink[2].rgb, min(d - S * 0.12, vein));
    Lay(_Ink[3].rgb, min(d - S * 0.16, vein - 1.0));
}

// A puddle of ice with straight edges; with a COUNT over 11 so many of them, and rounder. _More.x 1: so thin that one sees what it lies on.
void Patch(float2 q)
{
    float n = max(11.0, floor(COUNT + 0.5)), k = COUNT > 11.5 ? 0.83 : 0.66, a = atan2(q.y, q.x) / TAU * n, c = floor(a), S = SIZE * OPEN;
    float r0 = S * (k + (1.0 - k) * hash1(float2(wrapped(c, n), SEED))), r1 = S * (k + (1.0 - k) * hash1(float2(wrapped(c + 1.0, n), SEED)));
    float2 e0 = float2(cos(c / n * TAU), sin(c / n * TAU)), e1 = float2(cos((c + 1.0) / n * TAU), sin((c + 1.0) / n * TAU));
    float d = -Beside(q, e0 * r0, e1 * r1);
    float s = q.x + q.y * 0.6;
    if (_More.x > 0.5)
    {
        // Thicker at its edge, and light in long strokes on it, no two alike.
        float W = S * 0.36, i = floor(s / W), h = hash1(float2(i, SEED)), g = hash1(float2(i, SEED + 4.0));
        float stroke = min(S * (0.008 + 0.026 * h) - abs(s - (i + 0.3 + 0.4 * g) * W), S * (0.10 + 0.26 * g) - abs(q.y - S * (h - 0.5)));
        Veil(_Ink[1].rgb, 0.50, d);
        Veil(_Ink[2].rgb, 0.34, min(d, S * (0.05 + 0.05 * hash1(float2(wrapped(c, n), SEED + 7.0))) - d));
        Veil(_Ink[3].rgb, 0.55, min(d - S * 0.12, stroke));
        Lay(_Ink[2].rgb, min(d, 5.0 - d));
        Lay(_Ink[0].rgb, min(d + LINE, -d));
        return;
    }
    Lay(_Ink[0].rgb, d + LINE);
    Lay(_Ink[2].rgb, d);
    Lay(_Ink[1].rgb, min(d, 3.0 + S * 0.03 - d));
    float streak = max(S * 0.055 - abs(s - S * 0.18), S * 0.022 - abs(s - S * 0.32));
    Lay(_Ink[3].rgb, min(min(d - S * 0.10, streak), S * 0.38 - abs(q.y)));
}

// The road torn open along x: COUNT px wide in the middle, a light in it.
void Torn(float2 q)
{
    float L = SIZE * 0.5, f = q.x / L, n = SIZE / 8.0, c = floor(q.x / n), g = frac(q.x / n);
    float y = lerp(hash1(float2(c, SEED)), hash1(float2(c + 1.0, SEED)), g) * 2.0 - 1.0;
    float d = min((COUNT * OPEN * (1.0 - f * f) - abs(q.y - y * COUNT * 1.5)) * 0.75, (1.0 - abs(f)) * L * 0.3);
    Lay(_Ink[0].rgb, d + LINE);
    Lay(_Ink[1].rgb, d);
    Lay(_Ink[2].rgb, d - COUNT * OPEN * 0.36);
}

// How far a press reaches where they are attacked from all sides, flat on the deck and under everybody's feet: one sees through it, only its outer edge is strong. SIZE: how far
// from its middle; _More.x: half the angle it takes up (over 3.1: all around), _More.y: where it begins, _More.z: half as wide as a lane (0: a ring or a part of one), _More.w: past
// this from the middle there is nothing of it (0: everywhere). Its front runs out in a moment, then all of it goes at once.
void Reach(float2 q)
{
    float run = saturate(AGE / 0.17), front = lerp(_More.y, SIZE, 1.0 - (1.0 - run) * (1.0 - run)), go = 1.0 - smoothstep(0.50, 1.0, U), r = length(q);
    float far = _More.z > 0.5 ? front - q.x : front - r, side = 1000.0;
    if (_More.z > 0.5) side = _More.z - abs(q.y);
    else if (_More.x < 3.1) side = q.x * sin(_More.x) - abs(q.y) * cos(_More.x);
    if (_More.w > 0.5) far = min(far, _More.w - r);
    float from = _More.z > 0.5 ? q.x - _More.y : r - _More.y, d = min(far, side), inside = min(far - 11.0, side - 6.0);
    float soft = clamp(fwidth(d) * 0.8, PX * 0.7, PX * 2.4), begins = saturate(0.5 + from / soft) * go;
    float line_ = saturate(0.5 + (d + LINE) / soft), all = saturate(0.5 + d / soft), fill = saturate(0.5 + inside / soft);
    C = float4(_Ink[0].rgb, 1.0) * (line_ - all) * 0.8 + float4(_Ink[2].rgb, 1.0) * ((all - fill) * 0.95 + fill * 0.16);
    C *= begins;
}

void Solid(float2 q)
{
    if (SHAPE < 40.5) Spikes(q);
    else if (SHAPE < 41.5) Rocks(q);
    else if (SHAPE < 42.5) Horns(q);
    else if (SHAPE < 43.5) Bramble(q);
    else if (SHAPE < 44.5) Boulder(q);
    else if (SHAPE < 45.5) Shards(q);
    else if (SHAPE < 46.5) Card(q);
    else if (SHAPE < 47.5) Sheet(q);
    else if (SHAPE < 48.5) IceBlock(q);
    else if (SHAPE < 49.5) Ring(q);
    else if (SHAPE < 50.5) Dart(q);
    else if (SHAPE < 51.5) Wreath(q);
    else if (SHAPE < 52.5) Puff(q);
    else if (SHAPE < 53.5) Scorch(q);
    else if (SHAPE < 54.5) Patch(q);
    else if (SHAPE < 55.5) Torn(q);
    else if (SHAPE < 56.5) Gale(q);
    else Reach(q);
}

#else

// --- Power: no line round it, up to four hard colours, the deep one outside. Each gives how far inside every colour a spot lies. ---

// How far fire reaches at this angle, 0 to 1: licks of different length and width that lean this way and that.
float Licks(float a, float n, float deep, float row)
{
    float t = a / TAU * n + row * 0.37, c = floor(t), f = t - c, h = hash1(float2(wrapped(c, n), SEED * 1.7 + row)), g = lerp(0.36, 0.68, hash1(float2(wrapped(c, n) + 31.0, SEED + row)));
    float l = f < g ? f / g : (1.0 - f) / (1.0 - g);
    l = l * l * (1.6 - 0.6 * l);
    return 1.0 - deep + deep * l * (0.30 + 0.85 * h);
}
// Fire going off: COUNT licks, _More.y how deep they are cut, _More.x how much it leans upward. It is eaten away from inside until only licks are left.
float4 Blast(float2 q)
{
    float go = 1.0 - pow(1.0 - saturate(U * 1.9 + 0.14), 2.8), n = max(4.0, floor(COUNT)), r = length(q);
    float a = atan2(q.y, q.x) + 0.30 * r / SIZE, S = SIZE * go * (1.0 + _More.x * q.y / max(1.0, r));
    float cut = smoothstep(0.34, 1.0, U), hole = 999.0;
    if (cut > 0.0)
    {
        float2 e = q + float2(0.16, 0.20) * SIZE * (1.0 - cut);
        float turn = atan2(e.y, e.x);
        hole = length(e) - SIZE * (0.08 + 0.94 * cut) * (1.0 + 0.13 * sin(turn * 3.0 + SEED) + 0.07 * sin(turn * 5.0 + SEED * 2.0));
    }
    float4 k = float4(1.0, 0.83, 0.62 * (1.0 - 0.7 * smoothstep(0.35, 0.75, U)), 0.38 * (1.0 - smoothstep(0.22, 0.42, U)));
    float4 d = float4(S * Licks(a, n, _More.y, 0.0), S * k.y * Licks(a, n, _More.y, 0.0), S * k.z * Licks(a + 0.2, n, _More.y * 0.9, 1.0), S * k.w * Licks(a + 0.4, n, _More.y * 0.6, 2.0)) - float4(r, r, r, r);
    return min(d, float4(hole, hole - SIZE * 0.045, hole - SIZE * 0.10, hole - SIZE * 0.15));
}

// Three tongues out of one foot.
float TongueAt(float2 q, float k)
{
    float S = SIZE * (1.0 - 0.21 * k) * OPEN;
    if (S < 5.0) return -100.0;
    float w = SIZE * (0.27 - 0.055 * k) * (0.5 + 0.5 * OPEN), best = -100.0;
    for (int i = 0; i < 3; i++)
    {
        float h = hash1(float2(float(i) * 3.1, SEED)), side = i == 0 ? 0.0 : i == 1 ? -1.0 : 1.0;
        float tall = i == 0 ? 1.0 : 0.50 + 0.22 * h, thick = i == 0 ? 1.0 : 0.64;
        float y = q.y / (S * tall), p = saturate(y);
        float sway = wob(y * 1.3 - AGE * 2.7 + float(i) * 5.1, float(i)) * w * 1.25 * p + w * 0.75 * p * p * (h > 0.5 ? 1.0 : -1.0);
        float x = q.x - side * w * 0.80 * (1.0 - 0.3 * p) - sway;
        float wide = w * thick * 1.55 * pow(p + 0.09, 0.45) * pow(1.0 - p, 0.95);
        best = max(best, min((wide - abs(x)) * 0.82, min((1.0 - y) * S * 0.5, q.y + 1.0)));
    }
    return best;
}
float4 Tongue(float2 q) { return float4(TongueAt(q, 0.0), TongueAt(q, 1.0), TongueAt(q, 2.0), TongueAt(q, 3.0)); }

// A ball of fire flying toward +x.
float BallAt(float2 q, float k)
{
    float R = SIZE * (1.0 - 0.21 * k), a = atan2(q.y, q.x);
    // Its rim changes softly, ten times a second: a row of wob is 7 cells from the next, that would be another rim in every frame.
    float best = R * (1.0 + 0.07 * (noise1(float2(a * 1.4 + 9.0, k * 7.13 + AGE * 10.0 + SEED * 3.7)) * 2.0 - 1.0)) - length(q);
    for (int i = 0; i < 5; i++)
    {
        float lane = float(i) - 2.0, L = SIZE * OPEN * (3.3 - 0.62 * abs(lane)) * (1.0 - 0.20 * k) * (1.0 + 0.30 * wob(AGE * 4.1, 20.0 + float(i)));
        float x = -q.x / max(1.0, L), p = saturate(x);
        float c = lane * R * 0.31 * (1.0 + 0.25 * p) + wob(x * 1.7 - AGE * 7.0, 30.0 + float(i)) * SIZE * 0.42 * p;
        float wide = R * (i == 2 ? 0.62 : 0.36) * pow(1.0 - p, 0.80);
        best = max(best, min((wide - abs(q.y - c)) * 0.85, min(R * 0.05 - q.x, (1.0 - x) * L * 0.4)));
    }
    return best;
}
float4 Ball(float2 q) { return float4(BallAt(q, 0.0), BallAt(q - float2(SIZE * 0.04, 0.0), 1.0), BallAt(q - float2(SIZE * 0.09, 0.0), 2.0), BallAt(q - float2(SIZE * 0.15, 0.0), 3.0)); }

// What something quick leaves behind it: one long sliver and two short ones. SIZE: half as thick as it is, _More.x: how long.
float StreakAt(float2 q, float k)
{
    float L = _More.x * OPEN * (1.0 - 0.16 * k), w = SIZE * (1.0 - 0.30 * k), x = -q.x, p = saturate(x / max(1.0, L));
    float best = min((w * pow(1.0 - p, 0.8) * sqrt(saturate((x + w) / w)) - abs(q.y)) * 0.9, (L - x) * 0.4);
    if (k > 1.5) return best;
    for (int i = 0; i < 2; i++)
    {
        float s = i == 0 ? 1.0 : -1.0, l = L * (i == 0 ? 0.62 : 0.50), from = L * (i == 0 ? 0.10 : 0.22), u = (x - from) / max(1.0, l), v = w * 0.42 * sin(3.1416 * pow(saturate(u), 0.6));
        best = max(best, min(v - abs(q.y - s * SIZE * 1.55), min(x - from, (from + l - x) * 0.4)));
    }
    return best;
}
float4 Streak(float2 q) { return float4(StreakAt(q, 0.0), StreakAt(q, 1.0), StreakAt(q, 2.0), -100.0); }

// The mark of a blow: COUNT points with straight sides. _More: x how far each differs, y the notches' depth, z blunt ends, w how flat it is.
float PowAt(float2 q, float k)
{
    float n = max(3.0, floor(COUNT)), go = 1.0 - pow(1.0 - saturate(U * 2.4 + 0.24), 2.6), thin = 1.0 - smoothstep(0.30, 1.0, U), S = SIZE * go * k * (1.0 - smoothstep(0.55, 1.0, U));
    q.y *= 1.0 + _More.w;
    float r = length(q), t = atan2(q.y, q.x) / TAU * n, c = floor(t + 0.5), a = abs(t - c) / n * TAU;
    float tip = S * (1.0 - _More.x * hash1(float2(wrapped(c, n), SEED))) * lerp(0.70, 1.0, thin), low = S * (1.0 - _More.y) * lerp(0.35, 1.0, thin) * (1.0 - _More.x * 0.4);
    float2 p = float2(cos(a), sin(a)) * r;
    float d = -Beside(p, float2(tip, 0.0), float2(cos(0.5 * TAU / n), sin(0.5 * TAU / n)) * low);
    if (_More.z > 0.0) d = min(d, tip * (1.0 - _More.z) - p.x);
    return d;
}
float4 Pow_(float2 q) { return float4(PowAt(q, 1.0), PowAt(q, 0.76), PowAt(q, 0.50), PowAt(q, 0.26 * (1.0 - smoothstep(0.3, 0.6, U)))); }

// Lightning from the origin to (SIZE, 0), COUNT px thick; it jumps a dozen times a second.
float2 Knot(float j, float n, float t)
{
    if (j < 0.5) return float2(0.0, 0.0);
    if (j > n - 0.5) return float2(SIZE, 0.0);
    float side = wrapped(j, 2.0) < 0.5 ? 1.0 : -1.0;
    return float2((j + (hash1(float2(j + 9.0, SEED + t * 5.0)) - 0.5) * 0.55) * SIZE / n, side * SIZE * _More.x * (0.45 + 0.9 * hash1(float2(j, SEED + t * 7.0))));
}
float4 Zigzag(float2 q)
{
    float t = Boil(15.0), n = clamp(floor(SIZE / 66.0 + 0.5), 3.0, 9.0), P = SIZE / n, c = floor(q.x / P), W = COUNT * OPEN, best = -100.0;
    for (int i = -1; i <= 1; i++)
    {
        float j = c + float(i);
        if (j < -0.5 || j > n - 0.5) continue;
        float2 a = Knot(j, n, t), b = Knot(j + 1.0, n, t);
        float run = max(4.0, b.x - a.x), slope = (b.y - a.y) / run, g = saturate((q.x - a.x) / run);
        float ends = min(1.0, min(0.45 + q.x / P, (SIZE - q.x) / (P * 0.85)));
        float mid = a.y + slope * (q.x - a.x) - (b.y > a.y ? 1.0 : -1.0) * W * 0.55 * (1.0 - g), wide = W * lerp(1.42, 0.62, g) * ends;
        best = max(best, min((wide - abs(q.y - mid)) / sqrt(1.0 + slope * slope), min(q.x - a.x, b.x - q.x) + 1.5));
    }
    return float4(best, best - W * 0.30, best - W * 0.62, -100.0);
}

// A wave that runs out round a blow: a ring that breaks up into pieces with points. _More.x: how thick it is (of its size).
float WaveAt(float2 q, float k)
{
    float n = max(4.0, floor(COUNT)), go = 1.0 - pow(1.0 - U, 2.3), R = SIZE * (0.26 + 0.74 * go), r = length(q), t = atan2(q.y, q.x) / TAU * n + SEED, f = abs(frac(t) - 0.5) * 2.0;
    float h = hash1(float2(wrapped(floor(t), n), SEED)), W = SIZE * _More.x * (1.0 - smoothstep(0.10, 1.0, U)) * lerp(1.0, 0.65 + 0.5 * h, smoothstep(0.08, 0.40, U));
    // Whole at first; then it breaks, and each piece runs out in points.
    float gap = smoothstep(0.12, 1.0, U) * (0.75 + 0.7 * h), body = saturate((1.0 - gap - f) / 0.75 + saturate(1.2 - U * 5.0));
    W *= sqrt(body);
    return min(r - R + W * 0.72, R + W * 0.28 - r) - k * SIZE * _More.x * 0.17 * (1.0 - 0.6 * U) - 0.8 * saturate(1.0 - body * 4.0);
}
float4 Wave(float2 q) { return float4(WaveAt(q, 0.0), WaveAt(q, 1.0), WaveAt(q, 2.0), -100.0); }

// What Ram pushes before him: one bow of force, thick at the brow, its two points swept back over and under him. The front at the origin.
float BowAt(float2 q, float k)
{
    float S = SIZE * lerp(0.6, 1.0, OPEN), y = q.y / S, x = q.x / S;
    // Behind it tears into a few points.
    float jag = 0.12 * (1.0 - abs(frac(y * 2.3 + 0.5) * 2.0 - 1.0)) * saturate(1.0 - y * y);
    float front = (-1.02 * y * y - x) / sqrt(1.0 + 4.2 * y * y), back = (x + 0.46 - jag + 0.50 * y * y) / sqrt(1.0 + 1.0 * y * y);
    return S * (min(front - 0.075 * k, back - 0.050 * k));
}
float4 BowOf(float2 q) { return float4(BowAt(q, 0.0), BowAt(q, 1.0), BowAt(q, 2.0), -100.0); }

// Three claws dragged across.
float SlashAt(float2 q, float k)
{
    q = turned(q, 0.62);
    float best = -100.0;
    for (int i = 0; i < 3; i++)
    {
        float m = float(i) - 1.0, L = SIZE * (1.0 - 0.16 * abs(m)) * 0.5, run = OPEN * 2.0 - 1.0, b = q.x / SIZE * 2.0;
        float2 p = float2(q.x - m * SIZE * 0.06, q.y - m * SIZE * 0.25 - SIZE * 0.10 * (1.0 - b * b));
        float f = p.x / L, w = COUNT * (1.0 - f * f) * (1.0 - U * U) * (1.0 - 0.32 * k);
        best = max(best, min(w - abs(p.y), (run - f) * L * 0.5) * 0.92);
    }
    return best;
}
float4 Slash(float2 q) { return float4(SlashAt(q, 0.0), SlashAt(q, 1.0), SlashAt(q, 2.0), -100.0); }

float4 Power(float2 q)
{
    if (SHAPE < 60.5) return Blast(q);
    if (SHAPE < 61.5) return Tongue(q);
    if (SHAPE < 62.5) return Ball(q);
    if (SHAPE < 63.5) return Streak(q);
    if (SHAPE < 64.5) return Pow_(q);
    if (SHAPE < 65.5) return Zigzag(q);
    if (SHAPE < 66.5) return Wave(q);
    if (SHAPE < 67.5) return BowOf(q);
    return Slash(q);
}
#endif
#endif
