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
  for (const key of ['guest7_0', 'guest7_1']) mix.buffers.set(key, { duration: 1 } as AudioBuffer)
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
  assert.equal(mix.customer(6, 'order'), undefined)
  assert.equal(mix.customer(7, 'order'), 1)
  assert.equal(mix.audibleCue, null)
  assert.equal(mix.customer(7, 'order'), undefined)
  finish()
  clock.currentTime = 4
  assert.equal(mix.customer(7, 'order'), 1)
  assert.equal(new Set(played).size, 2)
  finish()
  clock.currentTime = 7
  mix.settings.voice = false
  assert.equal(mix.customer(7, 'order'), undefined)
})
