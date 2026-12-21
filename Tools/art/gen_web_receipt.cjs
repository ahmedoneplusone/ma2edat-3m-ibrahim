// Capture the web game's receipt frame and static ledger labels without its dynamic values.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {chromium}=require(process.argv[2]||'/workspace/game/node_modules/playwright');
const out=path.resolve('Assets/_Game/Resources/Art/Web'),meta=fs.readFileSync(path.join(out,'home-play.png.meta'),'utf8');
(async()=>{const b=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});const p=await b.newPage({viewport:{width:844,height:390},deviceScaleFactor:2});
await p.route('**/src/main.ts',async r=>{const res=await r.fetch(),body=await res.text();await r.fulfill({response:res,body:body+'\nwindow.__parity={get game(){return game},summary,receipt};'})});
await p.goto(process.argv[3]||'http://127.0.0.1:3174/',{waitUntil:'networkidle'});await p.addStyleTag({content:'*,*::before,*::after{animation:none!important;transition:none!important}'});
await p.locator('[data-act=play]').click();await p.locator('[data-act=skipLesson]').click();await p.evaluate(()=>{const g=window.__parity.game;g.guests.fill(null);g.done=true;g.served=5;g.elapsed=55;g.coins=37;g.burnt=0;g.sales={foul:2};g.serviceTime=16;window.__parity.summary();window.__parity.receipt()});
await p.addStyleTag({content:'html,body,#stage,#view,#overlay{background:transparent!important}#stage *{visibility:hidden!important}#stage .cap,#stage .cap *{visibility:visible!important}#stage .cap .hide,#stage .cap .hide *{visibility:hidden!important}'});
const sheet=p.locator('.sheet.workshop');await sheet.evaluate(e=>{e.classList.add('cap');e.querySelector('.popular').classList.add('hide');e.querySelectorAll('.ledger strong').forEach(x=>x.classList.add('hide'))});
const f=path.join(out,'receipt-frame.png');await p.screenshot({path:f,omitBackground:true,clip:{x:125,y:0,width:594,height:390}});if(!fs.existsSync(f+'.meta'))fs.writeFileSync(f+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')));
await b.close()})().catch(e=>{console.error(e);process.exit(1)});
