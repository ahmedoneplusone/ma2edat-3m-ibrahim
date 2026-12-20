// Capture the web cart-expansion sheet, unlock-count labels, and both toggle states.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {chromium}=require(process.argv[2]||'/workspace/game/node_modules/playwright');
const dir=path.resolve('Assets/_Game/Resources/Art/Web');
const meta=fs.readFileSync(path.join(dir,'home-play.png.meta'),'utf8');
(async()=>{const b=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
async function open(unlocked){let p=await b.newPage({viewport:{width:844,height:390},deviceScaleFactor:1.5});
 if(unlocked)await p.addInitScript(()=>localStorage.setItem('ibrahim.cart.v1',JSON.stringify({day:9,stars:[3,3,3,3,3,3,3,3]})));
 await p.goto(process.argv[3]||'http://127.0.0.1:3174/',{waitUntil:'networkidle'});
 await p.addStyleTag({content:'*,*::before,*::after{animation:none!important;transition:none!important}'});
 await p.locator('[data-act=shop]').click();await p.locator('[data-act=extension]').click();
 await p.addStyleTag({content:`html,body,#stage,#view,#overlay{background:transparent!important} #stage *{visibility:hidden!important} #stage .cap,#stage .cap *{visibility:visible!important} #stage .cap .hide,#stage .cap .hide *{visibility:hidden!important}`});return p}
async function snap(p,name){const f=path.join(dir,'expansion-'+name+'.png');await p.screenshot({path:f,omitBackground:true,clip:{x:130,y:0,width:584,height:390}});if(!fs.existsSync(f+'.meta'))fs.writeFileSync(f+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')))}
let p=await open(false),sheet=p.locator('.sheet.workshop'),row=p.locator('.workshop .row');
await sheet.evaluate(x=>x.classList.add('cap'));await row.evaluate(x=>x.classList.add('hide'));await snap(p,'locked-base');await sheet.evaluate(x=>x.classList.remove('cap'));await row.evaluate(x=>x.classList.remove('hide'));
const strong=row.locator('strong');for(let left=1;left<=24;left++){await strong.evaluate((e,n)=>{e.textContent='فاضل '+n+' نجمة على التوسعة';e.classList.add('cap')},left);await snap(p,'left-'+left);await strong.evaluate(e=>e.classList.remove('cap'))}await p.close();
p=await open(true);sheet=p.locator('.sheet.workshop');row=p.locator('.workshop .row');
await sheet.evaluate(x=>x.classList.add('cap'));await row.evaluate(x=>x.classList.add('hide'));await snap(p,'open-base');await sheet.evaluate(x=>x.classList.remove('cap'));await row.evaluate(x=>x.classList.remove('hide'));
let btn=row.locator('button');for(const [name,text] of [['open','وسّع العربية'],['shrink','رجّع التلات أطباق']]){await btn.evaluate((e,t)=>{e.textContent=t;e.classList.add('cap')},text);await snap(p,'button-'+name);await btn.evaluate(e=>e.classList.remove('cap'))}
await b.close();})().catch(e=>{console.error(e);process.exit(1)});
