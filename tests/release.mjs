import {chromium} from 'playwright'
import {preview} from 'vite'
import assert from 'node:assert/strict'
const n=Number(process.argv[2])
const server=await preview({preview:{port:3899,host:'127.0.0.1'}})
const b=await chromium.launch({executablePath:process.env.CHROMIUM||'/usr/bin/chromium'})
try{
const p=await b.newPage({viewport:{width:720,height:360},isMobile:true,hasTouch:true})
const errors=[]
p.on('pageerror',e=>errors.push(e.message))
await p.addInitScript(()=>{
 const key='ibrahim.cart.v1'
 if(!localStorage.getItem(key))localStorage.setItem(key,JSON.stringify({day:56,counts:{foul:24},seen:[12,0,7,0,0,0,0,12],stars:Array(55).fill(3),settings:{battery:true,voice:false,music:false}}))
})
if(n===46)await p.addInitScript(()=>{let frames=[],time=performance.now();window.requestAnimationFrame=f=>frames.push(f);window.advance=n=>{for(let i=0;i<n*10;i++){time+=100;const fs=frames;frames=[];fs.forEach(f=>f(time))}};localStorage.setItem("ibrahim.cart.v1",JSON.stringify({day:1,settings:{battery:true,voice:false}}))})
await p.goto(server.resolvedUrls.local[0])
const act=k=>p.locator('[data-act="'+k+'"]').last()
const tap=async k=>{await act(k).tap({timeout:3000,force:k==='play'});await p.waitForTimeout(300)}
const snap=async()=>p.screenshot({path:'/tmp/cart'+n+'.png'})
if(n===37){
 await tap('decorate');await tap('finish:2');await snap();await tap('applyFinish')
 await p.reload();await tap('play')
 assert.equal(await p.locator('#stage').getAttribute('data-finish'),'2')
}
if(n===38){
 await tap('levels');await snap();await tap('page:3');assert.equal(await act('day:26').count(),1);await tap('day:26');assert.equal(await p.locator('#stage.playing').count(),1)
}
if(n===39){
 await tap('journal');await tap('friend:0');await snap();assert.equal(await p.locator('.met').count(),3);await tap('close');await tap('friend:1');assert.equal(await p.locator('.met').count(),0)
}
if(n===40){
 await tap('settings');await tap('book:0');await snap();assert.equal(await p.locator('.rank2 meter').getAttribute('value'),'24');await tap('book:1');assert.equal(await p.locator('.rank0 meter').getAttribute('value'),'0')
}
if(n===41){
 await tap('journal');await snap();await p.locator('.weekly').tap();await p.waitForTimeout(400);assert.equal(await act('applyFinish').count(),0);await p.screenshot({path:'/tmp/locked41.png'})
}
if(n===42){
 await tap('journal');await tap('blitz');await p.waitForTimeout(2000);await snap();assert.equal(await p.locator('#time').innerText(),'1:00');await tap('use:bread');await p.waitForTimeout(1300);assert.notEqual(await p.locator('#time').innerText(),'1:00')
}
if(n===43){
 await tap('play');await p.waitForTimeout(1900);await tap('street');await snap();assert.ok(await p.locator('#street ellipse animate[attributeName="rx"]').count()>=14)
}
if(n===44){
 await tap("journal");await tap("blitz");await p.waitForTimeout(2800);await snap()
 for(const [a,b] of [[".plate",".station.bread"],[".station.bread","#guide"],[".station.fries","#guide"]]){const x=await p.locator(a).first().boundingBox(),y=await p.locator(b).boundingBox();assert.ok(x.y+x.height<y.y,JSON.stringify([a,b,x,y]))}
 await p.setViewportSize({width:568,height:320});await p.waitForTimeout(300);await p.screenshot({path:"/tmp/small44.png"})
 await tap("use:bread");await p.waitForTimeout(400);await p.screenshot({path:"/tmp/full44.png"})
}
if(n===45){
 await tap('shop');await tap('extension');await tap('expand');await tap('close');await tap('close');await tap('play');await p.waitForTimeout(2100);await tap('plate:3');await tap('use:bread');await tap('reserve');await snap();assert.equal(await act('plate:3').getAttribute('data-food'),'loaf');assert.equal(await act('reserve').getAttribute('data-state'),'boiling')
}
if(n===46){
 await p.evaluate(()=>{const click=k=>document.querySelector('[data-act="'+k+'"]').click();click('play');click('skipLesson');advance(4);click('use:bread');click('use:foul');advance(2);click('serve:0');advance(95)})
 await p.waitForTimeout(400);await p.screenshot({path:'/tmp/end46.png'});await tap('receipt');await snap();assert.match(await p.locator('.popular').innerText(),/فول/);await tap('close');assert.equal(await act('receipt').count(),1)
}
if(n===47){
 await p.evaluate(()=>localStorage.setItem('ibrahim.cart.v1',JSON.stringify({day:1,settings:{battery:true,voice:false}})));await p.reload()
 await tap('journal');await tap('blitz');await p.waitForTimeout(2400);await snap();await tap('use:bread');await tap('use:foul');assert.equal(await act('plate:0').getAttribute('data-food'),'foul');await tap('serve:0');assert.equal(await p.locator('.ladleFront img').getAttribute('src'),'/art/joy.webp');await p.screenshot({path:'/tmp/joy47.png'})
}
if(n===48){
 await p.evaluate(()=>localStorage.setItem('ibrahim.cart.v1',JSON.stringify({day:1,settings:{battery:true,voice:false}})));await p.reload()
 await tap('journal');await tap('blitz');await p.waitForTimeout(2600);await tap('use:bread');await tap('use:foul');await tap('serve:0');await snap()
 const tag=await p.locator('.quickPay').boundingBox(),hud=await p.locator('.day').boundingBox()
 assert.ok(tag.y>hud.y+hud.height&&tag.x+tag.width<hud.x)
 assert.match(await p.locator('.quickPay').innerText(),/٣/)
}
if(n===49){
 await tap('play');await p.waitForTimeout(2300);await tap('street')
 for(const [name,line] of [['cat','سمسم'],['bus','كرسي'],['bread','عيش'],['chef','معلّم']]){
  const rect=await p.locator(name==='chef'?'.cookHost:not(.ladleFront)':'[data-secret="'+name+'"]').boundingBox()
  await p.touchscreen.tap(rect.x+rect.width/2,name==='chef'?rect.y+rect.height*.23:rect.y+rect.height*.48)
  await p.waitForTimeout(420)
  if(name==='cat')await snap()
  assert.ok((await p.locator('.hello').innerText({timeout:1500})).includes(line),name)
  await p.waitForTimeout(680)
 }
 assert.equal(await p.locator('#gold').innerText(),'0')
}
if(n===50){
 await tap('journal');await tap('blitz');await p.waitForTimeout(2700)
 const actor=p.locator('.guest').nth(1)
 const before=await actor.getAttribute('data-gaze')
 await tap('plate:2');assert.notEqual(await actor.getAttribute('data-gaze'),before)
 await snap()
}
if(n===51){
 await tap('journal');await tap('blitz');await p.waitForTimeout(2100);await tap('use:bread')
 await act('use:foul').tap();assert.equal(await p.locator('.assembly.foul i').count(),5)
 await p.waitForTimeout(210);await p.screenshot({path:'/tmp/scoop51.png'})
 await act('use:tahini').tap();await p.waitForTimeout(180);await snap();assert.equal(await act('plate:0').getAttribute('data-food'),'foulA')
 await p.waitForTimeout(600);assert.equal(await p.locator('.assembly').count(),0)
}
if(n===52){
 await tap('journal');await tap('blitz');await p.waitForSelector('.cookHost[data-welcome]',{timeout:6500});await snap();assert.equal(await p.locator('.cookHost[data-welcome]').count(),2)
}
// next
assert.deepEqual(errors,[])
}finally{await b.close();server.httpServer.close()}
