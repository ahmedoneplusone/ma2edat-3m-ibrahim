import { blinkAt, draw, ramp, type MealArt } from './gait'
type Sound = (key: string, level: number) => void | number
const active = new Map<HTMLElement, Visitor>()
const reduced = () => matchMedia('(prefers-reduced-motion: reduce)').matches
const STRIDE = 0.475,
  TURN = 0.54,
  EAT = 2.07,
  REACT = 0.93
class Visitor {
  canvas = document.createElement('canvas')
  c: CanvasRenderingContext2D
  gaze=0
  time = 0
  wait = 0
  dir: number
  x0: number
  x1: number
  cycles: number
  outCycles: number
  stop: number
  next = 0
  leave = false
  angry = false
  notified = false
  answered=false
  lineLength = 1.12
  reacted = false
  reactionLength = REACT
  queue: MealArt[] = []
  start = Infinity
  soundIndex = 0
  lastFoot = -1
  lastPaint = -1
  constructor(
    public el: HTMLElement,
    public id: number,
    public face: number,
    public sound: Sound,
  ) {
    const right = id < 3 ? Number(el.dataset.act!.split(':')[1]) !== 0 : id % 2 === 0
    this.dir = right ? -1 : 1
    this.wait = (id === 1 ? 0.38 : 0) + (face===5?.65:0)
    el.dataset.from = right ? 'right' : 'left'
    const lane = el.parentElement!,
      w = el.offsetWidth,
      h = el.offsetHeight
    const center = el.offsetLeft + w * 0.285
    const left = -center - lane.offsetLeft - 0.37 * h,
      rightEdge = lane.clientWidth - center + 0.52 * h
    this.x0 = (right ? rightEdge : left) / w
    this.x1 = (right ? left : rightEdge) / w
    this.cycles = Math.max(2, Math.round(Math.abs(this.x0 * w) / (0.633 * h)))
    this.outCycles = Math.max(2, Math.round(Math.abs(this.x1 * w) / (0.633 * h)))
    this.stop = reduced() ? 0 : this.cycles * STRIDE + TURN + this.wait
    this.canvas.className = 'actor'
    this.canvas.width = 330
    this.canvas.height = 336
    this.canvas.setAttribute('aria-hidden', 'true')
    this.c = this.canvas.getContext('2d')!
    el.querySelector('.walker')!.append(this.canvas)
    this.update(0)
  }
  serve(html: string) {
    this.sound('finishOrder', this.face)
    const part = document.createElement('template')
    part.innerHTML = html
    const image = part.content.querySelector('img')!
    const kind = /(tea|mint|sahlab)\.webp/.test(html)
      ? 'tea'
      : /(bowl|moussaka|alex|pickles|oilbeans|shakshuka)\.webp/.test(html)
        ? 'bowl'
        : html.includes('egg.webp')
          ? 'egg'
          : 'sandwich'
    // Use a live image reference, since template images are inert.
    const art = new Image()
    art.src = image.getAttribute('src')!
    if (!this.queue.length) this.start = this.time
    this.queue.push({ kind, image: art, toppings: html })
  }
  exit(el: HTMLElement, won: boolean) {
    if (!won) this.sound('finishOrder', this.face)
    this.angry = !won
    this.leave = true
    if (!this.queue.length) this.start = this.time
    const departed = document.createElement('div')
    departed.className = 'depart ' + (won ? 'delighted' : 'disappointed')
    departed.setAttribute('aria-hidden', 'true')
    departed.style.left = (el.offsetLeft / el.parentElement!.clientWidth) * 100 + '%'
    departed.append(this.canvas)
    el.parentElement!.prepend(departed)
    this.el = departed
  }
  update(dt: number) {
    this.time += dt
    const motion = !reduced()
    const t = this.time
    const entered = t >= this.stop
    if (entered && !this.notified) {
      this.notified = true
      this.el.classList.add('atCart')
      if (!this.leave && !this.queue.length) this.lineLength = this.sound('order', this.face) || 1.12
    }
    let eat = t - this.start
    if (eat >= EAT && this.queue.length) {
      this.queue.shift()
      this.start += EAT
      eat -= EAT
      this.soundIndex = 0
      if (!this.leave && !this.queue.length) this.start = Infinity
    }
    const meal = this.queue[0]
    const reaction = this.leave && !meal ? eat : -1
    if (reaction >= 0 && !this.reacted) {
      this.reacted = true
      const duration = this.sound(this.angry ? 'angry' : 'happy', this.face)
      if (duration) this.reactionLength = Math.max(REACT, duration)
      if (this.angry && !duration) this.sound('lost', this.face)
    }
    const out = reaction - this.reactionLength
    const leaving = out > 0
    if (this.leave && (!motion || out > TURN + this.outCycles * STRIDE)) {
      this.el.remove()
      return
    }
    const walkIn = Math.max(0, t - this.wait)
    const stride = !motion
      ? this.cycles
      : leaving
        ? Math.max(0, out - TURN) / STRIDE
        : Math.min(this.cycles, walkIn / STRIDE)
    const turn = leaving ? out : Math.max(0, this.stop - t)
    const yaw = this.dir * ramp(0.08, 0.46, turn)
    const distance = 1 - ramp(0, TURN, turn)
    const effort = ramp(0.26, 0.57, turn)
    // Decelerate smoothly over the planted half-step, reversing on departure.
    const remaining=leaving?stride:this.cycles-stride
    const local=Math.min(1,remaining*2)
    const travel=remaining*local*(2-local)
    const x=travel*(leaving?this.x1/this.outCycles:this.x0/this.cycles)
    if (effort > 0.8 && t >= this.wait) {
      const foot = Math.floor(stride) + (leaving ? 100 : 0)
      if (foot !== this.lastFoot) {
        this.sound('step', 0.105)
        this.lastFoot = foot
      }
    }
    if (meal) {
      const cue =
        meal.kind === 'tea'
          ? 'sip'
          : meal.kind === 'egg'
            ? 'softbite'
            : meal.kind === 'bowl'
              ? 'clink'
              : 'bite'
      const times = [0.19, 0.59, 1.34, 1.85]
      while (this.soundIndex < times.length && eat >= times[this.soundIndex]) {
        const i = this.soundIndex++
        this.sound(i === 0 ? 'brush' : i === 3 ? 'swallow' : cue, i === 0 ? 0.14 : i === 3 ? 0.17 : 0.29)
      }
    }
    const speech = motion && !meal && !this.leave ? ((t - this.stop) * 1.12) / this.lineLength : -1
    if(!this.answered&&speech>=1.23){
      this.answered=true
      this.sound('answer',this.face)
    }
    const state =
      !entered || leaving
        ? Math.abs(yaw) > 0.8
          ? 'walk'
          : 'turn'
        : meal
          ? meal.kind
          : reaction >= 0
            ? this.angry
              ? 'angry'
              : 'happy'
            : speech >= 0 && speech < 1.12
              ? 'order'
              : 'wait'
    if (this.canvas.dataset.state !== state) this.canvas.dataset.state = state
    const target=motion&&state==='wait'?Number(this.el.dataset.gaze||0):0
    this.gaze+=(target-this.gaze)*(1-Math.exp(-dt*9))
    if(state==='wait'&&!blinkAt(this.face,t)&&!blinkAt(this.face,this.lastPaint)&&Math.abs(target-this.gaze)<.02&&t-this.lastPaint<.073)return
    this.lastPaint = t
    this.canvas.style.left = 28.5 + 100 * x + '%'
    this.canvas.style.zIndex = distance > 0.52 ? '1' : '0'
    draw(this.c, this.face, {
      yaw,
      gaze:this.gaze,
      headTurn:ramp(.01,.39,turn),
      distance,
      step: stride,
      effort,
      clock: motion ? t : 0,
      speech,
      meal,
      eat: meal ? eat : -1,
      reaction,
      angry: this.angry,
    })
  }
}
export function advanceVisitors(dt: number) {
  for (const [key, person] of active) {
    if (!person.canvas.isConnected) {
      active.delete(key)
      continue
    }
    person.update(dt)
  }
}
export function enterCart(el: HTMLElement, id: number, face: number, sound: Sound) {
  const actor = new Visitor(el, id, face, sound)
  active.set(actor.canvas, actor)
  return actor.stop
}
export function handOff(el: HTMLElement, meal: string, done: boolean) {
  const actor = active.get(el.querySelector('.actor')!)
  if (!actor) return
  if (!reduced()) actor.serve(meal)
  if (done) actor.exit(el, true)
}
export function leaveCart(el: HTMLElement) {
  active.get(el.querySelector('.actor')!)?.exit(el, false)
}
