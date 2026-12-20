// Rasterize the web shop's own layout and Arabic labels for Unity; gameplay values remain live.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {chromium}=require(process.argv[2]||'/workspace/game/node_modules/playwright');
const dir=path.resolve('Assets/_Game/Resources/Art/Web');
const meta=fs.readFileSync(path.join(dir,'home-play.png.meta'),'utf8');
(async()=>{const b=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
const p=await b.newPage({viewport:{width:844,height:390},deviceScaleFactor:1.5});await p.goto(process.argv[3]||'http://127.0.0.1:3174/',{waitUntil:'networkidle'});await p.locator('[data-act=shop]').click();
await p.addStyleTag({content:`*,*::before,*::after{animation:none!important;transition:none!important} html,body,#stage,#view,#overlay{background:transparent!important} #stage *{visibility:hidden!important} #stage .sheet.store{visibility:visible!important} #stage .cap,#stage .cap *{visibility:visible!important} #stage .cap .hide,#stage .cap .hide *{visibility:hidden!important}`});
async function snap(name,clip){let f=path.join(dir,'shop-'+name+'.png');await p.screenshot({path:f,omitBackground:true,clip});if(!fs.existsSync(f+'.meta'))fs.writeFileSync(f+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')))}
const screen={x:130,y:0,width:584,height:390};await snap('frame',screen);
await p.addStyleTag({content:'.sheet.store{background:transparent!important;box-shadow:none!important;border-color:transparent!important}'});
for(const [name,selector] of [['title','.store h2'],['close','.store .exit']]){let a=p.locator(selector);await a.evaluate(x=>x.classList.add('cap'));await snap(name,screen);await a.evaluate(x=>x.classList.remove('cap'))}
const order=['fries','tea','foul','egg','falafel','greens'];let layout=[];
for(let page=0;page<2;page++){
 if(page)await p.locator('[data-act="gear:1"]').evaluate(e=>e.click());
 let tabs=p.locator('.gearTabs');await tabs.evaluate(x=>x.classList.add('cap'));await snap('tabs-'+page,screen);await tabs.evaluate(x=>x.classList.remove('cap'));
 for(let slot=0;slot<3;slot++){
  let card=p.locator('.perks>div').nth(slot),box=await card.boundingBox(),clip={x:Math.floor(box.x)-8,y:Math.floor(box.y)-8,width:Math.ceil(box.width)+16,height:Math.ceil(box.height)+16};layout.push({key:order[page*3+slot],...clip});
  let image=card.locator('img'),label=card.locator('b'),desc=card.locator('small').first();
  await image.evaluate(x=>x.classList.add('cap'));await label.evaluate(x=>x.classList.add('cap'));await snap('item-'+order[page*3+slot],clip);await image.evaluate(x=>x.classList.remove('cap'));await label.evaluate(x=>x.classList.remove('cap'));
  for(let rank=0;rank<4;rank++){
   let text=await p.evaluate(async({key,rank})=>(await import('/src/equipment.ts')).benefit(key,rank),{key:order[page*3+slot],rank});
   await desc.evaluate((x,t)=>{x.textContent=t;x.classList.add('cap')},text);await snap('desc-'+order[page*3+slot]+'-'+rank,clip);await desc.evaluate(x=>x.classList.remove('cap'));
  }
 }
}
// Reset the page after changing descriptions, so controls keep their original positions.
await p.locator('[data-act="gear:0"]').evaluate(e=>e.click());
// Take button shells and footer labels from a fixed card, leaving live prices and timers to Unity.
let card=p.locator('.perks>div').first(),box=await card.boundingBox(),clip={x:Math.floor(box.x)-8,y:Math.floor(box.y)-8,width:Math.ceil(box.width)+16,height:Math.ceil(box.height)+16};
let button=card.locator('button');await button.evaluate(x=>{for(const n of [...x.childNodes]){if(n.nodeType===Node.TEXT_NODE){const span=document.createElement('span');span.className='hide';span.textContent=n.textContent;n.replaceWith(span)}else if(n.nodeType===Node.ELEMENT_NODE)n.classList.add('hide')}x.classList.add('cap')});
for(const color of ['green','orange','locked']){await button.evaluate((x,c)=>x.className='cap '+c,color);await snap('button-'+color,clip)}
await button.evaluate(x=>{x.className='locked';x.innerHTML='<span class="cap">تمام</span>'});await snap('max-label',clip);
await button.evaluate(x=>{x.innerHTML='<span class="hide">تمام</span>'});let duration=card.locator('.duration');
for(const [name,value] of [['instant','فوري'],['max','أعلى مستوى'],['speed','تسريع']]){await duration.evaluate((x,t)=>{x.textContent=t;x.classList.add('cap')},value);await snap('footer-'+name,clip);await duration.evaluate(x=>x.classList.remove('cap'))}
fs.writeFileSync('Tools/art/web-shop-layout.json',JSON.stringify({screen,cards:layout},null,2)+'\n');await b.close();})().catch(e=>{console.error(e);process.exit(1)});
