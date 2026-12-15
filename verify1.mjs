import { chromium } from 'playwright'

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
        act: e.dataset ? e.dataset.act : '',
        x: +r.x.toFixed(1), y: +r.y.toFixed(1), w: +r.width.toFixed(1), h: +r.height.toFixed(1),
        sh: e.scrollHeight, ch: e.clientHeight,
        text: (e.textContent || '').trim().slice(0, 34),
      }
    })
  }, sel)
const tap = async (act) => {
  await page.locator(`[data-act="${act}"]`).last().tap({ force: true })
  await page.waitForTimeout(300)
}
const shot = async (name, clip) => {
  await page.waitForTimeout(150)
  await page.screenshot({ path: `/downloads/${name}.png`, clip })
}

// ---------- brief card
await tap('play')
out.brief = await rects('.sheet.brief')
out.briefText = await page.evaluate(() => document.querySelector('.sheet.brief')?.innerText)
await shot('AUD2_brief')
await tap('close')

// ---------- settings (not paused): row heights, switch state
await tap('settings')
out.settingsRow = await rects('.prefs .row button')
out.optionsRows = await rects('.options button')
out.switchState = await page.evaluate(() => {
  const read = (i) => {
    const s = document.querySelectorAll('.options .switch')[i]
    const cs = getComputedStyle(s)
    const knob = getComputedStyle(s, ':before')
    return { cls: s.className.trim(), bg: cs.backgroundColor, knob: knob.marginLeft, act: s.closest('button').dataset.act }
  }
  return { voice: read(0), battery: read(4) }
})
await shot('AUD2_settings')
await tap('close')

// ---------- journal
await tap('journal')
out.journalSheet = await rects('.sheet.book')
out.portraits = await rects('.portraits')
out.portraitRows = (await rects('.portraits button')).slice(0, 3)
out.journalHeadText = await page.evaluate(() => document.querySelector('.journalHead')?.innerText)
await shot('AUD2_journal')
// scrolled to the end
await page.evaluate(() => { const p = document.querySelector('.portraits'); p.scrollTop = p.scrollHeight })
await shot('AUD2_journal_scrolled')
await tap('close')

// ---------- zoom pins
await tap('levels')
await tap('page:1')
out.backRoute = await rects('.backRoute')
out.pinParts = await page.evaluate(() => {
  const r = (e) => { const b = e.getBoundingClientRect(); return { x: +b.x.toFixed(1), y: +b.y.toFixed(1), w: +b.width.toFixed(1), h: +b.height.toFixed(1) } }
  const locked = [...document.querySelectorAll('.dayPin.locked')]
  const first = locked[0]
  const pin = r(first)
  return {
    pin,
    b: r(first.querySelector('b')),
    stars: r(first.querySelector('.stars')),
    lock: first.querySelector('.pinLock') ? r(first.querySelector('.pinLock')) : null,
    lockText: first.querySelector('b').textContent,
    starsInside: r(first.querySelector('.stars')).y + r(first.querySelector('.stars')).h <= pin.y + pin.h + 0.6,
  }
})
await shot('AUD2_zoom')
await tap('close')

// ---------- decorate
await tap('decorate')
out.choices = (await rects('.choices button')).map((c) => ({ act: c.act, w: c.w, h: c.h, text: c.text }))
await shot('AUD2_decorate')
await tap('close')

// ---------- play: sauce label, patience zones, then pause menu
await tap('play')
await tap('begin')
await page.waitForTimeout(1400)
out.sauceLabel = await rects('.sauce b')
out.stationTags = (await rects('.station .tag')).slice(0, 3)
out.waitCells = await page.evaluate(() => {
  const bars = [...document.querySelectorAll('.wait')]
  return bars.map((w) => {
    const r = w.getBoundingClientRect()
    const cells = [...w.querySelectorAll('i')].map((i) => {
      const b = i.getBoundingClientRect()
      return { w: +b.width.toFixed(1), h: +b.height.toFixed(1), bg: getComputedStyle(i).backgroundImage.slice(0, 40) }
    })
    return { x: +r.x.toFixed(1), y: +r.y.toFixed(1), w: +r.width.toFixed(1), h: +r.height.toFixed(1), cells }
  })
})
await shot('AUD2_play')
await tap('pause')
out.pauseRow = await rects('.pauseRow button')
out.pauseSheet = await rects('.sheet.prefs')
await shot('AUD2_pause')

console.log(JSON.stringify(out, null, 1))
await browser.close()
