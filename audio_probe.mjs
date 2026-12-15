import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:1,hasTouch:true,isMobile:true})
await page.addInitScript(() => {
  window.__lines = []
  window.__ctxs = []
  const files = new WeakMap()
  const origRead = Response.prototype.arrayBuffer
  Response.prototype.arrayBuffer = async function () {
    const data = await origRead.call(this)
    try { files.set(data, this.url.split('/').pop()) } catch {}
    return data
  }
  const decode = AudioContext.prototype.decodeAudioData
  AudioContext.prototype.decodeAudioData = async function (data, ...rest) {
    const name = files.get(data)
    const buf = await decode.call(this, data, ...rest)
    files.set(buf, name)
    return buf
  }
  const OrigCtx = window.AudioContext
  window.AudioContext = class extends OrigCtx {
    constructor(...a) { super(...a); window.__ctxs.push(this) }
  }
  const start = AudioBufferSourceNode.prototype.start
  AudioBufferSourceNode.prototype.start = function (...args) {
    const g = this.context.createGain ? null : null
    window.__lines.push({ name: files.get(this.buffer) || '?', loop: this.loop, at: +this.context.currentTime.toFixed(2), node: this })
    return start.apply(this, args)
  }
  const connect = AudioNode.prototype.connect
  AudioNode.prototype.connect = function (dest, ...rest) {
    if (this instanceof AudioBufferSourceNode) this.__dest = dest
    return connect.call(this, dest, ...rest)
  }
})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>localStorage.setItem('ibrahim.cart.v1', JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:true,voice:true,sfx:true,street:true}})))
await page.reload(); await page.waitForTimeout(2500)
const read = () => page.evaluate(() => {
  const ctx = window.__ctxs[0]
  const music = window.__lines.filter(l => (l.name||'').startsWith('bayati'))
  const last = music[music.length-1]
  return {
    ctx: ctx ? ctx.state : 'none',
    t: ctx ? +ctx.currentTime.toFixed(2) : null,
    musicNodes: music.length,
    lastMusic: last ? {name:last.name, loop:last.loop, at:last.at} : null,
    gain: last && last.node.__dest && last.node.__dest.gain ? +last.node.__dest.gain.value.toFixed(3) : null,
    allNames: window.__lines.map(l=>l.name).slice(-6),
  }
})
console.log('BEFORE-TAP', JSON.stringify(await read()))
await page.waitForTimeout(1200)
console.log('BEFORE-TAP-2', JSON.stringify(await read()))
// first touch on a neutral spot
await page.mouse.click(430, 200)
await page.waitForTimeout(2500)
console.log('AFTER-TAP', JSON.stringify(await read()))
await page.waitForTimeout(1500)
console.log('AFTER-TAP-2', JSON.stringify(await read()))
await browser.close()
