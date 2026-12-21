// Capture the original web how-to-play sheet at the shared landscape reference size.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {chromium}=require(process.argv[2]||'/workspace/game/node_modules/playwright');
(async()=>{const b=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
const p=await b.newPage({viewport:{width:844,height:390},deviceScaleFactor:1.5});
await p.goto(process.argv[3]||'http://127.0.0.1:3174/',{waitUntil:'networkidle'});
await p.addStyleTag({content:'*,*::before,*::after{animation:none!important;transition:none!important}'});
await p.locator('[data-act=settings]').click();await p.locator('[data-act=help]').click();
await p.addStyleTag({content:'html,body,#stage,#view,#overlay{background:transparent!important} #stage *{visibility:hidden!important} #stage .cap,#stage .cap *{visibility:visible!important}'});
await p.locator('.sheet.how').evaluate(e=>e.classList.add('cap'));
const dir=path.resolve('Assets/_Game/Resources/Art/Web'),file=path.join(dir,'help-sheet.png');
await p.screenshot({path:file,omitBackground:true,clip:{x:125,y:0,width:594,height:390}});
if(!fs.existsSync(file+'.meta')){let meta=fs.readFileSync(path.join(dir,'home-play.png.meta'),'utf8');fs.writeFileSync(file+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')))}
await b.close()})().catch(e=>{console.error(e.message);process.exit(1)});
