import { chromium } from 'playwright'
import assert from 'node:assert/strict'
const browser = await chromium.launch({ executablePath: process.env.CHROMIUM })
try {
  for (const [width, height, day] of [
    [568, 320, 22],
    [390, 844, 22],
    [1280, 590, 7],
    [844, 390, 1],
  ]) {
    const page = await browser.newPage({
      viewport: { width, height },
      reducedMotion: 'reduce',
      hasTouch: true,
    })
    await page.addInitScript(
      (day) =>
        localStorage.setItem(
          'ibrahim.cart.v1',
          JSON.stringify({ day, settings: { sfx: false, voice: false, street: false } }),
        ),
      day,
    )
    await page.goto(process.env.BASE_URL || 'http://localhost:3000')
    const tap = (k) =>
      page
        .locator('[data-act="' + k + '"]')
        .last()
        .tap({ force: true })
    await tap('play')
  if(await page.locator('[data-act="skipLesson"]').count()) await page.locator('[data-act="skipLesson"]').tap()
    await page.waitForTimeout(460)
    await tap('street')
    await page.waitForSelector('.playing:not(.strolling) .guest.atCart .ticket span')
    await page.waitForTimeout(350)
    const checks = await page.evaluate(() => {
      const inputs = [...document.querySelectorAll('.station,.sauce,.spot .plate')]
      const blocked = inputs
        .filter((el) => {
          const r = el.getBoundingClientRect()
          return !el.contains(document.elementFromPoint(r.x + r.width / 2, r.y + r.height / 2))
        })
        .map((el) => el.dataset.act)
      const table = document.querySelector('.playing .table')
      const centered = [...document.querySelectorAll('.guest.atCart canvas')].every(
        (el) => el.style.left === '28.5%',
      )
      return {
        blocked,
        centered,
        full: table.offsetWidth === table.parentElement.offsetWidth,
        count: inputs.length,
      }
    })
    console.log(width, height, day, checks)
    if (process.env.SHOTS) await page.screenshot({ path: process.env.SHOTS + '/cart-' + width + '.png' })
    assert.deepEqual(checks.blocked, [])
    assert.ok(checks.centered && checks.full && checks.count >= 7)
    await page.close()
  }
} finally {
  await browser.close()
}
