import test from 'node:test'
import assert from 'node:assert/strict'
import { Shift, newPerks } from '../src/game'
import { migrate, specs, keys } from '../src/equipment'
import { complete } from '../src/economy'
test('existing upgrades and running pan timers transfer exactly once', () => {
  const w = {
    perks: migrate({ heat: 1, charm: 2, tips: 3 }, 3),
    timers: migrate({ heat: 1000 }, Number.MAX_SAFE_INTEGER),
    cash: 120,
  }
  assert.deepEqual(w.perks, { fries: 1, egg: 1, falafel: 1, tea: 2, foul: 3, greens: 0 })
  assert.ok(complete(w, 1001))
  assert.equal(complete(w, 1002), false)
  assert.deepEqual(migrate(w.perks, 3), { fries: 2, egg: 2, falafel: 2, tea: 2, foul: 3, greens: 0 })
})
test('each station upgrades independently and final rank speeds it up', () => {
  for (const key of keys) {
    const w = newPerks()
    w[key] = 1
    const g = new Shift(22, w)
    for (const k of ['fries', 'falafel', 'egg'] as const) {
      g.use(k)
      for (let i = 0; i < 45; i++) g.tick(0.1)
      assert.equal(g.stoves[k].amount, k === key ? 3 : 2)
    }
    for (const k of ['tea', 'foul', 'tomato', 'lettuce'] as const) {
      const gear = k === 'tomato' || k === 'lettuce' ? 'greens' : k
      assert.equal(g.supplies[k].capacity, specs(gear, 0).capacity + Number(key === gear))
    }
    assert.ok(specs(key, 3).duration < specs(key, 2).duration)
  }
})
test('four actual servings transfer individually and a new batch starts only after depletion', () => {
  for (const key of ['fries', 'egg', 'falafel'] as const) {
    const g = new Shift(22, newPerks(3))
    g.use(key)
    for (let i = 0; i < 28; i++) g.tick(0.1)
    for (let count = 4; count > 0; count--) {
      assert.equal(g.stoves[key].amount, count)
      g.plate(0)
      if (key !== 'egg') g.use('bread')
      g.use(key)
      assert.equal(g.plates[0], key)
      g.discard(0)
    }
    assert.equal(g.stoves[key].state, 'idle')
    g.use(key)
    assert.equal(g.stoves[key].state, 'cooking')
  }
})
test('upgraded dry trays refill to five, kettle to four and pot to seven', () => {
  for (const k of ['tea', 'foul', 'tomato', 'lettuce'] as const) {
    const g = new Shift(22, newPerks(3))
    const stock = g.supplies[k]
    stock.left = 0
    g.use(k)
    assert.equal(stock.remaining, stock.duration)
    for (let i = 0; i < 20; i++) g.tick(0.1)
    assert.equal(stock.left, k === 'foul' ? 7 : k === 'tea' ? 4 : 5)
  }
})
