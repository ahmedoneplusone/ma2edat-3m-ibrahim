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
