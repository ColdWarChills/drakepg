// Rewritten for drakepg from octopus7/rustlab sfxlab (MIT, LICENSE-rustlab.txt): the fragment of src/screen.wgsl.
// Included by an effect after its `float4 effect(float3 ro, float3 rd, float time)`: one camera ray per pixel of the
// panel, premultiplied out (Blend One OneMinusSrcAlpha), brightness on the light, the edge fade and the panel's opacity.
#ifndef FXLAB_FRAG_INCLUDED
#define FXLAB_FRAG_INCLUDED

float4 fxFrag(fxV2f i) : SV_Target
{
    float3 ro, rd;
    fxCamera(i.uv, ro, rd);
    float4 c = effect(ro, rd, _FxT);
    c.rgb *= _Bright;
    c = max(c, 0) * (fxEdgeFade(i.uv) * _Alpha);
    c.a = saturate(c.a);
    return c;
}

#endif
