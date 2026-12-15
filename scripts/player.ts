// A deliberately sequential player: no knowledge of later arrivals, no parallel cooking.
// It must handle everything a real player can do, featured dishes included, or the
// numbers it produces say more about the bot than about the game.
import { newPerks, Shift, type Station } from '../src/game'
import { recipe } from '../src/recipes'
import { dishes } from '../src/specials'

export type PlayOptions = { tier?: number; latency?: number; random?: () => number; regulars?: readonly number[] }

export function play(day: number, options: PlayOptions = {}) {
  const { tier = 1, latency = 0.42, regulars = [] } = options
  const random = options.random ?? Math.random
  const g = new Shift(day, newPerks(tier), random, false, false, regulars)
  const elapse = (n: number) => {
    while (n > 1e-6 && !g.done) {
      g.tick(Math.min(0.1, n))
      n -= 0.1
    }
    g.events.length = 0
  }
  const tap = (key: Station) => {
    g.use(key)
    elapse(latency)
  }
  for (let turn = 0; turn < 400 && !g.done; turn++) {
    const target = g.guests.filter((guest) => guest !== null).sort((a, b) => a.patience - b.patience)[0]
    if (!target) {
      elapse(0.2)
      continue
    }
    const item = target.items[0]
    const steps = recipe(item)
    const ix = item === 'bowl' || item === 'egg' ? 2 : 0
    if (item !== 'tea' && g.plates[ix] && !(g.plates[ix] === 'loaf' && steps[0] === 'bread')) {
      g.discard(ix)
      elapse(0.55)
    }
    if (g.selected !== ix) {
      g.plate(ix)
      elapse(latency)
    }
    for (const k of steps) {
      if (g.done || !g.guests.includes(target)) break
      if (k === 'bread' && g.plates[ix] === 'loaf') continue
      if (k === 'fries' || k === 'egg' || k === 'falafel') {
        const stove = g.stoves[k]
        if (stove.state === 'burnt') tap(k)
        if (stove.state === 'idle') tap(k)
        if (stove.state === 'cooking') elapse(stove.remaining + 0.13)
      }
      if (k === 'tea' || k === 'foul' || k === 'tomato' || k === 'lettuce') {
        const supply = g.supplies[k]
        if (!supply.left) {
          tap(k)
          elapse(supply.remaining + 0.13)
        }
      }
      tap(k)
    }
    // Featured dishes are finished with a separate action, not a station tap.
    if (item in dishes) {
      g.feature()
      elapse(latency)
    }
    if (item !== 'tea') {
      g.serve(ix)
      elapse(latency)
    }
  }
  return g
}
