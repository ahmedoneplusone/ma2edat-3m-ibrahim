import {chromium,webkit} from 'playwright'
import assert from 'node:assert/strict'
const browser=process.env.ENGINE==='webkit'?await webkit.launch():await chromium.launch({executablePath:process.env.CHROMIUM})
try{
 const p=await browser.newPage({viewport:{width:720,height:360},isMobile:true,hasTouch:true})
 const errors=[]
 p.on('pageerror',e=>errors.push(e.message))
 const by=k=>p.locator('[data-act="'+k+'"]').last()
 const tap=async k=>{await by(k).tap({timeout:3500,force:k==='play'});await p.waitForTimeout(300)}
 const shot=async name=>{if(process.env.SHOTS)await p.screenshot({path:process.env.SHOTS+'/'+name+'.png'})}
 await p.goto(process.env.BASE_URL)
 await tap('play')
 await shot('intro')
 await tap('learn')
 await p.waitForSelector('.bread.point')
 await shot('bread')
 await tap('use:fries')
 assert.equal(await by('use:fries').getAttribute('data-state'),'idle')
 await tap('use:bread')
 await tap('use:foul')
 await shot('serve')
 await tap('serve:0')
 await tap('use:fries')
 await p.waitForSelector('.fries.point',{timeout:7000})
 await shot('fries')
 await tap('pause')
 await shot('pause')
 await tap('book:0')
 await shot('book')
 await tap('book:1')
 await tap('close')
 await tap('close')
 await tap('use:fries')
 await tap('serve:1')
 assert.equal(await p.locator('.skipCoach').count(),0)
 await p.waitForSelector('.point',{timeout:11000})
 assert.deepEqual(errors,[])
 console.log('Guided day 1, pause, recipes and idle hints passed')
}finally{await browser.close()}
