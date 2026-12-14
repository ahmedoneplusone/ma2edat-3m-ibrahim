import { chromium } from 'playwright'
import assert from 'node:assert/strict'
const browser = await chromium.launch({ executablePath: process.env.CHROMIUM })
try {
  const page = await browser.newPage({ viewport: { width: 900, height: 540 } })
  await page.goto(process.env.BASE_URL || 'http://localhost:5173')
  await page.evaluate(async () => {
    const { draw } = await import('/src/gait.ts')
    document.body.innerHTML =
      '<main style="position:fixed;inset:0;background:#f4d098;display:grid;grid-template-columns:repeat(6,150px);direction:ltr"></main>'
    const main = document.querySelector('main')
    await new Promise((r) => setTimeout(r, 1900))
    for (const id of [0,1,8])
      for (const yaw of [0,.33,.38,.42,.49,.58]) {
        const canvas = document.createElement('canvas')
        canvas.width = 330
        canvas.height = 336
        canvas.style = 'width:177px;height:180px;margin-left:-14px'
        main.append(canvas)
        draw(canvas.getContext('2d'), id, {
          yaw:0,gaze:1,
          distance: 1 - yaw,
          step: yaw,
          effort: yaw,
          clock: yaw===0?0:((3.3+(id%4)*.41)*10-id*1.637+yaw),
          speech: -1,
          eat: -1,
          reaction: -1,
          angry: false,
        })
      }
  })
  assert.equal(await page.locator('canvas').count(), 18)
  await page.screenshot({ path: process.env.SHOT || '/tmp/turn.png' })
} finally {
  await browser.close()
}
