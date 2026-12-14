// Waist-up character in a 110 x 112 drawing space.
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
const picture = (key: string) => {
  const img = new Image()
  img.src = '/art/' + key
  return img
}
const front = picture('front.png'),
  turn = picture('turn.png'),
  joy = picture('satisfied.png'),
  anger = picture('annoyed.png')
// Each atlas frame is registered at the chin. Last two values locate the lips.
// Per-character eye centres and lid radii, in 840-wide atlas coordinates.
const eyes=[
 [53,82,83,8,7],[165,201,77,10,8],[283,314,69,9,7],[402,437,76,9,6],
 [523,554,82,8,7],[641,675,83,9,7],[764,795,73,8,7],[54,86,217,9,6],
 [170,200,219,8,7],[289,318,218,8,6],[405,437,218,9,7],[522,553,218,8,6],
 [646,677,222,8,4],[764,796,214,8,6],
]
export function blinkAt(id:number,t:number){
 if(t<=0)return 0
 const phase=(t+id*1.637)%(3.3+(id%4)*.41)
 return pulse(phase,.32,.405,.438,.57)
}
const faces = [
  [37, 38, 264, 298, 173, 274],
  [316, 36, 288, 300, 469, 266],
  [610, 48, 294, 290, 761, 256],
  [910, 35, 301, 301, 1069, 264],
  [1224, 34, 283, 306, 1373, 276],
  [1509, 7, 331, 329, 1678, 277],
  [1841, 38, 280, 303, 1987, 264],
  [0, 384, 319, 320, 176, 621],
  [334, 391, 273, 315, 473, 624],
  [612, 382, 300, 330, 777, 635],
  [927, 392, 279, 314, 1074, 625],
  [1218, 382, 295, 329, 1373, 619],
  [1530, 385, 298, 326, 1683, 627],
  [1840, 392, 288, 329, 1991, 621],
]
const turns = [
  [6, 9, 295, 328],
  [302, 12, 315, 337],
  [622, 31, 300, 311],
  [925, 16, 311, 334],
  [1236, 16, 293, 327],
  [1531, 0, 345, 349],
  [1876, 22, 285, 323],
  [0, 371, 333, 339],
  [334, 373, 279, 323],
  [613, 363, 322, 345],
  [935, 365, 289, 345],
  [1234, 370, 305, 337],
  [1541, 373, 315, 339],
  [1864, 365, 308, 343],
]
export type MealArt = {
  kind: 'sandwich' | 'egg' | 'bowl' | 'tea'
  image: HTMLImageElement
  toppings: string
}
export type Pose = {
  gaze?: number
  headTurn?:number
  yaw: number
  distance: number
  step: number
  effort: number
  clock: number
  speech: number
  meal?: MealArt
  eat: number
  reaction: number
  angry: boolean
}
const ink = '#462133',
  pi = Math.PI
export const clamp = (x: number) => Math.min(1, Math.max(0, x))
export function ramp(a: number, b: number, t: number) {
  const f = clamp((t - a) / (b - a))
  return f * f * (3 - 2 * f)
}
const pulse = (t: number, a: number, b: number, c: number, d: number) =>
  ramp(a, b, t) * (1 - ramp(c, d, t))
const lerp = (x: number, y: number, t: number) => x + (y - x) * t
type V = [number, number]
export function draw(c: CanvasRenderingContext2D, id: number, p: Pose) {
  const { clock, meal, step, effort, angry } = p,
    side = Math.abs(p.yaw),
    face = 1 - side,
    dir = Math.sign(p.yaw) || 1
  const t = p.eat,
    k = meal?.kind
  const one = pulse(t, 0.32, 0.65, 0.75, 1.05),
    two = pulse(t, 1.1, 1.41, 1.51, 1.84)
  const lift = one + two,
    reach = meal ? pulse(t, 0, 0.26, 1.8, 2.06) : 0
  const mouthOpen = pulse(t, 0.43, 0.6, 0.64, 0.74) + pulse(t, 1.2, 1.36, 1.4, 1.5)
  const chew =
    (pulse(t, 0.74, 0.8, 1.08, 1.23) + pulse(t, 1.51, 1.58, 1.87, 2.04)) * (0.5 + 0.5 * Math.cos(t * 34))
  const sip = k === 'tea',
    bowl = k === 'bowl',
    egg = k === 'egg'
  const reaction = pulse(p.reaction, 0, 0.16, 0.7, 0.91)
  const bob =
    effort * (0.72 * Math.cos(step * 4 * pi - 0.42) + 0.23 * Math.sin(step * 2 * pi)) +
    0.45 * Math.sin(clock * 3) * face -
    (angry ? -1.2 : 2) * reaction

  const shirtBase = shirt[id],
    shade = seam[id],
    skinBase = skin[id]
  const long = [0, 1, 3, 5, 6, 7, 9, 10, 13].includes(id)
  const wide = [2, 3, 7, 11, 12].includes(id)
  const projection = Math.cos((side * pi) / 2)
  const breadth = wide ? 16 : [1, 4, 5, 10].includes(id) ? 12 : 14
  const shoulder = breadth * projection
  const sway = Math.sin(step * 2 * pi - 0.45) * effort
  const chest = lerp(wide ? 13 : 10, breadth, projection)
  const lean = p.yaw * 2.3 + sway * 0.55
  const z = lerp(1.52, 1.58, p.distance)
  c.setTransform(3, 0, 0, 3, 0, 0)
  c.clearRect(0, 0, 110, 112)
  c.translate(55, 6 - p.distance * 3)
  c.scale(z, z)
  type Color = string | CanvasGradient
  function oval(x: number, y: number, w: number, h: number, color: Color) {
    c.fillStyle = color
    c.beginPath()
    c.ellipse(x, y, w, h, 0, 0, 2 * pi)
    c.fill()
  }
  function path(d: string, fill: Color, stroke = ink, width = 0.78) {
    const shape = new Path2D(d)
    c.fillStyle = fill
    c.fill(shape)
    if (width) {
      c.lineWidth = width
      c.strokeStyle = stroke
      c.stroke(shape)
    }
  }
  function grad(x: number, y: number, u: number, v: number, ...colors: string[]) {
    const g = c.createLinearGradient(x, y, u, v)
    colors.forEach((color, i) => g.addColorStop(i / (colors.length - 1), color))
    return g
  }
  function line(a: V, b: V, w: number, color: Color) {
    c.lineCap = 'round'
    c.lineWidth = w
    c.strokeStyle = color
    c.beginPath()
    c.moveTo(...a)
    c.lineTo(...b)
    c.stroke()
  }
  const watch = (id === 10 || id === 12) && !meal && !angry && side < 0.01 && p.speech > 1.3
    ? pulse(p.speech % 5, 1.5, 1.96, 2.62, 3.1) : 0
  const gaze=p.gaze??0
  const headY = watch * 1.6 + bob + lift * (sip ? -1.4 : 1.2) + chew * 0.7 + reaction * Math.sin(p.reaction * 17)
  const headX = gaze*.68 + p.yaw * 1.4 + reaction * (angry ? Math.sin(p.reaction * 21) * 1.15 : 0)
  const tilt =
    gaze*.043 -watch * 0.12 + effort * 0.04 * Math.sin(step * 2 * pi) +
    face *
      (0.033 * Math.sin(clock * 2.3) + reaction * (angry ? 0.1 : -0.13) + lift * (sip ? -0.09 : 0.045))
  const [sx, sy, sw, sh, mx, my] = faces[id]
  const chin = 42,
    headH = 41,
    headW = (headH * sw) / sh
  const lipY = chin - ((sy + sh - my) / sh) * headH,
    lipX = ((mx - sx - sw / 2) * headW) / sw
  const mouth: V = [headX + lipX - (lipY - chin) * tilt, headY + lipY]
  const talk =
    p.speech >= 0 && p.speech < 1.12
      ? Math.abs(Math.sin(p.speech * 14.1)) * pulse(p.speech, 0, 0.08, 0.96, 1.12)
      : 0
  function head() {
    c.save()
    c.translate(headX, headY + chin)
    c.rotate(tilt)
    const angle=p.headTurn??side
    if (angle > 0.27) {
      const [x, y, w, h] = angle > 0.77 ? rects[id] : turns[id]
      const img = angle > 0.77 ? profiles : turn
      c.scale(dir, 1)
      if (img.naturalWidth)
        c.drawImage(img, x, y, w, h, ((-headH * w) / h) * 0.48, -headH, (headH * w) / h, headH)
    } else {
      const src = reaction > 0.44 ? (angry ? anger : joy) : front
      if (src.naturalWidth) c.drawImage(src, sx, sy, sw, sh, -headW / 2, -headH, headW, headH)
      if (src === front && front.naturalWidth) {
        const blink=blinkAt(id,clock)
        const [left,right,cy,rx,ry]=eyes[id]
        const ratio=front.naturalWidth/840
        for(const cx of [left,right]){
          c.save()
          c.translate((cx*ratio-sx-sw/2)*headH/sh,(cy*ratio-sy-sh)*headH/sh)
          c.scale(rx*ratio*headH/sh,ry*ratio*headH/sh)
          c.beginPath()
          c.ellipse(0,0,1.04,1.02,0,0,2*pi)
          c.clip()
          if(blink>0){
            c.fillStyle=grad(0,-1,0,1,skinBase,skinBase,skinBase)
            c.fillRect(-1.1,-1.1,2.2,2.2)
          }
          const open=1-blink
          if(open>.05)c.drawImage(front,(cx-rx*1.26)*ratio,(cy-ry*1.25)*ratio,rx*2.52*ratio,ry*2.5*ratio,-1.26+gaze*.145,-1.25*open+.09*Math.abs(gaze),2.52,2.5*open)
          if(blink>.58)path('M-1 -.07 Q0 .62 1 -.07','transparent','#59281b',.2)
          c.restore()
        }
        c.translate(lipX, lipY - chin)
        const open = Math.max(talk * 0.94, sip ? 0.37 * lift : mouthOpen, chew * (sip ? 0.18 : 0.42))
        if (open > 0.04) {
          c.rotate(-tilt * 0.15)
          c.scale(
            sip && lift > 0.15 ? 0.48 : 1 - 0.24 * Math.sin(p.speech * 16) ** 2 * Number(talk > 0),
            open,
          )
          path('M-5.4 -1 Q0 1 5.4 -1 C4 6 -4 6 -5.4 -1Z', '#57131a', '#84311e', 0.46)
          path('M-4.8 -.65 Q0 .95 4.8 -.65 Q3 1.9 0 1.55 Q-3 1.9 -4.8 -.65Z', '#fff9db', ink, 0)
          path('M-2.85 3.05Q0 1.5 2.85 3.05Q0 5 -2.85 3.05', '#ff7975', ink, 0)
        }
      }
    }
    c.restore()
  }
  function torso() {
    c.save()
    c.translate(lean, bob)
    c.transform(1, 0, -lean / 27, 1, lean * 1.45, 0)
    c.scale((dir * chest) / 15, 1)
    const fabric = grad(-16, 48, 15, 53, shade, shirtBase, shirtBase, shirtBase, shade)
    const waist = wide ? 15 : 11
    const belly = wide ? 19 : 14
    const contour = `M-6 36 Q-7 39 -12 40 C-20 43 -14 54 -${waist} 62 L-15 77 H16 Q${belly} 63 ${belly} 58 Q${belly + 1} 48 13 43 Q11 40 6 38 L5 35Z`
    path(contour, fabric)
    c.save()
    c.clip(new Path2D(contour))
    path(
      'M-15 46 Q-8 55 -2 54 Q-9 55 -12 53 Q-8 61 3 61 Q-6 64 -12 60 L-14 73 H-21Z',
      '#45163438',
      ink,
      0,
    )
    path('M-9 44 Q-2 48 12 44 Q4 51 -9 44', '#fff4d426', ink, 0)
    if (id === 2) for (const y of [46, 54, 62]) path('M-13 ' + y + 'h26v2h-26Z', '#8ecaff', ink, 0)
    if (id === 8) path('M-12 39H-8L-6 49H6L8 39H12V77H-12Z', '#375896')
    c.restore()
    if (id === 0) path('M-8 34Q-22 33 -17 50L-6 44Z', shirtBase)
    if ([1, 3, 7, 10].includes(id)) {
      const scarf = (
        { 1: '#eb5e56', 3: '#bb78d9', 7: '#402c42', 10: '#ffb422' } as Record<number, string>
      )[id]
      path('M-14 35Q-7 42 14 36Q14 44 3 48Q-12 46 -14 35Z', scarf)
      path('M-12 37Q-6 44 11 40Q-2 46 -12 37Z', '#59233560', ink, 0)
    } else {
      c.translate(10 * side, 0)
      c.scale(1 - side * 0.69, 1)
      path('M-6 38 L0 45 L6 38Z', skinBase, shade, 0.6)
      path('M-10 39L0 44L-6 48Z M10 39L0 44L6 48Z', shirtBase, shade, 0.7)
      if (id === 0) {
        line([-4, 44], [-5, 55], 1, '#fff2bf')
        line([4, 44], [5, 55], 1, '#fff2bf')
      } else for (const y of [48, 53, 58]) oval(0, y, 0.8, 0.8, '#ffdeaa')
    }
    c.restore()
  }
  // All grip targets and utensils are evaluated in the same space as the mouth.
  const cupAngle = -0.92 * lift
  const objectY = lerp(56, mouth[1] + (sip ? 0 : egg ? 1 : 4), lift)
  const objectX = lerp(sip ? 9 : 0, mouth[0] + (sip ? 1 : 0), lift)
  const spoonY = lerp(52, mouth[1], lift)
  const spoonX = lerp(-4, mouth[0], lift)
  const active = meal && t >= 0.242 && t < 1.91
  // A single curved sleeve runs from the sloping neckline to the cuff.
  // The far sleeve stays behind the ribcage throughout the turn.
  function relaxed(s: number) {
    const near = s === -dir
    const swing = Math.cos(step * 2 * pi - 0.36) * effort * s
    const x = shoulder + (near ? 2 : -3) * side
    const elbow = lerp((near ? 3 : -4) + swing * 3.5, breadth + 4, projection)
    const wrist = lerp((near ? 1 : -4) + swing * 8, breadth + 3, projection)
    const y = 45 + Math.sin(clock*2.35+id)*.38*face + 0.8 * side * (near ? 1 : -1) + sway * s * 0.65
    c.save()
    c.translate(lean, bob)
    c.scale(s, 1)
    const cloth = grad(x - 5, y, x + 6, y + 2, shade, shirtBase, shirtBase, shade)
    const cuff = long ? wrist : elbow
    const h = long ? 72 : 56
    if (!long)
      path(
        `M${elbow - 4} 53 Q${elbow - 5} 59 ${wrist - 3} 73 H${wrist + 4} Q${elbow + 6} 58 ${elbow + 4} 53Z`,
        grad(elbow - 4, 53, elbow + 5, 54, '#914224', skinBase, skinBase, '#a54f28'),
      )
    const outer = `M${x - 6} ${y - 6} C${x + 3} ${y - 5} ${x + 5} ${y - 3} ${x + 6} ${y + 4} Q${elbow + 6} 56 ${cuff + 5} ${h}`
    const inner = `Q${cuff} ${h + 2} ${cuff - 5} ${h - 1} Q${elbow - 4} 52 ${x - 4} ${y + 3}`
    path(outer + inner + `Q${x - 6} ${y - 1} ${x - 6} ${y - 6}Z`, cloth, ink, 0)
    path(outer + inner, 'transparent', ink, 0.68)
    path(
      `M${x - 2} ${y - 3} Q${x + 4} ${y - 2} ${x + 4} ${y + 5} Q${x + 2} ${y - 1} ${x - 2} ${y - 3}`,
      '#fff1cc38',
      ink,
      0,
    )
    if (!long) path(`M${elbow - 4} 53 q5 3 9 1`, 'transparent', shade, 0.65)
    c.restore()
  }
  function arm(s: number, back: boolean) {
    const swing = Math.cos(step * 2 * pi - 0.3) * effort * s
    const ax = s * shoulder + swing * 1.35,
      ay = 45 + bob + swing * 0.6
    let gx = s * 11,
      gy = 56
    if (sip) {
      gx = s > 0 ? objectX + 5 * Math.cos(cupAngle) - 8 * Math.sin(cupAngle) : -13
      gy = s > 0 ? objectY + 5 * Math.sin(cupAngle) + 8 * Math.cos(cupAngle) : 56
    }
    if (bowl) {
      gx = s > 0 ? spoonX + 16 : -12
      gy = s > 0 ? spoonY + 2 : 57
    }
    if (egg) {
      gx = s * 9 * (1 - (s < 0 ? one : two) * 0.55)
      gy = lerp(55, mouth[1] + 3, s < 0 ? one : two)
    }
    if (!egg && !bowl && !sip) {
      gx = objectX + s * 10
      gy = objectY + 2
    }
    const check = s < 0 ? watch : 0
    const restX = lerp(s * lerp(breadth + 3, angry ? 25 : 15, reaction), 2, check)
    const restY = lerp(lerp(71, angry ? 55 : 49, reaction), 47, check) + bob
    const wx = lerp(lerp(restX, gx, reach), dir * 1.5 + swing * 11, side)
    const wy = lerp(lerp(restY, gy, reach), 71 + bob - 2.4 * swing ** 2, side)
    const elbow: V = [
      lerp(s * (breadth + 4 + 4 * lift + reaction * 3), swing * 5.4 - dir * 1.1, side),
      lerp(58 - 5 * lift - reaction * 5 + bob, 58 + bob - swing ** 2, side),
    ]
    if (back) {
      // Sweep one outline around shoulder, elbow and wrist. Share the shoulder fill with the shirt.
      const sleeve = grad(ax - 6, ay, ax + 6, ay, shade, shirtBase, shirtBase, shade)
      const joint: V = [elbow[0] + (wx - elbow[0]) * 0.25, elbow[1] + (wy - elbow[1]) * 0.25]
      function sweep(edge: boolean) {
        c.lineCap = 'round'
        const pad = edge ? 1.12 : 0
        c.beginPath()
        c.moveTo(ax, ay)
        c.lineTo(elbow[0] * 0.75 + ax * 0.25, elbow[1] * 0.75 + ay * 0.25)
        c.quadraticCurveTo(...elbow, ...joint)
        c.lineTo(wx, wy)
        c.strokeStyle = edge ? ink : long ? sleeve : skinBase
        c.lineWidth = 7.7 + pad
        c.stroke()
        line(
          [ax, ay],
          [elbow[0] * 0.7 + ax * 0.3, elbow[1] * 0.7 + ay * 0.3],
          9.65 + pad,
          edge ? ink : sleeve,
        )
      }
      sweep(true)
      sweep(false)
      c.save()
      c.translate(ax, ay)
      c.scale(s, 1)
      path('M-6 -6 Q5 -5 5 3 L-3 2Z', grad(-5, 0, 5, 0, shirtBase, shirtBase, shade), ink, 0)
      path('M-6 -6 Q5 -5 5 3', 'transparent', ink, 0.68)
      c.restore()
      if (long) line(joint, [wx, wy], 7.6, sleeve)
      if (long) line([wx + (elbow[0] - wx) * 0.24, wy + (elbow[1] - wy) * 0.24], [wx, wy], 8, shade)
      if (reach < 0.18) return
      oval(wx, wy, 4.15, 4.4, ink)
      oval(wx, wy, 3.65, 3.9, skinBase)
      return
    }
    c.save()
    c.translate(wx, wy)
    if (check > 0) {
      c.save()
      c.globalAlpha *= check
      c.translate((elbow[0] - wx) * 0.31, (elbow[1] - wy) * 0.31)
      oval(0, 0, 3.1, 4.5, '#432417')
      oval(0, 0, 3, 3, '#df9d30')
      oval(0, 0, 2.3, 2.3, '#fff2cc')
      c.fillStyle = '#382510'
      c.fillRect(-0.35, -1.8, 0.7, 2)
      c.fillRect(0, -0.35, 1.6, 0.7)
      c.restore()
    }
    if (reach < 0.18) {
      // Let the wrist trail the forearm. Fingers only close around a prop.
      c.rotate(Math.atan2(elbow[0] - wx, wy - elbow[1]) * 0.78 - reaction * s * 0.36)
      c.scale(side > 0.5 ? -dir : s, 1)
      const palm = grad(-3, 0, 3, 2, '#ffcf98', skinBase, '#ba7049')
      path(
        'M-3 -1 Q-4 0 -5 3 Q-5 5 -3 4 L-2 3 Q-2 8 0 7 Q2 8 3 6 Q5 5 3 -1 Q0 -3 -3 -1Z',
        palm,
        '#66311f',
        0.6,
      )
      path('M0 7 L-.4 4 M2 6 L1.7 4', 'transparent', '#9b5536', 0.42)
      c.restore()
      return
    }
    c.scale(s, 1)
    c.rotate(0.2 - lift * 0.45)
    const fill = grad(0, -4, 0, 4, '#ffca8c', skinBase, '#b06439')
    path('M3 2Q2 5 -2 4L-5 2Q-6 1 -5 0Q-6 -1 -5 -2Q-5 -4 -3 -4L1 -3Q4 -2 3 2Z', fill, '#793920', 0.5)
    for (const y of [-1.5, 0.45, 2.2]) line([-4.8, y], [-1.5, y + 0.55], 0.39, '#9c4826')
    path('M2 0 Q0 -4 -3 -3 Q-4 -5 -1 -5 Q3 -5 3 0', skinBase, '#84381e', 0.42)
    c.restore()
  }
  function serve() {
    if (!active || !meal) return
    c.save()
    const bites = Number(t >= 0.707) + Number(t >= 1.467)
    if (sip) {
      c.translate(objectX, objectY)
      c.rotate(cupAngle)
      const glass = new Path2D('M-5 -1H5L4 13Q0 15 -4 13Z')
      c.fillStyle = '#e5fcffb0'
      c.fill(glass)
      c.save()
      c.clip()
      c.translate(0, 7)
      c.rotate(-cupAngle)
      const level = lerp(-5, 1, ramp(0.68, 0.88, t)) + 7 * ramp(1.44, 1.61, t)
      c.fillStyle = grad(0, level, 0, 9, '#ffb22b', '#ac290a', '#59170c')
      c.fillRect(-12, level, 24, 15)
      c.restore()
      c.strokeStyle = '#6b3c2d'
      c.lineWidth = 1.35
      c.stroke(glass)
      c.strokeStyle = '#fff'
      c.lineWidth = 0.65
      c.stroke(glass)
      line([-3, 1], [-2.6, 10], 0.95, '#ffffffae')
    } else if (bowl) {
      const steel = grad(-16, 0, 9, 0, '#646374', '#fff', '#9d939d', '#f8ebd4', '#686575')
      path('M-17 53Q-14 64 -4 64Q6 64 9 53Z', steel)
      oval(-4, 53, 13, 4.7, steel)
      oval(-4, 53, 11 - bites * 1.8, 3.4 - bites * 0.66, '#863516')
      for (let j = 0; j < 9 - bites * 3; j++)
        oval(
          -4 + Math.sin(j * 2.2) * (9 - 2 * bites),
          53 + Math.cos(j * 2.2) * 1.45,
          1.25,
          0.81,
          '#d27b41',
        )
      line([spoonX, spoonY], [spoonX + 16, spoonY + 2], 2.1, ink)
      line([spoonX, spoonY], [spoonX + 16, spoonY + 2], 1.34, '#eee9db')
      oval(spoonX, spoonY, 4.1, 1.85, '#776670')
      oval(spoonX, spoonY - 0.55, 3.95, 1.56, '#ece9ec')
      if (t < 0.7 || (t > 1.07 && t < 1.46)) oval(spoonX, spoonY - 1, 3.4, 1.5, '#a54d1a')
    } else if (egg) {
      for (const s of [-1, 1]) {
        if (s < 0 ? bites >= 1 : bites === 2) continue
        const l = s < 0 ? one : two
        const ex = s * (9 - 8 * l),
          ey = lerp(52, mouth[1], l)
        oval(ex, ey, 4.72, 5.8, '#8f512b')
        oval(ex, ey, 4.2, 5.3, '#fffce5')
        oval(ex, ey + 0.75, 2.55, 2.75, '#ffae14')
      }
    } else {
      c.translate(objectX, objectY)
      c.rotate(0.1 - 0.22 * lift)
      const w = 27 - bites * 2
      for (let j = 0; j < bites; j++) {
        const mask = new Path2D()
        mask.rect(-22, -22, 44, 44)
        mask.moveTo((j ? 4 : -3) + 5.8, -6)
        mask.arc(j ? 4 : -3, -6, 5.8, 0, 2 * pi)
        c.clip(mask, 'evenodd')
      }
      const img = meal.image
      if (img.naturalWidth) {
        const h = (w * img.naturalHeight) / img.naturalWidth
        c.drawImage(img, -w / 2, -h / 2, w, h)
      }
      if (meal.toppings.includes('leaf'))
        for (let j = -2; j <= 2; j++) oval(3 * j, -1 - j, 2, 1.5, '#87ba25')
      if (meal.toppings.includes('slice'))
        for (let j = -1; j <= 1; j++) oval(4 * j, -1 - j, 2, 1.4, '#e63b13')
      if (meal.toppings.includes('pour')) {
        if (meal.toppings.includes('tahini')) line([-6, 1], [6, -3], 1.2, '#fbe1a0')
        if (meal.toppings.includes('chili')) line([-6, 2], [6, -2], 1.2, '#da300e')
      }
    }
    c.restore()
  }
  if (reach === 0 && reaction === 0 && !watch) {
    relaxed(dir)
    torso()
    // Reveal only the outer edge of the far sleeve as the chest rotates.
    // At full profile it is entirely occluded. At rest both cuffs match.
    c.save()
    c.beginPath()
    const seamX = lerp(breadth + 7, breadth - 6, ramp(0.64, 1, projection))
    c.rect(dir * seamX, 34, dir * 30, 45)
    c.clip()
    relaxed(dir)
    c.restore()
    relaxed(-dir)
    head()
  } else {
    torso()
    head()
    for (const s of [-1, 1]) arm(s, true)
    serve()
    for (const s of [-1, 1]) arm(s, false)
  }
  if (reaction > 0.12) {
    c.save()
    c.translate(20, -4 * reaction + 11)
    c.scale(reaction, reaction)
    if (angry) path('M-7 -1L-2 -2L-1 -7L1 -7L2 -2L7 -1L7 1L2 2L1 7H-1L-2 2L-7 1Z', '#ff390a', '#fff', 1)
    else path('M0 6C-16 -4 -3 -11 0 -4C4 -11 15 -3 0 6Z', '#ff3764', '#fff', 0.9)
    c.restore()
  }
}
