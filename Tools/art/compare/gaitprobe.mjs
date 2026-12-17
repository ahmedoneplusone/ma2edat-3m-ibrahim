import { chromium } from 'playwright'
import fs from 'fs'
const browser = await chromium.launch({ executablePath: '/usr/bin/google-chrome' })
const page = await browser.newPage({ viewport: { width: 400, height: 400 }, deviceScaleFactor: 1 })
const poses = JSON.parse(process.argv[2] || '[]')
for (const p of poses) {
  await page.goto('http://localhost:5173/gaitprobe.html?' + new URLSearchParams(p).toString())
  await page.waitForFunction('window.__done', null, { timeout: 15000 })
  const png = await page.evaluate('window.__done')
  const out = `/downloads/probe-${p.id}.png`
  fs.writeFileSync(out, Buffer.from(png.split(',')[1], 'base64'))
  console.log('wrote', out)
}
await browser.close()
