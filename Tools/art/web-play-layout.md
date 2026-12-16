# The web play screen, as a spec for the Unity port

Source of truth: `balance/skip-cost` of the web game, at 844x390 design units (its own viewport), which is the same
design space `Game.cs` already uses. Numbers below come from `src/style.css` and `src/main.ts`, not from a picture.

A reference photograph of the real screen, taken by driving the built web game in a headless browser at 844x390,
mobile and touch, is at `web-ref/21-kitchen.png` in the worker's downloads. Regenerate it with `shots3.mjs` in the
web checkout (build, serve `dist`, run with playwright and `/usr/bin/google-chrome`).

## Screen, top to bottom

- Top bar (`.bar`): pause button (round, blue) and the coin pill in a left group; the day pill `.day` centred
  ("الحسين، يوم 1"); a right group with the served-count pill (`0/4` + "طلب") and the clock pill (`1:30`).
- Street and customers behind the counter: `street.webp` as the backdrop, `microbus.webp`, `rider.webp`, `tray.webp`
  as background traffic, then the customers `c0..c13` along a line just above the counter.
- The host (`host.webp`, the man with the ladle) stands at the left end of the counter, in front of it.
- `.kitchen`: `bottom: 7.5%`, `left: 5.7%`, `right: 5.7%`, `height: 36%` - so in design units it sits from y 29 to
  y 169, from x 48 to x 796. `display:flex`, items aligned to the bottom, `space-between`.
- `.prep` inside the kitchen: `width: 62%`, `height: 65%`, its stations `width: 24%` and `scaleX(1.08)`.
- Stations in the reference, left to right: foul pot (`pot.webp`, label فول), bread basket (`basket.webp`, عيش),
  three steel plates (`plate.webp`), frying pan with fries (`pan.webp`, بطاطس), tea kettle (`kettle.webp`, اتلي المته).
- Bottom band: `background: url(/art/cart-front.svg) center/100% 100%` over `#9c2514`, carrying "يا ولي النعم".
- Order ticket at the top right: a dish card with the picture and a three-segment patience bar (red, amber, green).

## Art

All of it is in the web repository's `public/art` (92 files). The 44 that the play screen needs are already ported
into `Assets/_Game/Resources/Art/Web/` as plain PNG blobs, with pixel sizes in `web-art.json`:

`street`, `wood`, `host`, `chef`, `pot`, `basket`, `pan`, `kettle`, `plate`, `bowl`, `coin`, `microbus`, `rider`,
`tray`, `loaf`, `foul`, `fries`, `tea`, `glass`, `tomatoes`, `aubergine`, `pickles`, `greens`, `tahini`, `chili`,
`ladle`, `lane0`, `lane1`, `logo`, `c0..c13`, and `cart-front` (rasterised from the SVG at 3x, 3840x330).

## Rules for the port

- Reproduce this composition, its proportions and its oddities. Do not redesign, improve or invent.
- Where a piece is not ported yet, it stays visibly missing and is named in the report; nothing is faked to look done.
- The old Unity cart composition (`Backgrounds/play_*`, `Stations/*`, `Characters/AmIbrahim/*`) is the thing being
  replaced by this, not a base to keep.
