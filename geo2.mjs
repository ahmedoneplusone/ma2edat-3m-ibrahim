import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:0,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:1,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.1','done')})
await page.reload(); await page.waitForTimeout(700)
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(400)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(1500)
// tap the cook host during the stroll to raise a flyout
const host = await page.locator('.cookHost').first().boundingBox()
await page.mouse.click(host.x+host.width/2, host.y+host.height/2)
await page.waitForTimeout(300)
const hello = await page.evaluate(()=>{
  const h=document.querySelector('.hello'); const d=document.querySelector('.day')
  const r=(e)=>{const b=e.getBoundingClientRect();return {x:+b.x.toFixed(1),y:+b.y.toFixed(1),w:+b.width.toFixed(1),h:+b.height.toFixed(1),right:+b.right.toFixed(1),bottom:+b.bottom.toFixed(1)}}
  if(!h||!d) return {hello:h?r(h):null, day:d?r(d):null}
  const a=r(h), b=r(d)
  const overlap = !(a.right<b.x||a.x>b.right||a.bottom<b.y||a.y>b.bottom)
  return {hello:a, day:b, overlap, text:h.textContent}
})
console.log('HELLO', JSON.stringify(hello))
await page.screenshot({path:'/downloads/AUD7_flyout.png'})
// plate glow vs guest bubble glow, measured
await page.waitForTimeout(3500)
const tap = async (k) => { const t=page.locator(`[data-act="${k}"]`).last(); if(await t.count()){ await t.tap({force:true,timeout:5000}).catch(()=>{}); await page.waitForTimeout(280) } }
await tap('use:bread'); await tap('use:foul')
const glow = await page.evaluate(()=>{
  const p=document.querySelector('.plate.matched')
  const img=p?p.querySelector('img'):null
  const food=p?p.querySelector('.food'):null
  const bub=document.querySelector('.guest:is(.recipient,.teaReady) .bubble')
  const cs=(e)=>e?getComputedStyle(e):null
  return {
    plateMatched: !!p,
    plateFilter: img?cs(img).filter:null,
    plateFoodAnim: food?cs(food).animation:null,
    bubbleShadow: bub?cs(bub).boxShadow:null,
    bubbleAfter: bub?getComputedStyle(bub,'::after').boxShadow:null,
    guestClasses: document.querySelector('.guest:is(.recipient,.teaReady)')?.className||null,
  }
})
console.log('GLOW', JSON.stringify(glow, null, 1))
await browser.close()
