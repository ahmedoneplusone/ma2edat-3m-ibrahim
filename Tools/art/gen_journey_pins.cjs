// Capture the web's round day buttons, retaining a readable lock at phone size.
const fs=require('fs'), path=require('path'), crypto=require('crypto');
const {chromium}=require(process.argv[2] || '/workspace/game/node_modules/playwright');
const dir=path.resolve('Assets/_Game/Resources/Art/Web');
const template=fs.readFileSync(path.join(dir,'home-play.png.meta'),'utf8');
(async()=>{
 const browser=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
 const page=await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2});
 await page.goto(process.argv[3] || 'http://127.0.0.1:3174/',{waitUntil:'networkidle'});
 await page.locator('[data-act=levels]').click(); await page.locator('[data-act="page:0"]').click();
 await page.addStyleTag({content:`*,*::before,*::after{animation:none!important;transition:none!important} html,body,#stage,#view,#overlay{background:transparent!important} #stage *{visibility:hidden!important} #stage .pin-capture,#stage .pin-capture *{visibility:visible!important}`});
 const button=page.locator('.dayPin').first(); const box=await button.boundingBox();
 const clip={x:Math.floor(box.x)-8,y:Math.floor(box.y)-8,width:Math.ceil(box.width)+16,height:Math.ceil(box.height)+20};
 const lock=await page.locator('.dayPin.locked svg.lock').first().evaluate(e=>e.outerHTML);
 for(const state of ['green','blue','locked']){
   await button.evaluate((e,{state,lock})=>{e.className='dayPin '+state+' pin-capture';e.innerHTML=state==='locked'?lock:'';const svg=e.querySelector('svg');if(svg){svg.style.width='24px';svg.style.height='24px';}}, {state,lock});
   const file=path.join(dir,'journey-day-'+state+'.png');await page.screenshot({path:file,omitBackground:true,clip});
   if(!fs.existsSync(file+'.meta'))fs.writeFileSync(file+'.meta',template.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')));
 }
 const back=page.locator('.backRoute'); await back.evaluate(e=>e.classList.add('pin-capture'));
 const b=await back.boundingBox(), bc={x:Math.floor(b.x)-7,y:Math.floor(b.y)-7,width:Math.ceil(b.width)+14,height:Math.ceil(b.height)+16};
 const backFile=path.join(dir,'journey-back.png');await page.screenshot({path:backFile,omitBackground:true,clip:bc});
 if(!fs.existsSync(backFile+'.meta'))fs.writeFileSync(backFile+'.meta',template.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')));
 console.log(JSON.stringify({back:bc}));
 await browser.close();
})().catch(e=>{console.error(e);process.exit(1)});
