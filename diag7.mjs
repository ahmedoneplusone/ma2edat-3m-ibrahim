import { chromium } from 'playwright'
const browser = await chromium.launch()
const page = await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2,hasTouch:true,isMobile:true})
await page.goto('http://localhost:3000/')
await page.evaluate(()=>{localStorage.setItem('ibrahim.cart.v1',JSON.stringify({counts:{},week:0,weeklyCount:0,prizes:0,expanded:true,finish:0,cash:420,ready:0,rushBest:0,best:0,seen:Array(14).fill(0),daily:'',adDay:'',adCount:0,timers:{},receipts:[],day:12,stars:Array(56).fill(0).map((_,i)=>i<11?3:0),perks:{fries:1,tea:0,foul:2,egg:0,falafel:0,greens:0},levels:{voice:1,music:1,sfx:1,street:1},settings:{battery:false,haptics:true,cloud:false,music:false,voice:false,sfx:false,street:false}}));localStorage.setItem('cart.lesson.12','done')})
await page.reload(); await page.waitForTimeout(600)
await page.locator('[data-act="shop"]').last().tap({force:true}); await page.waitForTimeout(1000)
const scan = () => page.evaluate(()=>{
  const rr=(e)=>{const b=e.getBoundingClientRect();return {x:+b.x.toFixed(1),y:+b.y.toFixed(1),w:+b.width.toFixed(1),h:+b.height.toFixed(1),b:+b.bottom.toFixed(1),r:+b.right.toFixed(1)}}
  const sheet=document.querySelector('.sheet.store')
  const cards=[...document.querySelectorAll('.store .cards > .card')].map(card=>{
    const g=(sel)=>{const e=card.querySelector(sel);return e?rr(e):null}
    const p={art:g('.artBox'),title:g('b'),sub:g('small'),stars:g('.stars'),price:g('button'),chip:g('.chip')}
    const overlaps=[]
    const list=[['art','title'],['title','sub'],['sub','stars'],['stars','price'],['price','chip']]
    for(const [a,b] of list) if(p[a]&&p[b]&&p[b].y < p[a].b) overlaps.push(a+'/'+b+':'+(p[b].y-p[a].b).toFixed(1))
    const kb=rr(card)
    for(const k of ['art','title','sub','stars','price','chip']){
      if(!p[k]) continue
      if(p[k].x<kb.x-0.1||p[k].r>kb.r+0.1||p[k].y<kb.y-0.1||p[k].b>kb.b+0.1) overlaps.push(k+' outside card')
    }
    return {name:(card.querySelector('b')||{}).textContent, overlaps, gaps:{'title->sub':+(p.sub.y-p.title.b).toFixed(1),'sub->stars':+(p.stars.y-p.sub.b).toFixed(1),'price->chip':+(p.chip.y-p.price.b).toFixed(1)}, chipFont:getComputedStyle(card.querySelector('.chip')).fontSize, cardH:kb.h}
  })
  const seg=document.querySelector('.store .seg'), funds=document.querySelector('.store .funds')
  return {sheet:rr(sheet), cards, funds:rr(funds), seg:rr(seg), gapFundsSeg:+(rr(seg).y-rr(funds).b).toFixed(1), gapSegCards:+(rr(document.querySelector('.store .cards')).y-rr(seg).b).toFixed(1), sheetToCardBottom:+(rr(sheet).b-rr(document.querySelector('.store .cards > .card')).b).toFixed(1)}
})
console.log('PAGE0', JSON.stringify(await scan(),null,1))
await page.locator('[data-act="gear:1"]').last().tap({force:true}); await page.waitForTimeout(700)
console.log('PAGE1', JSON.stringify(await scan(),null,1))
await page.locator('[data-act="extension"]').last().tap({force:true}); await page.waitForTimeout(900)
console.log('EXT', JSON.stringify(await page.evaluate(()=>{
  const rr=(e)=>{const b=e.getBoundingClientRect();return {x:+b.x.toFixed(1),y:+b.y.toFixed(1),w:+b.width.toFixed(1),h:+b.height.toFixed(1),b:+b.bottom.toFixed(1)}}
  const s=document.querySelector('.sheet.workshop')
  return {sheet:rr(s), art:rr(document.querySelector('.extArt')), hist:rr(document.querySelector('.history')), row:rr(document.querySelector('.row')), btn:(document.querySelector('[data-act="expand"]')?rr(document.querySelector('[data-act="expand"]')):null), btnText:(document.querySelector('[data-act="expand"]')||{}).textContent, body:s.innerText.slice(0,200)}
}),null,1))
await page.screenshot({path:'/downloads/AUD2_ext.png'})
await browser.close()
