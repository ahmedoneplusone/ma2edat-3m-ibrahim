import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.12','done')})
await page.reload(); await page.waitForTimeout(700)
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(500)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(4000)
const tap = async (k) => { const t=page.locator(`[data-act="${k}"]`).last(); if(await t.count()){ await t.tap({force:true,timeout:5000}).catch(()=>{}); await page.waitForTimeout(250) } }
// build a foul sandwich on plate 0
const st=async(t)=>console.log(t, JSON.stringify(await page.evaluate(()=>({stage:document.querySelector('#stage').className, guided:document.querySelector('#guide')?.textContent?.slice(0,20), plates:[...document.querySelectorAll('.plate')].map(p=>p.dataset.food||'-'), sel:document.querySelector('.plate.selected')?.dataset.act}))))
await st('start')
await tap('use:bread'); await st('bread')
await tap('use:foul'); await st('foul')
console.log('TICKS', await page.locator('.sendMeal').count())
const geo = await page.evaluate(()=>{
  const spot=document.querySelector('.spot'), plate=spot.querySelector('.plate')
  const a=spot.getBoundingClientRect(), b=plate.getBoundingClientRect()
  return {spot:{x:+a.x.toFixed(1),y:+a.y.toFixed(1),w:+a.width.toFixed(1),h:+a.height.toFixed(1)}, plate:{x:+b.x.toFixed(1),y:+b.y.toFixed(1),w:+b.width.toFixed(1),h:+b.height.toFixed(1)}, covers: b.width>=a.width-0.5 && b.height>=a.height-0.5}
})
console.log('GEO', JSON.stringify(geo))
const before = await page.evaluate(()=>document.querySelector('#count')?.textContent)
await page.screenshot({path:'/downloads/AUD6_dish_before.png'})
// tap the middle of the dish card
const box = await page.locator('.spot').first().boundingBox()
await page.mouse.click(box.x + box.width/2, box.y + box.height/2)
await page.waitForTimeout(700)
const after = await page.evaluate(()=>({count:document.querySelector('#count')?.textContent, plates:[...document.querySelectorAll('.plate')].map(p=>p.dataset.food||p.className)}))
console.log('SERVE', JSON.stringify({before, after}))
await page.screenshot({path:'/downloads/AUD6_dish_after.png'})
await browser.close()
