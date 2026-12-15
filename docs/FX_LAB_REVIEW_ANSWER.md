# Fireball review

Last checked: 2026-12-15 against commit a9cdf32c.
Read both implementations. Viewed the three sheets and sampled the silent clip in `art/tests/fxlab/step1`.
Live play, new timings and pixel parity not checked. No variants built. Rustlab was never run.

## 1. The look

**My pick is a hot folded edge that opens on impact.** Let a solid red fold cut across moving light.

### What I saw

- `sheet_today.png`, 0.58 s in the clip · The bird has a point and a crease. Its body gets lost against the trees.
- `sheet_lab.png`, 1.70 s · The white centre grabs the eye. The outer edge dissolves into orange.
- At 1.83–1.97 s the star and the next ball compete. Clear the first hit so the eye follows the second.
- `sheet_stills.png` · Half dim reveals floor light but loses the hero’s face. Keep the bright room.
- Keep the white core, rolling wake, quick release, local bounce on the ground and the kick in the monster.
- The eye needs a few pieces peeling off to read speed. The count of 156 is expendable.

### My order, using the brief’s numbers

- **3 · Cut the silhouette.** Keep a fixed point and notch while heat rolls behind them. Leave a halo outside. Skip the white outline.
- **1 · Flatten the body.** Use deep red, orange, gold and a small white centre. Smooth the cuts across a pixel. Keep the glow continuous.
- **6 · Carry the fold through.** Pinch the faces together at the staff. Split that seam on impact. Reveal torn paper before the number rises.
- **2 · Add overlap.** Give one raised flap a dark underside. More shadows will clutter the head.
- **5 · Replace most streaks.** Tumble offcuts that flash face, edge and back. Keep a few streaks for speed.
- **7 · Light the room locally.** Keep the warm patch under the moving head. Drop the whole-room dim for ordinary casts.
- **4 · Skip held flight.** At 12 pictures per second a 0.222 s flight has fewer than three frame intervals. Hold a crease through the impact pause instead.

**Missing** · Protect the hand and the target.

- Grow the wake only after the head clears the staff. At contact collapse the first halo as the next piece escapes.
- Use the existing recoil and hit stop. Reserve the brightest white for the instant the fold breaks.

### Runs read by shape, even against one boss

- **One** · A narrow dart folds shut and sticks. Its point marks the hit.
- **Two** · A hinged pair opens at contact. One face stays, the other peels through to the second foe.
- **Three** · A fan snaps open into a long cut. Each reached foe sheds a folded piece as the cut passes.
- With no further target, fold the remaining faces back into the same wound. Never imply bonus hits.
- Match the actual Fire targets in `blocks.ts:52–53,191–193`. A gold single earns the triple shape.

### Shared controls and proof

- Share a cut threshold, edge softness in pixels, palette with band stops, fold shadow offset and strength, and halo gain.
- Each move supplies its own shape, heat, motion and fold direction.
- `Fireball.shader:97–114` mixes many samples. Banding each sample alone will blend back into gradients.
- Accumulate heat with the same opacity weights as the light. Choose flat faces once after the loop, before adding halos.
- Apply `fwidth` to the final field outside the divergent loop. Preserve separate coverage for the cut body and light for the glow.
- Keep the blind small sheet and 3× edge check. Add matched clips at 1920 wide, same seed, row, scale, camera and hit time.
- Hide the row. Have a viewer call the run and the targets. Repeat against a solo boss.
- Restore the HUD and play through a wind-up. Reject a version that hides the staff, contact, damage number or Defend cue.
- Compare force against today's lab ball and paper against today's bolt. Use the bright room first.

## 2. The work, in order of risk

Paths below start in `unity/Assets`. Lab shaders are in `Resources/Fx/Lab`. Runtime files are in `Scripts/Game`.

### 1 · The clip shows the wrong tile

- **Seen** · At 1.20 s the row contains three Fires. At 1.43–1.50 s a blue Wind tile flies up before the Fireball. A second hit reaches the Boar.
- **Read** · `Editor/FxLabShots.cs:335–358` forces HP, suppresses casts and swings, replaces the row and plays slot zero immediately.
- **Likely cause** · `Ui/BlockRowLaunch.cs:59–74` reads the previous displayed slot. Normal clicks not checked.
- **Fix** · Deal before capture, let the UI draw, then play. Log the run and targets. Take another pass with live clocks.

### 2 · Cut spark work first

- **Read** · `Fireball.shader:67–77,112–133` already skips the volume on a box miss and stops when little light gets through.
- All panel pixels still visit the spark loop. `FxLabFrag.hlsl:11–14` fades the border after the work.
- **Fix** · Bound the sparks separately, including tails and glow. Skip that loop on misses. The body box is too small.
- Keep floor and halo outside that test. Check for clipped light with a difference image.
- Then cut streaks. Time body alone, sparks alone and both before thinning the march.
- Next try half-resolution light under a full-resolution fold. Bake frames last and check Focus.
- A baked glow needs light as well as coverage. An ordinary straight-alpha sheet loses additive pixels.

### 3 · Cost in a fight is still open

- **Reported** · RTX 5070 Ti pair/triple costs are 0.85/1.5 ms at 1080p and 1.5/2.4 ms at 1440p. See the [brief](FX_LAB_REVIEW_BRIEF.md#5-the-work).
- **Read** · `Editor/FxLabShots.cs:248–298` warms up, subtracts zero draws from 40, forces a readback and keeps the best of five on ARGBHalf.
- Useful for ranking variants. It includes CPU submission and waiting. One warm pose misses first use and overlap.
- Default width 437 fits a single. Front pair and triple widths are about 568 and 699 design pixels (`FxLab.cs:22`, `FxLabBolt.cs:21,38`). Prior call arguments not checked.
- `Shots` uses ARGB32 and (21 draws − 1) / 20 with full readback at the first time, lines 122–129 and 202–216. Keep those reports separate.
- **Fix** · Replay measured panel bounds. Compare off/on for cold, warm and overlapping throws in combat.
- Record median and slow GPU frames on a laptop. Include Focus and a ×2 stress test.
- `Fx/FxLab.cs:95–100` warms resources without drawing. `Screens/BlockBattleScreen.cs:553–555` sets slow or normal speed. Live ×2 not checked.

### 4 · Good translation, different composite

- **Read** · [Common](https://raw.githubusercontent.com/octopus7/rustlab/main/sfxlab/src/common.wgsl) and [light](https://raw.githubusercontent.com/octopus7/rustlab/main/sfxlab/src/light.wgsl) match `FxLabKit.hlsl:46–202` apart from the intended studio and floor changes.
- `mul(v,M)` preserves rotation with unchanged entries. `frac` handles negative input. Folding uses floor. No suspect `%` found.
- [Camera](https://raw.githubusercontent.com/octopus7/rustlab/main/sfxlab/src/screen.wgsl) and [starter](https://raw.githubusercontent.com/octopus7/rustlab/main/sfxlab/src/starter.wgsl) agree with `FxLabKit.hlsl:208–218` and `Starter.shader:40–52` at matching framing.
- [Fireball](https://raw.githubusercontent.com/octopus7/rustlab/main/sfxlab/effects/fireball/effect.wgsl) agrees with `Fireball.shader:43–133` by inspection. Long loops use `[loop]`, reads use `tex3Dlod`, and `point` and `line` were renamed.
- [Renderer](https://raw.githubusercontent.com/octopus7/rustlab/main/sfxlab/src/render.rs) uses RGBA8 unorm. The seed, shifts, repeating R8 noise and filtering agree with `Fx/FxLab.cs:32–61`.
- **Read** · `Fireball.shader:30,109–133` and `FxLabFrag.hlsl:11–15` give light + background × transmittance. Multiplying light by alpha again would darken the wake.
- Even at full opacity, studio removal, floor position, border fade and size-seeded jitter can change pixels. Camera clamping not checked.
- The saved still uses a square view and floor zero. `Fx/FxLabBolt.cs:28–39` varies the lower edge and floor.
- **Fix** · Keep Gamma. Match time, size, view and floor over black, grey and the fight. Check coverage and light separately.

### 5 · Make captures repeatable

- **Read** · `Editor/FxLabShots.cs:33–35,96,198` can reuse a shot folder within a second.
- **Read** · `FxLabShots.cs:320–385` deletes matching frames from the supplied clip folder. Cleanup only runs on normal completion.
- **Fix** · Use unique folders. Restore capture rate, random state, trial and render target even on cancellation.
- Reset `PanelSeen` per take. Add a matched launch-to-recovery strip, then side-by-side versions. Use differences for borders and regressions.
- Include revision, seed, camera, view, time, run, floor, shader errors and timing method with the strip.

### 6 · The guide covers an opaque ball

- **Read** · `HOWTO.md:6–22,35–38` and `Starter.shader:4,40–55` suffice for an opaque test ball.
- Change the Shader declaration on line 4 as well as the filename. The first line is credit. Keep the MIT notice.
- The floor is added before body attenuation here. Copying the guide's after-body example literally could shine light through the fold.
- **Fix** · Add a translucent example and clear-pixel test. Show `Play` for timed cleanup and `Done` for manual panels.
- `FxLabBolt.cs:22,41–49,55–61` randomizes time and ignores heading. Fix the test time and check a curved throw.

## 3. What breaks at ten and fifty

- **Ten, forecast** · Synchronous compilation backs up the editor. Duplicate names can spoil comparisons.
- Use unique file and shader names. One editor owner renders changed jobs and reports failures per effect.
- `FxLab.cs:45,64–77,147–159` shares a global noise texture and cached materials. Per-panel property blocks are appropriate. Keep the texture read-only and its name reserved.
- **Fifty, forecast** · Kit edits affect every shader. Cold draws, overlaps and review time become the likely costs.
- Run a small reference set on kit changes and all effects before release. Check interrupted fights for leftover panels.
- Scale only after a second, differently shaped move uses the kit without another Fireball-specific control.

## 4. What I would change from the start

- Begin with the existing folded bolt, add a hot interior and test the tear on contact first.
- Keep the lab ball as the reference for force. Spend the light budget where the eye follows the hit.
- Finish one complete move and prove its cost in combat before starting a batch.
