// Capture the web recipe book's frame, mastery badges and Arabic preparation notes.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),{execFileSync}=require('child_process');
const {chromium}=require(process.argv[2]||'/workspace/game/node_modules/playwright');
const dir=path.resolve('Assets/_Game/Resources/Art/Web');
const meta=fs.readFileSync(path.join(dir,'home-play.png.meta'),'utf8');
const notes={bread:'افتح العيش وحط الحشو قبل أي إضافات',egg:'اسلق البيض، ولما يستوي دوس تاني عشان تنقله',fried:'اقلي الأول، ولما تستوي دوس تاني عشان تحطها في العيش',bowl:'حط الفول في طبق من غير عيش',tea:'اغلي الميّه واستنى البخار، وبعدها صبّ لكل زبون',aubergine:'عيش وبعده باذنجان',cheese:'عيش وبعده جبنة',pickles:'اختار طبق فاضي ودوس مخلّل',mint:'اغلي البراد ودوس نعناع بدل الشاي',oilbeans:'طبق فول وبعده زيت حار',shakshuka:'بيضة في طبق وبعدها شكشوكة',stuffed:'سندوتش طعمية وبعده الحشوة',moussaka:'اختار طبق فاضي ودوس مسقعة',alex:'طبق فول وبعده خلطة إسكندرية',sahlab:'اغلي البراد ودوس سحلب بدل الشاي'};
(async()=>{let b=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});let p=await b.newPage({viewport:{width:844,height:390},deviceScaleFactor:1.5});
await p.goto(process.argv[3]||'http://127.0.0.1:3174/',{waitUntil:'networkidle'});await p.addStyleTag({content:'*,*::before,*::after{animation:none!important;transition:none!important}'});await p.locator('[data-act=settings]').click();await p.locator('[data-act="book:0"]').click();
await p.addStyleTag({content:'html,body,#stage,#view,#overlay{background:transparent!important} #stage *{visibility:hidden!important} #stage .cap,#stage .cap *{visibility:visible!important} #stage .hide,#stage .hide *{visibility:hidden!important}'});
async function snap(name){let f=path.join(dir,'book-'+name+'.png');await p.screenshot({path:f,omitBackground:true,clip:{x:125,y:0,width:594,height:390}});if(!fs.existsSync(f+'.meta'))fs.writeFileSync(f+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')))}
const sheet=p.locator('.sheet.recipe');await sheet.evaluate(e=>{e.classList.add('cap');e.querySelector('.medal').classList.add('hide');e.querySelectorAll('article>* , .row small').forEach(x=>x.classList.add('hide'))});await snap('frame');
await sheet.evaluate(e=>e.classList.remove('cap'));
const medal=p.locator('.medal');for(let i=0;i<4;i++){await medal.evaluate((e,i)=>{e.className='medal rank'+i+' cap';e.querySelector('b').textContent=['بتتعلّم','صنايعي','أسطى','معلّم'][i];e.querySelector('meter').classList.add('hide');e.querySelector('b[dir]').classList.add('hide')},i);await snap('rank-'+i)}await medal.evaluate(e=>e.classList.remove('cap'));
const note=p.locator('article p');for(const [id,value] of Object.entries(notes)){await note.evaluate((e,v)=>{e.classList.remove('hide');e.classList.add('cap');e.textContent=v},value);await snap('note-'+id)}
await note.evaluate(e=>e.classList.remove('cap'));
const title=p.locator('article small');const bases={foul:'ساندوتش فول',fries:'ساندوتش بطاطس',falafel:'ساندوتش طعمية',mix:'فول وبطاطس',foulEgg:'فول بالبيض'};
const toppings=[['L','خس'],['T','طماطم'],['A','طحينة'],['H','شطة']];
for(const [base,label] of Object.entries(bases))for(let bits=0;bits<16;bits++){
  if(base==='foulEgg' && (bits&3))continue;
  const selected=toppings.filter((_,i)=>bits&(1<<i));let suffix=['A','H','L','T'].filter(k=>selected.some(x=>x[0]===k)).join('');
  await title.evaluate((e,v)=>{e.classList.remove('hide');e.classList.add('cap');e.textContent=v},[label,...selected.map(x=>x[1])].join(' + '));await snap('name-'+base+suffix)
}
await title.evaluate(e=>e.classList.remove('cap'));
const arrow=p.locator('.recipeSteps em').first();await arrow.evaluate(e=>{e.parentElement.classList.remove('hide');e.classList.add('cap')});
const rect=await arrow.boundingBox(), file=path.join(dir,'book-arrow.png');
await p.screenshot({path:file,omitBackground:true,clip:{x:Math.floor(rect.x),y:Math.floor(rect.y),width:Math.ceil(rect.width)+1,height:Math.ceil(rect.height)+1}});
if(!fs.existsSync(file+'.meta'))fs.writeFileSync(file+'.meta',meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.randomUUID().replaceAll('-','')));
// These pieces contain only ink; trim the transparent canvas to avoid loading dozens of full-screen textures.
execFileSync('python3',[path.resolve('Tools/art/trim_web_book.py'),dir]);
await b.close()})().catch(e=>{console.error(e.message);process.exit(1)});
