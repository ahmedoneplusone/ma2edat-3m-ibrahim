import { chromium } from 'playwright'
import assert from 'node:assert/strict'
const b = await chromium.launch({ executablePath: process.env.CHROMIUM })
try {
  const page = await b.newPage({ viewport: { width: 667, height: 375 }, isMobile: true, hasTouch: true })
  await page.goto(process.env.BASE_URL || 'http://localhost:3000')
  await page.evaluate(() => {
    window.started = []
    const orig = AudioBufferSourceNode.prototype.start
    AudioBufferSourceNode.prototype.start = function (t, offset, ...args) {
      if (this.buffer.duration > 100) window.started.push([this.buffer.duration, offset])
      return orig.call(this, t, offset, ...args)
    }
  })
  const tap = async (k) => {
    await page
      .locator('[data-act="' + k + '"]')
      .last()
      .tap({ timeout: 3000, force: true })
    await page.waitForTimeout(400)
  }
  const wait = async (n) => page.waitForFunction((n) => window.started.length >= n, n, { timeout: 8000 })
  await tap('play')
  if(await page.locator('[data-act="skipLesson"]').count()) await page.locator('[data-act="skipLesson"]').tap()
  await wait(1)
  await tap('pause')
  await tap('toggle:music')
  await tap('close')
  assert.equal(await page.evaluate(() => window.started.length), 1)
  await tap('pause')
  await tap('toggle:music')
  await tap('close')
  await wait(2)
  await tap('pause')
  await tap('retry')
  if (await page.locator('[data-act="leave:retry"]').isVisible()) await tap('leave:retry')
  await wait(3)
  const plays = await page.evaluate(() => window.started)
  console.log(plays)
  assert.ok(plays[1][1] > 0 && plays[0][0] !== plays[2][0])
} finally {
  await b.close()
}
