// Capture one- and two-item customer recipe sheet frames from the web game.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {chromium}=require(process.argv[2]||'/workspace/game/node_modules/playwright');
(async()=>{const b=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});const p=await b.newPage({viewport:{width:844,height:390},deviceScaleFactor:1.5});await p.goto(process.argv[3]||'http://127.0.0.1:3174/',{waitUntil:'networkidle'});await p.addStyleTag({content:'*,*::before,*::after{animation:none!important;transition:none!important}'});await p.locator('[data-act=play]').first().click();let skip=p.locator('[data-act=skipLesson]');if(await skip.count())await skip.click();await p.waitForTimeout(2400);await p.locator('[data-act^="guest:"]').first().click();
await p.addStyleTag({content:'html,body,#stage,#view,#overlay{background:transparent!important} #stage *{visibility:hidden!important} #stage .cap,#stage .cap *{visibility:visible!important} #stage .hide,#stage .hide *{visibility:hidden!important}'});
const sheet=p.locator('.sheet.recipe');await sheet.evaluate(e=>{e.classList.add('cap');e.querySelectorAll('article>*').forEach(x=>x.classList.add('hide'))});
const dir=path.resolve('Assets/_Game/Resources/Art/Web'),meta=fs.readFileSync(path.join(dir,'home-play.png.meta'),'utf8');
async function save(name,clip){let file=path.join(dir,name+'.png');await p.screenshot({path:file,omitBackground:true,clip});if(!fs.existsSync(file+'.meta'))fs.writeFileSync(file+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')))}
for(const n of [1,2]){if(n===2)await sheet.locator('article').first().evaluate(e=>e.after(e.cloneNode(true)));await save(`order-help-${n}`,{x:125,y:0,width:594,height:390})}
await sheet.locator('h2').evaluate(e=>e.textContent='على حسابنا');await save('order-help-gift-2',{x:125,y:0,width:594,height:390});
await sheet.locator('article').last().evaluate(e=>e.remove());await save('order-help-gift-1',{x:125,y:0,width:594,height:390});
await sheet.evaluate(e=>e.classList.remove('cap'));const note=sheet.locator('article small');
for(const [key,text] of Object.entries({tea_wait:'الميّه بتغلي، استنى لحد ما البخار يطلع',tea_ready:'الشاي جاهز، دوس على البرّاد عشان تصبّ',tea_empty:'دوس على البرّاد عشان تغلي الميّه',egg:'اسلق البيض واختار طبق فاضي',bowl:'اختار طبق فاضي من غير عيش'})){
 await note.evaluate((e,t)=>{e.classList.remove('hide');e.classList.add('cap');e.textContent=t},text);const r=await note.boundingBox();await save('order-note-'+key,{x:Math.floor(r.x)-2,y:Math.floor(r.y)-2,width:Math.ceil(r.width)+4,height:Math.ceil(r.height)+4});
}
await b.close()})().catch(e=>{console.error(e.message);process.exit(1)});
