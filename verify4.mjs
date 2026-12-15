import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({ viewport:{width:844,height:390}, deviceScaleFactor:2, hasTouch:true, isMobile:true })
page.on('pageerror', e=>console.log('PAGEERROR', String(e)))
const base = {counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:0,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:1,stars:Array(56).fill(0),perks:{fries:0,tea:0,foul:0,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}
await page.goto('http://localhost:3000/')
await page.evaluate(s=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify(s));localStorage.setItem('cart.lesson.1','done')}, base)
await page.reload(); await page.waitForTimeout(600)
const state = async (tag) => {
  const s = await page.evaluate(()=>{
    const plates=[...document.querySelectorAll('#plates .plate')].map(p=>p.dataset.food||'')
    return {
      count: document.querySelector('#count')?.textContent,
      plates,
      stage: document.querySelector('#stage')?.className,
      overlay: document.querySelector('#overlay')?.children.length,
      panel: document.querySelector('.sheet')?.className||'',
      serves: [...document.querySelectorAll('.sendMeal')].map(b=>b.hidden?'hidden':'shown'),
      call: document.querySelector('#call')?.textContent?.slice(0,30),
    }
  })
  console.log(tag, JSON.stringify(s))
}
const tap = async (key) => {
  const t = page.locator(`[data-act="${key}"]`).last()
  await t.tap({ force:true, timeout:5000 })
  await page.waitForTimeout(160)
}
await tap('play'); await state('after play')
await tap('begin'); await state('after begin')
if (await page.locator('[data-act="skipLesson"]').count()) { await tap('skipLesson'); await state('after skip') } else console.log('no lesson')
await tap('use:bread'); await state('after bread')
await tap('use:foul'); await state('after foul')
await tap('plate:0'); await state('after plate0')
await page.screenshot({path:'/tmp/dbg1.png'})
await browser.close()
