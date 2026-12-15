import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:0,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:1,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.1','done')})
await page.reload(); await page.waitForTimeout(700)
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(400)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(5000)
// force the same story toast the frame caught
await page.evaluate(()=>{ const t=document.querySelector('#toast'); t.textContent='حكاية جديدة في الدفتر · بندق'; t.className='show'; const bar=document.querySelector('#view .bar'); t.style.top=(bar.getBoundingClientRect().bottom+6)+'px'; const c=document.querySelector('#call'); if(c&&c.textContent) c.classList.add('away') })
await page.waitForTimeout(250)
const check = await page.evaluate(()=>{
  const t=document.querySelector('#toast'); const tr=t.getBoundingClientRect()
  const inside=(r)=>!(r.right<tr.left||r.left>tr.right||r.bottom<tr.top||r.top>tr.bottom)
  const hits=[]
  for(const el of document.querySelectorAll('#view .bar *, #call, .hello, .guest .bubble, #count, #time')){
    if(getComputedStyle(el).visibility==='hidden') continue
    const r=el.getBoundingClientRect(); if(r.width&&r.height&&inside(r)) hits.push((el.className||el.tagName)+':'+(el.textContent||'').slice(0,20))
  }
  const r=(e)=>{const b=e.getBoundingClientRect();return {y:+b.y.toFixed(1),bottom:+b.bottom.toFixed(1),x:+b.x.toFixed(1),right:+b.right.toFixed(1)}}
  return {toast:{y:+tr.y.toFixed(1),bottom:+tr.bottom.toFixed(1),x:+tr.x.toFixed(1),right:+tr.right.toFixed(1)}, bar:r(document.querySelector('#view .bar')), call:document.querySelector('#call')?r(document.querySelector('#call')):null, hits}
})
console.log('TOAST', JSON.stringify(check))
await page.screenshot({path:'/downloads/AUD7_toast_play.png'})
await browser.close()
