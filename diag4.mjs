import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.12','done')})
await page.reload(); await page.waitForTimeout(600)
await page.locator('[data-act="levels"]').last().tap({force:true}); await page.waitForTimeout(1200)
await page.locator('[data-act="page:1"]').last().tap({force:true}); await page.waitForTimeout(1200)
console.log(JSON.stringify(await page.evaluate(()=>{
  const route=document.querySelector('.route')
  const cs=getComputedStyle(route)
  return {
    route:{dir:cs.direction,w:route.getBoundingClientRect().width,sw:route.scrollWidth,pos:cs.position},
    pins:[...document.querySelectorAll('.dayPin')].map(p=>({act:p.dataset.act,inline:p.getAttribute('style'),left:getComputedStyle(p).left,x:+p.getBoundingClientRect().x.toFixed(1),translate:getComputedStyle(p).translate}))
  }
}),null,1))
await browser.close()
