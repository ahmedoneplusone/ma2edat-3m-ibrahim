import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:1,hasTouch:true,isMobile:true})
await page.addInitScript(() => {
  window.__log = []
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
  const start = AudioBufferSourceNode.prototype.start
  AudioBufferSourceNode.prototype.start = function (...args) {
    const ctx = this.context
    window.__log.push({ name: files.get(this.buffer) || '?', loop: this.loop, t: +ctx.currentTime.toFixed(2) })
    return start.apply(this, args)
  }
  const connect = AudioNode.prototype.connect
  AudioNode.prototype.connect = function (dest, ...rest) {
    if (this instanceof AudioBufferSourceNode) { try { this.__g = dest.gain ? +dest.gain.value.toFixed(3) : null } catch {} }
    return connect.call(this, dest, ...rest)
  }
})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:true,voice:true,sfx:true,street:true}}));localStorage.setItem('cart.lesson.12','done')})
await page.reload(); await page.waitForTimeout(1500)
console.log('MENU', JSON.stringify((await page.evaluate(()=>window.__log)).map(l=>l.name)))
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(500)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(1200)
await page.evaluate(()=>{window.__log=[]})
// a normal shift: tap a station, a plate, serve, then sit idle for 12s
const tap = async (k) => { const t=page.locator(`[data-act="${k}"]`).last(); if(await t.count()){ await t.tap({force:true, timeout:4000}).catch(()=>{}); await page.waitForTimeout(300) } }
await tap('use:bread'); await tap('use:foul'); await tap('plate:0'); await tap('serve:0')
await page.waitForTimeout(12000)
const log = await page.evaluate(()=>window.__log)
const counts = {}
for (const l of log) counts[l.name] = (counts[l.name]||0)+1
console.log('SHIFT-SOUNDS', JSON.stringify(counts))
console.log('FIRST-20', JSON.stringify(log.slice(0,20)))
await browser.close()
