# Effects made rustlab's way: a brief for an outside review

Written 2026-12-15 by Claude for the designer to hand to ChatGPT. Everything a reviewer needs is in this file. Code facts are from branch `claude/unity-port` at commit `25025b97` (the same as the default branch `claude/sweet-cray-w6r64t`).

## 1. What is asked

We rewrote one effect from an outside project for our Unity game, and built a small tool around it. The designer likes the result and says it is not papery enough yet. Please review two things, in this order of weight:

1. **The look: how does this fire become paper without losing its force?** (section 4)
2. **The work: is the rewrite right, is it cheap enough, and will this way of working hold for many effects?** (section 5)

A written review is the ask. If you can also open the Unity project, build the variants of section 4 behind controls and show them as pictures; the limits are in section 7.

## 2. The game in six lines

- `drakepg`: a single-hero RPG for PC (Steam), Unity 6000.3, URP 17.3 with the 2D setup, C#, Gamma colour space, laid out for 1280x720 and drawn larger.
- The fight is in real time with a row of skill blocks. A run of one, two or three matching blocks plays as one move.
- **The look is cut paper:** flat painted shapes with clean cut edges, the hero a pinned paper doll, rooms built from paper layers with depth.
- Our own effects are paper too (`docs/PAPER_VFX_WORKFLOW.md`): sheets drawn by code, snapped to a few flat colours, pieces that fly out and thin as they turn edge-on, folds and facets (`unity/Assets/Resources/Fx/Paper*.shader`, `unity/Assets/Scripts/Game/Fx/BlockPaper.cs`, `PressFold.cs`).
- Before this job, none of our effect shaders was lit, had depth, or threw light on the ground.
- Original names and art only. Nothing from Artix Entertainment games.

## 3. What happened

- The designer watched the effects of `github.com/octopus7/rustlab` (MIT; Rust, wgpu, WGSL) and said: "the rustlab effects look insane", then "they looked crazy good. How do we do same things like he did ?"
- How that project works (our read is in `docs/research/what_others_do.md`, top entry): each effect is one fragment shader, `effect(ro, rd, time) -> rgb`, that works out the light along each line of sight into a small 3D scene. No meshes, no textures, one shared 64x64x64 block of noise. A tool draws any one effect at chosen moments in under a second, which let many agents work at once.
- We built step 1 of three (`docs/PLANS.md`, "Effects made the way rustlab makes them"): his shared kit rewritten in HLSL, his Fireball on top of it, a shot tool, and a trial in a real block fight behind a switch that is off by default.
- **His verdict on the result, whole:** "looks pretty good, still needs more papery feel. but this is much better than previously."

What he has said about effects before, in his words:

- 2026-12-13: "Visual effects are kinda below mid. really really want better visuals, more with vfx work, animations."
- 2026-12-14: "I want powerful visual response, skills and blocks should be powerful and distinctful, each block if it's single, dual or triple need to be very distinguishable."
- He likes hits that go far, pierce, and leave things stuck in the monster.
- Standing taste: clean flat shapes, no grain or noise texture on surfaces; flat cartoon stickers with a thick white rim, standing in a room with depth; he sees pixels, so every edge must be soft-stepped and clips are judged at 1920 wide or more.

## 4. The look: fire that is paper

### What is there now

- `unity/Assets/Resources/Fx/Lab/Fireball.shader`: his effect kept layer for layer. A burning body marched through a volume, coloured red to gold to white by heat; two halos; 156 sparks drawn as thin bright streaks; red light on the floor; wind streaks on the ground.
- It is drawn on one flat panel that flies from the mage's staff to the monster in place of today's folded-paper bolt. The gather at the staff and the hit are still today's paper effects.
- Pictures and the clip are in section 8.

### Why it does not read as paper (Claude's reading, not the designer's words)

- Colour runs in smooth gradients; paper is a few flat tones with a cut line between them.
- Every edge falls off softly into glow; paper ends in an edge.
- It moves as a fluid on every frame; our paper effects move in pieces that keep their shape, turn and thin edge-on.
- The sparks are streaks of light; ours are scraps with a face and an edge.
- Nothing in it casts the small shadow one sheet drops on the sheet below, which is what gives our rooms their depth.
- At the hit it hands over to a flat paper star, so two looks meet in one move.

### Directions Claude would try (ideas, none tried)

1. **Flat tones from the same heat:** snap the heat value to three or four steps (deep red, orange, gold, white) with a soft-stepped cut line (an `fwidth` edge, no stair-steps), and keep the volume march underneath so the shapes still roll and have depth.
2. **Sheets in layers:** treat each tone as its own sheet and let the brighter one drop a narrow dark offset shadow on the one below, so the fireball reads as stacked cut paper lit from one side.
3. **A cut edge with glow behind it:** end the body in a clean silhouette, with an optional thin pale rim like our stickers, and keep the halos as light behind the paper rather than as the body's own soft edge.
4. **Held shapes:** let the body's shape change at about 12 pictures a second while its flight stays smooth, as in stop-motion with paper.
5. **Scraps for sparks:** small torn or folded pieces that tumble and show a lit face and a thin dark edge, in place of streaks.
6. **One family at the hit:** the same tones and scraps carry into the gather and the burst, so the move is one look from start to end.
7. **The room answers:** the stage dims a little while the fire is out, and the fire's light lies on the ground as a flat warm shape. Stills with the room dimmed by half are in section 8.

### What we would like from you

- Which of these would you try first, which would you drop, and what is missing from the list? Say why in terms of what the eye reads.
- Where is the line? He called the glowing version "much better than previously", so the force must stay. Which parts of the realistic fire carry that force (the white-hot core, the rolling wake, the light on the floor, the count of sparks) and must survive the paper treatment?
- **Single, pair and triple must differ in kind, not only in size.** Today a longer run only makes the panel larger. With this technique, what would a single, a pair and a triple of fire each be?
- The paper treatment should live in the shared kit as a few controls, so that every later effect gets it without being written twice. Is that sound, and what should those controls be?
- How should the result be judged? We check a look with an unlabelled sheet of small pictures and at 3x on the edges. Name any better test.

## 5. The work

Files, all new unless marked:

| File | What it is |
| :-- | :-- |
| `unity/Assets/Resources/Fx/Lab/FxLabKit.hlsl` | His `common.wgsl`, `light.wgsl` and the camera of `screen.wgsl`, function for function, same names. The rewrite rules are at the top. |
| `unity/Assets/Resources/Fx/Lab/FxLabFrag.hlsl` | The fragment that calls an effect and writes it out. |
| `unity/Assets/Resources/Fx/Lab/Fireball.shader` | His `effects/fireball/effect.wgsl` rewritten. |
| `unity/Assets/Resources/Fx/Lab/Starter.shader` | His starter ball: the template for a new effect, and the test that the camera is right. |
| `unity/Assets/Resources/Fx/Lab/HOWTO.md` | How to add an effect, 38 lines. |
| `unity/Assets/Resources/Fx/Lab/LICENSE-rustlab.txt` | His MIT notice. |
| `unity/Assets/Scripts/Game/Fx/FxLab.cs` | The noise block made in code with his seed, a material by name, the panel, and the trial switch. |
| `unity/Assets/Scripts/Game/Fx/FxLabBolt.cs` | The throw in the block fight. |
| `unity/Assets/Editor/FxLabShots.cs` | The shot tool, the cost measure and the menu. |
| `unity/Assets/Scripts/Game/Fx/BlockHits.cs` (changed) | One added line in `BoltFly`: `if (LabBolt(t, b, from, land)) return;` |

How it differs from his, on purpose:

- His effect returns a whole picture over a dark studio. Ours returns light plus how much the body hides what is behind it (premultiplied, blend `One OneMinusSrcAlpha`); his studio gives 0; glow only adds.
- Time is a property set on each panel, never `_Time`, and in the fight it runs on our `Anim` clock, which battle speed scales.
- His floor at height 0 is lowered each frame onto our ground line.
- The panel fades out before its border so that no light ends in a straight line.

Please check:

1. **Is the rewrite faithful?** The usual traps from WGSL to HLSL: matrix and vector order (`M * v` became `mul(v, M)` with the same constructor numbers), `fract` and `%` on negatives, loops the compiler may unroll or refuse, texture reads inside loops (`tex3Dlod` only), names HLSL reserves. His sources are at `https://raw.githubusercontent.com/octopus7/rustlab/main/sfxlab/src/` and `.../sfxlab/effects/fireball/`.
2. **Colour.** His target is plain 8-bit with no tone curve and values above 1 clip when written. Our project is Gamma and also writes values straight. One known difference: our camera target clips after blending, his at write, so the two differ only while a panel fades. Is anything else off?
3. **Cost.** Measured: the panel at its size in the fight adds about 0.85 ms a frame at 1920x1080 and 1.5 ms at 2560x1440 for a run of two, 1.5 and 2.4 ms for a run of three, on an RTX 5070 Ti. That was a draw test in the editor (40 panels in one command buffer, minus the same with none), not a running fight. The body takes up to a couple of hundred steps per pixel and then loops over 156 sparks. What would you cut first for a weak laptop: fewer steps, a smaller panel drawn at half size, an early exit outside the body's box, or frames baked to a sheet? Is the measure itself sound?
4. **The shot tool.** `Drakepg.EditorTools.FxLabShots.Shots("Fireball", "0.5,1,1.5,2,2.5", 768)` draws without play mode, on black or over a picture of a real fight, into a new folder per run under `art/tests/fxlab/` with a `report.md`. Five 768 px pictures take about a quarter of a second. Anything missing that a worker making effects would need (a strip of frames, a side-by-side of two versions, a difference picture)?
5. **The how-to.** Could someone who has never seen this add a second effect from `HOWTO.md` and `Starter.shader` alone? What would trip them?
6. **Many effects at once.** The plan for step 3 is several workers, one effect file each, one Unity editor drawing for all of them. His project could do this because each effect is its own folder and the renderer needs no shared window. Where will ours break: shader compile time, one editor as a queue, name clashes, the global noise texture, anything else?

What was checked already:

- The starter ball lands where his camera maths puts it, to half a pixel, in the tool and in the running game, at two camera angles; its colour matches his to one step in 255.
- The noise block's first bytes match an independent run of his generator.
- A bot won a full mage block fight with the switch off and again with it on, with no errors and no panel left behind.
- The panel's outer 30 px change the picture by exactly nothing at all five moments.

## 6. Known rough (no need to find these again)

- The hit is still today's paper star, so two looks meet there.
- The wake covers the mage's arm and staff for three frames at the launch.
- The red halo and the light on the floor are faint unless the room is dimmed.
- In the fight the lab ball flies a flatter arc than today's bolt.
- Cost was not measured in a running fight; x2 battle speed and a hitch on the first throw were not checked.
- The shot tool falls back to a hard-coded folder, because the editor opens the project through a junction (`C:/Users/Epic/dk`).
- We have not seen rustlab's effects move. His code was read, never built or run.

## 7. Limits

- **A review first.** Say what is true in the code and pictures separately from what you would try. Leave out anything you did not read, run or see; "not checked" is a fine answer.
- Do not build or run rustlab's code or install Rust unless the designer says so. His MIT notice stays beside anything rewritten from his files.
- If you work in the project: one agent in the Unity editor at a time, so say so before you start. Work on your own branch from `claude/unity-port`; do not push to `claude/sweet-cray-w6r64t`.
- Variants go behind controls or as new files in `unity/Assets/Resources/Fx/Lab/`. The default look, and the game with the trial switch off, stay as they are.
- Do not touch these, which hold another session's unsaved work: `unity/Assets/Resources/Fx/BodyHit.shader`, `unity/Assets/Scripts/Game/Fx/FxBodySplash.cs`, `unity/Assets/Scenes/Boot.unity`, `unity/Packages/`, `unity/ProjectSettings/`, `unity/Assets/Editor/Dc*.cs`.
- No new packages or store assets, no Unity Particle System or VFX Graph for this: the point is one shader per effect.
- No grain or paper texture laid over surfaces; he reads that as dirty.

## 8. What to look at

In Unity: menu Drakepg, Fx Lab, tick "Trial: lab Fireball in the block fight"; then Play, Block fight, Mage, and play a Fire block. Untick for today's bolt.

On this PC, under `C:\Users\Epic\Desktop\dragonfab\.claude\worktrees\unity-port\art\tests\fxlab\step1\` (not in git):

| File | Shows |
| :-- | :-- |
| `fireball_clip_today_then_lab.mp4` | Today's bolt, then the lab Fireball, same fight and framing, then both slowed 4x. 1920x1080, 60 a second, 11 s. |
| `sheet_today.png`, `sheet_lab.png` | The same move frame by frame, old and new. |
| `sheet_stills.png` | Five moments: on black, over the fight, and with the room dimmed by half. |
| `stills_black\`, `stills_fight\`, `stills_fight_dim50\` | The single pictures, each folder with its `report.md`. |

If you cannot open the repository, ask the designer for the clip, the three sheets, and these five files: `FxLabKit.hlsl`, `FxLabFrag.hlsl`, `Fireball.shader`, `FxLabBolt.cs`, `HOWTO.md`.

## 9. What we want back

1. **The look:** your order for the directions in section 4, anything missing, what must survive, and what single, pair and triple should be. If you built variants: one labelled sheet, same moments, same framing, old beside new.
2. **The work:** findings in order of weight. For each: the file and line or the picture, what is wrong, how sure you are (read, ran, or guess), and the smallest fix.
3. **The way of working:** what will break at ten effects and at fifty.
4. **Anything you would do differently from the start**, said plainly, even if it means this route is the wrong one.
