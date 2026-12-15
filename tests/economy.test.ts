import test from 'node:test'
import assert from 'node:assert/strict'
import { upgrade, complete, credit, grantReward, skipCost, remaining } from '../src/economy'
import { newPerks } from '../src/game'
const base = () => ({ cash: 2000, perks: newPerks(), timers: {}, receipts: [] })
test('instant first rank and parallel offline work survive reload and settle once', () => {
  const w = base()
  for (const k of ['fries', 'foul'] as const) {
    assert.ok(upgrade(w, k, false, 1000))
    assert.equal(w.perks[k], 1)
    assert.ok(upgrade(w, k, false, 1000))
    assert.equal(upgrade(w, k, false, 1000), false)
  }
  const copy = JSON.parse(JSON.stringify(w))
  assert.equal(remaining(copy, 'foul', 31000), 60)
  assert.equal(complete(copy, 90000), false)
  assert.ok(complete(copy, 91000))
  assert.equal(complete(copy, 91001), false)
  assert.deepEqual(copy.perks, { ...newPerks(), fries: 2, foul: 2 })
  assert.equal(copy.cash, 1550)
})
test('skip charges once, never overspends and last 15 seconds are free', () => {
  const w = base()
  // banded ladder: under 2:00 -> 50, up to 3:30 -> 100, above -> 150; rank adds a fee
  assert.deepEqual([300, 211, 210, 120, 119, 16, 15, 0].map((l) => skipCost(l, 1)), [150, 150, 100, 100, 50, 50, 0, 0])
  assert.deepEqual([300, 210, 119, 16, 15].map((l) => skipCost(l, 2)), [200, 150, 100, 100, 0])
  // a skip must never cost more than the upgrade it finishes, or skipping stops being a choice
  assert.ok(skipCost(300, 2) < 320)
  upgrade(w, 'fries', false, 100)
  upgrade(w, 'fries', false, 100)
  const cash = w.cash
  assert.ok(upgrade(w, 'fries', true, 100))
  assert.equal(w.cash, cash - 50)
  assert.equal(upgrade(w, 'fries', true, 100), false)
  upgrade(w, 'fries', false, 100)
  w.cash = 0
  assert.equal(upgrade(w, 'fries', true, 100), false)
  assert.ok(upgrade(w, 'fries', true, 285100))
  assert.equal(w.perks.fries, 3)
  assert.equal(upgrade(w, 'fries', false, 300100), false)
})
test('a backwards clock jump neither finishes nor rewinds a timer', () => {
  const w = base()
  upgrade(w, 'fries', false, 1000)
  upgrade(w, 'fries', false, 1000)
  assert.equal(remaining(w, 'fries', 31000), 60)
  assert.equal(remaining(w, 'fries', 1000), 90)
  assert.equal(remaining(w, 'fries', 31000), 60)
  assert.equal(complete(w, 1000), false)
  assert.equal(remaining(w, 'fries', 61000), 30)
  assert.equal(complete(w, 91000), true)
  assert.equal(w.perks.fries, 2)
})
test('receipt and balance roll back together, redelivery grants exactly once', () => {
  const w = base()
  assert.equal(
    credit(w, 'abc', 400, () => false),
    false,
  )
  assert.deepEqual(w, base())
  assert.ok(credit(w, 'abc', 400, () => true))
  assert.ok(credit(w, 'abc', 400, () => false))
  assert.equal(
    credit(w, 'xyz', 999, () => true),
    false,
  )
  assert.equal(w.cash, 2400)
})

test('a rewarded view pays 50 once, and a second view pays again', () => {
  const w = base()
  assert.equal(grantReward(w, 'ad:1', 50, () => true), true)
  assert.equal(w.cash, 2050)
  assert.equal(grantReward(w, 'ad:1', 50, () => true), true)
  assert.equal(w.cash, 2050)
  assert.equal(grantReward(w, 'ad:2', 50, () => true), true)
  assert.equal(w.cash, 2100)
  assert.equal(grantReward(w, '', 50, () => true), false)
  const before = w.cash
  assert.equal(grantReward(w, 'ad:3', 50, () => false), false)
  assert.equal(w.cash, before)
})
