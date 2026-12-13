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
