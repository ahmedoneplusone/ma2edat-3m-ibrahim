import test from 'node:test'
import assert from 'node:assert/strict'
import { Breaks } from '../src/commerce'
function setup() {
  let last = ''
  const storage = {
    getItem: () => last,
    setItem: (_: string, v: string) => {
      last = v
    },
  }
  return { gate: new Breaks(storage), storage }
}
test('no ads on retries, failures, early shifts or ordinary days', async () => {
  const { gate } = setup()
  let calls = 0
  for (let d = 1; d <= 24; d++) {
    await gate.prepare(d, false, async () => {
      calls++
    })
    await gate.prepare(d, true, async () => {
      calls++
    })
  }
  assert.equal(calls, 4)
})
test('no delayed ads, no offline ads, no ads for owners or failed loads', async () => {
  const { gate } = setup()
  let resolve!: () => void
  const pending = gate.prepare(5, true, () => new Promise<void>((r) => (resolve = r)))
  assert.equal(gate.take(true, true), false)
  resolve()
  await pending
  assert.equal(gate.take(true, true), false)
  for (const [online, free] of [
    [false, true],
    [true, false],
  ]) {
    await gate.prepare(5, true, async () => {})
    assert.equal(gate.take(online, free), false)
  }
  await gate.prepare(5, true, async () => {
    throw Error()
  })
  assert.equal(gate.take(true, true), false)
})
test('cooldown survives restarts and two breaks cap a session', async (t) => {
  t.mock.timers.enable({ apis: ['Date'], now: 1000000 })
  const { gate, storage } = setup()
  const play = async (g: Breaks, d: number) => {
    await g.prepare(d, true, async () => {})
    return g.take(true, true)
  }
  assert.equal(await play(gate, 5), true)
  assert.equal(await play(new Breaks(storage), 10), false)
  t.mock.timers.tick(600000)
  assert.equal(await play(gate, 15), true)
  t.mock.timers.tick(600000)
  assert.equal(await play(gate, 20), false)
})
