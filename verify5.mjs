import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({ viewport:{width:844,height:390}, deviceScaleFactor:2, hasTouch:true, isMobile:true })
page.on('pageerror', e=>console.log('PAGEERROR', String(e)))
const base = {counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:0,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:1,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}
await page.goto('http://localhost:3000/')
await page.evaluate(s=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify(s));localStorage.setItem('cart.lesson.1','done')}, base)
await page.reload(); await page.waitForTimeout(600)
const tap = async (key) => {
  const t = page.locator(`[data-act="${key}"]`).last()
  if (key.startsWith('serve:')) await t.waitFor({state:'visible', timeout:9000})
  await t.tap({force:true, timeout:6000})
  await page.waitForTimeout(200)
}
await tap('play'); await tap('begin')
await tap('use:bread'); await tap('use:foul'); await tap('plate:0'); await tap('serve:0')
await tap('use:fries')
await page.locator('[data-state=ready]').waitFor({timeout:15000})
await tap('use:fries'); await tap('serve:1')
await tap('use:bread'); await tap('use:foul'); await tap('plate:0'); await tap('serve:0')
await tap('use:fries'); await tap('serve:1')
await page.waitForTimeout(1700)
await tap('use:bread'); await tap('use:foul'); await tap('plate:0'); await tap('serve:0')
await page.locator('.result').waitFor({timeout:8000})
await page.waitForTimeout(450)
console.log('RESULT-DOM', JSON.stringify(await page.evaluate(()=>{
  const bits=[...document.querySelectorAll('.confetti')]
  const sh=document.querySelector('.sheet.result')
  const r=sh?sh.getBoundingClientRect():null
  return {confetti:bits.length, parent: bits[0]?bits[0].parentElement.id:null, sheet: r?{y:+r.y.toFixed(1),h:+r.height.toFixed(1)}:null}
})))
await page.screenshot({path:'/downloads/AUD2_results.png'})
await page.waitForTimeout(500)
await page.screenshot({path:'/downloads/AUD2_results2.png'})
await browser.close()
