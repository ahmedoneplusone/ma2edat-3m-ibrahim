# Measured and derived constants

The rule for this port: every box and every paint value comes from the browser, read off the web's own markup with
`getBoundingClientRect()` and `getComputedStyle()` in headless Chrome. A value that is measured off a screenshot, or
worked out by arithmetic from a stylesheet, is not evidence and has produced four wrong numbers in this port already.

This is the list of every value in the code that is NOT a browser rect or a computed style, so the next element built
on one is flagged before it ships rather than after. Anything added here needs a note saying where it came from and
what would replace it with a rect.

## Open

- **`CustomerScale = 1.13`** (`Game.cs`, the customer row). A measurement off the web's play screen: "a customer's
  head is about 127 design units above the counter line". There is no rect to read instead, because a customer on the
  web is a canvas drawn by `customers.ts` and not an element with a box; the honest replacement is to measure the
  drawn figure's ink inside that canvas at 4x and fit the scale to it. Until then this is a measured constant.

## Fitted, with no rect available

- **The ring's halo** (`RingGlowSpread = 3.8`, `RingGlowSigma = 4.6`, `RingGlowStrength = 1.6`). A box-shadow has no
  rect, so the shape was fitted to the web's own pixel profile, sampled outward from the ring's outer edge. The band
  widths it sits on (`RingCyan = 2.925`, `RingBlue = 4.563`, reach `18.2`) are computed-style values in em, not fits.

## Fixed, kept here so they are not reintroduced

- **The tag pills** were `size * letters * 0.62` wide, which came out 1.6 to 4.2 units narrow on each side, and brown
  where the web's pill is green. Now baked from the live page's own `.tag` rects (51dc9a0).
- **`SY`** was 0.556959 where the browser's user unit is 0.512692, which squashed every street element.
- **The street filter** was 0.86 / 0.82 where `.playing #street` computes to `saturate(0.93) blur(0.585px)`.
- **The lane ratio** was 216.1 where the lane `<image>` is 860.88 x 198.92.
- **The pot** was fitted to rim pixels in a crop; it is now the foul station's own picture box, 120.05 x 112.7.
- **`StationBottom`, `CustomerFeet`, `PlateTop`** were 330, 214.5 and 200 against the browser's 336.97, 210.59 and
  196.94.

## Decided by Ahmed, never reconciled against the web

The selected plate's ring is yellow where the web's is cyan; the arrow is yellow where the web's is cyan; the arrow
rests 8 design units above the ring's top edge where the web pins it to the plate's edge; and it bobs 3 units over 2
seconds where the web's is still. These are named values in one block in `Game.cs`. They are not faults.
