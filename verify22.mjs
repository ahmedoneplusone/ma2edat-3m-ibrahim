import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:0,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:1,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.1','done')})
await page.reload(); await page.waitForTimeout(700)
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(400)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(5000)
const out = await page.evaluate(()=>{
  const R=e=>{const b=e.getBoundingClientRect();return {sel:e.className||e.id,y:+b.y.toFixed(1),bottom:+b.bottom.toFixed(1),x:+b.x.toFixed(1),right:+b.right.toFixed(1),vis:getComputedStyle(e).visibility,text:(e.textContent||'').trim().slice(0,26)}}
  const out=[]
  for(const sel of ['#view .bar','.guests','.kitchen','.stations','.rail','#call','#count','#time','.tray','.orderbar','#combo','.goal','.note','.hint','.ticket']){
    document.querySelectorAll(sel).forEach(e=>out.push(R(e)))
  }
  // every direct child of #view and of .playing
  const v=document.querySelector('#view .playing')||document.querySelector('#view')
  const kids=[...v.children].map(R)
  return {kids, out}
})
console.log(JSON.stringify(out,null,1))
await browser.close()
