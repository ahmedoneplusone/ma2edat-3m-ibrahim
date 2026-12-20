// Capture the original web settings and pause sheets with iOS controls visible.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {chromium}=require(process.argv[2]||'/workspace/game/node_modules/playwright');
const dir=path.resolve('Assets/_Game/Resources/Art/Web');
const meta=fs.readFileSync(path.join(dir,'home-play.png.meta'),'utf8');
(async()=>{const b=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
async function open(paused){const p=await b.newPage({viewport:{width:844,height:390},deviceScaleFactor:1.5});
 await p.addInitScript(()=>{window.webkit={messageHandlers:{cart:{postMessage(){}}}}});
 await p.goto(process.argv[3]||'http://127.0.0.1:3174/',{waitUntil:'networkidle'});
 await p.addStyleTag({content:'*,*::before,*::after{animation:none!important;transition:none!important}'});
 if(paused){await p.locator('[data-act=play]').first().click();await p.locator('[data-act=skipLesson]').click();await p.locator('[data-act=pause]').click()}
 else await p.locator('[data-act=settings]').click();
 await p.addStyleTag({content:`html,body,#stage,#view,#overlay{background:transparent!important} #stage *{visibility:hidden!important} #stage .cap,#stage .cap *{visibility:visible!important} #stage .cap .hide,#stage .cap .hide *{visibility:hidden!important}`});return p}
async function snap(p,name,clip={x:145,y:0,width:554,height:390}){const f=path.join(dir,'settings-'+name+'.png');await p.screenshot({path:f,omitBackground:true,clip});if(!fs.existsSync(f+'.meta'))fs.writeFileSync(f+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')))}
for(const mode of ['home','pause']){const p=await open(mode==='pause'),sheet=p.locator('.sheet.prefs'),options=sheet.locator('.options'),row=sheet.locator('.row');
 await sheet.evaluate(e=>e.classList.add('cap'));await options.evaluate(e=>e.classList.add('hide'));await row.evaluate(e=>e.classList.add('hide'));await snap(p,mode+'-base');await sheet.evaluate(e=>e.classList.remove('cap'));await options.evaluate(e=>e.classList.remove('hide'));await row.evaluate(e=>e.classList.remove('hide'));
 await options.evaluate(e=>{e.classList.add('cap');e.querySelectorAll('.switch,input').forEach(x=>x.classList.add('hide'))});await snap(p,mode+'-labels');await options.evaluate(e=>{e.classList.remove('cap');e.querySelectorAll('.switch,input').forEach(x=>x.classList.remove('hide'))});
 await row.evaluate(e=>e.classList.add('cap'));await snap(p,mode+'-actions');await row.evaluate(e=>e.classList.remove('cap'));
 if(mode==='home'){const sw=options.locator('.switch').first();for(const state of ['on','off']){await sw.evaluate((e,s)=>e.className='switch cap '+(s==='on'?'on':''),state);await snap(p,'switch-'+state,{x:428,y:93,width:50,height:30})}}
 await p.close();}
await b.close();})().catch(e=>{console.error(e.message);process.exit(1)});
