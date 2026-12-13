import { chromium, webkit } from 'playwright'
import assert from 'node:assert/strict'
const engine = process.env.ENGINE === 'webkit' ? webkit : chromium
const browser = await engine.launch({
  executablePath: engine === chromium ? process.env.CHROMIUM : undefined,
})
const page = await browser.newPage({
  viewport: engine === chromium ? { width: 740, height: 360 } : { width: 390, height: 844 },
  hasTouch: true,
  isMobile: true,
})
const issues = []
page.on('pageerror', (e) => issues.push(String(e)))
await page.addInitScript(() => {
  let multiplier = 1,
    last = 0,
    elapsed = 0
  window.fast = (n) => (multiplier = n)
  const frame = window.requestAnimationFrame.bind(window)
  window.requestAnimationFrame = (fn) =>
    frame((t) => {
      elapsed += (t - last) * multiplier
      last = t
      fn(elapsed)
    })
  Math.random = () => 0.01
})
const tap = (key) =>
  page
    .locator('[data-act="' + key + '"]')
    .last()
    .tap({ force: true })
const wait = (n) => page.waitForTimeout(n)
try {
  await page.goto(process.env.BASE_URL || 'http://localhost:3000')
  await page.evaluate(() =>
    localStorage.setItem(
      'ibrahim.cart.v1',
      JSON.stringify({ day: 22, settings: { music: false, sfx: false, street: false, voice: false } }),
    ),
  )
  await page.reload()
  await tap('play')
  await wait(400)
  await tap('street')
  await wait(140)
  assert.equal(await page.locator('.walker').count(), 3)
  assert.equal(await page.locator('.guest[data-from=right]').count(), 2)
  assert.equal(await page.locator('.guest[data-from=left]').count(), 1)
  assert.ok(await page.locator('canvas.profile').count() >= 1)
  assert.equal(await page.locator('.quarter').count(), 3)
  assert.equal(await page.locator('.guest:enabled').count(), 0)
  assert.equal(await page.locator('.ticket span').count(), 0)
  const bubble = page.locator('.bubble').first()
  assert.ok(await bubble.evaluate((el) => +getComputedStyle(el).opacity < 0.1))
  await page.waitForSelector('.guest:first-child:enabled')
  await wait(290)
  assert.ok(await page.locator('.speakingMouth').first().evaluate(el =>
    el.querySelector('i').getAnimations().some(a=>a.animationName==='syllables')))
  assert.ok(await bubble.evaluate((el) => +getComputedStyle(el).opacity > 0.95))
  for (const key of ['use:bread', 'use:foul', 'use:lettuce', 'use:tomato', 'serve:0']) {
    await tap(key)
    await wait(63)
  }
  await page.locator('.delighted .sample').waitFor({ state: 'attached', timeout: 2000 })
  assert.equal(await page.locator('.delighted .sandwich').count(), 1)
  await wait(390)
  assert.equal(await page.locator('.delighted .mood').count(), 1)
  if (process.env.SHOT) await page.screenshot({ path: process.env.SHOT })
  await page.locator('.delighted').waitFor({ state: 'detached', timeout: 7000 })
  await page.evaluate(() => window.fast(12))
  await page.locator('.disappointed .mood').first().waitFor({ state: 'attached', timeout: 30000 })
  assert.deepEqual(issues, [])
  console.log('Walk, ticket reveal, bite, happy exit and lost-customer reaction passed')
} finally {
  await browser.close()
}
