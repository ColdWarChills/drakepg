// The light every paper thing of the climb stands in: the floor (PaperPlace), the figures, masks and standing cut-outs
// (PaperCard), what a spell cuts into the floor (PaperCut) and what stands up from it (PaperPiece). Set for all of them
// at once by Game/Fx/PaperLight.cs. All places are in stage px (y down), lying on the floor.
#ifndef PAPER_LIGHT_INCLUDED
#define PAPER_LIGHT_INCLUDED

#define PAPER_LAMPS 6
#define PAPER_WAVES 5
#define PAPER_RUNS 3

float4 _PaperMid;                    // the lit middle x, y; how far its light reaches (floor px); how flat the floor lies
float4 _PaperSun;                    // its colour, its strength
float4 _PaperDusk;                   // what a figure's own colours are multiplied by far out
float4 _PaperFigure;                 // and in full light
float _PaperOwn;                     // 1: a figure shows the very colours of its picture in the light _PaperFigure, only spells light it more (the heroes' road); 0: as above
float4 _PaperLampAt[PAPER_LAMPS];    // spells: x, y, reach, strength
float4 _PaperLampCol[PAPER_LAMPS];   // colour, how high over the floor it burns
float4 _PaperWaveAt[PAPER_WAVES];    // the floor moving: x, y, radius, width
float4 _PaperWaveOf[PAPER_WAVES];    // height in sheets; 0 a ring running out, 1 a pit or a heap
float4 _PaperRunAt[PAPER_RUNS];      // light running out under the sheets: x, y, radius, width
float4 _PaperRunCol[PAPER_RUNS];     // colour, strength
float4 _PaperCount;                  // lamps, waves, runs
float4 _PaperOut;                    // where the light ends (PaperField): the landing x, y; how flat; how far up the roads (0: nowhere)
float4 _PaperWays;                   // how many roads; where their far legs begin on the side; how far up the one straight ahead; half their width
float4 _PaperShaded;                 // behind that line: what a figure's own colours are multiplied by; the light left on the floor

float PaperStage2World(float v) { return v * .01; }
float2 PaperStage(float3 world) { return float2(world.x * 100 + 640, 360 - world.y * 100); }
float4 PaperWorld(float2 stage) { return float4((stage.x - 640) * .01, (360 - stage.y) * .01, 0, 1); }

// A floor distance: what looks half as deep on the screen is as far as what is wide.
float PaperFar(float2 a, float2 b) { return length((a - b) / float2(1, _PaperMid.w)); }

// How much of the middle's light reaches a spot on the floor, 1 to 0.
float PaperFall(float2 floorAt) { return 1 / (1 + pow(PaperFar(floorAt, _PaperMid.xy) / _PaperMid.z, 2.6)); }

// How far behind the end of the light a spot on the floor lies, in floor px; under 0 it is in the light.
float PaperBehind(float2 floorAt)
{
    float2 f = float2(floorAt.x - _PaperOut.x, (floorAt.y - _PaperOut.y) / max(.05, _PaperOut.z));
    if (_PaperOut.w <= 0) return -1000;
    // Two roads round a square cut: its far corner.
    if (_PaperWays.x > 1.5 && _PaperWays.x < 2.5) return min(f.x - f.y, -f.x - f.y) * .70710678 - _PaperOut.w;
    // Roads that go straight away: behind a line across each, wider the farther off.
    float up = -f.y - _PaperOut.w, x = _PaperWays.x > 2.5 ? abs(f.x) : f.x;
    float d = min(up, x - _PaperWays.y + 40 + max(up, 0) * .35);
    if (_PaperWays.x > 2.5) { float on = -f.y - _PaperWays.z; d = max(d, min(on, _PaperWays.w + 40 + max(on, 0) * .35 - x)); }
    return d;
}

float PaperLampPower(int i, float2 floorAt)
{
    float d = PaperFar(floorAt, _PaperLampAt[i].xy) / _PaperLampAt[i].z;
    return _PaperLampAt[i].w / (1 + d * d * 4) * saturate(1.6 - d * .8);
}

// Light on a card that stands on the floor at `feet`, seen at `at`; `n`: the way its edge faces here (0 inside the
// card, up to 1 long at the edge). `ink` is the picture's colour. Figures never sink into the dark: they are the game.
// `low`: it hangs right over the light, which reaches it from under it (the masks). `own`: how little it cares where the
// light ends (what stands beside the roads).
float3 PaperLit(float3 ink, float2 at, float2 feet, float2 n, float low, float own)
{
    float fall = PaperFall(feet);
    float2 l = _PaperMid.xy - float2(0, 130) - at;
    l = lerp(l / max(1, length(l)), float2(0, 1), low);
    float3 light = lerp(_PaperDusk.rgb, _PaperFigure.rgb, saturate(fall * 1.25));
    float turn = dot(n, l);
    // The edge toward the light catches it, the edge away from it goes into its own shade.
    light *= 1 + (turn > 0 ? .34 : .52) * turn * lerp(.55, 1, fall);
    light = lerp(light, _PaperFigure.rgb, _PaperOwn);
    light *= lerp(1, _PaperShaded.rgb, smoothstep(-22, 22, PaperBehind(feet)) * (1 - own));
    float3 col = ink * light;
    [loop] for (int i = 0; i < (int)_PaperCount.x; i++)
    {
        float p = PaperLampPower(i, feet);
        float2 w = _PaperLampAt[i].xy - float2(0, _PaperLampCol[i].w) - at;
        w /= max(1, length(w));
        col += _PaperLampCol[i].rgb * p * (ink * .34 + (ink * .5 + .5) * .95 * saturate(dot(n, w)));
    }
    return col;
}

// Bright colours lean to white softly instead of being cut off flat. On the road only what is brighter than a picture can be.
float3 PaperShoulder(float3 c)
{
    float top = max(c.r, max(c.g, c.b));
    float eased = _PaperOwn > .5 ? min(top, 1) : top < .8 ? top : .8 + .2 * (1 - exp(-(top - .8) / .2));
    return lerp(c * (eased / max(top, 1e-4)), eased.xxx, .3 * saturate((top - 1) * .8));
}
#endif
