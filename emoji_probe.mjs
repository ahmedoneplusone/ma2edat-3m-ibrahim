import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:3, hasTouch:true, isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}))})
await page.reload(); await page.waitForTimeout(600)
await page.locator('.home .counter.gold').last().tap({force:true}); await page.waitForTimeout(900)
const info = await page.evaluate(()=>{
  const t=document.querySelector('.tipLine')
  return {
    text:t.textContent,
    last:t.textContent.slice(-2),
    hasEmoji:/\u{1F602}/u.test(t.textContent),
    codes:[...t.textContent].slice(-2).map(c=>'U+'+c.codePointAt(0).toString(16).toUpperCase()),
    font:getComputedStyle(t).fontFamily,
    balooHasEmoji:document.fonts.check('16px "Baloo Bhaijaan 2 Variable"', '😂'),
    balooHasArabic:document.fonts.check('16px "Baloo Bhaijaan 2 Variable"', 'ا'),
    size:getComputedStyle(t).fontSize,
  }
})
console.log('INFO', JSON.stringify(info))
// which platform font actually renders the line, and the emoji span
const cdp = await page.context().newCDPSession(page)
await cdp.send('DOM.enable'); await cdp.send('CSS.enable')
const doc = await cdp.send('DOM.getDocument')
const node = await cdp.send('DOM.querySelector',{nodeId:doc.root.nodeId, selector:'.tipLine'})
const fonts = await cdp.send('CSS.getPlatformFontsForNode',{nodeId:node.nodeId})
console.log('PLATFORM-FONTS', JSON.stringify(fonts))
const box = await page.locator('.tipLine').boundingBox()
await page.screenshot({path:'/downloads/EMOJI_line.png', clip:{x:box.x-2,y:box.y-2,width:box.width+4,height:box.height+4}})
console.log('BOX', JSON.stringify(box))
await browser.close()
