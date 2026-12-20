// Rasterize the web game's own CSS fringe at 2x; keep transparency and the original colors/shadows.
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { chromium } = require(process.argv[2]);
const web = process.argv[3], out = process.argv[4];
const css = fs.readFileSync(path.join(web, 'src/road.css'), 'utf8');
const template = fs.readFileSync(path.join(out, 'Text/btn_coach.png.meta'), 'utf8');
(async () => {
  const browser = await chromium.launch({ executablePath: '/usr/bin/chromium', headless: true, args: ['--no-sandbox'] });
  const page = await browser.newPage({ viewport: { width: 844, height: 390 }, deviceScaleFactor: 2 });
  for (let id = 1; id <= 8; id++) {
    await page.setContent(`<style>html,body{margin:0;background:transparent}#stage{position:absolute;inset:0;width:844px;height:390px;font-size:3.9px;background:transparent;overflow:hidden}${css}</style><div id="stage" class="playing" data-finish="${id}"><div class="fringe"></div></div>`);
    const name = `cart-fringe-${id}.png`, file = path.join(out, 'Web', name);
    await page.screenshot({ path: file, omitBackground: true, clip: { x: 0, y: 0, width: 844, height: 32 } });
    const meta = file + '.meta';
    if (!fs.existsSync(meta)) fs.writeFileSync(meta, template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6', crypto.randomUUID().replaceAll('-', '')));
  }
  await browser.close();
})().catch(error => { console.error(error); process.exit(1); });
