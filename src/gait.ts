// Side view in a 90 x 112 drawing space. The feet follow the pavement;
// each knee is the forward intersection of the thigh and shin circles.
const profiles = new Image()
profiles.src = '/art/profiles.png'
const shirt = [
  '#ffbc25',
  '#159f9a',
  '#377adb',
  '#ac71d2',
  '#f37629',
  '#9938ab',
  '#466b88',
  '#b01e71',
  '#d93930',
  '#a16839',
  '#347379',
  '#528038',
  '#b32531',
  '#afbdc1',
]
const seam = [
  '#bb570d',
  '#07595a',
  '#183a85',
  '#622b89',
  '#ae390f',
  '#57195d',
  '#19384d',
  '#680b52',
  '#882b20',
  '#673819',
  '#193438',
  '#25452f',
  '#651329',
  '#556273',
]
const skin = [
  '#ee955a',
  '#ffbb80',
  '#e89760',
  '#e5a173',
  '#ba6431',
  '#ffb784',
  '#cf783c',
  '#eb9455',
  '#ae522b',
  '#d58444',
  '#ffb277',
  '#bd6335',
  '#c77238',
  '#da8a4b',
]
export const complexion = (id: number) => skin[id]
const rects = [
  [14, 30, 277, 288],
  [308, 25, 287, 316],
  [620, 38, 287, 283],
  [921, 36, 305, 301],
  [1239, 31, 301, 286],
  [1540, 7, 320, 330],
  [1886, 41, 278, 277],
  [4, 391, 311, 311],
  [324, 389, 282, 304],
  [617, 378, 305, 323],
  [929, 390, 289, 316],
  [1233, 379, 301, 320],
  [1551, 380, 301, 316],
  [1862, 382, 305, 313],
]
type Pen = CanvasRenderingContext2D
const ink = '#422331'
function paint(c: Pen, id: number, phase: number, dir: number, anger: boolean, effort: number) {
  const tau = Math.PI * 2
  const bob = effort * 1.3 * Math.cos(phase * tau * 2)
  const hip = 64 + bob
  const wide = [2, 3, 7, 11, 12].includes(id)
  const cloth = shirt[id],
    shade = seam[id],
    hand = skin[id]
  c.setTransform(3, 0, 0, 3, 0, 0)
  c.clearRect(0, 0, 90, 112)
  c.translate(45, 0)
  c.scale(dir, 1)
  function oval(x: number, y: number, w: number, h: number, col: string) {
    c.fillStyle = col
    c.beginPath()
    c.ellipse(x, y, w, h, 0, 0, tau)
    c.fill()
  }
  function shape(d: string, fill: string | CanvasGradient, outline = ink, w = 1.15) {
    const p = new Path2D(d)
    c.fillStyle = fill
    c.fill(p)
    if (w) {
      c.lineWidth = w
      c.strokeStyle = outline
      c.stroke(p)
    }
  }
  function limb(x: number, y: number, u: number, v: number, width: number, col: string, shadow: string) {
    c.lineCap = 'round'
    c.beginPath()
    c.moveTo(x, y)
    c.lineTo(u, v)
    for (const [w, color] of [
      [width + 2, ink],
      [width, shadow],
      [width * 0.72, col],
    ] as const) {
      c.lineWidth = w
      c.strokeStyle = color
      c.stroke()
    }
  }
  oval(1, 105, 23, 3, '#4c2c2866')
  function leg(far: boolean) {
    const t = (phase + (far ? 0.5 : 0)) % 1
    const swing = Math.max(0, (t - 0.5) * 2)
    const x = effort * (t < 0.5 ? 19 - 76 * t : -19 * Math.cos(swing * Math.PI)) + (far ? 1 : -1)
    const y = 99 - 11 * effort * Math.sin(swing * Math.PI)
    const d = Math.hypot(x, y - hip)
    const bend = Math.sqrt(Math.max(0, 20 ** 2 - (d * d) / 4)) / d
    const kx = x / 2 + (y - hip) * bend,
      ky = (y + hip) / 2 - x * bend
    const pants = far ? '#25304a' : id === 13 || id === 9 ? '#7f7167' : '#40577c'
    limb(0, hip, kx, ky, 11, pants, '#242337')
    limb(kx, ky, x, y, 9, pants, '#242337')
    c.save()
    c.translate(x, y)
    c.rotate(0.57 * effort * Math.sin(swing * tau))
    shape('M-5 -3L3 -3Q6 0 12 1Q16 2 15 6H-5Z', far ? '#392632' : '#613934')
    shape('M-5 4H15V6H-5Z', '#ffe2a6', ink, 0.65)
    c.restore()
  }
  function arm(far: boolean) {
    const a = (far ? -1 : 1) * Math.cos(phase * tau) * effort
    const x = 13 * a - 3,
      y = 54 + bob - 4 * a * a
    const u = x + 6 + 10 * a,
      v = y + 12 - 4 * Math.max(a, 0)
    limb(-1, 40 + bob, x, y, 9, far ? shade : cloth, shade)
    const long = [0, 1, 3, 5, 6, 7, 9, 10, 13].includes(id)
    limb(x, y, u, v, 7, long ? cloth : hand, long ? shade : '#a24a29')
    oval(u + 1, v + 1, 5.2, 5.6, ink)
    oval(u + 1, v + 1, 4.2, 4.6, hand)
    oval(u + 3, v, 2, 2.4, '#ffd49e')
  }
  arm(true)
  leg(true)
  leg(false)
  c.save()
  c.translate(0, bob)
  c.scale(wide ? 1.2 : 1, 1)
  const fabric = c.createLinearGradient(-13, 0, 14, 0)
  fabric.addColorStop(0, shade)
  fabric.addColorStop(0.55, cloth)
  fabric.addColorStop(1, shade)
  shape('M-7 30L7 30L7 41H-7Z', hand)
  shape('M-11 42Q-7 33 4 35Q12 36 14 51L15 66Q4 71 -13 66Z', fabric)
  if (id === 2) for (const y of [46, 54, 62]) shape('M-11 ' + y + 'h24v2h-24Z', '#88cffa', ink, 0)
  if (id === 8) shape('M-10 37L-6 36L7 53H13V66H-12V55H1Z', '#375896')
  if (id === 9 || id === 13 || id === 7) shape('M-12 60Q0 65 13 60L16 83Q1 88 -17 83Z', fabric)
  if (id === 0) shape('M-8 34Q-22 33 -17 50L-6 44Z', cloth)
  c.restore()
  arm(false)
  if (profiles.naturalWidth) {
    const [x, y, w, h] = rects[id],
      height = (39 * h) / w
    c.save()
    c.translate(1, 37 + bob)
    c.rotate(anger ? 0.17 : 0.044 * effort * Math.sin(phase * tau))
    c.drawImage(profiles, x, y, w, h, -18, 4 - height, 39, height)
    c.restore()
  }
}
export function walk(el: HTMLElement, face: number, dir: number, out: boolean, delay = 0) {
  const lane = el.parentElement!
  const width = el.offsetWidth
  const height = lane.clientHeight * 0.89
  const left = out ? dir > 0 : dir < 0
  const start = el.offsetLeft + width * 0.285
  const distance = left
    ? lane.clientWidth - start + height * 0.42
    : start + lane.offsetLeft + height * 0.42
  const cycles = Math.max(2, Math.round(distance / (height * 0.69)))
  const duration = cycles * 315
  const canvas = document.createElement('canvas')
  canvas.width = 270
  canvas.height = 336
  canvas.className = 'profile'
  canvas.setAttribute('aria-hidden', 'true')
  el.append(canvas)
  const c = canvas.getContext('2d')!
  el.style.setProperty('--walk', duration + delay + 'ms')
  const travel = (((left ? 1 : -1) * distance) / width) * 100
  const frames = [{ left: 28.5 + travel + '%' }, { left: '28.5%' }]
  const animation = canvas.animate(out ? frames.reverse() : frames, { duration, delay, fill: 'both' })
  const angry = el.classList.contains('disappointed')
  let drawn = -1
  function draw() {
    if (!el.isConnected || !canvas.isConnected) return
    if (el.closest('.strolling') || document.querySelector('#overlay .sheet:not(.result)')) {
      if (animation.playState === 'running') animation.pause()
    } else if (animation.playState === 'paused') animation.play()
    const time = Number(animation.currentTime ?? 0) - delay
    const t = Math.min(1, Math.max(0, time / duration))
    if (time >= 0 && (Math.abs(time - drawn) > 22 || drawn < 0)) {
      const turn = out ? Math.min(1, time / 155) : Math.min(1, (duration - time) / 155)
      canvas.style.opacity = String(Math.min(1, turn * 1.75))
      canvas.style.transform = 'translateX(-50%) scaleX(' + (0.42 + 0.58 * turn) + ')'
      paint(c, face, (t * cycles) % 1, dir, angry, turn)
      drawn = time
    }
    if (t < 1) requestAnimationFrame(draw)
    else if (out) el.remove()
    else canvas.remove()
  }
  draw()
  return duration + delay
}
