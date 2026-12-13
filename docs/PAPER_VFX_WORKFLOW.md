# Paper effects for the block fight

## See it in Unity

Open the existing `dk` project, play the Boot scene, choose Continue or New Game and touch a roaming monster. Try a single Strike, a run of three Strikes, Guard and a lethal three-block Fire. The Review page has a 15-second reel and two finishes side by side at half speed. The reel uses staged editor fights with sound effects mixed in after recording.

The game uses original sheets drawn by code. No store package, model server or video player is required. The quickest way to change a shape is to open `.claude/worktrees/unity-port/scripts/paper_vfx.html` in a browser. Click any of the ten filenames to save its transparent sheet. Change the colour, silhouette or timing in the corresponding drawing function to make another variant. The model workflow below is optional.

| In Unity | What to keep readable |
| --- | --- |
| Crane, Wake | The bird faces right. The game aims it and draws its tail. Keep the beak on the same pixel in every cell. |
| Shear | A single clockwise gold crescent sweeps down the right side. Keep the middle open for the target. |
| Petals, Blaze | Petals is the white contact. Blaze gives it a red and gold second beat. Replace Blaze first when trying a new burst. |
| Aegis, Ink, Crystal | Guard and Defend open a shield. Poison leaves green ink. Knives and ice use sharp facets. Healing plays the facets backwards. |
| Dust, Flecks | Ground contact throws dust sideways. Keep falling scraps small enough to see the next enemy. |

## Make new art locally

Run these commands from `C:\Users\Epic\Desktop\dragonfab` with ComfyUI on 127.0.0.1:8188 (`C:\Users\Epic\ComfyUI_windows_portable\run_nvidia_gpu.bat`). Use original drawings or references you own.

**What works (tried 2026-12-13):** a Qwen key picture of real cut paper, whose pieces are then moved in code (step 2). **What doesn't:** LTX 2.5 image-to-video (5 takes) and a Qwen picture that holds all 16 frames (2 tries). See "What was tried" below.

### 1. Make a key image with Qwen

```powershell
python scripts/paper_keys.py hit --seed 1705 --matte --run
python scripts/paper_keys.py slash --seed 1704 --matte --run
```

These write `art/review/paper_vfx/keys/<effect>_key_<seed>.png` with real alpha (values under 10 zeroed). `--matte` also writes `_magenta.png` on exact #FF00FF, needed for video only. About 15-40 s per image on the RTX 5070 Ti; the first after a model swap is slower. Leave out `--run` to see the prompt. There is also `hit_contact`, a small closed star. Two seeds per effect are enough to pick from.

Qwen ignores the size it is asked for and fills the square. That doesn't matter for step 2, which scales the key itself. Pick the key whose pieces are separate (the hit) and that bows the right way (the slash). Reject keys with dark shadow strips along the edges.

### 2. Move the key's pieces in code (the route that works)

```powershell
python scripts/paper_keys.py hit --animate art/review/paper_vfx/keys/hit_key_1705.png --seed 12
python scripts/paper_keys.py slash --animate art/review/paper_vfx/keys/slash_key_1704.png --flat 6 --seed 10
```

Each writes one 2048 × 2048 RGBA sheet (4 × 4, read from the top left) into `art/review/paper_vfx/` in about 2 s, with no model.

- **Hit:** the key is split into its separate paper pieces by alpha (pieces that touch are split by a 3 px erosion). Cells 0-2 are a small contact opening fast. In cells 3-14 the same pieces fly out, spin a little and thin across their flight line as if turning edge-on. Every piece starts at least half the burst radius out, so the centre stays empty. Cell 15 is empty.
- **Slash:** the crescent is cut into 9 wedges along its arc. It is drawn tail to tip over cells 0-3 while turning 18° clockwise. From cell 5 the wedges peel off from the tail, fly out, fall and shrink.
- `--flat N` snaps the key to N flat colours and smooths the band edges into clean cut lines. Use it when Qwen paints a smooth gradient (slash 1704 has one).
- `--flip` mirrors the key first.
- The `--seed` sets the spin and drift. Timings and distances are at the top of `animate_hit` / `animate_slash`.

### 3. (Not recommended) Animate the key with LTX 2.5

`node scripts/paper_ltx.mjs run <key_magenta.png> <take name> --effect hit|slash --seed N --size 512|768 [--compression 18] --prompt "..."` queues one take through the HTTP API and saves its frames to `art/review/paper_vfx/takes/<name>/`. It takes 45-65 s at 512 or 768, 49 frames, one distilled pass. First-frame strength is 1, because the template's 0.7 belongs to its half-size first stage. CFG is 1, so the negative prompt does nothing. `node scripts/paper_ltx.mjs` with no arguments still writes the two drag-in UI workflows (`Paper-hit.json`, `Paper-slash.json`).

### 4. Pack frames

The packer needs Node and FFmpeg on PATH. It reads 16 evenly spaced frames from the selected interval (inclusive, zero-based) and removes the magenta matte. The matte is measured in each frame's corners, because LTX returns about (248,9,242) and it varies. The key is a tight ramp, so edges stay crisp. Blue spill is clamped, which suits warm paper.

```powershell
node scripts/paper_pack.mjs "art/review/paper_vfx/takes/slash_t2/frame_%03d.png" art/review/paper_vfx/work/slash_t2_pack.png 0 15
```

For an RGBA source append `--rgba`. Inspect over grey and dark green, and zoom 3× on edges for magenta fringe.

### 5. Try one sheet in the game

Stop Play. Keep a copy of the current PNG outside Assets, then replace just the matching PNG in `.claude/worktrees/unity-port/unity/Assets/Resources/Fx/PaperImpact`. Keep its filename and `.meta` file. No slicing in the Sprite Editor is needed. The importer uses Default, sRGB, alpha transparency, Clamp, Bilinear, no mipmaps, uncompressed. The max size is 1024, or 512 for Dust and Flecks.

Replay the same move at full speed. Check that the damage number, enemy cast and next block are readable. The strongest frame should happen early enough to see it at 30 fps. A player should be able to tell a single from a triple with the sound off. Try the finishing hit on a round enemy and a wide one.

`BlockPaper.cs` controls sheet timing, scale and colour. `BlockHits.cs` controls the hero gesture and contact. `PressFold.cs` and `PaperImpactMesh.cs` move the printed facets. To compare in an editor session, set `Drakepg.BlockLooks.Paper = false` and `Drakepg.BlockLooks.Kill = 1` before entering the fight. Restore `true` and `3` for the paper version. These are development switches.

## What was tried (2026-12-13)

- **LTX 2.5 i2v:** 3 hit takes, from the open key, the closed key, and the open key at 768. Each time the burst moved as one rigid object: it turned edge-on, re-formed as a pinwheel or a flower, then shrank to a dot. Even "the pieces slide outward, the gap grows" pulled it together. It never scattered.
- **LTX slash:** one take sat still for 36 frames with blob-like chips. One at 768 with compression 35 spun the crescent like a moon, its shape and colours drifting, with no cut and no peel.
- **Frame 0** is already softer than the key at 512.
- **Qwen 4 × 4 sheet:** different pieces and colours in each cell. The slash drew swords and digits. Unusable.
- **The rule:** these effects need the same rigid pieces in every frame, and both models redraw them each frame. Qwen is good for the paper look and code is good for motion.
