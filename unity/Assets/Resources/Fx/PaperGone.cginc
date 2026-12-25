// How a paper figure goes (Game/Fx/MaskClimbFalls.cs): burnt away from the feet up, cut in two, torn in two, punched to
// confetti, crumpled into a ball or broken in four. Everything is measured in the card's own px from its middle (y up), so
// the pattern turns and flies with the piece. A quarter more on the kind (1.25, 2.25: the heroes' road, RoadFoeEnds.cs): no light and no
// pale lip, hard edges and a line of ink.
#ifndef PAPER_GONE_INCLUDED
#define PAPER_GONE_INCLUDED

float4 _CardGone;                    // 1 burns, 2 cut, 3 torn, 4 punched, 5 crumpled, 6 broken (minus: the other half); how far 0-1; seed; angle, or which of the four
float4 _CardMid;                     // its middle in the picture's own units, design px a unit, how tall it is in px

float gone_hash(float2 p)
{
    p = p - 289.0 * floor(p / 289.0);
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}
float gone_noise(float2 p)
{
    float2 i = floor(p), f = frac(p), u = f * f * (3 - 2 * f);
    return lerp(lerp(gone_hash(i), gone_hash(i + float2(1, 0)), u.x), lerp(gone_hash(i + float2(0, 1)), gone_hash(i + 1), u.x), u.y);
}
float gone_zig(float t, float step_, float row)
{
    float c = t / step_, i = floor(c);
    return lerp(gone_hash(float2(i, row)), gone_hash(float2(i + 1, row)), c - i) - .5;
}

// How much of the card is left at q (1 all, 0 none). `ink` is darkened or made pale at the edge, `glow` is light of its own.
float PaperLeft(float2 q, float px, inout float3 ink, inout float3 glow)
{
    float kind = abs(_CardGone.x), side = _CardGone.x < 0 ? -1 : 1, u = _CardGone.y, seed = _CardGone.z, tall = _CardMid.w;
    float3 lip = float3(.98, .93, .84);
    bool inked = frac(kind) > .1 && frac(kind) < .4;
    if (inked) lip = float3(.102, .075, .133);
    float d;
    [branch] if (kind < 1.5)
    {
        float n = gone_noise(q / 32 + seed) * .62 + gone_noise(q / 12 + seed * 2.3) * .28 + gone_noise(q / 5 + seed) * .10;
        d = ((q.y / tall + .5) * .60 + n * .62 - u * 1.30 + .05) * tall * .6;
        float near = max(0, d);
        if (inked)
        {
            // Charred, with a rim of fire.
            ink = lerp(ink, lip, saturate(.5 + (11 - near) / px));
            ink = lerp(ink, float3(.95, .44, .11), saturate(.5 + (4.5 - near) / px));
            return saturate(.5 + d / px);
        }
        ink *= lerp(.07, 1, saturate((near - 1.5) / 17));
        glow += float3(1, .50, .12) * exp(-near / 2.2) * 1.5 + float3(1, .20, .02) * exp(-near / 10) * .40;
        return saturate(.5 + d / px);
    }
    [branch] if (kind < 3.5)
    {
        float2 along = float2(cos(_CardGone.w), sin(_CardGone.w));
        float t = dot(q, along), wide = inked ? 3.4 : 1.8;
        d = dot(q, float2(-along.y, along.x));
        if (kind > 2.5) { d += gone_zig(t, 19, seed) * 26 + gone_zig(t, 6, seed + 3) * 5; wide = 4 + 4 * gone_noise(q / 6 + seed); }
        d *= side;
        ink = lerp(ink, lip, 1 - smoothstep(wide - px, wide + px, d));
        return saturate(.5 + d / px);
    }
    [branch] if (kind < 4.5)
    {
        const float cell = 16;
        float2 g = q / cell;
        g.x += .5 * frac(floor(g.y) * .5) * 2;
        float h = gone_hash(floor(g) + seed), r = cell * .75 * smoothstep(h * .55, h * .55 + .42, u);
        d = length((frac(g) - .5) * cell) - r;
        float punched = step(.6, r);
        ink = lerp(ink, lip, punched * (1 - smoothstep(1.1, 1.1 + px, d)));
        glow += float3(.60, .38, 1) * punched * exp(-max(0, d) / 2.5) * .55 * (1 - u);
        return lerp(1, saturate(.5 + d / px), punched);
    }
    [branch] if (kind < 5.5)
    {
        // Every fold turns the paper beyond it a little to or from the light.
        float turn = 0, fold = 0;
        [unroll] for (int k = 0; k < 7; k++)
        {
            float a = gone_hash(float2(k, seed)) * 6.2831853;
            float e = dot(q, float2(cos(a), sin(a))) - (gone_hash(float2(k + 7, seed)) - .5) * tall * .62;
            turn += (e > 0 ? 1 : -1) * (.4 + .6 * gone_hash(float2(k + 13, seed)));
            fold = max(fold, 1 - abs(e) / 2.2);
        }
        ink *= 1 + u * .15 * turn;
        ink = lerp(ink, lip, saturate(fold) * .45 * u);
        float a2 = atan2(q.y, q.x);
        d = lerp(tall * 1.5, tall * .36, u) * (1 + .20 * gone_zig(a2 + 7, .55, seed)) - length(q);
        ink *= lerp(1, .50 + .50 * saturate(d / (tall * .16)), u);
        return saturate(.5 + d / px);
    }
    float w = _CardGone.w, a3 = seed * 2.1;
    float2 x = float2(cos(a3), sin(a3));
    float d1 = dot(q, x) + gone_zig(dot(q, float2(-x.y, x.x)), 34, seed) * 30;
    float d2 = dot(q, float2(-x.y, x.x)) + gone_zig(dot(q, x), 34, seed + 5) * 30;
    d = min((w < 1.5 ? 1 : -1) * d1, (fmod(w, 2) < .5 ? 1 : -1) * d2);
    ink = lerp(ink, float3(.80, .93, 1), .35);
    ink = lerp(ink, float3(.96, .99, 1), 1 - smoothstep(2.4 - px, 2.4 + px, d));
    return saturate(.5 + d / px);
}
#endif
