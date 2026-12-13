import { chromium, webkit } from 'playwright'
import assert from 'node:assert/strict'
const engine = process.env.ENGINE === 'webkit' ? webkit : chromium
const browser = await engine.launch({
  executablePath: engine === chromium ? process.env.CHROMIUM : undefined,
})
try {
  const page = await browser.newPage({ viewport: { width: 360, height: 180 }, deviceScaleFactor: 2 })
  await page.route('**/src/main.ts*', async (route) => {
    const response = await route.fetch()
    await route.fulfill({ response, body: (await response.text()) + '\nwindow.renderMeal=food;' })
  })
  await page.goto(process.env.BASE_URL || 'http://localhost:3000')
  await page.waitForFunction(() => window.renderMeal?.('falafel').includes('blob:'))
  const results = await page.evaluate(async () => {
    const tray = document.createElement('div')
    tray.style.cssText =
      'position:fixed;inset:0;z-index:99999;background:#ffefcb;display:grid;grid-template-columns:repeat(4,1fr);direction:ltr'
    document.body.append(tray)
    const results = []
    for (const sauce of ['', 'AH'])
      for (const veg of ['', 'T', 'L', 'LT']) {
        const cell = document.createElement('div')
        cell.style.cssText = 'position:relative;font-size:1px'
        cell.innerHTML =
          '<div class="ticket"><span class="sandwich">' +
          window.renderMeal('falafel' + sauce + veg) +
          '</span></div>'
        tray.append(cell)
        const art = cell.querySelector('img')
        await art.decode()
        results.push([
          veg ? art.src.endsWith('/falafel' + veg + '.webp') : art.src.startsWith('blob:'),
          cell.querySelectorAll('.leaf,.slice').length,
          cell.querySelectorAll('.pour path').length,
        ])
      }
    return results
  })
  for (const [i, row] of results.entries()) assert.deepEqual(row, [true, 0, i < 4 ? 0 : 2])
  if (process.env.SHOTS) await page.screenshot({ path: process.env.SHOTS + '/falafel.png' })
  console.log('Eight sandwich tickets passed')
} finally {
  await browser.close()
}
