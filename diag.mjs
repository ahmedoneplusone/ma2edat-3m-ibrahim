import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({ viewport:{width:844,height:390}, deviceScaleFactor:2, hasTouch:true, isMobile:true })
await page.goto('http://localhost:3000/')
await page.evaluate(()=>localStorage.setItem('ibrahim.cart.v1', JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:true,voice:true,sfx:true,street:true}})))
await page.reload(); await page.waitForTimeout(600)
await page.locator('[data-act="shop"]').last().tap({force:true}); await page.waitForTimeout(500)
console.log(JSON.stringify(await page.evaluate(()=>{
  const st=document.querySelector('#stage'), sheet=document.querySelector('.sheet.store')
  const cs=getComputedStyle(st), ss=getComputedStyle(sheet)
  return {
    stage:{w:st.getBoundingClientRect().width, font:cs.fontSize, u:cs.getPropertyValue('--u'), px:cs.getPropertyValue('--px'), transform:cs.transform, zoom:cs.zoom},
    sheet:{w:sheet.getBoundingClientRect().width, font:ss.fontSize, w_css:ss.width},
    overlay:getComputedStyle(document.querySelector('#overlay')).fontSize,
    bodyFont:getComputedStyle(document.body).fontSize,
  }
}),null,1))
await browser.close()
