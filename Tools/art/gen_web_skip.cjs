// Capture the web time-skip sheet, equipment labels and all possible coin-cost buttons.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {chromium}=require(process.argv[2]||'/workspace/game/node_modules/playwright');
const dir=path.resolve('Assets/_Game/Resources/Art/Web');
const meta=fs.readFileSync(path.join(dir,'home-play.png.meta'),'utf8');
(async()=>{const b=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
const p=await b.newPage({viewport:{width:844,height:390},deviceScaleFactor:1.5});
await p.addInitScript(()=>{window.setInterval=()=>0;const perks={fries:1,tea:1,foul:1,egg:1,falafel:1,greens:1},timers={};for(const k of Object.keys(perks))timers[k]=Date.now()+300000;localStorage.setItem('ibrahim.cart.v1',JSON.stringify({day:1,cash:1000,perks,timers}))});
await p.goto(process.argv[3]||'http://127.0.0.1:3174/',{waitUntil:'networkidle'});
await p.addStyleTag({content:'*,*::before,*::after{animation:none!important;transition:none!important}'});await p.locator('[data-act=shop]').click();
await p.addStyleTag({content:`html,body,#stage,#view,#overlay{background:transparent!important} #stage *{visibility:hidden!important} #stage .cap,#stage .cap *{visibility:visible!important} #stage .cap .hide,#stage .cap .hide *{visibility:hidden!important}`});
async function snap(name){const f=path.join(dir,'skip-'+name+'.png');await p.screenshot({path:f,omitBackground:true,clip:{x:130,y:0,width:584,height:390}});if(!fs.existsSync(f+'.meta'))fs.writeFileSync(f+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')))}
let positions={};const keys=['fries','tea','foul','egg','falafel','greens'];
for(let i=0;i<keys.length;i++){
 if(i===3)await p.locator('[data-act="gear:1"]').evaluate(e=>e.click());
 await p.locator(`[data-act="rush:${keys[i]}"]`).evaluate(e=>e.click());
 const sheet=p.locator('.sheet.support'),first=sheet.locator('p').first(),timer=sheet.locator('#left25'),row=sheet.locator('.row');
 await timer.evaluate(e=>{e.textContent='5:00';e.classList.add('hide')});
 if(i===0){await sheet.evaluate(e=>e.classList.add('cap'));await first.evaluate(e=>e.classList.add('hide'));await row.evaluate(e=>e.classList.add('hide'));await snap('base');await sheet.evaluate(e=>e.classList.remove('cap'));await first.evaluate(e=>e.classList.remove('hide'));await row.evaluate(e=>e.classList.remove('hide'))}
 await first.evaluate(e=>e.classList.add('cap'));let box=await timer.boundingBox();positions[keys[i]]={x:box.x+box.width/2,y:box.y+box.height/2};await snap('label-'+keys[i]);await first.evaluate(e=>e.classList.remove('cap'));
 if(i===keys.length-1){const button=row.locator('[data-act^="skip:"]');await row.evaluate(e=>e.classList.add('cap'));
  for(let cost=0;cost<=29;cost++){await button.evaluate((e,n)=>e.textContent=n?'خلّص بـ '+n+' عملة':'خلّص مجانًا',cost);await snap('row-'+cost)}await row.evaluate(e=>e.classList.remove('cap'))}
 await sheet.locator('.exit').evaluate(e=>e.click());
}
fs.writeFileSync('Tools/art/web-skip-layout.json',JSON.stringify(positions,null,2)+'\n');await b.close();})().catch(e=>{console.error(e.message);process.exit(1)});
