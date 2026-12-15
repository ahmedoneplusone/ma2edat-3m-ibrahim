import cast from './cast.json'
type Moment = 'order' | 'happy' | 'angry'
const guests: Record<number, Partial<Record<Moment, string[]>>> = cast
const streets = ['khan', 'garden']
// Each line has one semantic owner. A dropped reaction never queues behind an unrelated one.
const cues = {
  start: ['yalla'],
  streak: ['kol_elneam', 'kol_elneam_1'],
  arrive: ['hader'],
  paid: ['bilhana'],
  combo: ['ya_waly', 'ya_waly_1', 'ya_waly_2'],
  burn: ['ya_sater_ya_rab'],
  lost: ['maalesh'],
  win: ['madad_win'],
  perfect: ['madad_win'],
  finale: ['madad_win'],
  fail: ['maalesh'],
  zero: ['star_0'],
}
type Cue = keyof typeof cues
const rank: Record<Cue, number> = {
  start: 2,
  streak: 2,
  arrive: 1,
  paid: 1,
  combo: 2,
  lost: 3,
  burn: 3,
  win: 4,
  perfect: 4,
  finale: 4,
  fail: 4,
  zero: 4,
}
// Debug aid: name every source that starts, with its gain and start time, so a
// sound heard in a build can be identified in one run. It ships off, and the
// log is only built while it is on.
export function audioLogEnabled() {
  try {
    return localStorage.getItem('cart.audioLog') === '1' || new URLSearchParams(location.search).has('audiolog')
  } catch {
    return false
  }
}
let logPanel: HTMLElement | null = null
const logRows: string[] = []
export function audioLogStart(name: string, gain: number, at: number, channel: string) {
  logRows.push(`${at.toFixed(2)}s  ${name}  gain ${gain.toFixed(2)}  ${channel}`)
  if (logRows.length > 12) logRows.shift()
  if (!logPanel) {
    logPanel = document.createElement('div')
    logPanel.id = 'audioLog'
    document.body.append(logPanel)
  }
  logPanel.textContent = logRows.join('\n')
}
export function audioLogClear() {
  logRows.length = 0
  logPanel?.remove()
  logPanel = null
}

export class Director {
  until = -Infinity
  current: Cue | null = null
  last = new Map<Cue, number>()
  take = new Map<Cue, number>()
  choose(cue: Cue, now: number) {
    const gap =
      cue === 'streak' ? 22 : cue === 'arrive' ? 16 : cue === 'paid' ? 10 : cue === 'combo' ? 8 : 5
    if (rank[cue] < 4 && now - (this.last.get(cue) ?? -100) < gap) return
    if (this.current && rank[cue] < 4) {
      if (now < this.until && (rank[cue] < 3 || rank[cue] <= rank[this.current])) return
      if (now >= this.until && now - this.until < (rank[cue] >= 3 ? 0.45 : 2.4)) return
    }
    const n = this.take.get(cue) ?? 0
    return cues[cue][n % cues[cue].length]
  }
  record(cue: Cue, now: number, duration: number) {
    this.take.set(cue, (this.take.get(cue) ?? 0) + 1)
    this.current = cue
    this.until = now + duration
    this.last.set(cue, now)
  }
  reset() {
    this.until = -Infinity
    this.current = null
    this.last.clear()
  }
}
export type Settings = { voice: boolean; sfx: boolean; street?: boolean; music?: boolean; battery?:boolean; haptics?:boolean; cloud?:boolean }
type Source = { node: AudioBufferSourceNode; gain: GainNode }
const effects =
  'leaf slice crisp squeeze step0 step1 step2 brush sip swallow clink softbite bite pour boil cut scoop serve coin button trash wrong ready win lose unlock burnt fry_loop place combo_3 tick'.split(
    ' ',
  )
export class Mixer {
  ctx?: AudioContext
  buffers = new Map<string, AudioBuffer>()
  director = new Director()
  voice?: Source
  get audibleCue() {
    if (this.visitor !== null || !this.voice || !this.ctx) return null
    const remaining = this.director.until - this.ctx.currentTime
    return remaining > 0 && remaining <= this.voice.node.buffer!.duration ? this.director.current : null
  }
  private visitor: number | null = null
  private nextLine = new Map<string, number>()
  private district = Math.floor(Math.random() * streets.length)
  private panActive = false
  frying?: Source
  ambience?: Source
  inStreet = false
  generation = 0
  settings: Settings
  levels = {voice:1,street:1,music:1,sfx:1}
  private buses = new Map<keyof Mixer['levels'],GainNode>()
  volume(key:keyof Mixer['levels'],value:number){
    this.levels[key]=Math.max(0,Math.min(1,value))
    if(this.ctx)this.buses.get(key)?.gain.setTargetAtTime(this.levels[key],this.ctx.currentTime,.03)
  }
  constructor(settings: Settings) {
    this.settings = settings
  }
  unlock() {
    if (!window.AudioContext) return
    if (!this.ctx) {
      this.ctx = new AudioContext()
      for (const name of [
        'yalla',
        ...Object.keys(import.meta.glob('/public/audio/coach_*.m4a')).map(p=>p.split('/').pop()!.slice(0,-4)),
        'button',
        ...streets,
        'glass',
        'kettle',
        'breadSnap',
        'oil',
        ...Object.values(guests).flatMap((g) => Object.values(g).flat()),
        ...Object.values(cues).flat(),
        ...effects,
      ].filter((n, i, a) => a.indexOf(n) === i)) {
        fetch('/audio/' + name + '.m4a')
          .then((r) => r.arrayBuffer())
          .then((b) => this.ctx!.decodeAudioData(b))
          .then((b) => {
            this.buffers.set(name, b)
            if (name === 'fry_loop') this.sizzle(this.panActive)
            if (streets.includes(name)) this.sync()
          })
          .catch((e) => console.warn('Audio unavailable', name, e))
      }
    }
    if (this.ctx.state !== 'running') void this.ctx.resume()
    // iOS and Chromium both start the context suspended; the first gesture is
    // what unlocks it, so whatever should be playing starts from here.
    this.sync()
  }
  private source(name: string, volume: number, loop = false, delay = 0, offset = 0) {
    const buffer = this.buffers.get(name),
      c = this.ctx
    if (!buffer || !c) return
    const node = c.createBufferSource(),
      gain = c.createGain()
    gain.gain.value = volume
    node.buffer = buffer
    if (!loop && effects.includes(name) && !['win', 'lose', 'unlock', 'tick'].includes(name))
      node.playbackRate.value = 0.96 + Math.random() * 0.08
    node.loop = loop
    node.connect(gain)
    const channel = streets.includes(name)?'street':name.startsWith('bayati')?'music':effects.includes(name)||['glass','oil','breadSnap','kettle'].includes(name)?'sfx':'voice'
    let bus=this.buses.get(channel)
    if(!bus){
      bus=c.createGain()
      bus.gain.value=this.levels[channel]
      bus.connect(c.destination)
      this.buses.set(channel,bus)
    }
    gain.connect(bus)
    node.onended = () => {
      node.disconnect()
      gain.disconnect()
    }
    node.start(c.currentTime + delay, streets.includes(name) ? Math.random() * 12 : offset)
    if (audioLogEnabled()) audioLogStart(name, volume, c.currentTime + delay, channel)
    return { node, gain }
  }
  private fade(src?: Source) {
    if (!src || !this.ctx) return
    const t = this.ctx.currentTime,
      p = src.gain.gain
    p.cancelScheduledValues(t)
    p.setValueAtTime(p.value, t)
    p.linearRampToValueAtTime(0, t + 0.085)
    src.node.stop(t + 0.09)
  }
  // The menu is the street scene too, so a theme exists from the first frame
  // rather than only after the first shift starts.
  private theme = 1
  private track?: Source
  private trackStart = 0
  private offset = 0
  private loading?: AbortController
  finaleMusic() {
    if(!this.inStreet||!this.settings.music||!this.ctx)return
    const old=this.track
    this.loading?.abort()
    this.loading=undefined
    this.track=undefined
    this.theme=this.theme===1?2:1
    this.offset=0
    this.syncMusic()
    if(old){
      const now=this.ctx.currentTime
      old.gain.gain.cancelScheduledValues(now)
      old.gain.gain.setValueAtTime(old.gain.gain.value,now)
      old.gain.gain.linearRampToValueAtTime(0,now+1.1)
      old.node.stop(now+1.15)
    }
  }
  private syncMusic() {
    const ctx = this.ctx
    if (!ctx || !this.theme) return
    const name = 'bayati' + this.theme
    if (!this.inStreet || !this.settings.music) {
      this.loading?.abort()
      this.loading = undefined
      if (this.track) {
        this.offset = (ctx.currentTime - this.trackStart) % this.track.node.buffer!.duration
        this.fade(this.track)
        this.track = undefined
      }
      return
    }
    if (this.track || this.loading) return
    if (this.buffers.has(name)) {
      this.trackStart = ctx.currentTime - this.offset
      this.track = this.source(name, 0, true, 0, this.offset)
      this.duck()
      return
    }
    const request = new AbortController()
    this.loading = request
    fetch('/audio/' + name + '.m4a', { signal: request.signal })
      .then((r) => r.arrayBuffer())
      .then((bytes) => ctx.decodeAudioData(bytes))
      .then((buffer) => {
        if (request.signal.aborted) return
        this.loading = undefined
        this.buffers.set(name, buffer)
        this.syncMusic()
      })
      .catch((error) => {
        if (request.signal.aborted) return
        this.loading = undefined
        console.warn('Audio unavailable', name, error)
      })
  }
  private duck() {
    if (this.track && this.ctx)
      this.track.gain.gain.setTargetAtTime(
        this.voice ? 0.065 : 0.23,
        this.ctx.currentTime,
        this.voice ? 0.035 : 0.33,
      )
    if (this.frying && this.ctx)
      this.frying.gain.gain.setTargetAtTime(
        this.voice ? 0.065 : 0.22,
        this.ctx.currentTime,
        this.voice ? 0.025 : 0.19,
      )
    if (this.ambience && this.ctx)
      this.ambience.gain.gain.setTargetAtTime(
        this.voice ? 0.055 : 0.31,
        this.ctx.currentTime,
        this.voice ? 0.03 : 0.32,
      )
  }
  street(on: boolean) {
    this.inStreet = on
    this.syncMusic()
    if (on && this.settings.street !== false) {
      this.ambience ??= this.source(streets[this.district], 0.05, true)
    } else if (this.ambience) {
      this.fade(this.ambience)
      this.ambience = undefined
    }
    this.duck()
  }
  sync() {
    this.street(this.inStreet)
    if (!this.settings.voice) this.stopVoice()
    if (!this.settings.sfx) this.sizzle(false)
    this.duck()
  }
  sizzle(on: boolean) {
    this.panActive = on && this.settings.sfx
    if (this.panActive) {
      this.frying ??= this.source('fry_loop', this.voice ? 0.065 : 0.22, true)
    } else if (this.frying) {
      this.fade(this.frying)
      this.frying = undefined
    }
  }
  private lastStep = -Infinity
  private shoe = 0
  effect(name: string, volume = 0.47, delay = 0) {
    if (name === 'step') {
      if (!this.ctx || this.ctx.currentTime - this.lastStep < 0.405) return
      this.lastStep = this.ctx.currentTime
      this.shoe = (this.shoe + 1) % 3
      name += this.shoe
    }
    if (this.settings.sfx) this.source(name, volume * (this.voice ? 0.48 : 1), false, delay)
  }
  finishOrder(face: number) {
    if (this.visitor !== face || !this.ctx || !this.voice) return
    this.fade(this.voice)
    this.voice = undefined
    this.visitor = null
    this.director.until = this.ctx.currentTime
    this.duck()
  }
  customer(face: number, moment: Moment) {
    const pool = guests[face]?.[moment]
    if (!pool?.length || !this.ctx || !this.inStreet || !this.settings.voice || this.voice) return
    const now = this.ctx.currentTime
    if (now < this.director.until + 0.6) return
    const key = face + '-' + moment
    const i = this.nextLine.get(key) ?? Math.floor(Math.random() * pool.length)
    const name = pool[i]
    const buffer = this.buffers.get(name)
    if (!buffer) return
    this.nextLine.set(key, (i + 1) % pool.length)
    this.director.until = now + buffer.duration
    this.visitor = face
    this.playLine(this.source(name, 0.76)!)
    return buffer.duration
  }
  private lessonKey=''
  coach(key:string) {
    if(key===this.lessonKey)return
    if(this.lessonKey)this.stopVoice()
    const name='coach_'+key
    const clip=this.buffers.get(name)
    if(!clip||!this.ctx||!this.settings.voice)return
    this.stopVoice()
    this.lessonKey=key
    this.director.until=this.ctx.currentTime+clip.duration
    this.playLine(this.source(name,.86)!)
  }
  say(cue: Cue) {
    if (!this.ctx || !this.settings.voice) return
    if (this.visitor !== null && rank[cue] < 3) return
    const now = this.ctx.currentTime,
      name = this.director.choose(cue, now)
    if (!name) return
    const b = this.buffers.get(name)
    if (!b) return
    const delay = rank[cue] === 4 ? 0.5 : 0.11
    this.fade(this.voice)
    const src = this.source(name, 0.86, false, delay)!
    this.director.record(cue, now, b.duration + delay)
    this.visitor = null
    this.playLine(src)
  }
  private playLine(src: Source) {
    this.voice = src
    this.duck()
    src.node.addEventListener('ended', () => {
      if (this.voice === src) {
        this.visitor = null
        this.voice = undefined
        this.duck()
      }
    })
  }
  start() {
    this.street(false)
    this.buffers.delete('bayati' + this.theme)
    this.theme = this.theme === 1 ? 2 : 1
    this.offset = 0
    this.district = (this.district + 1) % streets.length
    this.street(true)
    this.stopVoice()
    const id = this.generation
    const run = (n: number) => {
      if (this.generation !== id || !this.settings.voice) return
      if (this.buffers.has('yalla')) this.say('start')
      else if (n > 0) setTimeout(() => run(n - 1), 60)
    }
    run(16)
  }
  stopVoice() {
    this.lessonKey=''
    this.visitor = null
    this.generation++
    this.fade(this.voice)
    this.voice = undefined
    this.director.reset()
    this.duck()
  }
  reset() {
    this.street(false)
    this.sizzle(false)
    this.stopVoice()
  }
}
