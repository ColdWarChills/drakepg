// How the floor of the heroes' road moves under a blow, and what a spell throws on it: for the road (PaperRoad.shader) and the round deck (PaperDeck.shader).
// After PaperLight.cginc.
#ifndef PAPER_FLOOR_INCLUDED
#define PAPER_FLOOR_INCLUDED

// How much of a pixel lies past an edge that is `d` px away. (PaperLeaves.cginc has the same.)
float Edge(float d, float px) { return saturate(.5 + d / px); }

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
        sum += _PaperLampCol[i].rgb * _PaperLampAt[i].w * (.34 * Edge(.26 * reach - d, flat_) + .26 * Edge(.52 * reach - d, flat_) + .18 * Edge(.86 * reach - d, flat_));
    }
    [loop] for (int m = 0; m < (int)_PaperCount.z; m++)
    {
        float off = abs(PaperFar(f, _PaperRunAt[m].xy) - _PaperRunAt[m].z), wide = max(1, _PaperRunAt[m].w);
        sum += _PaperRunCol[m].rgb * _PaperRunCol[m].w * (.14 * Edge(1.1 * wide - off, flat_) + .16 * Edge(.45 * wide - off, flat_));
    }
    return sum;
}
#endif
