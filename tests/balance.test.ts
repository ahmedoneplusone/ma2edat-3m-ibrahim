import test from 'node:test'
import assert from 'node:assert/strict'
import { days } from '../src/game'
import { play } from '../scripts/player'

const seedOf = () => {
  let seed = 17041
  return () => (seed = (seed * 16807) % 2147483647) / 2147483647
}

test('every day of the campaign is winnable for a competent player', () => {
  for (let day = 1; day <= days; day++) {
    const g = play(day, { tier: 1, latency: 0.42, random: seedOf() })
    assert.ok(g.done, `day ${day} never finished`)
    assert.ok(g.stars > 0, `day ${day} cannot be cleared`)
  }
})

test('a slow player still gets through the opening district, so early days are not a wall', () => {
  for (let day = 1; day <= 8; day++) {
    const g = play(day, { tier: 1, latency: 1.3, random: seedOf() })
    assert.ok(g.done, `day ${day} never finished`)
    assert.ok(g.stars > 0, `day ${day} cannot be cleared even slowly`)
  }
})
