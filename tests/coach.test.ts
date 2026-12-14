import test from 'node:test'
import assert from 'node:assert/strict'
import {intro,nextStep,unlocked} from '../src/coach'
import {Shift,days,newPerks,type Station} from '../src/game'
import {dishes} from '../src/specials'

test('all introductory orders can be served by following the indicated action',()=>{
 for(let day=1;day<=days;day++){
  if(!intro(day))continue
  for(const roll of [.02,.42,.93]){
   const g=new Shift(day,newPerks(),()=>roll)
   for(let n=0;n<32&&g.served<(day===1?2:1);n++){
    const slot=day===1?g.served:day===8||day===10?1:0
    const step=nextStep(g,slot)
    assert.ok(step,'day '+day+' '+JSON.stringify([g.plates,g.guests[slot]?.items]))
    const [a,k]=step.action.split(':')
    if(step.wait)g.tick(30,step.wait)
    else if(a==='use')g.use(k as Station)
    else if(a==='plate')g.plate(+k)
    else if(a==='feature')g.feature()
    else g.serve(+k)
    g.tick(60,'freeze')
   }
   assert.equal(g.elapsed,0)
   assert.equal(g.served,day===1?2:1,'day '+day)
  }
 }
})
test('lessons isolate the demonstrated timer and preserve patience',()=>{
 const g=new Shift(9)
 g.use('fries');g.use('tea')
 const patience=g.guests[0]!.patience
 g.tick(10,'tea')
 assert.equal(g.supplies.tea.left,2)
 assert.equal(g.stoves.fries.remaining,g.stoves.fries.duration)
 g.tick(10,'fries');g.tick(99,'freeze')
 assert.equal(g.stoves.fries.state,'ready')
 assert.equal(g.guests[0]!.patience,patience)
})
test('book unlocks specials and hints recognise a partly filled plate',()=>{
 assert.deepEqual(unlocked(1),['foul','fries'])
 for(const item of Object.keys(dishes))assert.ok(unlocked(days).some(x=>x===item))
 const g=new Shift(22)
 g.plates[1]='foulT'
 assert.equal(nextStep(g,0)?.action,'plate:1')
 g.plate(1)
 assert.equal(nextStep(g,0)?.action,'use:lettuce')
})
