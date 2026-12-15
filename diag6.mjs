import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.12','done')})
await page.reload(); await page.waitForTimeout(600)
await page.locator('[data-act="shop"]').last().tap({force:true}); await page.waitForTimeout(1200)
console.log(JSON.stringify(await page.evaluate(()=>{
  const r=(e)=>{const b=e.getBoundingClientRect();return {x:+b.x.toFixed(1),y:+b.y.toFixed(1),w:+b.width.toFixed(1),h:+b.height.toFixed(1),b:+b.bottom.toFixed(1)}}
  const card=document.querySelectorAll('.store .cards > .card')[0]
  const q=(sel)=>{const e=card.querySelector(sel);return e?{...r(e),font:getComputedStyle(e).fontSize,text:(e.textContent||'').slice(0,20)}:null}
  const sheet=document.querySelector('.sheet.store')
  const cs=getComputedStyle(sheet)
  const parts={sheet:r(sheet), card:r(card), art:q('.artBox'), title:q('b'), sub:q('small'), stars:q('.stars'), price:q('button'), chip:q('.chip')}
  const gaps={}
  const order=['art','title','sub','stars','price','chip']
  for(let i=0;i<order.length-1;i++){
    const a=parts[order[i]], b=parts[order[i+1]]
    if(a&&b) gaps[order[i]+'->'+order[i+1]] = +(b.y-a.b).toFixed(1)
  }
  return {parts, gaps}
}),null,1))
await browser.close()
