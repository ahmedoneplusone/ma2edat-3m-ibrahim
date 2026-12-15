// Balance harness: plays every day with a sequential player and fails loudly when a
// day cannot be cleared, so a 56-day game cannot ship with only the first 24 checked.
import { days } from '../src/game'
import { play } from './player'

const repeats = Number(process.argv[2] ?? 100)
const latency = Number(process.argv[3] ?? 0.42)
const tier = Number(process.argv[4] ?? 1)
let seed = 17041
const random = () => (seed = (seed * 16807) % 2147483647) / 2147483647

let unwinnable: number[] = []
console.log('day,cleared,perfect,avgServed,avgLost,avgBurnt,avgCoins')
for (let day = 1; day <= days; day++) {
  let clear = 0,
    perfect = 0,
    served = 0,
    lost = 0,
    burnt = 0,
    coins = 0
  for (let pass = 0; pass < repeats; pass++) {
    const g = play(day, { tier, latency, random })
    if (!g.done) throw Error('player stuck on day ' + day)
    clear += Number(g.stars > 0)
    perfect += Number(g.stars === 3)
    served += g.served
    lost += g.lost
    burnt += g.burnt
    coins += g.coins
  }
  if (clear === 0) unwinnable.push(day)
  console.log(
    [day, clear / repeats, perfect / repeats, served / repeats, lost / repeats, burnt / repeats, (coins / repeats).toFixed(1)].join(','),
  )
}
if (unwinnable.length) {
  console.error('unwinnable days for this player: ' + unwinnable.join(','))
  process.exit(1)
}
