# Porting the web's customers: what src/gait.ts actually does

The web game has no customer pictures. Every customer is composed at run time from five atlases and three colour
tables, then animated on four clocks. This note records what the port has to reproduce, so it can be done without
reading the TypeScript again each session. Source of truth: `src/gait.ts` on `balance/skip-cost`, 588 lines.

## What is already in the port

- `Assets/_Game/Resources/Art/Web/`: `profiles.png`, `front.png`, `turn.png`, `satisfied.png`, `annoyed.png`, the
  web's own files, committed as plain PNGs.
- `Assets/_Game/Scripts/Game/GaitData.cs`: the fourteen shirt, seam and complexion colours; the profile crops; the
  eye centres and lid radii; the front and turn frame rectangles with their lip points; and `BlinkAt(id, t)`.
  All numbers are the web's, lifted mechanically from the TypeScript.

## The drawing space

The canvas is 110 x 112 units and is drawn at 3x. The origin is translated to `(55, 6 - distance * 3)` and then
scaled by `z = lerp(1.52, 1.58, distance)`. So a customer is roughly 165 units tall in a 330 x 336 canvas.

Per character: `long` ids are 0,1,3,5,6,7,9,10,13 (long sleeves); `wide` ids are 2,3,7,11,12; breadth is 16 for
wide, 12 for ids 1,4,5,10, and 14 otherwise. `yaw` turns the figure (side = |yaw|, face = 1 - side, dir = sign(yaw)).

## The pose the web feeds in

`Pose { gaze, headTurn, yaw, distance, step, effort, clock, speech, meal, eat, reaction, angry }`.
The clocks come from the caller: stride 0.475 per step, turn 0.54, eat 2.07, react 0.93. `step` drives the walk,
`effort` the bob, `clock` the idle sway and the blink, `speech` the mouth, `eat` the meal animation, `reaction` the
happy or angry face.

## The order of drawing

1. Head: translate to `(headX, headY + chin)` with `chin = 42`, rotate by `tilt`. If `|yaw| > 0.27` draw the `turn`
   frame (or the full profile crop past 0.77), mirrored by `dir`. Otherwise draw the `front` frame, then the eyes
   from the `front` atlas with the blink, then the mouth as three bezier shapes whose height is the larger of the
   talk, sip and chew amounts.
2. Body and arms: torso from the shirt gradient with the seam shade, shoulders and chest width from `breadth` and the
   projection, arms as round-capped lines with the sleeve colour, hands in the skin colour, the ladle or the meal in
   the right hand during the eat animation, then the reaction frame (`satisfied` or `annoyed`) past 0.44.
3. The ink outline is `#462133` at 0.78 units, drawn round every path.

## What Unity does not have

`CanvasRenderingContext2D`. The port needs a small painter with: filled ellipse, filled path with bezier segments and
an optional stroke, round-capped line, image blit with a source crop and a transform, and a clip to an ellipse for
the eyes. Two routes:

- **Faithful**: a CPU painter that composes each customer into a `Texture2D` (needs the atlases imported readable),
  with the same operations and the same order. This is the only route that is actually parity, and it is a few
  hundred lines plus its own visual check.
- **Reduced**: sprites cut from the atlases at load time, assembled as a child `SpriteRenderer` hierarchy (head,
  body, two arms, eyes, mouth) and animated by moving and rotating the parts. Cheaper, but the bezier mouth, the eye
  clip and the sleeve shading will not match the web, so it is not parity and should not be presented as such.

## Status

Tables and atlases in (commit 6fb0f1e). The painter is not written. The customers on screen are still the old Unity
sprites with separate blink and talk faces, which the web does not have.

## Reference frames to check the port against

`Tools/art/ref/gait/` holds pictures taken from the web game itself, at a 2x device scale, by screenshotting the
character canvas in a headless Chrome against the running build:

- `customer-0-a.png`, `customer-1-a.png`, `customer-2-a.png`: three customers standing at the cart, the composed
  result of the whole renderer. A ported figure is right when it can be laid over these and the silhouette, the eyes
  and the mouth line up.
- `walk-00` through `walk-08` (every second one kept): one customer walking in from the left, so the stride, the
  bob and the head turn can be compared frame by frame.

The canvas behind each is the live street, so they are references for the figure, not transparent overlays.

To take more: `gaitref.mjs` and `gaitwalk.mjs` in the web checkout drive `vite preview` on port 4173 and screenshot
`.guest .actor`; both need the built web game (`npm run build`) and the Chrome on this machine.

## Two things that cost a frame each

- `Resources.Load<Texture2D>("Art/Web/front")` comes back null: the art importer brings these PNGs in as sprites, so
  the texture is the sprite's texture. Load the `Sprite` and use `.texture`. The renderer now logs
  `[Maeda] gait: no atlas at ...` when that fails, so a silent miss cannot happen twice.
- The gait path runs only under `MAEDA_AUTOPLAY` for now. The shipped build still draws the old customer sprites, so
  a normal build says nothing about whether the compositor works.

## Two more that cost a frame each

- The canvas buffer is y-down from the top, a Texture2D's rows are y-up from the bottom. `ToTexture` has to write the
  rows back the other way round and `Readable` has to hand the atlas over top row first. With only one of the two
  flips in place the body landed above the head while the face still looked upright, because an atlas crop was being
  flipped once on the way in and once on the way out. `maeda-gait-<id>.png` in the simulator artifact is the composed
  figure itself; it is what settled this, not the frame.
- `BuildKitchen` used to place three painted customers (`Web/c1`, `Web/c6`, `Web/c9`) at the counter. They are not in
  the web: every customer there is a live 330 x 336 canvas that walks in. Those three sat exactly where the live
  customers belong, so the frame kept showing them no matter what the compositor produced. Removed.

## The canvas surface

`GaitCanvas` now carries what `src/gait.ts` actually uses, so the figure can be ported call for call rather than
re-derived: a save/restore transform stack with translate, scale, rotate and the raw `transform(a,b,c,d,e,f)` the web
uses to shear the torso, linear gradients sampled per pixel in local coordinates, polygon clipping (the torso creases
and the eye lids), round-capped polyline strokes for the ink outlines, and `drawImage` with a source crop. The
supersample is folded into the base matrix, so every coordinate in `GaitFigure` is a design unit exactly as written in
the web's source.

Flattening differs from a browser in one way worth knowing: quadratic and cubic curves are flattened into straight
segments (8 and 10 steps) and joins are round rather than mitred. At 330 x 336 that is below a pixel, but it is not
the browser's rasteriser and should not be claimed as identical.

## What the port now does that the web does not, and what it still cannot do

- **Customers stand on the counter line.** They used to be placed at design y 302, a number from the layout before the
  kitchen was moved into the web's coordinates (844 x 390, counter top 221). At 302 every customer stood behind the
  counter band and the whole figure was hidden; the counter looked empty even when the compositor worked. They now
  stand at the counter top, as the web's guest row does.
- **The cutting board has no picture.** The web has no cutting board: the loaf goes from the basket straight onto a
  plate. None of the board art this port asked for (empty, loaf, half) was ever in the repository either. The board
  stays as the tap target and the loaf's home and draws nothing. This is a difference from the web in the mechanic,
  not only in the art, and needs a decision rather than a drawing.
- **The figure is painted once, when the customer appears.** The web redraws a 330 x 336 canvas every frame, driven by
  four clocks. Redrawing that in C# per customer per frame is a frame-budget question that has not been answered yet,
  so a customer currently stands still. The clocks are the next piece of work.

## Comparing the port against the web, character for character

Two pictures of "a customer" are only comparable if they are the same character in the same pose on the same canvas.
`Tools/art/compare/` holds the way to get the web's side of that exactly:

- `gaitprobe.html` is served by `vite` (the dev server, not the preview build, so it can import `/src/gait.ts`). It
  draws one character at a fixed pose into a 330 x 336 canvas and hands back the PNG: `?id=2&yaw=0&gaze=0&step=0&effort=0&eat=0&reaction=0`.
- `gaitprobe.mjs` drives it: `node gaitprobe.mjs '[{"id":2},{"id":10}]'` writes `/downloads/probe-<id>.png`.
- The Unity side writes `maeda-gait-all-<id>.png` for all fourteen under `MAEDA_AUTOPLAY`, so there is always a
  matching character to compare.

Scale the Unity render (264 x 269 at Px 2.4) up to 330 x 336 and put the two side by side before claiming anything
about proportion. Measured that way the head-to-body ratio matches the web to within one percent; the differences that
are left are shape and edge faults, not layout.
