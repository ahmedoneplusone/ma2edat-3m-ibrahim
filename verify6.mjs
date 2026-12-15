import { chromium } from 'playwright'
const browser = await chromium.launch()
const base = {counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}

// zones
{
  const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
  await page.goto('http://localhost:3000/')
  await page.evaluate(s=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify(s));localStorage.setItem('cart.lesson.12','done')}, base)
  await page.reload(); await page.waitForTimeout(600)
  await page.locator('[data-act="play"]').last().tap({force:true}); await page.waitForTimeout(500)
  await page.locator('[data-act="begin"]').last().tap({force:true}); await page.waitForTimeout(1500)
  const read = () => page.evaluate(()=>{
    const sc=(el)=>{const m=/scaleX\(([\d.]+)\)/.exec(el.style.transform||'');return m?parseFloat(m[1]):1}
    return [...document.querySelectorAll('.wait')].map(w=>{
      const c=[...w.querySelectorAll('i')]
      if(c.length<3)return null
      const [r,o,g]=c.map(sc)
      const f = g<1?0.5+0.5*g:o<1?0.25+0.25*o:0.25*r
      return +f.toFixed(2)
    })
  })
  let done=null
  for(let i=0;i<140;i++){
    const bars=(await read()).filter(v=>v!==null)
    if(bars.length>=3){
      const z=bars.slice(0,3).map(f=>f>0.5?'green':f>0.25?'amber':'red')
      if(new Set(z).size===3){ done={bars:bars.slice(0,3),z}; await page.waitForTimeout(120); await page.screenshot({path:'/downloads/AUD2_zones.png'}); break }
    }
    await page.waitForTimeout(350)
  }
  console.log('ZONES', JSON.stringify(done))
  await page.close()
}

// district zoom, settled
{
  const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
  await page.goto('http://localhost:3000/')
  await page.evaluate(s=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify(s));localStorage.setItem('cart.lesson.12','done')}, base)
  await page.reload(); await page.waitForTimeout(600)
  await page.locator('[data-act="levels"]').last().tap({force:true}); await page.waitForTimeout(1300)
  await page.locator('[data-act="page:1"]').last().tap({force:true}); await page.waitForTimeout(2500)
  console.log('PINS', JSON.stringify(await page.evaluate(()=>{
    const r=(e)=>{const b=e.getBoundingClientRect();return {x:+b.x.toFixed(1),y:+b.y.toFixed(1),w:+b.width.toFixed(1),h:+b.height.toFixed(1)}}
    return [...document.querySelectorAll('.dayPin')].map(p=>({act:p.dataset.act,cls:p.className,box:r(p),b:p.querySelector('b')?r(p.querySelector('b')):null,stars:p.querySelector('.stars')?r(p.querySelector('.stars')):null,lock:p.querySelector('.pinLock')?r(p.querySelector('.pinLock')):null}))
  })))
  await page.screenshot({path:'/downloads/AUD2_zoom.png'})
  await page.close()
}
await browser.close()
