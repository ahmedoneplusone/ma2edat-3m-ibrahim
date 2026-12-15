import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:3,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}))})
await page.reload(); await page.waitForTimeout(600)
await page.locator('.home .counter.gold').last().tap({force:true}); await page.waitForTimeout(900)
const box = await page.locator('.tipLine').boundingBox()
await page.screenshot({path:'/tmp/emoji_game.png', clip:{x:box.x-2,y:box.y-2,width:box.width+4,height:box.height+4}})
// which platform fonts draw the line now, and the emoji span alone
const cdp = await page.context().newCDPSession(page)
await cdp.send('DOM.enable'); await cdp.send('CSS.enable')
const doc = await cdp.send('DOM.getDocument')
const line = await cdp.send('DOM.querySelector',{nodeId:doc.root.nodeId, selector:'.tipLine'})
const span = await cdp.send('DOM.querySelector',{nodeId:doc.root.nodeId, selector:'.tipLine .emoji'})
console.log('LINE-FONTS', JSON.stringify(await cdp.send('CSS.getPlatformFontsForNode',{nodeId:line.nodeId})))
console.log('SPAN-FONTS', JSON.stringify(await cdp.send('CSS.getPlatformFontsForNode',{nodeId:span.nodeId})))
console.log('SPAN', JSON.stringify(await page.evaluate(()=>{
  const s=document.querySelector('.tipLine .emoji')
  return {text:s.textContent, codes:[...s.textContent].map(c=>'U+'+c.codePointAt(0).toString(16).toUpperCase()), font:getComputedStyle(s).fontFamily, size:getComputedStyle(s).fontSize}
})))
await page.close()

// the same character in a plain system text field, same browser, same scale
const plain = await browser.newPage({viewport:{width:600,height:120},deviceScaleFactor:3})
await plain.setContent(`<body style="margin:0;background:#fff8e0">
<input id="f" value="😂" style="font: 400 12.48px sans-serif; padding:4px 6px; border:1px solid #888; background:#fff; width:120px">
</body>`)
await plain.waitForTimeout(300)
const fb = await plain.locator('#f').boundingBox()
await plain.screenshot({path:'/tmp/emoji_field.png', clip:{x:fb.x,y:fb.y,width:fb.width,height:fb.height}})
const cdp2 = await plain.context().newCDPSession(plain)
await cdp2.send('DOM.enable'); await cdp2.send('CSS.enable')
const d2 = await cdp2.send('DOM.getDocument')
const n2 = await cdp2.send('DOM.querySelector',{nodeId:d2.root.nodeId, selector:'#f'})
console.log('FIELD-FONTS', JSON.stringify(await cdp2.send('CSS.getPlatformFontsForNode',{nodeId:n2.nodeId})))
await browser.close()
