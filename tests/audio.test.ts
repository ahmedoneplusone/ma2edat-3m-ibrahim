import test from 'node:test'
import assert from 'node:assert/strict'
import { Mixer } from '../src/audio'

test('chef speech follows playback, including pre-roll and delayed ended events', () => {
  const mixer = new Mixer({ music: true, voice: true, sfx: true })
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
