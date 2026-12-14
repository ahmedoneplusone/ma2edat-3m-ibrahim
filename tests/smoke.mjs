import { chromium, webkit } from 'playwright'
import assert from 'node:assert/strict'
import { mkdir } from 'node:fs/promises'
const engine = process.env.ENGINE === 'webkit' ? webkit : chromium
const browser = await engine.launch({
  executablePath: engine === chromium ? process.env.CHROMIUM : undefined,
})
const page = await browser.newPage({
  viewport: { width: 844, height: 390 },
  deviceScaleFactor: 2,
  hasTouch: true,
  isMobile: true,
})
const issues = []
page.on('pageerror', (e) => issues.push(String(e)))
page.on('console', (m) => {
  if (m.type() === 'error' || m.text().includes('Audio unavailable')) issues.push(m.text())
})
page.on('response', (r) => {
  if (r.status() >= 400) issues.push(r.url())
})
await page.addInitScript(() => {
  window.lines = []
  const files = new WeakMap()
  const originalRead = Response.prototype.arrayBuffer
  Response.prototype.arrayBuffer = async function () {
    const data = await originalRead.call(this)
    files.set(data, this.url.split('/').pop())
    return data
  }
  const decode = AudioContext.prototype.decodeAudioData
  AudioContext.prototype.decodeAudioData = async function (data, ...args) {
    const name = files.get(data)
    const decoded = await decode.call(this, data, ...args)
    files.set(decoded, name)
    return decoded
  }
  const connect = AudioNode.prototype.connect
  AudioNode.prototype.connect = function (...args) {
    if (this instanceof AudioBufferSourceNode && files.get(this.buffer) === 'fry_loop.m4a')
      window.pan = args[0].gain
    return connect.apply(this, args)
  }
  const original = AudioBufferSourceNode.prototype.start
  AudioBufferSourceNode.prototype.start = function (...args) {
    window.lines.push([this.buffer.duration, this.loop, files.get(this.buffer)])
    return original.apply(this, args)
  }
})
const target = (key) => page.locator('[data-act="' + key + '"]')
async function tap(key) {
  if (key.startsWith('serve:')) await target(key).last().waitFor({state:'visible', timeout:8000})
  await target(key).last().tap({ force: key !== 'skipLesson', timeout: 5000 })
  await page.waitForTimeout(120)
}
async function snap(name) {
  await page.waitForTimeout(850)
  if (process.env.SHOTS) await page.screenshot({ path: process.env.SHOTS + '/' + name + '.png' })
}
try {
  if (process.env.SHOTS) await mkdir(process.env.SHOTS, { recursive: true })
  await page.goto(process.env.BASE_URL || 'http://localhost:3000')
  await snap('Home')
  await tap('play')
  if(await target('skipLesson').count())await tap('skipLesson')
  await snap('Cart')
  await tap('use:bread')
  await tap('use:foul')
  await snap('Foul')
  await tap('plate:0')
  await tap('serve:0')
  await tap('use:fries')
  await tap('pause')
  await page.waitForTimeout(550)
  const t = await page.locator('#time').textContent()
  await page.waitForTimeout(1050)
  assert.equal(await page.locator('#time').textContent(), t)
  await tap('close')
  await page.locator('[data-state=ready]').waitFor({ timeout: 15000 })
  await tap('use:fries')
  await tap('serve:1')
  await tap('use:bread')
  await tap('use:foul')
  await tap('plate:0')
  await tap('serve:0')
  await tap('use:fries')
  await tap('serve:1')
  await page.waitForTimeout(1650)
  await tap('use:bread')
  await tap('use:foul')
  await tap('plate:0')
  await tap('serve:0')
  await page.locator('.result').waitFor({ timeout: 4000 })
  await snap('Result')
  const data = await page.evaluate(() => JSON.parse(localStorage.getItem('ibrahim.cart.v1')))
  assert.equal(data.day, 2)
  assert.equal(data.stars[0], 3)
  const sounds = await page.evaluate(() => window.lines)
  console.log('Audio sources (seconds, loop)', JSON.stringify(sounds))
  assert.ok(
    !sounds.some(([, , n]) => n === 'cairo.m4a'),
    'no background music',
  )
  assert.ok(
    sounds.some(([d, l, n]) => !l && n === 'madad_win.m4a' && d > 3.4 && d < 4.1),
    'perfect celebration',
  )
  await tap('home')
  await tap('shop')
  await page.waitForTimeout(450)
  await tap('buy:fries')
  await page.reload()
  assert.equal(
    await page.evaluate(() => JSON.parse(localStorage.getItem('ibrahim.cart.v1')).perks.fries),
    1,
  )
  await page.setViewportSize({ width: 390, height: 844 })
  await page.waitForTimeout(500)
  await tap('play')
  if(await target('skipLesson').count())await tap('skipLesson')
  await page.waitForFunction(() => document.querySelector('#call')?.textContent, null, { timeout: 4000 })
  await tap('use:fries')
  await page.waitForFunction(() => window.pan?.value < 0.1, null, { timeout: 2000 })
  await page.waitForFunction(() => window.pan?.value > 0.19, null, { timeout: 3000 })
  await tap('use:tea')
  await page.locator('.tea[data-mode=full]').waitFor({ timeout: 10000 })
  assert.equal(await page.locator('.tea .stock .filled').count(), 2)
  assert.equal(await target('guest:0').evaluate((el) => el.classList.contains('teaReady')), true)
  await tap('guest:0')
  assert.equal(await page.locator('.recipe').count(), 0)
  assert.equal(await page.locator('#count').textContent(), '1/5')
  assert.equal(await page.locator('.tea .stock .filled').count(), 1)
  console.log('Passed first shift, pause/resume, shop, save, portrait, tea service.')
  assert.deepEqual(issues, [])
} finally {
  if (issues.length) console.log(issues.slice(0, 3))
  await browser.close()
}
