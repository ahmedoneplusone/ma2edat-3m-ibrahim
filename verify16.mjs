import { chromium } from 'playwright'
const browser = await chromium.launch()
const save={counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:10,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(s=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify(s));localStorage.setItem('cart.lesson.12','done')},save)
await page.reload(); await page.waitForTimeout(600)
const check = () => page.evaluate(()=>{
  const t=document.querySelector('#toast')
  const tr=t.getBoundingClientRect()
  const inside=(r)=>!(r.right<tr.left||r.left>tr.right||r.bottom<tr.top||r.top>tr.bottom)
  const hits=[]
  for(const el of document.querySelectorAll('.sheet h2, .sheet p, .sheet small, .sheet b, .sheet strong, .sheet button, .sheet .chip, .sheet .stars, .sheet input, .sheet .history')){
    if(getComputedStyle(el).visibility==='hidden') continue
    const r=el.getBoundingClientRect()
    if(r.width&&r.height&&inside(r)) hits.push((el.className||el.tagName)+':'+(el.textContent||'').trim().slice(0,24))
  }
  return {toast:t.textContent, cls:t.className, rect:{y:+tr.y.toFixed(1),h:+tr.height.toFixed(1),x:+tr.x.toFixed(1),w:+tr.width.toFixed(1)}, hits}
})
// store sheet, station card, funds toast (long message)
await page.locator('[data-act="shop"]').last().tap({force:true}); await page.waitForTimeout(900)
await page.locator('[data-act="buy:fries"]').last().tap({force:true}); await page.waitForTimeout(350)
console.log('STORE', JSON.stringify(await check()))
await page.screenshot({path:'/downloads/AUD4_toast_store.png'})
await page.waitForTimeout(1800)
// extension sheet, funds toast
await page.locator('[data-act="extension"]').last().tap({force:true}); await page.waitForTimeout(700)
await page.locator('[data-act="expand"]').last().tap({force:true}); await page.waitForTimeout(350)
console.log('EXT', JSON.stringify(await check()))
await page.screenshot({path:'/downloads/AUD4_toast_ext.png'})
await page.waitForTimeout(1800)
// short message on the same small sheet
await page.evaluate(()=>{const t=document.querySelector('#toast'); t.textContent='+٥٠ جنيه'; t.className='show'; document.querySelector('.sheet h2')?.classList.add('away')})
await page.waitForTimeout(200)
console.log('SHORT', JSON.stringify(await check()))
await page.screenshot({path:'/downloads/AUD4_toast_short.png'})
await page.waitForTimeout(100)
// long message, widest sheet
await page.locator('[data-act="close"]').last().tap({force:true}); await page.waitForTimeout(600)
await page.locator('[data-act="shop"]').last().tap({force:true}); await page.waitForTimeout(700)
await page.evaluate(()=>{const t=document.querySelector('#toast'); t.textContent='ده رسالة طويلة عشان نشوف الرسالة الطويلة بتمشي فين على الشاشة كلها'; t.className='show'; document.querySelector('.sheet h2')?.classList.add('away')})
await page.waitForTimeout(200)
console.log('LONG', JSON.stringify(await check()))
await page.screenshot({path:'/downloads/AUD4_toast_long.png'})
await browser.close()
