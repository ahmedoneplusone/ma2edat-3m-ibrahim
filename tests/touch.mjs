import { chromium, webkit } from 'playwright'
import assert from 'node:assert/strict'
import { mkdir } from 'node:fs/promises'
const engine = process.env.ENGINE === 'webkit' ? webkit : chromium
const browser = await engine.launch({
  executablePath: engine === chromium ? process.env.CHROMIUM : undefined,
})
const page = await browser.newPage({
  viewport: { width: 844, height: 390 },
  hasTouch: true,
  isMobile: true,
})
const folder = process.env.SHOTS || '/tmp/cart-touch'
await mkdir(folder, { recursive: true })
const issues = []
page.on('pageerror', (e) => issues.push(String(e)))
page.on('response', (r) => {
  if (r.status() >= 400) issues.push(r.url())
})
const act = (k) => page.locator('[data-act="' + k + '"]').last()
const wait = (n) => page.waitForTimeout(n)
const tap = async (k) => {
  await act(k).tap({ timeout: 6000, force: !(await act(k).evaluate((el) => el.closest(".sheet") !== null)) })
  await wait(125)
}
const snap = async (n) => {
  await wait(420)
  await page.screenshot({ path: folder + '/' + n + '.png' })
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
          settings: { sfx: false, voice: false },
          perks: { heat: 3, charm: 0, tips: 0 },
        }),
      ),
    day,
  )
  await page.reload()
  await tap('play')
  if(await act('skipLesson').count())await tap('skipLesson')
  await tap('street')
  await page.waitForSelector(".guest:first-child:enabled")
  await wait(270)
}
try {
  await load(22)
  await tap('use:bread')
  await tap('guest:0')
  await snap('recipe')
  const timer = await page.locator('#time').textContent()
  await wait(1120)
  assert.equal(await page.locator('#time').textContent(), timer)
  await tap('close')
  await tap('use:foul')
  await tap('use:tomato')
  await tap('use:lettuce')
  await snap('tomato-lettuce')
  assert.equal(await act('plate:0').getAttribute('data-food'), 'foulLT')
  await tap('serve:0')
  assert.equal(await page.locator('#count').textContent(), '1/14')
  await tap('pause')
  await snap('paused')
  const effects = page.getByRole('switch', { name: 'المؤثرات' })
  await effects.focus()
  await page.keyboard.press('Space')
  assert.equal(await effects.getAttribute('aria-checked'), 'true')
  assert.ok(await effects.evaluate((el) => document.activeElement === el))
  await tap('toggle:sfx')
  assert.equal(await effects.getAttribute('aria-checked'), 'false')
  assert.equal(await effects.locator('.on').count(), 0)
  await tap('help')
  await snap('help')
  await tap('close')
  await tap('close')
  await load(16, 667, 375)
  await tap('use:falafel')
  await tap('use:bread')
  await page.locator('.falafel[data-state=ready]').waitFor({ timeout: 9000 })
  await tap('use:falafel')
  await tap('use:tahini')
  await tap('use:chili')
  assert.equal(await act('plate:0').getAttribute('data-food'), 'falafelAH')
  await snap('sauces')
  await tap('guest:0')
  assert.equal(await page.locator('#count').textContent(), '1/11')
  await load(8, 390, 844)
  await tap('use:bread')
  await tap('use:foul')
  await tap('serve:0')
  assert.equal(await page.locator('#gold').textContent(), '0')
  assert.equal(await page.locator('#count').textContent(), '1/7')
  await snap('charity')
  await load(19, 740, 360)
  await tap('use:bread')
  await tap('use:foul')
  await tap('use:lettuce')
  await snap('lettuce')
  assert.equal(await act('plate:0').getAttribute('data-food'), 'foulL')
  await tap('serve:0')
  assert.equal(await page.locator('#count').textContent(), '1/12')
  await load(22, 568, 320)
  await tap('use:bread')
  await tap('use:fries')
  await tap('pause')
  const frozen = await page.locator('#time').textContent()
  await tap('home')
  await snap('leave')
  assert.equal(await act('leave:home').isVisible(), true)
  await wait(1850)
  assert.equal(await page.locator('#time').textContent(), frozen)
  assert.equal(await act('use:fries').getAttribute('data-state'), 'cooking')
  await tap('close')
  assert.equal(await act('plate:0').getAttribute('data-food'), 'loaf')
  await tap('pause')
  await tap('retry')
  await tap('leave:retry')
  assert.equal(await act('plate:0').getAttribute('data-food'), '')
  await tap('use:bread')
  await tap('pause')
  await tap('home')
  await tap('leave:home')
  assert.equal(await act('play').isVisible(), true)
  assert.deepEqual(issues, [])
  console.log('Passed touch recipes, timers, toppings, guest service and free meal in portrait.')
} finally {
  await snap('last')
  await browser.close()
}
