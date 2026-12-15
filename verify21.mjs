import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:0,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:1,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.1','done')})
await page.reload(); await page.waitForTimeout(700)
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(400)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(5000)
await page.evaluate(()=>{ const t=document.querySelector('#toast'); t.textContent='حكاية جديدة في الدفتر · بندق'; t.className='show'; const bar=document.querySelector('#view .bar'); t.style.top=(bar.getBoundingClientRect().bottom+6)+'px' })
await page.waitForTimeout(200)
const out = await page.evaluate(()=>{
  const t=document.querySelector('#toast').getBoundingClientRect()
  const rows=[]
  document.querySelectorAll('.guest').forEach((g,i)=>{const b=g.getBoundingClientRect();const bub=g.querySelector('.bubble');const bb=bub?bub.getBoundingClientRect():null;
    rows.push({i,guest:{y:+b.y.toFixed(1),bottom:+b.bottom.toFixed(1),x:+b.x.toFixed(1),right:+b.right.toFixed(1)},bubble:bb?{y:+bb.y.toFixed(1),bottom:+bb.bottom.toFixed(1),x:+bb.x.toFixed(1),right:+bb.right.toFixed(1),text:(bub.textContent||'').slice(0,24)}:null})})
  const ov=r=>!(r.right<t.left||r.left>t.right||r.bottom<t.top||r.top>t.bottom)
  return {toast:{y:+t.y.toFixed(1),bottom:+t.bottom.toFixed(1),x:+t.x.toFixed(1),right:+t.right.toFixed(1)}, rows, overlap: rows.filter(r=>r.bubble&&ov(r.bubble)).map(r=>r.i)}
})
console.log(JSON.stringify(out,null,1))
await page.screenshot({path:'/downloads/AUD7_toast_play.png'})
await browser.close()
