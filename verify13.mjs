import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
page.on('pageerror',e=>console.log('PAGEERROR',String(e)))
const save={counts:{},week:0,weeklyCount:0,prizes:0,expanded:false,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}
await page.goto('http://localhost:3000/')
await page.evaluate(s=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify(s));localStorage.setItem('cart.lesson.12','done')}, save)
await page.reload(); await page.waitForTimeout(700)
const r=(sel)=>page.evaluate(sel=>{const e=document.querySelector(sel);if(!e)return null;const b=e.getBoundingClientRect();return {x:+b.x.toFixed(1),y:+b.y.toFixed(1),w:+b.width.toFixed(1),h:+b.height.toFixed(1)}},sel)
const tap=async(k)=>{await page.locator(`[data-act="${k}"]`).last().tap({force:true});await page.waitForTimeout(700)}
const out={}
// home pill
out.homePill=await r('.home .counter.gold')
out.pillTag=await page.evaluate(()=>document.querySelector('.home .counter.gold').tagName)
await tap('packs')
out.sheetFromHome=await page.evaluate(()=>document.querySelector('.sheet')?.className)
await page.screenshot({path:'/downloads/AUD2_coin_home.png'})
await tap('close')
out.afterCloseHome=await page.evaluate(()=>({panel:document.querySelector('#overlay').children.length, stage:document.querySelector('#stage').className}))
// store balance pill
await tap('shop')
out.storeBal=await r('.store .funds .bal')
await page.screenshot({path:'/downloads/AUD2_store3.png'})
await tap('packs')
await tap('close')
out.backToStore=await page.evaluate(()=>document.querySelector('.sheet')?.className)
// extension sheet
await tap('extension')
out.extBefore=await page.evaluate(()=>({txt:document.querySelector('.sheet.workshop')?.innerText.slice(0,120), btn:(document.querySelector('[data-act="expand"]')||{}).textContent||null}))
await page.screenshot({path:'/downloads/AUD2_ext1.png'})
await tap('expand')
out.extAfter=await page.evaluate(()=>({expanded:JSON.parse(localStorage.getItem('ibrahim.cart.v1')).expanded, btn:(document.querySelector('[data-act="expand"]')||{}).textContent||null, txt:document.querySelector('.sheet.workshop')?.innerText.slice(0,120)}))
await page.screenshot({path:'/downloads/AUD2_ext2.png'})
// HUD coin during a shift
await tap('close')
await tap('close')
await tap('play'); await tap('begin'); await page.waitForTimeout(2500)
await tap('use:bread')
const t1=await page.evaluate(()=>document.querySelector('#time').textContent)
await tap('packs')
const t2=await page.evaluate(()=>document.querySelector('#time').textContent)
await page.waitForTimeout(1600)
const t3=await page.evaluate(()=>document.querySelector('#time').textContent)
out.hud={t1,t2,t3,sheet:await page.evaluate(()=>document.querySelector('.sheet')?.className)}
await page.screenshot({path:'/downloads/AUD2_coin_hud.png'})
await tap('close')
const t4=await page.evaluate(()=>document.querySelector('#time').textContent)
await page.waitForTimeout(1200)
out.hudAfter={t4,t5:await page.evaluate(()=>document.querySelector('#time').textContent), overlay:await page.evaluate(()=>document.querySelector('#overlay').children.length)}
console.log(JSON.stringify(out,null,1))
await browser.close()
