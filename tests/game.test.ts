import {dishes,type Dish} from '../src/specials'
import test from 'node:test'
import assert from 'node:assert/strict'
import { newPerks, Shift, days, makeMenu, type Order } from '../src/game'
import { Director } from '../src/audio'
const time = (g: Shift, n: number) => {
  for (let i = 0; i < n * 10; i++) g.tick(0.1)
}
test('tutorial waits indefinitely, splits bread onto free plates and pays exactly once', () => {
  const g = new Shift(1)
  time(g, 120)
  assert.equal(g.left, 90)
  g.use('bread')
  assert.deepEqual(g.plates, ['loaf', 'loaf', ''])
  g.use('foul')
  g.plate(0)
  assert.equal(g.served, 0)
  g.serve(0)
  g.serve(0)
  assert.equal(g.served, 1)
  assert.equal(g.coins, 14)
  time(g, 2)
  assert.equal(Boolean(g.guests[0]), false)
  time(g, 0.4)
  assert.equal(g.guests[0]?.id, 3)
})
test('fryer has a deadline, can burn and recover, provides two servings', () => {
  const g = new Shift(1)
  g.use('fries')
  time(g, 4)
  assert.equal(g.stoves.fries.amount, 2)
  time(g, 16)
  assert.equal(g.burnt, 1)
  g.use('fries')
  g.use('fries')
  g.use('bread')
  time(g, 4)
  g.use('fries')
  g.plate(1)
  g.use('fries')
  assert.deepEqual(g.plates, ['fries', 'fries', ''])
  assert.equal(g.stoves.fries.state, 'idle')
})
test('lost guests can end a shift, no late rewards or late spawns', () => {
  const g = new Shift(1)
  g.use('bread')
  time(g, 50)
  assert.ok(g.done)
  assert.equal(g.stars, 0)
  g.use('foul')
  g.plate(0)
  time(g, 60)
  assert.equal(g.coins, 0)
  assert.equal(g.events.filter((e) => e.kind === 'end').length, 1)
})
test('multi item tickets pay only at completion', () => {
  const g = new Shift(9)
  g.guests[0]!.items = ['tea', 'friesT']
  g.use('tea')
  time(g, 3)
  g.use('tea')
  assert.equal(g.coins, 0)
  g.use('fries')
  time(g, 4)
  g.use('bread')
  g.use('fries')
  g.use('tomato')
  g.guest(0)
  assert.equal(g.served, 1)
  assert.equal(g.plates[0], '')
})
test('mix accepts either filling first', () => {
  for (const order of [
    ['fries', 'foul'],
    ['foul', 'fries'],
  ] as const) {
    const g = new Shift(5)
    g.use('bread')
    g.use('fries')
    time(g, 4)
    for (const f of order) g.use(f)
    assert.equal(g.plates[0], 'mix')
  }
})
test('orders respect unlocks', () => {
  for (let d = 1; d <= days; d++) {
    for (const t of makeMenu(d).flat()) {
      if (t.endsWith('T')) assert.ok(d >= 3)
      if (t.startsWith('mix')) assert.ok(d >= 5)
      if (t === 'bowl') assert.ok(d >= 7)
      if (t.startsWith('falafel')) assert.ok(d >= 9)
    }
  }
})
for(const rank of [0,3])test('all campaign days can be cleared with equipment rank '+rank, () => {
  for (let day = 1; day <= days; day++) {
    let seed = day
    const g = new Shift(
      day,
      newPerks(rank),
      () => (seed = (seed * 16807) % 2147483647) / 2147483647,
    )
    const restock = (k: keyof typeof g.supplies) => {
      if (!g.supplies[k].left) {
        g.use(k)
        time(g, g.supplies[k].duration)
      }
    }
    const useStock = (k: keyof typeof g.supplies) => {
      restock(k)
      g.use(k)
    }
    const make = (item: Order) => {
      if(item in dishes){
        const need=dishes[item as Dish][1]
        const i=need==='loaf'||need==='falafel'?0:2
        g.plate(i)
        if(need==='tea'){restock('tea');g.feature();return}
        if(i===0&&!g.plates[i])g.use('bread')
        if(i===2&&g.plates[i])g.discard(i)
        if(need==='bowl')useStock('foul')
        if(need==='egg'||need==='falafel'){
          if(g.stoves[need].state==='burnt')g.use(need)
          if(g.stoves[need].state==='idle'){g.use(need);time(g,rank?2.7:4.4)}
          g.use(need)
        }
        g.feature()
        assert.equal(g.plates[i],item)
        g.serve(i)
        return
      }
      if (item === 'tea') {
        restock('tea')
        g.use('tea')
        return
      }
      if (item === 'egg' || item.startsWith('foulEgg')) {
        const i = item === 'egg' ? 2 : 0
        if (g.plates[i] && item === 'egg') g.discard(i)
        g.plate(i)
        if (item.startsWith('foulEgg')) {
          if (!g.plates[i]) g.use('bread')
          useStock('foul')
        }
        if (g.stoves.egg.state === 'idle') {
          g.use('egg')
          time(g,rank?2.7:4.4)
        }
        g.use('egg')
        if (item.includes('A')) g.use('tahini')
        if (item.includes('H')) g.use('chili')
        assert.equal(g.plates[i], item)
        g.serve(i)
        return
      }
      const i = item === 'bowl' ? 2 : 0
      if (item !== 'bowl' && !g.plates[i]) {
        g.plate(i)
        g.use('bread')
      }
      if (g.plates[i] === 'loaf' && item === 'bowl') g.discard(i)
      g.plate(i)
      if (item.startsWith('foul') || item === 'bowl' || item.startsWith('mix')) useStock('foul')
      if (item.startsWith('fries') || item.startsWith('mix') || item.startsWith('falafel')) {
        const k = item.startsWith('falafel') ? 'falafel' : 'fries'
        if(g.stoves[k].state==='burnt')g.use(k)
        if (g.stoves[k].state === 'idle') {
          g.use(k)
          time(g,rank?2.7:4.4)
        }
        g.use(k)
      }
      if (item.includes('L')) useStock('lettuce')
      if (item.endsWith('T')) useStock('tomato')
      if (item.includes('A')) g.use('tahini')
      if (item.includes('H')) g.use('chili')
      assert.equal(g.plates[i], item)
      g.serve(i)
    }
    for (let i = 0; !g.done && i < 500; i++) {
      const guest = g.guests.filter((p) => p !== null).sort((a, b) => a.patience - b.patience)[0]
      if (guest) make(guest.items[0])
      time(g, 0.1)
    }
    assert.ok(rank?g.stars===3:g.stars>0, 'day ' + day + ' lost ' + g.lost + ' burnt ' + g.burnt + ' left ' + g.left)
    assert.equal(g.done, true)
  }
})
test('speech priority, cooldown, variant rotation and scene reset', () => {
  const d = new Director()
  assert.equal(d.choose('start', 0), 'yalla')
  d.record('start', 0, 1.33)
  assert.equal(d.choose('paid', 0.5), undefined)
  assert.equal(d.choose('arrive', 2), undefined)
  assert.equal(d.choose('combo', 4), 'ya_waly')
  d.record('combo', 4, 1.8)
  assert.equal(d.choose('burn', 4.2), 'ya_sater_ya_rab')
  d.record('burn', 4.2, 2.2)
  assert.equal(d.choose('lost', 4.5), undefined)
  assert.equal(d.choose('burn', 9), undefined)
  assert.equal(d.choose('combo', 13), 'ya_waly_1')
  d.record('combo', 13, 1.8)
  assert.equal(d.choose('perfect', 13.1), 'madad_win')
  d.record('perfect', 13.1, 7)
  assert.equal(d.choose('arrive', 18), undefined)
  d.reset()
  assert.equal(d.choose('start', 18), 'yalla')
})
test('boiled eggs hold, transfer separately and combine with ful', () => {
  const g = new Shift(6)
  g.guests[0]!.items = ['foulEgg', 'egg']
  g.use('egg')
  time(g, 6)
  assert.equal(g.stoves.egg.amount, 2)
  g.use('bread')
  g.use('foul')
  g.use('egg')
  assert.equal(g.plates[0], 'foulEgg')
  assert.equal(g.stoves.egg.amount, 1)
  g.guest(0)
  g.plate(2)
  g.use('egg')
  assert.equal(g.plates[2], 'egg')
  assert.equal(g.stoves.egg.state, 'idle')
  g.guest(0)
  assert.equal(g.served, 1)
})
test('two cups per kettle cycle, no lost tea without an order', () => {
  const g = new Shift(2, undefined, () => 0.95)
  g.guests[0]!.items = ['tea', 'tea']
  g.use('tea')
  time(g, 1)
  g.use('tea')
  assert.ok(g.supplies.tea.remaining < 2.1)
  assert.equal(g.guests[0]!.items.length, 2)
  time(g, 2)
  g.use('tea')
  assert.equal(g.guests[0]!.items.length, 1)
  assert.equal(g.supplies.tea.left, 1)
  g.use('tea')
  assert.equal(g.supplies.tea.left, 0)
  assert.equal(g.supplies.tea.remaining, 0)
  assert.equal(g.served, 1)
  g.guests.forEach((c) => {
    if (c) c.items = ['foul']
  })
  g.use('tea')
  time(g, 3)
  g.use('tea')
  assert.equal(g.supplies.tea.left, 2)
})
test('refills only start on an empty station tap and do not auto-transfer', () => {
  const g = new Shift(3)
  for (let i = 0; i < 5; i++) {
    g.plates[0] = 'loaf'
    g.plate(0)
    g.use('foul')
    if (i < 3) g.use('tomato')
  }
  for (const k of ['tomato', 'foul'] as const) {
    assert.equal(g.supplies[k].left, 0)
    assert.equal(g.supplies[k].remaining, 0)
    g.use(k)
  }
  time(g, 2)
  assert.equal(g.supplies.tomato.left, 3)
  assert.equal(g.supplies.foul.left, 0)
  time(g, 1)
  assert.equal(g.supplies.foul.left, 5)
  assert.equal(g.plates[0], 'foul')
})
test('selecting food never sells it or redirects ingredients to a different plate', () => {
  const g = new Shift(6)
  g.guests[0]!.items = ['foul']
  g.plates[0] = 'foul'
  g.plates[1] = 'loaf'
  g.plate(0)
  g.use('foul')
  assert.equal(g.served, 0)
  assert.equal(g.plates[1], 'loaf')
  assert.equal(g.supplies.foul.left, 5)
  g.use('tomato')
  assert.equal(g.plates[0], 'foulT')
})
test('regulars rotate through fourteen portraits without repeating a face in the opening queue', () => {
  const faces = new Set<number>()
  for (let day = 1; day <= 12; day++) {
    const g = new Shift(day)
    const ids = g.guests.map((c) => c!.face)
    assert.equal(new Set(ids).size, 3)
    ids.forEach((id) => faces.add(id))
  }
  assert.equal(faces.size, 14)
})
test('a free sandwich is mandatory, has no patience deadline and earns no cash', () => {
  const g = new Shift(8)
  g.started = true
  const guest = g.guests[1]!
  time(g, 5)
  assert.equal(guest.patience, guest.max)
  g.served = g.config.goal
  assert.equal(g.stars, 0)
  g.plates[0] = 'foul'
  g.serve(0)
  assert.equal(g.guests[1], null)
  assert.equal(g.coins, 0)
  assert.ok(g.stars > 0)
})
test('driver has a shorter wait and one clear order', () => {
  const g = new Shift(10)
  assert.deepEqual(g.guests[1]?.items, ['fries'])
  assert.ok(g.guests[1]!.max < g.config.patience)
})
test('sauces unlock gradually and stay on the chosen sandwich in either order', () => {
  for (const meal of ['falafel', 'fries', 'foul'] as const) {
    const g = new Shift(16)
    g.plates[0] = 'egg'
    g.use('chili')
    assert.equal(g.plates[0], 'egg')
    g.plates[1] = meal
    g.plate(1)
    g.use('chili')
    g.use('tomato')
    g.use('tahini')
    g.use('chili')
    assert.equal(g.plates[1], meal + 'AHT')
    assert.equal(g.plates[0], 'egg')
  }
  const early = new Shift(10)
  early.plates[0] = 'foul'
  early.use('tahini')
  assert.equal(early.plates[0], 'foul')
  for (const cue of ['win', 'perfect', 'finale'] as const)
    assert.equal(new Director().choose(cue, 0), 'madad_win')
})
test('lettuce uses three portions, blocks duplicates and refills on demand', () => {
  const g = new Shift(19)
  for (let i = 0; i < 3; i++) {
    g.plates[i] = 'fries'
    g.plate(i)
    g.use('lettuce')
    if (i < 2) g.use('lettuce')
    assert.equal(g.plates[i], 'friesL')
    assert.equal(g.supplies.lettuce.left, 2 - i)
  }
  time(g, 3)
  assert.equal(g.supplies.lettuce.left, 0)
  g.use('lettuce')
  time(g, 1)
  assert.equal(g.supplies.lettuce.left, 0)
  time(g, 1)
  assert.equal(g.supplies.lettuce.left, 3)
  g.plates[1] = 'foul'
  g.plate(1)
  g.use('tomato')
  g.use('lettuce')
  assert.equal(g.plates[1], 'foulLT')
})
test('new meals ease into combinations and cap topping and side load', () => {
  let seed = 19
  for (let day = 1; day <= 24; day++)
    for (let trial = 0; trial < 75; trial++) {
      const orders = makeMenu(day, () => (seed = (seed * 16807) % 2147483647) / 2147483647)
      for (const order of orders) {
        const item = order[0],
          count = item.match(/[AHLT]/g)?.length ?? 0
        assert.ok(count <= 2)
        if (count === 2) assert.equal(order.length, 1)
        if (item.includes('L')) {
          assert.ok(day >= 19)
          if (day <= 20) {
            assert.equal(count, 1)
            assert.equal(order.length, 1)
          }
        }
        if (item.includes('A')) assert.ok(day >= 11)
        if (item.includes('H')) assert.ok(day >= 14)
      }
    }
})
test('one four-second warning per batch and boiled eggs keep safely', () => {
  const g = new Shift(4)
  g.use('fries')
  g.use('egg')
  time(g, 21)
  assert.equal(g.events.filter((e) => e.kind === 'warning').length, 1)
  assert.equal(g.stoves.fries.state, 'ready')
  time(g, 4)
  assert.equal(g.stoves.fries.state, 'burnt')
  assert.equal(g.stoves.egg.state, 'ready')
  assert.equal(g.events.filter((e) => e.kind === 'warning').length, 1)
})
test('a spare pita half leaves space for a boiled egg or bowl when opening bread again', () => {
  const g = new Shift(7)
  g.use('bread')
  g.plates[0] = ''
  g.plate(0)
  g.use('bread')
  assert.deepEqual(g.plates, ['loaf', 'loaf', ''])
  g.plate(2)
  g.use('egg')
  time(g, 5)
  g.use('egg')
  assert.equal(g.plates[2], 'egg')
})
test('only an unfinished shift with player actions needs exit confirmation', () => {
  const g = new Shift(1)
  assert.equal(g.hasUnsavedShift, false)
  g.use('bread')
  assert.equal(g.hasUnsavedShift, true)
  time(g, 300)
  assert.equal(g.done, true)
  assert.equal(g.hasUnsavedShift, false)
})
test('misplaced lettuce suggests the matching sandwich without spending or moving it', () => {
  const g = new Shift(19)
  g.plates[1] = 'foul'
  g.use('lettuce')
  assert.equal(g.events.at(-1)?.slot, 1)
  assert.equal(g.selected, 0)
  assert.equal(g.plates[1], 'foul')
  g.plate(1)
  g.use('lettuce')
  g.use('lettuce')
  assert.match(String(g.events.at(-1)?.value), /موجودة/)
  assert.equal(g.supplies.lettuce.left, 2)
})
test('plate preview follows urgency and gift priority, while explicit guest taps stay direct', () => {
  const g = new Shift(19)
  for (const guest of g.guests) {
    guest!.items = ['foul']
    guest!.special = undefined
    guest!.patience = 15
  }
  g.guests[2]!.patience = 2
  g.plates[0] = 'foul'
  assert.equal(g.recipient(0), 2)
  assert.equal(g.recipient(1), -1)
  g.guests[1]!.special = 'gift'
  assert.equal(g.recipient(0), 1)
  g.serve(0)
  assert.equal(g.guests[1], null)
  g.plates[0] = 'foul'
  assert.equal(g.recipient(0), 2)
  g.guest(0)
  assert.equal(g.guests[0], null)
  assert.ok(g.guests[2])
})
test('results explain charity, timeouts, missed customers and lost perfect ratings', () => {
  const g = new Shift(8)
  g.served = g.config.goal
  assert.match(g.resultTip, /الصدقة/)
  g.guests[1] = null
  assert.match(g.resultTip, /لكل الزباين/)
  g.served = g.menu.length
  g.burnt = 1
  assert.match(g.resultTip, /يتحرق/)
  g.burnt = 0
  assert.match(g.resultTip, /مبسوطة/)
  g.served = 0
  g.elapsed = g.config.seconds
  assert.match(g.resultTip, /الوقت خلص/)
})
test('direct tea service waits for boiling, respects tapped guest and keeps mixed orders intact', () => {
  const g = new Shift(8)
  g.guests[0]!.items = ['tea']
  g.guests[2]!.items = ['fries', 'tea']
  g.use('tea')
  g.guest(0)
  assert.equal(g.served, 0)
  time(g, 3.1)
  g.guest(2)
  assert.equal(g.supplies.tea.left, 2)
  g.plates[0] = 'fries'
  g.guest(2)
  assert.ok(g.canPourFor(2))
  g.guest(2)
  assert.equal(g.guests[2], null)
  assert.equal(g.supplies.tea.left, 1)
  assert.ok(g.canPourFor(0))
  g.guest(0)
  assert.equal(g.supplies.tea.left, 0)
  assert.equal(g.served, 2)
})

test('approaching customers cannot lose patience or receive food before stopping', () => {
  const g = new Shift(2)
  g.guests[0]!.items = ['tea']
  g.guests[1]!.items = ['fries']
  g.guests[2]!.items = ['foul']
  const patience = g.guests[0]!.patience
  g.approach[0] = 1.7
  g.supplies.tea.left = 2
  g.use('tea')
  g.guest(0)
  time(g, 1)
  assert.equal(g.guests[0]!.patience, patience)
  assert.equal(g.supplies.tea.left, 2)
  assert.equal(g.canPourFor(0), false)
  time(g, 1)
  assert.ok(g.canPourFor(0))
  assert.equal(g.events.filter(e=>e.kind==='atCart').length,1)
  g.guest(0)
  assert.equal(g.supplies.tea.left, 1)
})

test('endless keeps serving beyond one menu, ends after three losses and preserves day rules',()=>{
 const g=new Shift(1,newPerks(),()=>.3,true)
 g.use("bread")
 for(let n=0;n<12;n++){
   const i=g.guests.findIndex(Boolean)
   if(i<0){time(g,2.5);continue}
   const item=g.guests[i]!.items[0]
   if(item==='tea')throw Error()
   g.plates[0]=item;g.guest(i)
 }
 assert.ok(g.served>5 && !g.done)
 g.use('bread');time(g,130)
 assert.ok(g.done)
 assert.equal(g.lost,3)
})
test('fast orders earn an extra three coins, gifts never pay or expire',()=>{
 const g=new Shift(32)
 g.use('bread');g.use('foul');g.guest(1)
 assert.equal(g.coins,0)
 assert.equal(g.perfect,0)
 g.plates[0]='pickles';g.guest(0)
 assert.equal(g.perfect,1)
 assert.equal(g.coins,17)
})
