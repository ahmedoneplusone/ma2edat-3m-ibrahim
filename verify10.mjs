import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
const base = {counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}
await page.goto('http://localhost:3000/')
await page.evaluate(s=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify(s));localStorage.setItem('cart.lesson.12','done')}, base)
await page.reload(); await page.waitForTimeout(600)
await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(500)
await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(2500)
await page.locator('[data-act="use:bread"]').last().tap({force:true}); await page.waitForTimeout(1500)
const read = () => page.evaluate(()=>{
  const sc=(el)=>{const m=/scaleX\(([\d.]+)\)/.exec(el.style.transform||'');return m?parseFloat(m[1]):1}
  return [...document.querySelectorAll('.wait')].map(w=>{
    const c=[...w.querySelectorAll('i')]
    if(c.length<3)return null
    const [r,o,g]=c.map(sc)
    return +(g<1?0.5+0.5*g:(o<1?0.25+0.25*o:(r<1?0.25*r:1))).toFixed(2)
  }).filter(v=>v!==null)
})
const saved={}
for(let i=0;i<40;i++){
  const bars=await read()
  const zs=[...new Set(bars.map(f=>f>0.5?'green':f>0.25?'amber':'red'))]
  console.log(i, JSON.stringify(bars), zs.join(','))
  for(const z of zs){ if(!saved[z]){ saved[z]=bars; await page.screenshot({path:`/downloads/AUD2_zone_${z}.png`}) } }
  if(saved.green&&saved.amber&&saved.red) break
  await page.waitForTimeout(700)
}
console.log('SAVED', Object.keys(saved).join(','))
await browser.close()
