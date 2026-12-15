// Proves the built game runs with no internet: every request that is not the
// local static server is recorded and refused.
import { chromium } from 'playwright'
import { mkdir } from 'node:fs/promises'
const BASE = process.env.BASE_URL || 'http://localhost:3000'
const OUT = '/downloads/cart'
await mkdir(OUT, { recursive: true })
const browser = await chromium.launch()
const context = await browser.newContext({ viewport: { width: 844, height: 390 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true })
const external = []
await context.route('**/*', (route) => {
  const url = new URL(route.request().url())
  if (url.hostname === 'localhost' || url.hostname === '127.0.0.1') return route.continue()
  external.push(route.request().url())
  return route.abort()
})
const page = await context.newPage()
const errors = []
page.on('pageerror', (e) => errors.push(String(e)))
await page.addInitScript(() => {
  // seed once, so a reload proves the save survives instead of being rewritten
  if (!localStorage.getItem('ibrahim.cart.v1')) localStorage.setItem('ibrahim.cart.v1', JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',timers:{},receipts:[],day:1,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{music:false,voice:false,sfx:false,street:false}}))
  for (let d = 1; d <= 56; d++) if (!localStorage.getItem('cart.lesson.' + d)) localStorage.setItem('cart.lesson.' + d, 'done')
  let cbs = [], now = performance.now()
  window.requestAnimationFrame = (f) => cbs.push(f)
  window.advance = (n) => { for (let i = 0; i < Math.ceil(n * 10); i++) { now += 100; const f = cbs; cbs = []; for (const x of f) x(now) } }
})
await page.goto(BASE, { waitUntil: 'networkidle' })
await page.evaluate(() => window.advance(1))
await page.waitForTimeout(400)
await page.screenshot({ path: OUT + '/80_offline_home.png' })
const tap = async (k) => { await page.locator(`[data-act="${k}"]:visible`).first().tap({ force: true, timeout: 5000 }); await page.waitForTimeout(60) }
await tap('play')
// walk the first guest to the cart
for (let i = 0; i < 30; i++) {
  await page.evaluate(() => window.advance(0.5))
  const ready = await page.evaluate(() => [...document.querySelectorAll('.guest')].some((e) => e.dataset.ticket))
  if (ready) break
}
await tap('use:bread')
await tap('use:foul')
await tap('plate:0')
await tap('serve:0')
await page.waitForTimeout(400)
await page.screenshot({ path: OUT + '/81_offline_playing.png' })
const served = await page.evaluate(() => document.querySelector('#count')?.textContent)
// run the shift out so coins are credited and written to the save
for (let i = 0; i < 120; i++) {
  await page.evaluate(() => window.advance(2))
  if (await page.evaluate(() => !!document.querySelector('.result'))) break
}
await page.waitForTimeout(300)
await page.screenshot({ path: OUT + '/82_offline_result.png' })
const cash = await page.evaluate(() => JSON.parse(localStorage.getItem('ibrahim.cart.v1')).cash)
await page.reload({ waitUntil: 'networkidle' })
await page.waitForTimeout(400)
const afterReload = await page.evaluate(() => {
  const s = JSON.parse(localStorage.getItem('ibrahim.cart.v1'))
  return { day: s.day, cash: s.cash }
})
console.log('served:', served, 'cash after serve:', cash, 'after reload:', JSON.stringify(afterReload))
console.log('external requests attempted:', external.length, external.slice(0, 5))
console.log('page errors:', errors.length, errors.slice(0, 3))
await browser.close()
if (external.length || errors.length) process.exit(1)
