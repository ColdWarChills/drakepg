// Rewritten for drakepg from octopus7/rustlab sfxlab (MIT, LICENSE-rustlab.txt beside this file):
// src/common.wgsl, src/light.wgsl and the camera of src/screen.wgsl, function for function, same names.
//
// HOW AN EFFECT IS REWRITTEN (his effect.wgsl -> one Lab/<Name>.shader, see HOWTO.md):
//  - His effect() returns a finished picture over his dark studio. Ours returns float4(light, coverage), premultiplied,
//    drawn with Blend One OneMinusSrcAlpha over the fight: studio() gives 0, and alpha = 1 - (everything that dims what
//    is behind, e.g. his `col = col*trans + light` gives alpha 1 - trans). Light added before that dimming stays
//    dimmed with it; light added after (halos, sparks, floor glow) goes into rgb with alpha 0, i.e. it simply adds.
//  - WGSL -> HLSL: vec3f -> float3, let/var -> float, fract -> frac, mix -> lerp, select(f, t, c) -> (c ? t : f),
//    vec2i -> int2, a matrix times a vector `M * v` -> `mul(v, M)` with the SAME constructor numbers (fxRotate too).
//    Rename locals that are HLSL words: line, point, sample, triangle, half -> ln, pt, smp, tri, hf.
//    `frame.size` -> _Size.xy, `frame.time` -> the time argument. Floors at y = 0 -> y = fxGround; floor light * _Floor.
//    Long loops get [loop]; textures are read with tex3Dlod only (no derivatives in loops).
#ifndef FXLAB_KIT_INCLUDED
#define FXLAB_KIT_INCLUDED

#include "UnityCG.cginc"

// ---------------------------------------------------------------- the frame (set per panel, never _Time)

float _FxT;        // seconds: the effect's own clock (a moment can be drawn exactly)
float4 _Size;      // xy: the panel's size in screen pixels (his frame.size; his per-pixel jitter needs it)
float4 _View;      // the window of his camera's picture plane the panel shows: left, bottom, right, top (his card: -.5 .. .5)
float _Yaw;        // degrees; 0 looks from +Z, 90 from +X
float _Pitch;      // degrees down (his default 12)
float _Zoom;       // his zoom: camera distance 1.75 / zoom
float _Bright;     // overall brightness (rgb only)
float _Floor;      // floor light strength
float _FloorY;     // floor height in metres (his floor is y = 0; lower it to lay his floor light on our ground)
float _Edge;       // fade to nothing this far (uv) from the panel's border, so no light ends in a straight line
float _Alpha;      // whole panel opacity (fades in and out)

#define fxGround _FloorY

// ---------------------------------------------------------------- common.wgsl

// Noise is a read-only, filtered 3D lattice shared by the effects (FxLab.Noise: 64^3 R8, his seed, repeat, bilinear).
sampler3D _FxNoise;

// His dark studio, as nothing: our effects are laid over a fight.
float3 studio(float3 rd)
{
    return float3(0, 0, 0);
}

float2 boxRange(float3 ro, float3 rd, float3 lo, float3 hi)
{
    float3 inv = abs(rd) > 1e-8 ? 1.0 / rd : 1e8;
    float3 a = (lo - ro) * inv;
    float3 b = (hi - ro) * inv;
    float3 nearV = min(a, b);
    float3 farV = max(a, b);
    return float2(max(max(nearV.x, nearV.y), max(nearV.z, 0.0)), min(min(farV.x, farV.y), farV.z));
}

float noise3(float3 p)
{
    float3 f = frac(p);
    float3 uv = floor(p) + f * f * (3.0 - 2.0 * f) + 0.5;
    return tex3Dlod(_FxNoise, float4(uv / 64.0, 0)).r;
}

float fbm3(float3 p)
{
    return 0.57 * noise3(p) + 0.29 * noise3(p.yzx * 2.03 + float3(17.7, 9.2, 7.2))
         + 0.14 * noise3(p.zxy * 4.11 + float3(29.6, 5.3, 7.6));
}

float hash21(float2 p)
{
    float3 v = frac(p.xyx * 0.1031);
    v += dot(v, v.yzx + 33.33);
    return frac((v.x + v.y) * v.z);
}

float noise2(float2 p)
{
    // Add offsets as integers before converting to float (his note: a float offset fused into the hash can give the
    // same corner two different values).
    int2 i = int2(floor(p));
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = lerp(hash21(float2(i)), hash21(float2(i + int2(1, 0))), u.x);
    float b = lerp(hash21(float2(i + int2(0, 1))), hash21(float2(i + int2(1, 1))), u.x);
    return lerp(a, b, u.y);
}

float fbm(float2 p)
{
    float2 v = p;
    float sum = 0.0;
    float weight = 8.0 / 15.0;
    [unroll] for (int i = 0; i < 4; i++)
    {
        sum += weight * noise2(v);
        v = mul(v, float2x2(1.6, 1.2, -1.2, 1.6)) + float2(3.4, 7.9);
        weight *= 0.5;
    }
    return sum;
}

// ---------------------------------------------------------------- light.wgsl

// World-space primitives for luminous effects. Distances, stroke widths and velocities are in metres.
static const float fxTau = 6.28318530718;
static const float3 fxCenter = float3(0.0, 0.30, 0.0);

// Use as mul(v, fxRotate(a)) where his code says fxRotate(a) * v.
float2x2 fxRotate(float a)
{
    return float2x2(cos(a), sin(a), -sin(a), cos(a));
}

float2 fxPolar(float a)
{
    return float2(cos(a), sin(a));
}

// Signed sector coordinates + index. The index wraps at the negative X axis.
float3 fxFold(float2 q, float n)
{
    float k = round(atan2(q.y, q.x) * n / fxTau);
    return float3(mul(q, fxRotate(-k * fxTau / n)), k - floor(k / n) * n);
}

float fxBox(float3 p, float3 radius)
{
    float3 d = abs(p) - radius;
    return length(max(d, 0)) + min(max(d.x, max(d.y, d.z)), 0.0);
}

float fxRod(float3 p, float3 a, float3 b)
{
    float3 v = b - a;
    return length(p - a - v * clamp(dot(p - a, v) / max(dot(v, v), 1e-9), 0.0, 1.0));
}

float fxPlane(float3 ro, float3 rd, float3 normal, float h)
{
    float d = dot(normal, rd);
    if (abs(d) < 1e-5) return -1.0;
    return (h - dot(normal, ro)) / d;
}

// Surface depths. Endpoints are reversed on a miss.
float2 fxBall(float3 ro, float3 rd, float radius)
{
    float d = dot(ro, rd);
    float det = d * d - dot(ro, ro) + radius * radius;
    if (det < 0.0) return float2(1, -1);
    return -d + float2(-1, 1) * sqrt(det);
}

// Closest approach, fractional position along the segment and ray depth.
float3 fxTrail(float3 ro, float3 rd, float3 a, float3 b)
{
    float3 delta = a - ro;
    float3 v = b - a;
    float3 side = delta - rd * dot(delta, rd);
    float3 span = v - rd * dot(v, rd);
    float h = clamp(-dot(side, span) / max(1e-12, dot(span, span)), 0.0, 1.0);
    return float3(length(side + h * span), h, dot(delta + v * h, rd));
}

float fxRay(float3 delta, float3 rd)
{
    return length(delta - rd * dot(delta, rd));
}

float fxGlow(float distance, float width)
{
    float d = abs(distance) / width;
    return exp(-d * d) + 0.36 * exp(-d * 0.42) + 0.055 * exp(-d * 0.12);
}

// Four diffraction spikes aligned with the world up vector, with camera roll derived from the ray.
float fxStar(float3 delta, float3 rd, float w)
{
    float3 perpendicular = normalize(float3(rd.z, 0, -rd.x) + float3(1e-7, 0, 0));
    float2 d = abs(float2(dot(delta, perpendicular), dot(delta, cross(rd, perpendicular)))) / w;
    float r = length(d);
    return 1.7 * exp(-r * r) + 0.64 * exp(-r * 0.34)
        + 0.82 * exp(-min(d.x, d.y) * 3.4 - max(d.x, d.y) * 0.126);
}

float3 fxBrass(float3 n, float3 rd, float3 tint)
{
    float3 r = reflect(rd, n);
    float fresnel = pow(1.0 - clamp(-dot(n, rd), 0.0, 1.0), 3.0);
    float edge = pow(max(0.0, dot(r, normalize(float3(-0.8, 0.45, 0.42)))), 24.0);
    float strip = exp(-37.0 * (r.x - 0.32) * (r.x - 0.32)) * abs(r.z);
    float sky = 0.12 + 0.5 * smoothstep(-0.16, 0.55, r.y) + 0.32 * exp(-26.0 * abs(r.y + 0.16));
    return tint * (sky + 0.46 * fresnel + 0.51 * strip + 0.91 * edge) + float3(0.49, 0.43, 0.32) * (edge + strip * strip);
}

// Ground bounce. Ours: only the light (his studio is 0), on the floor at fxGround, scaled by _Floor.
float3 fxFloor(float3 ro, float3 rd, float3 light, float radius)
{
    if (rd.y >= -0.0001) return studio(rd);
    float2 p = ro.xz - rd.xz * (ro.y - fxGround) / rd.y;
    float d = dot(p, p) / (radius * radius);
    return studio(rd) + _Floor * light * exp(-d) * (0.72 + 0.38 * noise3(float3(p * 47.0, 1)));
}

// ---------------------------------------------------------------- screen.wgsl (his camera, on a panel)

// His camera: an orbit round (0, 0.30, 0) at 1.75 / zoom metres, focal 1.75; `uv` 0-1 over the panel, y up.
void fxCamera(float2 uv, out float3 ro, out float3 rd)
{
    float2 p = lerp(_View.xy, _View.zw, uv);
    float yaw = radians(_Yaw), pitch = radians(_Pitch);
    float3 horizontal = float3(sin(yaw), 0, cos(yaw));
    float3 back = horizontal * cos(pitch) + float3(0.0, sin(pitch), 0.0);
    float3 right = float3(horizontal.z, 0, -horizontal.x);
    float3 up = cross(back, right);
    ro = float3(0, 0.30, 0) + (1.75 / max(_Zoom, 1e-3)) * back;
    rd = normalize(p.x * right + p.y * up - 1.75 * back);
}

float fxEdgeFade(float2 uv)
{
    if (_Edge <= 0) return 1;
    float2 e = min(uv, 1 - uv);
    return smoothstep(0, _Edge, e.x) * smoothstep(0, _Edge, e.y);
}

struct fxIn { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
struct fxV2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

fxV2f fxVert(fxIn v)
{
    fxV2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    return o;
}

// The effect file defines `float4 effect(float3 ro, float3 rd, float time)`, then includes FxLabFrag.hlsl (fxFrag).
#endif
