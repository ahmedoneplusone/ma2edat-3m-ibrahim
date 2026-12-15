import { chromium } from 'playwright'
import { mkdir } from 'node:fs/promises'

const OUT = process.env.OUT || '/tmp/base'
await mkdir(OUT, { recursive: true })
const browser = await chromium.launch()
const page = await browser.newPage({
  viewport: { width: 844, height: 390 },
  deviceScaleFactor: 2,
  hasTouch: true,
  isMobile: true,
})
const save = {
  counts: {}, week: 0, weeklyCount: 0, prizes: 0, expanded: true, finish: 0,
  cash: 420, ready: 0, rushBest: 0, best: 0,
  seen: Array(14).fill(0), daily: '', adDay: '', adCount: 0, timers: {}, receipts: [],
  day: 12, stars: Array(56).fill(0).map((_, i) => (i < 11 ? 3 : 0)),
  perks: { fries: 0, tea: 0, foul: 0, egg: 0, falafel: 0, greens: 0 },
  levels: { voice: 1, music: 1, sfx: 1, street: 1 },
  settings: { battery: false, haptics: true, cloud: false, music: true, voice: true, sfx: true, street: true },
}
await page.goto('http://localhost:3000/')
await page.evaluate((s) => localStorage.setItem('ibrahim.cart.v1', JSON.stringify(s)), save)
await page.reload()
await page.waitForTimeout(600)

const out = {}
const rects = (sel) =>
  page.evaluate((sel) => {
    const list = [...document.querySelectorAll(sel)]
    return list.map((e) => {
      const r = e.getBoundingClientRect()
      return {
        cls: e.className && String(e.className).slice(0, 40),
        act: e.dataset ? e.dataset.act : '',
        x: +r.x.toFixed(1), y: +r.y.toFixed(1), w: +r.width.toFixed(1), h: +r.height.toFixed(1),
        sh: e.scrollHeight, ch: e.clientHeight,
        text: (e.textContent || '').trim().slice(0, 28),
      }
    })
  }, sel)
const tap = async (act) => {
  await page.locator(`[data-act="${act}"]`).last().tap({ force: true })
  await page.waitForTimeout(320)
}
const shot = async (name) => {
  await page.waitForTimeout(120)
  await page.screenshot({ path: `${OUT}/${name}.png` })
}

// ---- settings + switch state proof
await tap('settings')
out.settingsSheet = await rects('.sheet.prefs')
out.settingRows = await rects('.options button')
out.switches = await rects('.switch')
out.settingsRowButtons = await rects('.prefs .row button')
out.switchOn = await page.evaluate(() => {
  const s = document.querySelector('.options .switch')
  const cs = getComputedStyle(s)
  const knob = getComputedStyle(s, ':before')
  return { cls: s.className, bg: cs.backgroundColor, knobMarginLeft: knob.marginLeft }
})
await page.screenshot({ path: `${OUT}/sw_on.png`, clip: await page.evaluate(() => {
  const r = document.querySelector('.options button').getBoundingClientRect()
  return { x: r.x - 4, y: r.y - 4, width: r.width + 8, height: r.height + 8 }
}) })
await tap('toggle:music')
out.switchOff = await page.evaluate(() => {
  const s = document.querySelector('.options .switch')
  const cs = getComputedStyle(s)
  const knob = getComputedStyle(s, ':before')
  return { cls: s.className, bg: cs.backgroundColor, knobMarginLeft: knob.marginLeft }
})
await page.screenshot({ path: `${OUT}/sw_off.png`, clip: await page.evaluate(() => {
  const r = document.querySelector('.options button').getBoundingClientRect()
  return { x: r.x - 4, y: r.y - 4, width: r.width + 8, height: r.height + 8 }
}) })
await tap('toggle:music')
await tap('close')

// ---- journal
await tap('journal')
out.journalSheet = await rects('.sheet.book')
out.portraits = await rects('.portraits')
out.portraitRows = await rects('.portraits button')
out.journalHead = await rects('.journalHead')
await shot('journal')
await tap('close')

// ---- journey + zoom pins
await tap('levels')
out.backRoute = await rects('.backRoute')
await tap('page:1')
out.dayPins = (await rects('.dayPin')).slice(0, 4)
out.pinParts = await page.evaluate(() => {
  const pin = document.querySelectorAll('.dayPin')[0]
  const r = (e) => { const b = e.getBoundingClientRect(); return { x: +b.x.toFixed(1), y: +b.y.toFixed(1), w: +b.width.toFixed(1), h: +b.height.toFixed(1) } }
  const locked = [...document.querySelectorAll('.dayPin.locked')]
  const first = locked[0] || pin
  return {
    first: r(first),
    b: first.querySelector('b') ? r(first.querySelector('b')) : null,
    stars: first.querySelector('.stars') ? r(first.querySelector('.stars')) : null,
    lock: first.querySelector('.lock') ? r(first.querySelector('.lock')) : null,
    lockedCount: locked.length,
  }
})
await shot('zoom')
await tap('close')

// ---- decorate
await tap('decorate')
out.choices = await rects('.choices button')
await shot('decorate')
await tap('close')

// ---- play screen: sauces + station tags
await tap('play')
await page.waitForTimeout(900)
out.sauces = await rects('.sauces')
out.sauceBtn = await rects('.sauce')
out.sauceLabels = await rects('.sauce b')
out.stationTags = (await rects('.station .tag')).slice(0, 3)
out.waitBar = await rects('.wait')
out.waitCells = await rects('.wait i')
await shot('play')

console.log(JSON.stringify(out, null, 1))
await browser.close()
