// Masses of leaves far off, worked out and not painted (PaperFar.shader, PaperRoad.shader): one row of round crowns with the tips of leaves all round
// them. Hard edges, as wide as one px of the screen at every zoom.
#ifndef PAPER_LEAVES_INCLUDED
#define PAPER_LEAVES_INCLUDED

float hash11(float p) { p = frac(p * .1031); p *= p + 33.33; p *= p + p; return frac(p); }

// How much of a pixel lies past an edge that is `d` px away.
float On(float d, float px) { return saturate(.5 + d / px); }

// The line a row of crowns hangs on: `arch.x` the height of its middle, and how it comes down at the sides: `arch.y` how fast, from `arch.z` px on.
float Arch(float x, float3 arch) { float o = max(0, abs(x - 40) - arch.z); return arch.x + o * o * arch.y; }

// How deep inside the row `p` lies, in px. `wide`: a crown a so many px; `line_`: the line's height; `low` and `more`: a crown's least radius and how
// much bigger it may be, in shares of `wide`; `tip`: how long the leaves are.
float LeavesOn(float2 p, float wide, float seed, float3 arch, float mid, float low, float more, float tip)
{
    float cell = floor(p.x / wide), d = -10000;
    [unroll] for (int i = -1; i <= 1; i++)
    {
        float c = cell + i, h = hash11(c * 3.7 + seed), g = hash11(c * 5.3 + seed + 7);
        float x = (c + .5 + (h - .5) * .5) * wide;
        float2 o = float2(p.x - x, p.y - Arch(x - mid, arch) - (g - .5) * wide * .3);
        d = max(d, (low + more * g) * wide + wide * tip * (1 - 2 * abs(sin(atan2(o.y, o.x) * 8.5 + h * 6))) - length(o));
    }
    return d;
}

float Leaves(float2 p, float wide, float seed, float line_, float mid, float low, float more, float tip) { return LeavesOn(p, wide, seed, float3(line_, 0, 0), mid, low, more, tip); }
#endif
