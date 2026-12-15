# Fx Lab: adding an effect (rustlab's way)

One effect = one shader file here. It works out the effect along a camera ray for every pixel of a flat panel.
The shared kit is `FxLabKit.hlsl` (his common/light/screen code) plus `FxLabFrag.hlsl`. His licence is in `LICENSE-rustlab.txt`.

## 1. Copy the template
Copy `Starter.shader` to `<Name>.shader`. Rename it in the first line: `Shader "Drakepg/FxLab/<Name>"`. Keep the credit line on top.
The file name is the effect's name everywhere (`FxLab.Spawn("<Name>", ...)`, the shot tool). Nothing else needs to be registered.

## 2. Rewrite his `effect.wgsl` almost line by line
- `fn effect(ro, rd, time) -> vec3f` becomes `float4 effect(float3 ro, float3 rd, float time)`. It returns **light and coverage**, not a picture.
  His studio is 0. Alpha = how much the body hides what is behind it. His `col = col*trans + light` gives `alpha = 1 - trans`.
  Glow added after that (halos, sparks, floor light) only adds: it goes into rgb and leaves alpha alone.
  A solid surface returns `float4(colour, 1)`, and a miss returns `float4(0, 0, 0, 0)`.
- Types and functions: `vec3f` to `float3`, `let/var` to `float`, `fract` to `frac`, `mix` to `lerp`, `vec2i` to `int2`,
  `select(f, t, c)` to `(c ? t : f)`, `i32(x)` to `int(x)`, `f32(i)` to `float(i)`.
- Matrices: `M * v` becomes `mul(v, M)` with the **same numbers** in the constructor, and `fxRotate(a) * v` becomes `mul(v, fxRotate(a))`.
- Rename locals that HLSL reserves: `line`, `point`, `sample`, `triangle` and `half` become `ln`, `pt`, `smp`, `tri` and `hf`.
- `frame.size` becomes `_Size.xy`. Time is always the `time` argument, never `_Time`.
- His floor at `y = 0` becomes `fxGround`, and any light on the floor is multiplied by `_Floor`. `fxFloor` already does both.
- Put `[loop]` on long loops, and read noise only through `noise3` / `fbm3`, which use `tex3Dlod`.
- Keep `#pragma editor_sync_compilation`, so the first draw is the effect and not a blank shader.

## 3. Look at it without play mode
Use Unity menu **Drakepg > Fx Lab > Shots of every effect**, or run it through `execute_code`:
```
Drakepg.EditorTools.FxLabShots.Shots("MyEffect", "0.5,1,1.5,2,2.5", 768);              // on black, his card framing
Drakepg.EditorTools.FxLabShots.Shots("MyEffect", "1,2", backdrop: "C:/.../fight.png",
    x: 640, y: 470, k: 450, dim: 0.5f, view: 0.95f, edge: 0.08f);                     // over a fight picture
```
Each run writes its PNGs and a `report.md` (times, settings, ms per draw, compile errors) to a new folder `art/tests/fxlab/run-.../`.
`k` is how many pixels his card spans; `x, y` is where his camera's target (0, 0.30, 0) lands. Use a `view` wider than 0.5 with
`edge` about 0.08 over a bright fight, so glow fades out before the panel's edge. `yaw`, `pitch` and `zoom` work as in his tool.

## 4. In a fight
`FxLab.Spawn(name, parent, sortingOrder)` gives a panel. Set its `Time`, `View`, `FloorY`, `Alpha` and the rest, then
`Place(targetDesignPx, k)` every frame from an `Anim` tween. `FxLabBolt.cs` shows a full throw: the mage's Fire, behind the
**Trial** tick in the same menu. `FxLab.Project` gives a world point's spot under his camera, and `FxLab.FloorFor` lowers his floor onto our ground.
