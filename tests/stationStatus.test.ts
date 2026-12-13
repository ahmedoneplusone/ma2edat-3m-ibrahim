import test from 'node:test'
import assert from 'node:assert/strict'
import { Shift } from '../src/game'
import { panStatus } from '../src/stationStatus'

test('pan descriptions distinguish empty, busy, ready, last serving and cleanup', () => {
  const g = new Shift(22)
  const status = () => panStatus('fries', g.stoves.fries)
  assert.match(status(), /القلي/)
  g.use('fries')
  assert.match(status(), /بتستوي/)
  for (let i = 0; i < 40; i++) g.tick(0.1)
  assert.match(status(), /حصتين/)
  g.use('bread')
  g.use('fries')
  assert.match(status(), /آخر حصة/)
  g.stoves.fries.remaining = 0.05
  g.tick(0.1)
  assert.match(status(), /تنضّف/)
  g.use('fries')
  assert.match(status(), /القلي/)
})
