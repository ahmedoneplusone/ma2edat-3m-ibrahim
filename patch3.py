import io, sys

def patch(path, pairs, append=None):
    with io.open(path, encoding='utf-8') as f:
        src = f.read()
    for i, (old, new) in enumerate(pairs):
        n = src.count(old)
        if n != 1:
            print('FAIL %s pair %d count=%d' % (path, i, n))
            print('---OLD---')
            print(old[:400])
            sys.exit(1)
        src = src.replace(old, new)
    if append:
        src = src.rstrip() + '\n' + append
    with io.open(path, 'w', encoding='utf-8') as f:
        f.write(src)
    print('patched', path, len(pairs))

patch('src/style.css', [
    # one design pixel available everywhere inside the stage
    (
        "#stage {\n  --u: 1vh;",
        "#stage {\n  --u: 1vh;\n  /* One design pixel: at the 390 px reference height 1em works out to 3.9 px,\n     so the px figures used for hit areas stay exact there and scale with vh. */\n  --px: calc(var(--u) / 3.9);",
    ),
    # patience meter: three zones in the same footprint
    (
        """.wait {
  position: absolute;
  bottom: 10%;
  width: 80%;
  height: 3.1em;
  background: #623017;
  border: 0.42em solid #60280e;
  border-radius: 4em;
  overflow: hidden;
}
.wait i {
  display: block;
  height: 100%;
  background: linear-gradient(#c4ff61, #6fe619 48%, #32b405 52%);
  transform-origin: left;
  border-radius: 4em;
}
.wait i.slow {
  background: #ffb513;
}
.wait i.danger {
  background: #ff5037;
}""",
        """/* Three zones in the same footprint. The bar drains from the right, so the
   red zone is the last thing left: how close a guest is to leaving reads from
   the shape of the bar, not from learning what a colour means. */
.wait {
  position: absolute;
  bottom: 10%;
  width: 80%;
  height: 3.1em;
  display: flex;
  gap: 0.3em;
  background: #623017;
  border: 0.42em solid #60280e;
  border-radius: 4em;
  overflow: hidden;
}
.wait i {
  display: block;
  height: 100%;
  flex: 1 1 0;
  transform-origin: left;
  border-radius: 4em;
}
.wait i:nth-child(1) {
  background: linear-gradient(#ff9a7a, #ff5037);
}
.wait i:nth-child(2) {
  background: linear-gradient(#ffd35e, #ffb513);
}
.wait i:nth-child(3) {
  flex-grow: 2;
  background: linear-gradient(#c4ff61, #6fe619 48%, #32b405 52%);
}""",
    ),
    # store close button back to the corner every other sheet uses
    (
        """.store .exit {
  /* The currency cluster sits flush against the right edge, so the close button
     takes the other corner instead of overlapping the balance. */
  top: 0.6em;
  right: auto;
  left: 0.6em;
}""",
        """.store .exit {
  /* Same corner as every other sheet. The currency cluster moves to the other
     side instead of the close button moving here. */
  top: 0.6em;
  right: 0.6em;
  left: auto;
}""",
    ),
    # cluster to the left, off the close button's corner
    (
        """  /* The balance, the ad button and the pack button are one currency cluster, so
     they sit together against the start edge, which is the right in RTL. The
     row stays direction:ltr for the coin-then-number pill, so the cluster is
     pushed with flex-end and the balance is written last. */
  justify-content: flex-end;""",
        """  /* The balance, the ad button and the pack button are one currency cluster.
     The close button owns the top right corner on every sheet, so the cluster
     takes the other side. The row stays direction:ltr for the coin-then-number
     pill, so the cluster is pushed with flex-start and the balance is written
     last. */
  justify-content: flex-start;""",
    ),
    # store tabs: active bright, inactive muted, hit area at least 32 px
    (
        """.store .seg button {
  flex: 1 1 0;
  min-width: 0;
  font-size: 3.4em;
  padding: 0.38em 0.25em;
  border: 0;
  border-radius: 1.1em;
  box-shadow: none;
  text-shadow: none;
  background: #fff0c4;
  color: #8a4a1e;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}""",
        """.store .seg button {
  flex: 1 1 0;
  min-width: 0;
  min-height: calc(var(--px) * 32);
  font-size: 3.4em;
  padding: 0.38em 0.25em;
  border: 0;
  border-radius: 1.1em;
  box-shadow: none;
  text-shadow: none;
  /* Inactive tabs are the quiet ones; only the active tab is bright. */
  background: #efdcb4;
  color: #96714a;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}""",
    ),
    (
        """.store .seg button.ext {
  background: linear-gradient(#ffd873, #f9a92c);
  color: #7a3a10;
}""",
        """.store .seg button.ext {
  background: #f6e3bb;
  color: #8a5a2c;
  box-shadow: inset 0 0 0 0.12em #d9a95c;
}""",
    ),
    # the ad and pack buttons are taps too
    (
        """.store .funds button {
  font-size: 0.76em;
  padding: 0.12em 0.7em;""",
        """.store .funds button {
  font-size: 0.76em;
  min-height: calc(var(--px) * 32);
  padding: 0.12em 0.7em;""",
    ),
    # sauces wear the same label pill as every station
    (
        """.sauce b {
  position: absolute;
  top: 43%;
  height: 35%;
  width: 114%;
  left: -7%;
  display: grid;
  place-items: center;
  background: linear-gradient(90deg, #f4ca88, #fffde0, #ffdc9e);
  color: #15501e;
  font-size: 3.25em;
  border-radius: 0.35em;
  border: 0.1em solid #8e550e;
  text-shadow: none;
}
.chili b {
  color: #971c07;
}""",
        """/* The sauces carry the same label pill as the stations, hanging off the base
   of the bottle instead of a cream box across its middle. */
.sauce b {
  position: absolute;
  top: auto;
  bottom: -0.75em;
  height: auto;
  width: 120%;
  left: -10%;
  display: grid;
  place-items: center;
  padding: 0.02em 0.4em 0.08em;
  background: linear-gradient(#129cac, #034d69);
  color: #fff8d2;
  font-size: 3.25em;
  border-radius: 0.55em;
  border: 0.1em solid #ffd15a;
  box-shadow:
    0 0 0 0.08em #6e2a14,
    0 0.13em 0.07em #4117;
  text-shadow: none;
}
.chili b {
  color: #fff8d2;
}""",
    ),
], append="""
/* ---- Approved audit fixes ---------------------------------------------- */

/* The settings row carries three buttons of very different text length. They
   share one line and one height instead of wrapping into two heights. */
.prefs .row {
  gap: 2.4em;
}
.prefs .row button:not(.round) {
  font-size: 4.9em;
  padding: 0.43em 0.8em;
  white-space: nowrap;
}

/* Pause menu: resuming is the widest and only green control, and everything
   else drops to an icon button so nothing outranks it. */
.pauseRow {
  gap: 1.8em;
  align-items: center;
}
.pauseRow .wide {
  flex: 1 1 auto;
  min-height: calc(var(--px) * 48);
  border-radius: 1.6em;
}
.pauseRow .round {
  flex: 0 0 auto;
  width: 10.4em;
  height: 10.4em;
}

/* One tap between the home screen and the shift: the day, what wins it, and
   what it pays. The shift itself is still built on the tap. */
.sheet.brief {
  width: 150em;
  text-align: center;
}
.brief b {
  display: block;
  font-size: 5.2em;
  color: #0b655e;
}
.brief p {
  font-size: 4.2em;
  margin: 0.5em auto;
}
.brief p strong {
  color: #b1470e;
}
.brief .row button {
  font-size: 5.2em;
}

/* The note at the foot of the coin sheet. A side column would have to shrink
   the packs row, so it takes a footer band instead. */
.tipLine {
  display: block;
  margin: 0.8em auto 0;
  max-width: 90%;
  font-size: 3.2em;
  font-weight: 400;
  line-height: 1.5;
  color: #8a5a2c;
}
""")

patch('src/road.css', [
    (
        """.route .dayPin{width:16em;height:16em;border-radius:50%;align-content:center}
.route .dayPin b{font-size:5em;line-height:1}
.route .dayPin .stars{font-size:.64em;margin:.4em 0 0}
.route .dayPin .lock{width:6em;height:6em}""",
        """.route .dayPin{position:relative;width:16em;height:16em;border-radius:50%;display:grid;place-content:center;justify-items:center}
.route .dayPin b{font-size:5em;line-height:1}
.route .dayPin .stars{font-size:.64em;margin:.4em 0 0}
/* The padlock is a badge on the pin, not a drawing across it: the day number
   and its stars stay visible. */
.route .dayPin .pinLock{position:absolute;top:-.7em;right:-.7em;width:5.6em;height:5.6em;display:grid;place-items:center;padding:.9em;border-radius:50%;background:#135752;border:.12em solid #ffd15a;box-shadow:0 .3em .4em #40250788}
.route .dayPin .pinLock svg{width:100%;height:100%}""",
    ),
    (
        """.route .backRoute{left:10%;top:16%;font-size:3.6em}""",
        """.route .backRoute{left:10%;top:16%;font-size:3.6em;min-height:calc(var(--px) * 32);display:grid;place-items:center}""",
    ),
    (
        """#stage .choices button{min-width:5.5em;font-size:3.5em}""",
        """#stage .choices button{min-width:5.5em;min-height:calc(var(--px) * 32);font-size:3.5em;display:inline-flex;align-items:center;justify-content:center;gap:.35em}
.choices .need{display:inline-flex;align-items:center;gap:.25em;font-size:.8em}
.choices .need svg{width:1em;height:1em}""",
    ),
    (
        """#stage .portraits{height:30em}""",
        """/* Two whole rows and a clean edge instead of a row sliced through its text;
   the fade and the snap are what say there is more below. */
#stage .portraits{height:calc(var(--px) * 151);scroll-snap-type:y proximity;mask-image:linear-gradient(#000 0 calc(100% - 10px),#0000 100%)}
#stage .portraits button{scroll-snap-align:start}""",
    ),
])
