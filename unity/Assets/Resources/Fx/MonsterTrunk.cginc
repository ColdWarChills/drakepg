// The Mammoth's trunk (World/PaperMonster.Trunk.cs, 2026-12-26), for passes 6 and 7 of MonsterPaper.shader: a tube bent and blown up anew for every picture, in the
// same flat colours, with the same hard steps of light and the same ink as the cut pieces round it.
#include "UnityCG.cginc"

float4 _SkinLight, _SkinBase, _SkinShade, _SkinCrease, _TipLight, _TipBase, _TipShade, _TrunkInk;
float4 _Trunk;                  // x: its length in px; y: where its red end begins, in parts of the length; z: how tight it is blown up, 0 to 1

struct V { float4 pos : POSITION; float3 uv : TEXCOORD0; float3 ex : TEXCOORD1; };
struct F { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; float3 ex : TEXCOORD1; };

// uv: along it (0 to 1; in its round end and its hole: how far out), across it (px from its middle; in the round things -1 to 1), its radius there in px.
// (In px it goes evenly over both triangles of a piece whose two ends are not equally thick; as a part of the radius its light would have teeth.)
// ex: how much the side over 0 looks to the light (-1 to 1); what it is (0 the tube, 1 its round end, 2 the hole in that, 3 the disc under its root, 4 a drop); 1 = in ink.
F trunkVert(V a)
{
    F o;
    o.pos = UnityObjectToClipPos(a.pos);
    o.uv = a.uv;
    o.ex = a.ex;
    return o;
}

float across(F i) { return i.ex.y < .5 ? i.uv.y / max(i.uv.z, .01) : i.uv.y; }

float covered(F i)
{
    float far = i.ex.y < .5 ? abs(across(i)) : length(i.uv.xy);
    // A drop is pointed at its upper end.
    if (i.ex.y > 3.5) far = length(float2(i.uv.x, i.uv.y / max(.02, 1 - .62 * saturate(-i.uv.x) - .38 * saturate(-i.uv.x) * saturate(-i.uv.x))));
    return saturate((1 - far) * i.uv.z + .5);
}

// 1 where x is over 0, with an edge one px wide; `px`: how many px one of x is.
float over(float x, float px) { return saturate(x * px + .5); }

float3 skinned(F i)
{
    float what = i.ex.y, r = i.uv.z, v = clamp(across(i), -1, 1), g = i.ex.x;
    if (what > 3.5) return lerp(float3(.66, .84, .90), float3(.93, .98, 1), over(-.30 - length(float2(i.uv.x - .15, i.uv.y + .30)) + .52, r));
    if (what > 2.5) return _SkinBase.rgb;
    if (what > 1.5) return float3(.23, .08, .14);
    float u = what > .5 ? 1 : i.uv.x, wide = _Trunk.x;
    float tight = _Trunk.z * smoothstep(0, .22, u), red = over(u - _Trunk.y - .018 * (1 - v * v), wide);
    float3 base = lerp(_SkinBase.rgb, float3(.76, .49, .42), tight), light = lerp(_SkinLight.rgb, float3(.89, .65, .55), tight), shade = lerp(_SkinShade.rgb, float3(.57, .32, .32), tight);
    base = lerp(base, _TipBase.rgb, red);
    light = lerp(light, _TipLight.rgb, red);
    shade = lerp(shade, _TipShade.rgb, red);
    // Where it grows out of the face it has the face's own colour.
    float t = saturate((u - .075) / .09), k = abs(g) * t, side = v * sign(g);
    float3 c = lerp(base, shade, over(-side - 1 + .55 * k, r) * step(.01, k));
    c = lerp(c, light, over(side - 1 + .25 * k, r) * step(.01, k));
    // Its folds go with it as it swells: farther apart, and shorter where the skin is tight.
    float first = .15, gap = (_Trunk.y - .03 - first) / 8, n = clamp(round((u - .02 * (1 - v * v) - first) / gap), 0, 8);
    float off = abs(u - .02 * (1 - v * v) - first - n * gap) * wide, half_ = lerp(.62, .5, _Trunk.z) * wide / 130;
    float end = (frac(n * .5) < .25 ? .10 : .50) - .55 * _Trunk.z * smoothstep(.2, .5, u) * (1 - smoothstep(.62, .85, u));
    float fold = saturate(half_ + .5 - off) * over(end - v, r) * saturate(t * 2 - .2) * (1 - red) * (what < .5 ? 1 : 0);
    c = lerp(c, lerp(_SkinCrease.rgb, shade, .6 * _Trunk.z), fold);
    // Tight as a balloon it shines.
    float2 e = float2((u - .46) / .075, (side - .52) / .13);
    c = lerp(c, float3(1, .86, .79), over(1 - length(e), min(r * .13, wide * .075)) * step(.55, _Trunk.z) * step(.3, k) * (what < .5 ? 1 : 0));
    return c;
}
