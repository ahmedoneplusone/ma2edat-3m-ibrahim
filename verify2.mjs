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
  perks: { fries: 1, tea: 0, foul: 2, egg: 0, falafel: 0, greens: 0 },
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
        cls: String(e.className || '').slice(0, 30),
        x: +r.x.toFixed(1), y: +r.y.toFixed(1), w: +r.width.toFixed(1), h: +r.height.toFixed(1),
        text: (e.textContent || '').trim().slice(0, 26),
      }
    })
  }, sel)
const tap = async (act) => {
  await page.locator(`[data-act="${act}"]`).last().tap({ force: true })
  await page.waitForTimeout(900)
}
const shot = async (name) => {
  await page.waitForTimeout(200)
  await page.screenshot({ path: `/downloads/${name}.png` })
}

// store
await tap('shop')
out.storeSheet = await rects('.sheet.store')
out.storeExit = await rects('.store .exit')
out.funds = await rects('.store .funds')
out.bal = await rects('.store .bal')
out.buys = await rects('.store .funds button')
out.segButtons = await rects('.store .seg button')
out.seg = await rects('.store .seg')
out.cards = await rects('.store .cards > .card')
await shot('AUD2_store')

// coin sheet
await tap('packs')
out.packsSheet = await rects('.sheet.support')
out.packsChildren = await page.evaluate(() => {
  const s = document.querySelector('.sheet.support')
  return [...s.children].map((e) => ({
    tag: e.tagName, cls: String(e.className || '').slice(0, 24),
    text: (e.textContent || '').trim().slice(0, 60),
    h: +e.getBoundingClientRect().height.toFixed(1),
  }))
})
out.packsButtons = await rects('.sheet.support .row button')
out.tipLine = await page.evaluate(() => {
  const t = document.querySelector('.tipLine')
  if (!t) return null
  const r = t.getBoundingClientRect()
  const cs = getComputedStyle(t)
  return { text: t.textContent, w: +r.width.toFixed(1), h: +r.height.toFixed(1), font: cs.fontSize, weight: cs.fontWeight }
})
await shot('AUD2_packs')
await tap('close')
await tap('close')

// settings row with the extra (ios-only) button
await tap('settings')
out.settingsRowIos = await rects('.prefs .row button')
await shot('AUD2_settings_ios')
await tap('close')

console.log(JSON.stringify(out, null, 1))
await browser.close()
