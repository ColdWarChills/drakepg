# Look techniques: a world painted in on paper, and other effects that stop a viewer (2026-12-20)

A research note. Web reading only. Labels:
- **[read]**: I opened the page and it says this.
- **[search]**: I saw it only in a search summary and did not open the page.
- **[my knowledge]**: not checked against a source.

No source I found gives frame times for these effects. Costs below are given as passes, texture reads per pixel and render texture sizes. Measure them in the game.

---

## 1. The painted-in world: how to build it

**The goal.** Blank cream paper everywhere. Around the hero, the fight and every hit, the stage is painted in. The painted patch has stroke-shaped edges, and a band of pencil lines and ink flecks sits just outside it. The patch grows where things happen and can slowly fade back to paper.

**The idea in one line.** Keep a persistent grey mask that says how painted each spot of the stage is. Every frame, stamp brush shapes into it. A full-screen composite then picks paper, pencil or paint per pixel from that mask. [my knowledge]

### The textures and passes

1. **Reveal mask.** One render texture, single channel (R8, linear, no MSAA). It maps to the stage rectangle in world space, not to the screen. That way the patch stays put when the camera moves. Half the screen size is plenty, because the edges come from noise and not from mask detail. [my knowledge]
   - **Unity's built-in way:** a Custom Render Texture with Double Buffered on. The shader reads the last result while writing the new one, and update zones let you touch only small areas, for example splatting drops and then running a full pass. Each double-buffer swap copies the texture, so it costs more at high resolution. Update() runs at the start of the next frame, not straight away. [read] [Unity 6 manual, Custom Render Texture configure, current version, no date](https://docs.unity.com/en-us/engine/current/manual/materials-and-shaders/textures/render-texture/class-custom-render-texture/configure)
   - **Cheaper way:** paint-only stamps need no double buffer. Draw the stamp quads into the mask with a Max blend (BlendOp Max), so values only rise. For fade-back, run one full-mask quad per frame with a small reverse-subtract blend. That gives no ping-pong and no copy. [my knowledge]
2. **Brush stamps.** Make a small atlas of 6 to 10 stroke shapes: dabs, long brush pulls and dry-brush ends, with soft alpha. Each event stamps a few of them with random rotation and scale:
   - the hero's position, every few frames
   - each shot along its path
   - a big splash on each hit
   - a wide ring on a boss intro

   This is what turns a radius circle into something that looks hand-painted. [my knowledge]

   Unity forum threads on fog of war describe the same thing [search]:
   - the older version used separate cameras that don't clear, with a feathered circle as the brush
   - URP cameras no longer offer "don't clear", so you need a render texture you own

   Threads: [2D Fog of War effect](https://discussions.unity.com/t/2d-fog-of-war-effect/683567), [Cheap way in making Fog of War](https://discussions.unity.com/t/cheap-way-in-making-fog-of-war-718249/718249).
3. **Composite, the key math in words.**
   - `m` = the mask value at this pixel.
   - `n` = a stroke-noise texture sampled in world space. Its streaks should run one way, like brush hairs.
   - Shift the mask by the noise: `e = m + (n - 0.5) * edgeNoise`.
   - **Painted amount** = smoothstep around a threshold `t`, with the width taken from `fwidth(e)` so the edge stays about one pixel soft at any zoom.
   - **Pencil band** = a narrower bump just below `t`, i.e. where `e` is between `t - band` and `t`. Multiply it by a pencil-hatch texture (world space) and by a construction-line texture (a few long straight strokes).
   - **Final** = paper, darkened by pencil in the band, with the painted stage laid on top by the painted amount.
   - Add **edge darkening** where the painted amount changes fast. This is the watercolor "pigment pools at the edge" look: darken by the gradient of the painted amount.

   [my knowledge] Montesdeoca's real-time watercolor work lists edge darkening, pigment bleeding, paper distortion and granulation as the separate parts of that look. [search] [Eurographics digital library, NPAR 2017 "Edge- and substrate-based effects for watercolor stylization"](https://diglib.eg.org/handle/10.2312/npar2017a02)
4. **Boiling edges.** Hand-drawn animation is held for a few frames, so quantize time: `snap(time, 1/8 s)`. Use that snapped time to offset the noise UVs in step 3, so the edge, pencil and paper grain redraw about 8 times a second instead of sliding smoothly. Zucconi does the same for sprites: he snaps time so the jitter changes only a few times a second, and feeds vertex position plus snapped time into a hash. The sprite mesh must be imported as Tight so there are vertices to move. [read] [Alan Zucconi, Sprite Doodle Shader Effect, 2019-04-16](https://www.alanzucconi.com/2019/04/16/sprite-doodle-shader-effect)
5. **Ink flecks and floating bits.** A particle system that spawns along the current reveal edge, for example on points around each fresh stamp:
   - dark ink dots that fall and stick
   - a few slow feathers or paper specks that drift upward

   VFX Graph works with the 2D Renderer only through a Shader Graph output: replace the unlit output with "Output Particle Shader Graph Quad" and pick the hidden VFXSpriteLit graph. The page does not cover sorting. [read] [Unity 6.2 manual, VFX Graph and 2D Renderer](https://docs.unity.cn/6000.2/Documentation/Manual/urp/2d-visual-effect-graph-compatibility.html) For a few hundred flecks, the plain Particle System is enough. [my knowledge]
6. **Painterly filter on the painted stage only, last.** This is a generalized Kuwahara filter: circle split into 8 sectors, polynomial weights instead of Gaussian. Heckel's comparison [read] ([Maxime Heckel, "On Crafting Painterly Shaders", 2024-10-29](https://blog.maximeheckel.com/posts/on-crafting-painterly-shaders)):
   - The plain box version looks boxy.
   - Gaussian weights are costly.
   - The polynomial version is enough in most cases.
   - The anisotropic version, where the kernel follows edge flow, needs three passes (structure tensor, filter, finish) and gains only a subtle improvement.
   - His final touches: quantize, push darks and lights apart, boost saturation, then blend in a paper texture.

   Acerola's MIT-licensed Unity code has Basic, Generalized and Anisotropic Kuwahara plus Difference of Gaussians. It is written for the **built-in pipeline (Unity 2021.3)**, so it is a reference to port into a URP pass, not drop-in code. [read] [GarrettGunnell/Post-Processing on GitHub](https://github.com/GarrettGunnell/Post-Processing)
   - **Cost:** a sector Kuwahara reads every pixel in its disc, about pi times r squared reads per pixel. That is roughly 50 at radius 4 and roughly 110 at radius 6. Run it at half resolution and only on stage layers. [my knowledge]
7. **Paper on top.** Multiply a cream paper texture with grain over everything except the UI. Run the "pigment" through it, so grain shows more where the paint is thin. [my knowledge]

### Where this goes in Unity 6 URP 2D

- **Full Screen Pass Renderer Feature.** It injects a full-screen material at one of three points:
  - Before Transparents
  - Before Post Processing
  - After Post Processing (the default)

  Its Color requirement binds a copy to `_BlitTexture`, and Fetch Color Buffer gives the current camera color. Materials come from the "Fullscreen" Shader Graph or the SRP Blit shader templates. Each requirement adds passes and memory. **The page does not say whether it works with the 2D Renderer.** [read] [Unity 6.3 manual, Full Screen Pass Renderer Feature](https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/urp/custom-post-processing/renderer-feature-full-screen-pass)
- **2D Renderer's own route: Camera Sorting Layer Texture.** The renderer copies the screen up to a chosen "Foremost Sorting Layer" into `_CameraSortingLayerTexture`, optionally downsampled (2x bilinear, 4x box, 4x bilinear). A sprite or quad on a later layer can read it. That lets you filter the stage layers while the figures and hits drawn after them stay sharp. [read] [Unity 6.0 manual, Renderer 2D Data](https://docs.unity3d.com/6/Documentation/Manual/urp/2DRendererData-overview.html)

### Order within one frame [my knowledge]

1. Stamp the frame's events into the mask.
2. Draw the stage layers (floor, backdrop, set pieces).
3. Optional: filter the stage with Kuwahara.
4. Composite paper, pencil band and painted stage, using the mask.
5. Draw the figures, shots and hit effects, unfiltered and fully visible.
6. Add paper grain, then the UI.

Why this order: if the composite ran after the figures, any figure standing outside the painted patch would be covered by paper. So the composite has to sit **between** the stage layers and the figures. The Camera Sorting Layer Texture route (stage layers captured, composite drawn as a quad on a layer just above them, figures on later layers) is the route the docs show can sit there. A Full Screen Pass only has fixed injection points, which may not fall between sorting layers.

### Order to build it, and what to test first

1. **Test first, half a day:** try both routes on 6000.3.
   - Does a trivial Full Screen Pass (invert colors, Fetch Color Buffer) run on the 2D Renderer at all, and can it land between sorting layers?
   - Does a quad reading `_CameraSortingLayerTexture` above the stage layers work, with figures drawn after it?
   - Does UI Toolkit draw after both, so the HUD is not painted over?

   Pick the route that sits between stage and figures. Most likely that is the sorting-layer route. [my knowledge: all unconfirmed]
2. Check what the 2D Renderer gives sprites in depth and normals. Most likely nothing useful. Then pencil edges must come from color, alpha or your own mask, not from a depth or normal edge pass as in 3D. [my knowledge]
3. Build the mask render texture, the Max-blend stamps from the hero position, and a hard composite (paper vs stage). Show it.
4. Add noise edges with the fwidth width, then the stepped-time boil.
5. Add the pencil band and construction lines, then the ink flecks.
6. Add the paper grain and edge darkening.
7. Add Kuwahara last. It is the costliest step and the one most likely to blur the fight.

### What usually goes wrong

- **"Shower door" effect:** a texture fixed to the screen while the world moves looks like a glass pane in front of the game. [search] [Meier 1996, painterly rendering (PDF)](https://www.cs.princeton.edu/courses/archive/fall00/cs597b/papers/meier96.pdf)
  - Anchor the paper, stroke noise and hatch textures to the world, or to the stage.
  - With a mostly fixed fight camera this matters only for shakes and zooms. A shake moves the world under a screen-fixed paper. Either shake the paper too, or anchor it to the world. [my knowledge]
- **Crawling and flicker:** the Kuwahara and noise edges shimmer on moving sprites and during smooth camera moves. Stepped time hides much of it, and so does running the filter at a fixed half resolution. [my knowledge]
- **Fade-back too fast or tied to frame rate:** an R8 mask can't subtract less than 1/255 per frame, so at 60 fps a full fade takes at least about 4 seconds, and the timing changes with frame rate. Use a 16-bit mask (R16) for a slow fade, or fade every N frames by a time-based amount. [my knowledge]
- **Hard pixel stairs on the reveal edge** when the mask render texture is small or point-filtered. Use bilinear filtering and the fwidth-soft smoothstep. [my knowledge]
- **Readability:** filtering the figures and hit effects makes the fight harder to read. Filter the stage layers only. [my knowledge] Heckel's anisotropic filter also went noisy with the paper's suggested settings and needed trial-and-error tuning. [read] (Heckel, above)

---

## 2. Effects ranked by first impression per work

Rank is my judgement for this game: paper-cutout figures on a dark stage, a real-time fight, 5-second clips. [my knowledge unless a row says read]

| # | Effect | What the player sees | How in Unity 6 URP (2D) | Cost and catch | Link |
|---|---|---|---|---|---|
| 1 | **Painted-in stage (mask reveal)** | The arena starts as paper and is painted where the fight happens. Every hit leaves a splash of world. | Section 1: mask render texture, brush stamps, full-screen composite. | 1 small render texture, one quad per stamp, 1 composite pass (about 5 reads per pixel without Kuwahara [my knowledge]). Catch: risk of mush. Keep figures unfiltered. | [read] [Unity Custom Render Texture](https://docs.unity.com/en-us/engine/current/manual/materials-and-shaders/textures/render-texture/class-custom-render-texture/configure) |
| 2 | **Boiling lines (on-twos jitter)** | Outlines and figures redraw a few times a second, like a hand-drawn cartoon. | Vertex or UV offset in the sprite shader, from a hash of position plus snapped time. | Nearly free. Catch: the mesh needs vertices (Tight), and too much makes edges jumpy. | [read] [Zucconi 2019](https://www.alanzucconi.com/2019/04/16/sprite-doodle-shader-effect) |
| 3 | **2D lights with normal maps on cut paper** | Hit flashes and spells light the paper figures from the side. Paper edges catch light, and the dark stage gets pools of light. | Sprite-Lit shader plus `_NormalMap` and `_MaskTex` as secondary textures in the Sprite Editor. Light blend styles are set in Renderer 2D Data. | One normal map per figure; flat paper needs only a gentle bevel. Catch: many overlapping lights cost fill. | [read] [Renderer 2D Data](https://docs.unity3d.com/6/Documentation/Manual/urp/2DRendererData-overview.html); [search] [Secondary Textures](https://docs.unity.com/en-us/engine/6000.3/manual/unity2d/sprite/sprite-editor-window-reference/secondary-textures-editor-reference) |
| 4 | **Ink and paper debris particles that stick** | Hits spray ink flecks and paper scraps that land and stay on the paper. | Particle System or VFX Graph with VFXSpriteLit. "Stays" = stamp into the reveal mask, or a second "stain" render texture. | Low. Catch: VFX Graph in 2D needs the Shader Graph output, and sorting is not documented. | [read] [VFX Graph + 2D](https://docs.unity.cn/6000.2/Documentation/Manual/urp/2d-visual-effect-graph-compatibility.html) |
| 5 | **Shockwave and heat distortion** | A ring of warped paper on big hits; heat haze on fire spells. | A distortion sprite on a layer above the Foremost Sorting Layer that samples `_CameraSortingLayerTexture` with an offset. | One extra screen copy, downsample allowed. Catch: forum reports of the 2D volumetric light option not mixing well with it. | [read] [Renderer 2D Data](https://docs.unity3d.com/6/Documentation/Manual/urp/2DRendererData-overview.html); [search] [Unity forum](https://discussions.unity.com/t/_camerasortinglayertexture-fails-to-get-the-volumetric-of-light2d/860042) |
| 6 | **Paper diorama depth (layers, drop shadows, slight tilt)** | Figures and set pieces as card layers with a real shadow on the layer behind, and a slight parallax on camera moves. | Sprites at different z with a perspective camera, or a soft shadow sprite offset per layer. 2D Shadow Caster on figures. | Cheap. Catch: a perspective camera changes pixel scale, so pick it early. | [read] [Cult of the Lamb, Unity blog 2022-10-28](https://unity.com/blog/games/recipe-behind-smash-hit-cult-of-the-lamb) (2.5D sprites placed in 3D, custom lighting) |
| 7 | **Kuwahara painterly filter on the stage** | Backgrounds look like thick paint strokes, not clean art. | Full-screen or sorting-layer pass, generalized 8-sector version, half resolution. | About pi times r squared reads per pixel (about 50 at radius 4) [my knowledge], so the costliest here. Catch: shimmer on motion; blurs readability. | [read] [Heckel 2024](https://blog.maximeheckel.com/posts/on-crafting-painterly-shaders); [read] [Acerola repo](https://github.com/GarrettGunnell/Post-Processing) |
| 8 | **Wide soft outlines and glows (SDF / jump flood)** | Any figure can get a thick paper rim, or a growing glow on a charged attack, at any width. | Render the figure silhouettes to a mask, then jump flood about log2(width) passes into a distance field, then draw a rim from the distance. | Cost grows with the log of the width, not the width. Catch: an extra mask target. A plain rim in the sprite art is free if the width never changes. | [search] [Ben Golus, "The Quest for Very Wide Outlines"](https://bgolus.medium.com/the-quest-for-very-wide-outlines-ba82ed442cd9) (403 when fetched) |
| 9 | **Flow-map smear and wet paint** | Fresh paint near a hit runs and smears for a moment; banners and water flow. | A flow map (direction in RG) distorts UVs. Two phases half a cycle apart with triangle weights hide the reset, and noise in alpha staggers it. | 2 extra reads. Catch: needs authored flow maps; repeats if not staggered. | [read] [Catlike Coding, Texture Distortion (Unity 2017.4)](https://catlikecoding.com/unity/tutorials/flow/texture-distortion/) |
| 10 | **Print misregistration and chromatic shift** | Color plates slightly off from the ink line, like a cheap printed comic, with a stronger split on big hits. | In the final pass, sample the color with small per-channel or per-plate offsets; bigger on impact for a few frames. | Nearly free. Catch: constant use tires the eye; keep it as a hit accent. | [read] [CRT shader gist for LÖVE, 2026-01-05](https://gist.github.com/gingerbeardman/7392ee84fdb2e405d7437b5b12e4c12d) (RGB shift, scanlines, curvature; the gist does not say it is Balatro's) |
| 11 | **Real-time 2D fluid for smoke and ink** | Ink smoke rolls off hits and swirls when figures pass through it. | A small Navier-Stokes grid in compute or ping-pong render textures; sprites add "dye" and objects push it. | Medium to high work. Catch: tuning takes time [my knowledge]. | [read] [Animal Well, PlayStation Blog 2022-07-20](https://blog.playstation.com/?p=367113) |
| 12 | **Stop-motion frame stepping for the whole stage** | Background and particles update on twos while input stays smooth. | Snap the time input of the stage shaders and particles to 1/12 s; the fight logic keeps full rate. | Free. Catch: must not touch hit feedback timing. A held frame on hit reads as lag to this team's designer. | [my knowledge] |

Left out on purpose: cloth or paper physics on figures (2D bone deformation with spring wiggle). I found no source to check it in this round.

---

## 3. What the good-looking small hits do

- **Animal Well** (2024, solo, own engine). Known for pixel art that glows and moves like few other 2D games [my knowledge]. What the developer describes [read]:
  - Many layers composited per frame, with lights placed in the front layers that light the background.
  - Hand-drawn normal maps on the backgrounds.
  - Some background shapes raymarched from signed distance fields, with reflections.
  - A Navier-Stokes fluid layer for water and smoke: sprites draw "dye" into it, objects push it, and its colors are thresholded to fit the pixel art.

  Sources: [PlayStation Blog, 2022-07-20](https://blog.playstation.com/?p=367113); [Game Developer, 2024-05-23](https://gamedeveloper.com/art/animal-well-s-haunting-style-owes-much-to-procedural-animation). Lesson: lots of small layered effects on a strict palette, not one big filter.
- **BALL x PIT** (2025, Kenny Sun, Devolver).
  - Moved from the cute mobile look of its inspiration (Punball) to a "gritty, desaturated, grim-dark" style with a hired artist team.
  - The writer credits the darker style as part of its Steam success and reports over 15,000 reviews.
  - He also flags that late runs fill the screen with balls and particles until "you can't actually see what's going on".

  [read] [How To Market A Game, 2025-12-01](https://howtomarketagame.com/2025/12/01/ball-x-pit-my-game-of-the-year-2025/). Reviews describe a mix of pixel art and low-poly 3D. [search] No technical devlog found.
- **Slotbound** (2026-11-12, solo, Optima Arch). [read] [Steam page](https://store.steampowered.com/app/4459590/Slotbound/)
  - The store tags it "Pixel Graphics" and "2D" and says little about its look.
  - Its AI note says various visual assets and promo material were made with generative AI tools and refined by the developer.
  - TweakTown reports over $1M in sales [search; page returned 403]. My read: its look is not what it is known for [my knowledge].
- **Crusaders Quest** (2014, LoadComplete).
  - The pixel-art look and block chains are its known traits [search].
  - The official "about" page I opened had no text on the visuals [read: empty]. Nothing technical found.
- **SCHiM** (released 2024, made in Unity: both [search]). Technique below [read]: [80.lv, 2023-04-14](https://80.lv/articles/the-creative-and-technical-aspects-of-developing-schim)
  - A four-color palette per level, bold flat shapes and shadows you jump between.
  - Outlines started as inverted-hull shaders and moved to post-processing so figures could show more detail.
  - Lesson: a very strict palette plus one strong line rule reads instantly in clips.
- **The Plucky Squire** (2024, Unreal). A storybook world: flat 2D drawings move across paper-textured pages, then step out into a lit 3D room. The developers say Unreal's lighting, materials and particles gave the pages their paper feel. [search; the Unreal interview page returned 403] [Unreal Engine developer interview](https://www.unrealengine.com/en-US/developer-interviews/the-plucky-squire-blends-2d-and-3d-visuals-in-aesthetically-pleasing-and-mechanically-interesting-ways)

Older paper-look references, before 2024:
- **Cult of the Lamb** (2022, Unity). 2.5D: sprites placed in 3D to build pseudo-3D sets; lighting is "a big part" of the look, with custom solutions for the 2.5D setup. [read] [Unity blog, 2022-10-28](https://unity.com/blog/games/recipe-behind-smash-hit-cult-of-the-lamb)
- **Paper Cut Mansion** (2022, Unity). Pencil drawings on real paper were scanned and multiplied over a cardboard texture, with a rough watercolor color layer. The pieces were cut out in Blender and given thickness with a corrugated edge. [read] [Game Developer, 2022-12-01](https://gamedeveloper.com/art/deep-dive-how-paper-cut-mansion-was-made)
- **A pencil-comic Unreal 5 environment.** Graphite overlays in post driven by world normals, crosshatch that gets denser in shadow, and outlines from normals plus depth. [read] [80.lv, 2025-04-29](https://80.lv/articles/achieving-surreal-stylized-pencil-drawn-comic-look-for-ue5-environment). This is the closest found match to the pencil band in the reference clip. It relies on 3D normals, which a 2D sprite stage does not have.

---

## 4. Not found or not checked

- **The reference clip's game.** Searches on both halves of the maker's quote found nothing. Its actual technique is unknown.
- **Whether the Full Screen Pass Renderer Feature runs on the 2D Renderer in 6000.3, and whether UI Toolkit draws after it.** The docs don't say. Test it first.
- **Frame-time costs** for any of these effects. None of the sources gave numbers.
- **Balatro.** No first-hand source on its CRT or card shader. Secondary pages say it uses GLSL shaders on the LÖVE canvas [search]. A Unity recreation of its card feel exists, but I did not read its breakdown: [80.lv, 2024-05-02](https://80.lv/articles/balatro-s-card-movements-shaders-recreated-in-unity).
- **Tiny Glade** (2024). No rendering talk found; only interviews about Bevy and Rust [search].
- **Paper Trail** (2024). Only press about its paper-folding design; the one shader article is a vague secondary piece [search].
- **BALL x PIT, Slotbound and Crusaders Quest:** no technical write-ups on how their visuals are built.
- **Ben Golus's outline article, TweakTown's Slotbound article and The Plucky Squire interview** returned 403; only search summaries were used.
- **Cloth or paper physics on figures, and light shafts through cut paper** (the 2D light "volumetric" option): not researched this round.
