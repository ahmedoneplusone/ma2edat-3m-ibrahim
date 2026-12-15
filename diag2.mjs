import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({ viewport:{width:844,height:390}, deviceScaleFactor:2, hasTouch:true, isMobile:true })
await page.goto('http://localhost:3000/')
await page.evaluate(()=>localStorage.setItem('ibrahim.cart.v1', JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:true,voice:true,sfx:true,street:true}})))
await page.reload(); await page.waitForTimeout(600)
await page.locator('[data-act="shop"]').last().tap({force:true}); await page.waitForTimeout(900)
console.log(JSON.stringify(await page.evaluate(()=>{
  const r=(e)=>{const b=e.getBoundingClientRect();return {y:+b.y.toFixed(1),h:+b.height.toFixed(1),bottom:+(b.y+b.height).toFixed(1),x:+b.x.toFixed(1),w:+b.width.toFixed(1)}}
  return {
    sheet:r(document.querySelector('.sheet.store')),
    h2:r(document.querySelector('.sheet.store h2')),
    funds:r(document.querySelector('.store .funds')),
    seg:r(document.querySelector('.store .seg')),
    cards:r(document.querySelector('.store .cards')),
    card:r(document.querySelector('.store .cards > .card')),
  }
}),null,1))
await browser.close()
