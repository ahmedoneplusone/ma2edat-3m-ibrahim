import { chromium } from 'playwright'
const browser = await chromium.launch()
const S = 3
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:S,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}))})
await page.reload(); await page.waitForTimeout(600)
await page.locator('.home .counter.gold').last().tap({force:true}); await page.waitForTimeout(900)
const line = await page.locator('.tipLine').boundingBox()
const span = await page.locator('.tipLine .emoji').boundingBox()
await page.screenshot({path:'/tmp/eg.png', clip:{x:line.x-2,y:line.y-2,width:line.width+4,height:line.height+4}})
await page.close()
const plain = await browser.newPage({viewport:{width:600,height:120},deviceScaleFactor:S})
await plain.setContent(`<body style="margin:0;background:#fff8e0"><input id="f" value="😂" style="font:400 12.48px sans-serif;padding:4px 6px;border:1px solid #888;background:#fff;width:120px"></body>`)
await plain.waitForTimeout(300)
const fb = await plain.locator('#f').boundingBox()
await plain.screenshot({path:'/tmp/ef.png', clip:{x:fb.x,y:fb.y,width:fb.width,height:fb.height}})
// where the glyph sits inside the input: measure with a range on the value
const glyph = await plain.evaluate(()=>{
  const i=document.querySelector('#f'); const r=i.getBoundingClientRect()
  return {x:r.x+6, y:r.y+5, w:20, h:20}
})
await browser.close()
const out = {S, line, span, gameClip:{x:(span.x-(line.x-2))*S, y:(span.y-(line.y-2))*S, w:span.width*S, h:span.height*S}, fieldClip:{x:6*S, y:5*S, w:20*S, h:20*S}}
console.log(JSON.stringify(out))
