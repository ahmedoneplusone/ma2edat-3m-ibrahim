// Capture the original web journey artwork, not a redesigned map.
const fs=require('fs'), path=require('path'), crypto=require('crypto');
const {chromium}=require(process.argv[2] || '/workspace/game/node_modules/playwright');
const out=path.resolve('Assets/_Game/Resources/Art/Web');
const template=fs.readFileSync(path.resolve('Assets/_Game/Resources/Art/Web/home-play.png.meta'),'utf8');
(async()=>{const browser=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
const page=await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:1.5});
await page.goto(process.argv[3] || 'http://127.0.0.1:3174/',{waitUntil:'networkidle'});await page.locator('[data-act=levels]').click();
await page.addStyleTag({content:`*,*::before,*::after{animation:none!important;transition:none!important} html,body,#stage,#view,#overlay{background:transparent!important} #street,#view>*{visibility:hidden!important} .sheet.journey{visibility:visible!important} .sheet.journey>*{visibility:hidden!important} .sheet.journey .capture,.sheet.journey .capture *{visibility:visible!important} .sheet.journey .capture .hide,.sheet.journey .capture .hide *{visibility:hidden!important}`});
async function snap(name,clip){const file=path.join(out,'journey-'+name+'.png');await page.screenshot({path:file,omitBackground:true,clip});let meta=file+'.meta';if(!fs.existsSync(meta))fs.writeFileSync(meta,template.replace(/guid: [0-9a-f]+/, 'guid: '+crypto.randomUUID().replaceAll('-','')));}
const full={x:65,y:22,width:714,height:330};
// Frame has no title or route; screenshot retains exact border and shadow.
await snap('frame',full);
await page.addStyleTag({content:'.sheet.journey{background:transparent!important;box-shadow:none!important;border-color:transparent!important}'});
const h=page.locator('.journey h2');await h.evaluate(e=>e.classList.add('capture'));
const names=['رحلة العربية','الحسين','السيدة زينب','العتبة','شبرا','وسط البلد','إمبابة','إسكندرية'];
for(let i=0;i<names.length;i++){await h.evaluate((e,t)=>e.textContent=t,names[i]);await snap('title-'+i,full)}
await h.evaluate(e=>e.classList.remove('capture'));
const close=page.locator('.journey .exit');await close.evaluate(e=>e.classList.add('capture'));await snap('close',full);await close.evaluate(e=>e.classList.remove('capture'));
const route=page.locator('.route');await route.evaluate(e=>{e.classList.add('capture');e.querySelectorAll('button').forEach(x=>x.classList.add('hide'))});
const routeClip={x:93,y:93,width:658,height:235};
await route.evaluate(e=>e.querySelector('svg').classList.add('hide'));
for(let i=0;i<7;i++){await route.evaluate((e,i)=>e.style.setProperty('--scene',`url(/art/lane${i}.webp)`),i);await page.waitForTimeout(80);await snap('route-'+i,routeClip)}
await route.evaluate(e=>e.querySelector('svg').classList.remove('hide'));
// Capture the two paths separately so they share the seven neighborhood backgrounds.
await route.evaluate(e=>{e.style.background='transparent';e.querySelectorAll('button').forEach(x=>x.classList.add('hide'))});
await snap('path-overview',routeClip);
const pathPoints='100,241.5 220,136.5 350,241.5 470,108.5 590,234.5 700,105 810,231 920,108.5';
await route.evaluate((e,p)=>e.querySelectorAll('polyline').forEach(x=>x.setAttribute('points',p)),pathPoints);
await snap('path-days',routeClip);
await route.evaluate(e=>e.classList.remove('capture'));
const stops=page.locator('.stop');const boxes=[];
for(let i=0;i<7;i++){const el=stops.nth(i), box=await el.boundingBox();const clip={x:Math.max(0,Math.floor(box.x)-8),y:Math.max(0,Math.floor(box.y)-8),width:Math.ceil(box.width)+16,height:Math.ceil(box.height)+20};boxes.push(clip);for(const state of ['future','current','past']){await el.evaluate((e,s)=>{e.className='stop capture '+(s==='past'?'':s);e.classList.remove('hide')},state);await snap('stop-'+i+'-'+state,clip);await el.evaluate(e=>{e.classList.remove('capture');e.classList.add('hide')})}}
fs.writeFileSync('Tools/art/journey-layout.json',JSON.stringify({full,routeClip,boxes},null,2)+'\n');await browser.close();
})().catch(e=>{console.error(e);process.exit(1)});
