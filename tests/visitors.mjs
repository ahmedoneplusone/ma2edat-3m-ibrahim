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
  if(await page.locator('[data-act="skipLesson"]').count()) await page.locator('[data-act="skipLesson"]').tap()
  await wait(400)
  await tap('street')
  await wait(140)
  assert.equal(await page.locator('.walker').count(), 3)
  assert.equal(await page.locator('.guest[data-from=right]').count(), 2)
  assert.equal(await page.locator('.guest[data-from=left]').count(), 1)
  assert.ok((await page.locator('canvas.actor[data-state=walk]').count()) >= 1)
  assert.equal(await page.locator('.guest canvas.actor').count(), 3)
  assert.equal(await page.locator('.guest:enabled').count(), 0)
  assert.equal(await page.locator('.ticket span').count(), 0)
  const bubble = page.locator('.bubble').first()
  assert.ok(await bubble.evaluate((el) => getComputedStyle(el).visibility === 'hidden'))
  await page.waitForSelector('.guest:first-child:enabled')
  await wait(290)
  const actor = await page.locator('.guest:first-child canvas.actor').elementHandle()
  assert.equal(await actor.getAttribute('data-state'), 'order')
  const frame = () => actor.evaluate((el) => el.toDataURL())
  const talking = await frame()
  await wait(150)
  assert.notEqual(await frame(), talking)
  assert.ok(await bubble.evaluate((el) => +getComputedStyle(el).opacity > 0.95))
  for (const key of ['use:bread', 'use:foul', 'use:lettuce', 'use:tomato', 'serve:0']) {
    await tap(key)
    await wait(63)
  }
  await page.locator('.delighted .actor[data-state=sandwich]').waitFor({ timeout: 2000 })
  assert.ok(await actor.evaluate((el) => el.matches('.delighted .actor')))
  const grip = await frame()
  await wait(490)
  assert.notEqual(await frame(), grip)
  await page.locator('.delighted .actor[data-state=happy]').waitFor({ timeout: 5000 })
  if (process.env.SHOT) await page.screenshot({ path: process.env.SHOT })
  await page.locator('.delighted').waitFor({ state: 'detached', timeout: 8500 })
  await page.evaluate(() => window.fast(12))
  await page
    .locator('.disappointed .actor[data-state=angry]')
    .first()
    .waitFor({ state: 'attached', timeout: 50000 })
  assert.deepEqual(issues, [])
  console.log('Walk, ticket reveal, bite, happy exit and lost-customer reaction passed')
} finally {
  await browser.close()
}
