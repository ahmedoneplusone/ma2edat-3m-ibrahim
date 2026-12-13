// A deliberately sequential player. No knowledge of later arrivals or parallel cooking.
import { Shift, type Station } from '../src/game'
import { recipe } from '../src/recipes'
const repeats = Number(process.argv[2] ?? 100)
const latency = Number(process.argv[3] ?? 0.42)
const tier = Number(process.argv[4] ?? 1)
let seed = 17041
function random() {
  return (seed = (seed * 16807) % 2147483647) / 2147483647
}
console.log('day,cleared,perfect,avgServed,avgLost,avgBurnt')
for (let day = 1; day <= 24; day++) {
  let clear = 0,
    perfect = 0,
    served = 0,
    lost = 0,
    burnt = 0
  for (let pass = 0; pass < repeats; pass++) {
    const g = new Shift(day, { heat: tier, charm: tier, tips: 0 }, random)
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
    for (let turn = 0; turn < 200 && !g.done; turn++) {
      const target = g.guests.filter((g) => g !== null).sort((a, b) => a.patience - b.patience)[0]
      if (!target) {
        elapse(0.2)
        continue
      }
      const item = target.items[0],
        steps = recipe(item)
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
          const st = g.stoves[k]
          if (st.state === 'burnt') tap(k)
          if (st.state === 'idle') tap(k)
          if (st.state === 'cooking') elapse(st.remaining + 0.13)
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
      if (item !== 'tea') {
        g.serve(ix)
        elapse(latency)
      }
    }
    if (!g.done) throw Error('stuck on ' + day)
    clear += Number(g.stars > 0)
    perfect += Number(g.stars === 3)
    served += g.served
    lost += g.lost
    burnt += g.burnt
  }
  console.log(
    [day, clear / repeats, perfect / repeats, served / repeats, lost / repeats, burnt / repeats].join(
      ',',
    ),
  )
}
