import {test} from 'node:test'
import assert from 'node:assert/strict'
import {mastery,record} from '../src/progress'
import {friendship} from '../src/friends'
test('rank promotions happen once per recipe family, independent from friendship',()=>{
 const counts:Record<string,number>={}
 for(let i=1;i<=51;i++)assert.equal(!!record(counts,i%2?'foulT':'foulAL'),[5,20,50].includes(i))
 record(counts,'foulEgg')
 assert.deepEqual(counts,{foul:51,foulEgg:1})
 assert.equal(mastery(51).rank,3)
 assert.deepEqual([0,1,2,3,7].map(v=>friendship(v).rank),[0,1,1,2,3])
})
import {weeklyState} from '../src/progress'
test('weekly reward survives Saturday rollover without repeat payout',()=>{
 const s={week:0,weeklyCount:0,prizes:0}
 const friday=new Date(2026,11,18,23,59)
 const w=weeklyState(s,friday,100)
 assert.ok(w.earned)
 const saved={week:w.week,weeklyCount:w.count,prizes:w.prizes}
 assert.equal(weeklyState(saved,friday,2).earned,false)
 const next=weeklyState(saved,new Date(2026,11,19))
 assert.equal(next.count,0)
 assert.equal(next.prizes,w.prizes)
 assert.notEqual(next.id,w.id)
})
import {Shift} from '../src/game'
test('rush has three waves and exits at 60s without campaign progress',()=>{
 const g=new Shift(3,undefined,()=>.2,true,true)
 g.use('bread')
 for(let i=0;i<60;i++){
   assert.equal(g.wave,1+Math.floor(i/20))
   assert.ok(!g.done)
   g.tick(1)
 }
 assert.ok(g.done)
 assert.equal(g.events.filter(e=>e.kind==='wave').length,2)
})
import {weather,sky} from '../src/weather'
test('weather respects early training and season',()=>{
 assert.equal(sky(weather(1,2)),'')
 assert.match(sky(weather(8,1)),/ellipse/)
 assert.equal(weather(7,3),'spring')
 assert.equal(weather(7,6),'summer')
})
test('fourth plate can be selected and served, spare kettle waits then refills',()=>{
 const g=new Shift(2)
 g.expand();g.expand()
 g.plate(3);g.use('bread');g.use('foul')
 assert.equal(g.plates[3],'foul')
 g.guests[1]!.items=['foul']
 g.plate(0);g.guest(1)
 assert.equal(g.plates[3],'')
 g.use('tea');g.boilReserve();g.tick(5)
 assert.equal(g.reserve,'full')
 g.supplies.tea.left=1;g.guest(0)
 assert.equal(g.reserve,'empty')
 assert.equal(g.supplies.tea.left,2)
})
test('receipt includes real tips, wait and wasted portions',()=>{
 const g=new Shift(1)
 g.use('bread');g.use('foul');g.tick(2);g.serve(0)
 assert.equal(g.serviceTime,2)
 assert.equal(g.tips,5)
 assert.equal(g.bestseller,'foul')
 g.discard(1);g.use('fries');g.tick(5);g.tick(18)
 assert.equal(g.wasted,3)
})
