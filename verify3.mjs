import { chromium } from 'playwright'

const browser = await chromium.launch()

const mk = async () => {
  const page = await browser.newPage({
    viewport: { width: 844, height: 390 },
    deviceScaleFactor: 2,
    hasTouch: true,
    isMobile: true,
  })
  page.on('pageerror', (e) => console.log('PAGEERROR', String(e)))
  return page
}
const base = {
  counts: {}, week: 0, weeklyCount: 0, prizes: 0, expanded: false, finish: 0,
  cash: 0, ready: 0, rushBest: 0, best: 0,
  seen: Array(14).fill(0), daily: '', adDay: '', adCount: 0, timers: {}, receipts: [],
  day: 1, stars: Array(56).fill(0),
  perks: { fries: 0, tea: 0, foul: 0, egg: 0, falafel: 0, greens: 0 },
  levels: { voice: 1, music: 1, sfx: 1, street: 1 },
  settings: { battery: false, haptics: true, cloud: false, music: false, voice: false, sfx: false, street: false },
}

// ---------- 1. results screen with confetti
{
  const page = await mk()
  await page.goto('http://localhost:3000/')
  await page.evaluate((s) => { localStorage.setItem('ibrahim.cart.v1', JSON.stringify(s)); localStorage.setItem('cart.lesson.1','done') }, base)
  await page.reload()
  await page.waitForTimeout(600)
  const tap = async (key) => {
    const t = page.locator(`[data-act="${key}"]`).last()
    if (key.startsWith('serve:')) await t.waitFor({ state: 'visible', timeout: 8000 })
    await t.tap({ force: true, timeout: 5000 })
    await page.waitForTimeout(120)
  }
  await tap('play')
  await tap('begin')
  if (await page.locator('[data-act="skipLesson"]').count()) await tap('skipLesson')
  await tap('use:bread')
  await tap('use:foul')
  await tap('plate:0')
  await tap('serve:0')
  await tap('use:fries')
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
  await page.locator('.result').waitFor({ timeout: 6000 })
  await page.waitForTimeout(500)
  const dom = await page.evaluate(() => {
    const bits = [...document.querySelectorAll('.confetti')]
    const sheet = document.querySelector('.sheet.result')
    const s = sheet.getBoundingClientRect()
    return {
      confetti: bits.length,
      parent: bits[0] ? bits[0].parentElement.id : null,
      sheet: { x: +s.x.toFixed(1), y: +s.y.toFixed(1), w: +s.width.toFixed(1), h: +s.height.toFixed(1) },
      overlayZ: getComputedStyle(document.querySelector('#overlay')).zIndex,
      viewZ: getComputedStyle(document.querySelector('#view')).zIndex,
    }
  })
  console.log('RESULTS', JSON.stringify(dom))
  await page.screenshot({ path: '/downloads/AUD2_results.png' })
  await page.waitForTimeout(400)
  await page.screenshot({ path: '/downloads/AUD2_results2.png' })
  await page.close()
}

// ---------- 2. patience meter in all three zones
{
  const page = await mk()
  await page.goto('http://localhost:3000/')
  await page.evaluate(
    (s) => { localStorage.setItem('ibrahim.cart.v1', JSON.stringify({ ...s, day: 12, cash: 420, expanded: true })); localStorage.setItem('cart.lesson.12','done') },
    base,
  )
  await page.reload()
  await page.waitForTimeout(600)
  await page.locator('[data-act="play"]').last().tap({ force: true })
  await page.waitForTimeout(500)
  await page.locator('[data-act="begin"]').last().tap({ force: true })
  await page.waitForTimeout(1200)
  if (await page.locator('[data-act="skipLesson"]').count())
    await page.locator('[data-act="skipLesson"]').last().tap({ force: true })
  const read = () =>
    page.evaluate(() => {
      const scale = (el) => {
        const m = /scaleX\(([\d.]+)\)/.exec(el.style.transform || '')
        return m ? parseFloat(m[1]) : 1
      }
      return [...document.querySelectorAll('.wait')].map((w) => {
        const cells = [...w.querySelectorAll('i')]
        if (cells.length < 3) return null
        const [r, o, g] = cells.map(scale)
        const f = g < 1 ? 0.5 + 0.5 * g : o < 1 ? 0.25 + 0.25 * o : 0.25 * r
        return { f: +f.toFixed(2), r, o, g }
      })
    })
  let best = null
  for (let i = 0; i < 120; i++) {
    const bars = await read()
    const live = bars.filter(Boolean)
    if (live.length >= 3) {
      const zones = live.slice(0, 3).map((b) => (b.f > 0.5 ? 'green' : b.f > 0.25 ? 'amber' : 'red'))
      if (new Set(zones).size === 3) {
        best = { zones, bars: live.slice(0, 3) }
        await page.waitForTimeout(150)
        await page.screenshot({ path: '/downloads/AUD2_zones.png' })
        break
      }
    }
    await page.waitForTimeout(400)
  }
  console.log('ZONES', JSON.stringify(best))
  if (!best) await page.screenshot({ path: '/downloads/AUD2_zones_fallback.png' })
  await page.close()
}

// ---------- 3. district zoom with pins settled
{
  const page = await mk()
  await page.goto('http://localhost:3000/')
  await page.evaluate(
    (s) => { localStorage.setItem('ibrahim.cart.v1', JSON.stringify({ ...s, day: 12, stars: Array(56).fill(0).map((_, i) => (i < 11 ? 3 : 0)) })); localStorage.setItem('cart.lesson.12','done') },
    base,
  )
  await page.reload()
  await page.waitForTimeout(600)
  await page.locator('[data-act="levels"]').last().tap({ force: true })
  await page.waitForTimeout(1200)
  await page.locator('[data-act="page:1"]').last().tap({ force: true })
  await page.waitForTimeout(2200)
  const info = await page.evaluate(() => {
    const r = (e) => { const b = e.getBoundingClientRect(); return { x: +b.x.toFixed(1), y: +b.y.toFixed(1), w: +b.width.toFixed(1), h: +b.height.toFixed(1) } }
    return [...document.querySelectorAll('.dayPin')].map((p) => ({
      act: p.dataset.act, cls: p.className, box: r(p),
      b: p.querySelector('b') ? r(p.querySelector('b')) : null,
      stars: p.querySelector('.stars') ? r(p.querySelector('.stars')) : null,
      lock: p.querySelector('.pinLock') ? r(p.querySelector('.pinLock')) : null,
    }))
  })
  console.log('PINS', JSON.stringify(info))
  await page.screenshot({ path: '/downloads/AUD2_zoom.png' })
  await page.close()
}

await browser.close()
