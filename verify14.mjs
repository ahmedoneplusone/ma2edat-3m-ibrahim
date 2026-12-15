import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
const save={counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{fries:{left:95,seen:Date.now()}},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}
await page.goto('http://localhost:3000/')
await page.evaluate(s=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify(s));localStorage.setItem('cart.lesson.12','done')}, save)
await page.reload(); await page.waitForTimeout(600)
await page.locator('[data-act="shop"]').last().tap({force:true}); await page.waitForTimeout(900)
const samples=[]
for(let i=0;i<5;i++){ samples.push(await page.evaluate(()=>document.querySelector('[data-act="rush:fries"]')?.textContent)); await page.waitForTimeout(1000) }
console.log('TICKS', JSON.stringify(samples))
await page.screenshot({path:'/downloads/AUD2_running.png'})
await browser.close()
