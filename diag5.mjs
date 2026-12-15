import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.12','done')})
await page.reload(); await page.waitForTimeout(600)
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(500)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(3000)
for (const t of [0,2,4,6,9]) {
  if (t) await page.waitForTimeout(t===2?2000:t===4?2000:t===6?2000:3000)
  console.log(t, JSON.stringify(await page.evaluate(()=>{
    const bars=[...document.querySelectorAll('.wait')].map(w=>[...w.querySelectorAll('i')].map(i=>i.style.transform))
    return {time:document.querySelector('#time')?.textContent, count:document.querySelector('#count')?.textContent,
      guests:[...document.querySelectorAll('.guest')].map(g=>g.className.replace('guest ','')),
      bars}
  })))
}
await browser.close()
