import { chromium, webkit } from 'playwright'
import assert from 'node:assert/strict'
const engine = process.env.ENGINE === 'webkit' ? webkit : chromium
const browser = await engine.launch({
  executablePath: engine === chromium ? process.env.CHROMIUM : undefined,
})
const page = await browser.newPage({
  viewport: { width: 844, height: 390 },
  hasTouch: true,
  isMobile: true,
})
const issues = []
page.on('pageerror', (e) => issues.push(String(e)))
page.on('response', (r) => {
  if (r.status() >= 400) issues.push(r.url())
})
const act = (k) => page.locator('[data-act="' + k + '"]').last()
const wait = (n) => page.waitForTimeout(n)
const tap = async (k) => {
  await act(k).tap({ timeout: 6000, force: true })
  await wait(125)
}
const base = process.env.BASE_URL || 'http://localhost:3000'
await page.addInitScript(() => {
  Math.random = () => 0.01
})
const load = async (day, width = 844, height = 390) => {
  await page.setViewportSize({ width, height })
  await page.goto(base)
  await page.evaluate(
    (day) =>
      localStorage.setItem(
        'ibrahim.cart.v1',
        JSON.stringify({
          day,
          cash: 50,
          stars: Array(24).fill(0),
          settings: { music: false, sfx: false, voice: false },
          perks: { fries: 0 },
        }),
      ),
    day,
  )
  await page.reload()
  await tap('play')
  if(await page.locator('[data-act="skipLesson"]').count()) await page.locator('[data-act="skipLesson"]').tap()
  await tap('street')
  await page.waitForSelector(".guest:first-child:enabled")
  await wait(270)
}
try {
  for (const [w, h] of [
    [568, 320],
    [320, 568],
  ]) {
    await load(22, w, h)
    await tap('use:bread')
    const plate = act('plate:0')
    const food = () => plate.getAttribute('data-food')
    const before = await food()
    assert.ok(before)
    const { x, y, width, height } = await plate.boundingBox()
    const press = async () => {
      await page.mouse.move(x + width / 2, y + height / 2)
      await page.mouse.down()
      await wait(200)
    }
    await press()
    await page.mouse.move(x + width / 2 + 30, y + height / 2)
    await wait(430)
    await page.mouse.up()
    assert.equal(await food(), before, 'sliding away must cancel discard')
    await press()
    await wait(430)
    await page.mouse.up()
    assert.ok(!(await food()), 'deliberate hold must still clear the plate')
  }
  await load(19, 568, 320)
  await tap('use:bread')
  await tap('use:foul')
  await tap('plate:1')
  await tap('use:lettuce')
  assert.equal(await act('plate:0').getAttribute('data-suggested'), 'true')
  assert.equal(await act('plate:1').getAttribute('aria-pressed'), 'true')
  await tap('plate:0')
  assert.equal(await page.locator('[data-suggested]').count(), 0)
  await tap('use:lettuce')
  assert.equal(await act('plate:0').getAttribute('data-food'), 'foulL')
  const recipient = page.locator('.guest.recipient')
  assert.equal(await recipient.getAttribute('data-act'), 'guest:0')
  await wait(300)
  if (process.env.PREVIEW) await page.screenshot({ path: process.env.PREVIEW })
  await tap('plate:1')
  assert.equal(await recipient.count(), 0)
  await tap('plate:0')
  assert.equal(await recipient.count(), 1)
  await tap('serve:0')
  assert.equal(await recipient.count(), 0)
  await load(22, 568, 320)
  const pan = act('use:fries')
  const label = () => pan.getAttribute('aria-label')
  const slots = pan.locator('.slots i:visible')
  assert.match(await label(), /القلي/)
  await tap('use:fries')
  assert.match(await label(), /بتستوي/)
  await tap('use:bread')
  await page.locator('.fries[data-state=ready]').waitFor({ timeout: 6000 })
  assert.equal(await slots.count(), 2)
  assert.match(await label(), /حصتين/)
  await wait(450)
  await tap('use:fries')
  assert.equal(await slots.count(), 1)
  assert.match(await label(), /آخر حصة/)
  assert.equal(await slots.evaluate((el) => getComputedStyle(el).animationName), 'lastPortion')
  await page.emulateMedia({ reducedMotion: 'reduce' })
  assert.notEqual(await slots.evaluate((el) => getComputedStyle(el).animationName), 'lastPortion')
  await tap('use:bread')
  await tap('use:fries')
  assert.equal(await slots.count(), 0)
  assert.match(await label(), /القلي/)
  assert.deepEqual(issues, [])
  console.log('Plate hold and portion checks passed')
} finally {
  await browser.close()
}
