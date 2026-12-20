// Capture original web home artwork, shadows, buttons and rays with transparent backgrounds at 2x.
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const { chromium } = require(process.argv[2]);
const url = process.argv[3], out = process.argv[4];
const template = fs.readFileSync(path.join(out, 'Text/btn_coach.png.meta'), 'utf8');
const definitions = [
  ['rays','.rays',true],['table','.table',false],['hero','.hero',false],['brand','.brand',false],
  ['pot','.still.pot',false],['basket','.still.stack',false],['tea','.still.tea',false],
  ['play','.actions [data-act="play"]',false],['levels','.actions [data-act="levels"]',false],
  ['shop','.actions [data-act="shop"]',false],['journal','.journal:not(.decorate)',false],['decorate','.journal.decorate',false],
];
(async()=>{
 const browser=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
 const page=await browser.newPage({viewport:{width:844,height:390},deviceScaleFactor:2});
 await page.goto(url,{waitUntil:'networkidle'});
 await page.addStyleTag({content:`*,*::before,*::after{animation:none!important;transition:none!important} html,body,#stage,#view{background:transparent!important} #street{visibility:hidden!important} #view>*{visibility:hidden!important} #view .capture,#view .capture *{visibility:visible!important} #view .spark,#view .steam,#view .capture small{visibility:hidden!important}`});
 const records={};
 for(const [name,selector,full] of definitions){
   await page.evaluate(()=>document.querySelectorAll('.capture').forEach(el=>el.classList.remove('capture')));
   const el=page.locator(selector).first();await el.evaluate(node=>node.classList.add('capture'));
   const box=await el.boundingBox();if(!box)throw Error('Missing '+selector);
   const clip=full?{x:0,y:0,width:844,height:390}:(()=>{const x=Math.max(0,Math.floor(box.x)-16),y=Math.max(0,Math.floor(box.y)-16);const right=Math.min(844,Math.ceil(box.x+box.width)+16),bottom=Math.min(390,Math.ceil(box.y+box.height)+24);return{x,y,width:right-x,height:bottom-y}})();
   const file=path.join(out,'Web','home-'+name+'.png');
   await page.screenshot({path:file,omitBackground:true,clip});
   const meta=file+'.meta';if(!fs.existsSync(meta))fs.writeFileSync(meta,template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',crypto.randomUUID().replaceAll('-','')));
   records[name]=clip;
 }
 fs.writeFileSync(path.join(__dirname,'home-layout.json'),JSON.stringify(records,null,2)+'\n');
 await browser.close();
})().catch(error=>{console.error(error);process.exit(1)});
