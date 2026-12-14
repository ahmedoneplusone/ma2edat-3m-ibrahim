import { chromium, webkit } from 'playwright'
import assert from 'node:assert/strict'
const engine = process.env.ENGINE === 'webkit' ? webkit : chromium
const b = await engine.launch({ executablePath: engine === chromium ? process.env.CHROMIUM : undefined })
try {
  const p = await b.newPage({ viewport: { width: 1184, height: 548 }, hasTouch: true })
  const errors = []
  p.on('pageerror', (e) => errors.push(String(e)))
  await p.addInitScript(() => {
    localStorage.setItem(
      'ibrahim.cart.v1',
      JSON.stringify({
        day: 22,
        cash: 810,
        perks: { heat: 3, charm: 3, tips: 3, greens: 3 },
        settings: { street: false, sfx: false, voice: false },
      }),
    )
    Math.random = () => 0.01
  })
  await p.goto(process.env.BASE_URL || 'http://localhost:3000')
  const tap = (act) =>
    p
      .locator('[data-act="' + act + '"]')
      .last()
      .tap({ timeout: 3500, force: true })
  const wait = (ms) => p.waitForTimeout(ms)
  const shot = async (name) => {
    if (process.env.SHOTS) {
      await wait(350)
      await p.screenshot({ path: process.env.SHOTS + '/' + name + '26.png' })
    }
  }
  await tap('shop')
  await wait(370)
  await tap('gear:1')
  await wait(330)
  await shot('Equipment')
  await tap('close')
  await tap('play')
  if(await p.locator('[data-act="skipLesson"]').count()) await p.locator('[data-act="skipLesson"]').tap()
  await wait(520)
  await tap('street')
  await p.waitForSelector('.guest:enabled')
  for (const k of ['tea', 'egg', 'falafel', 'fries']) await tap('use:' + k)
  await shot('Cooking')
  await p.waitForSelector('.falafel[data-state=ready]', { timeout: 8000 })
  await shot('Ready')
  for (const k of ['fries', 'falafel', 'egg'])
    assert.equal(await p.locator('.' + k + ' .slots i:visible').count(), 4)
  for (const [key, count] of Object.entries({ tea: 4, foul: 7, tomato: 5, lettuce: 5 }))
    assert.equal(await p.locator('.' + key + ' .stock .filled').count(), count)
  for (const k of ['egg', 'falafel', 'fries']) {
    if (k === 'falafel') await tap('use:bread')
    if (k === 'fries') await tap('plate:2')
    await tap('use:' + k)
    assert.equal(await p.locator('.' + k + ' .slots i:visible').count(), 3)
  }
  await shot('Three')
  assert.equal(await p.locator('.egg .shell').count(), 3)
  assert.equal(await p.locator('.falafel .patty').count(), 3)
  assert.deepEqual(errors, [])
  console.log('Legacy conversion, enlarged trays, four to three servings passed')
} finally {
  await b.close()
}
