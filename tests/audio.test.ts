import test from 'node:test'
import assert from 'node:assert/strict'
import { Mixer } from '../src/audio'

test('chef speech follows playback, including pre-roll and delayed ended events', () => {
  const mixer = new Mixer({ voice: true, sfx: true })
  const clock = { currentTime: 10 }
  mixer.ctx = clock as AudioContext
  mixer.voice = { node: { buffer: { duration: 2 } } } as typeof mixer.voice
  mixer.director.record('burn', 10, 2.11)
  assert.equal(mixer.audibleCue, null)
  clock.currentTime = 10.12
  assert.equal(mixer.audibleCue, 'burn')
  clock.currentTime = 12.12
  assert.equal(mixer.audibleCue, null)
})

test('simultaneous visitors share a quiet, rotating footstep track', () => {
  const mixer = new Mixer({ voice: false, sfx: true })
  const clock = { currentTime: 0 }
  mixer.ctx = clock as AudioContext
  const played: string[] = []
  Object.assign(mixer, { source: (name: string) => played.push(name) })
  for (const t of [0, 0, 0.12, 0.34, 0.48, 0.58, 0.84, 0.98]) {
    clock.currentTime = t
    mixer.effect('step')
  }
  assert.deepEqual(played, ['step1', 'step2', 'step0'])
})

test('customer greetings rotate on the matching portrait and never animate Ibrahim', () => {
  const mix = new Mixer({ voice: true, sfx: true })
  const clock = { currentTime: 1 }
  mix.ctx = clock as AudioContext
  mix.inStreet = true
  const played: string[] = []
  let finish = () => {}
  for (const key of ['v1_order_0', 'v1_order_1']) mix.buffers.set(key, { duration: 1 } as AudioBuffer)
  Object.assign(mix, {
    source(name: string) {
      played.push(name)
      return {
        node: {
          addEventListener(_: string, done: () => void) {
            finish = done
          },
        },
      }
    },
  })
  assert.equal(mix.customer(99, 'order'), undefined)
  assert.equal(mix.customer(1, 'order'), 1)
  assert.equal(mix.audibleCue, null)
  assert.equal(mix.customer(1, 'order'), undefined)
  finish()
  clock.currentTime = 4
  assert.equal(mix.customer(1, 'order'), 1)
  assert.equal(new Set(played).size, 2)
  finish()
  clock.currentTime = 7
  mix.settings.voice = false
  assert.equal(mix.customer(1, 'order'), undefined)
})

test('serving a customer fades only their own line and preserves chef alerts', () => {
  const mix = new Mixer({ voice: true, sfx: true })
  mix.ctx = { currentTime: 1 } as AudioContext
  mix.inStreet = true
  let faded = 0
  Object.assign(mix, { fade: () => faded++, source: () => ({ node: { addEventListener() {} } }) })
  for (const key of ['v0_order_0', 'v0_order_1', 'ya_sater_ya_rab'])
    mix.buffers.set(key, { duration: 1 } as AudioBuffer)
  assert.equal(mix.customer(0, 'order'), 1)
  mix.finishOrder(1)
  assert.equal(faded, 0)
  mix.finishOrder(0)
  assert.equal(faded, 1)
  assert.equal(mix.voice, undefined)
  mix.say('burn')
  const alert = mix.voice
  assert.ok(alert)
  mix.finishOrder(0)
  assert.equal(mix.voice, alert)
})

import cast from '../src/cast.json'
import { existsSync } from 'node:fs'

test('each face has its own offline lines, with no angry line for the gift guest', () => {
  assert.equal(Object.keys(cast).length, 14)
  const unique = new Set<string>()
  for (const [face, pool] of Object.entries(cast)) {
    assert.ok(pool.order.length && pool.happy.length)
    assert.equal('angry' in pool, face !== '13')
    for (const [moment, names] of Object.entries(pool)) {
      for (const name of names) {
        assert.ok(name.startsWith('v' + face + '_' + moment + '_'))
        assert.ok(existsSync('public/audio/' + name + '.m4a'))
        assert.ok(!unique.has(name))
        unique.add(name)
      }
    }
  }
})
