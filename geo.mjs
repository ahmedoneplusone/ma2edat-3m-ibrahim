import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:0,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:1,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.1','done')})
await page.reload(); await page.waitForTimeout(700)
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(400)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(1200)
const dump = () => page.evaluate(()=>{
  const r=(e)=>{const b=e.getBoundingClientRect();return {x:+b.x.toFixed(1),y:+b.y.toFixed(1),w:+b.width.toFixed(1),h:+b.height.toFixed(1),right:+b.right.toFixed(1),bottom:+b.bottom.toFixed(1)}}
  const secrets=[...document.querySelectorAll('#street [data-secret]')].map(e=>({id:e.dataset.secret,...r(e)}))
  const bar=document.querySelector('.bar')
  return {
    stage:document.querySelector('#stage').className,
    secrets,
    bread:document.querySelector('.station.bread')?r(document.querySelector('.station.bread')):null,
    bar:bar?r(bar):null,
    barKids:bar?[...bar.children].map(c=>({cls:c.className,...r(c)})):[],
    spots:[...document.querySelectorAll('.spot')].map(r),
    hello:(document.querySelector('.hello')?r(document.querySelector('.hello')):null),
  }
})
console.log('STROLLING', JSON.stringify(await dump(), null, 1))
await page.waitForTimeout(3500)
console.log('PLAYING', JSON.stringify(await dump(), null, 1))
await browser.close()
