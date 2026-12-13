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

Run these commands in PowerShell from `C:\Users\Epic\Desktop\dragonfab`. Use original drawings or references you own. Start by making one clean pose. The motion and the game camera should stay separate.

### 1. Make a key image with Qwen

Start `C:\Users\Epic\ComfyUI_windows_portable\run_nvidia_gpu.bat`. The two commands below submit one job each to the local server at 127.0.0.1 on port 8188. Omit `--run` to print the full prompt and destination first.

```powershell
python scripts/paper_keys.py hit --seed 1703 --matte --run
python scripts/paper_keys.py slash --seed 1704 --matte --run
```

Look in `art/review/paper_vfx` for `hit_matte_1703.png` and `slash_matte_1704.png`. Use a new seed for each retry. The runner uses the existing Qwen 2.1 graph, 1024 square, 30 Euler steps, CFG 1, no image references. For a still cutout omit `--matte` and check for real alpha. A checkerboard painted into an RGB image will show up in combat.

Pick the burst with a strong directional silhouette and three clean values at thumbnail size. For the slash, look for a fine tip, thick leading edge and one hard fold on the underside. Reject cast shadows, glow or pink reflections. Keep the background flat magenta for video.

### 2. Animate the key with LTX 2.5

1. Drag `art/review/paper_vfx/Paper-hit.json` or `Paper-slash.json` into ComfyUI. These local files have already been generated. On a fresh checkout, run `node scripts/paper_ltx.mjs` once. It reads the installed portable template and checks the four required model files. It refuses to overwrite a workflow.
2. In **Choose the hit key on magenta** or **Choose the slash key on magenta**, upload the matching PNG. The graph has a motion prompt, 512 × 512 pixels, 49 frames at 24 fps and a fixed seed. Use one pass. The local Gemma 12B encoder handles the prompt. The extra E2B prompt enhancer and 2× upscaler in the bundled template are skipped. The joint latent uses the audio VAE. Only the video frames are decoded.
3. For each new take change the **Save Image** prefix, for example to `paper_vfx/hit2/frame`, to give it its own folder. Queue once. Check the first, peak and last frames. Keep one snap with a fixed centre. Discard takes that pan, pulse twice, bend the background or turn the paper into smoke.
4. For a hit, aim for a small contact, a fast radial opening, then separated shards and an empty centre. For a slash, let the tail chase the leading tip and peel apart. Keep the actual enemy fold in Unity. It needs the current monster texture, wounds and floor position.

The workflow files and paths were checked locally. Model inference was not run. If a node is missing after a ComfyUI update, the HTML exporter above works offline.

### 3. Pack and preview

The packer needs Node and FFmpeg on PATH. It reads 16 evenly spaced frames from the selected interval, removes the magenta matte and adds padding. The first and last arguments are inclusive, zero-based indices within the input. The first saved file is frame 0 even if its filename starts at 00001.

```powershell
$frames = "$HOME\ComfyUI_windows_portable\ComfyUI\output\paper_vfx"
$out = "art/review/paper_vfx"
node scripts/paper_pack.mjs "$frames\hit\frame_%05d_.png" "$out\Blaze.png" 0 48
node scripts/paper_pack.mjs "$frames\slash\frame_%05d_.png" "$out\Shear.png" 0 48
```

For a clip use the MP4 path as the first argument. For a transparent PNG sequence or RGBA video append `--rgba`. Use real alpha for pink or purple art. If the motion only fills frames 6 through 36, use `6 36` and choose a new output name. Keep the result as one 2048 × 2048 RGBA PNG, four columns by four rows, read from the top left. Inspect it over light and dark backgrounds for fringing and clipped tips.

### 4. Try one sheet in the game

Stop Play. Keep a copy of the current PNG outside Assets, then replace just the matching PNG in `.claude/worktrees/unity-port/unity/Assets/Resources/Fx/PaperImpact`. Keep its filename and `.meta` file. No slicing in the Sprite Editor is needed. The importer uses Default, sRGB, alpha transparency, Clamp, Bilinear, no mipmaps, uncompressed. The max size is 1024, or 512 for Dust and Flecks.

Replay the same move at full speed. Check that the damage number, enemy cast and next block are readable. The strongest frame should happen early enough to see it at 30 fps. A player should be able to tell a single from a triple with the sound off. Try the finishing hit on a round enemy and a wide one.

`BlockPaper.cs` controls sheet timing, scale and colour. `BlockHits.cs` controls the hero gesture and contact. `PressFold.cs` and `PaperImpactMesh.cs` move the printed facets. To compare in an editor session, set `Drakepg.BlockLooks.Paper = false` and `Drakepg.BlockLooks.Kill = 1` before entering the fight. Restore `true` and `3` for the paper version. These are development switches.
