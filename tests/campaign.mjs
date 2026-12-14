// Browser regression through the full campaign. Only the clock, initial perks and random seed are
// supplied by the harness. Orders and stock are read through the same rendered controls as players.
import { chromium, webkit } from 'playwright'
import assert from 'node:assert/strict'
const engine = process.env.ENGINE === 'webkit' ? webkit : chromium
const browser = await engine.launch({
  executablePath: engine === chromium ? process.env.CHROMIUM : undefined,
})
const page = await browser.newPage({
  viewport: { width: Number(process.env.WIDTH || 844), height: Number(process.env.HEIGHT || 390) },
  hasTouch: true,
  isMobile: true,
})
const issues = []
page.on('pageerror', (err) => issues.push(String(err)))
page.on('response', (r) => {
  if (r.status() >= 400) issues.push(r.url())
})
await page.addInitScript(
  (seed) => {
    localStorage.setItem(
      'ibrahim.cart.v1',
      JSON.stringify({
        day: 1,
        perks: { heat: 3, tips: 0, charm: 3 },
        settings: { music: false, voice: false, street: false, sfx: false },
      }),
    )
    Math.random = () => (seed = (seed * 16807) % 2147483647) / 2147483647
    let callbacks = [],
      now = performance.now()
    window.requestAnimationFrame = (f) => callbacks.push(f)
    window.advance = (n) => {
      for (let i = 0; i < Math.ceil(n * 10); i++) {
        now += 100
        const frame = callbacks
        callbacks = []
        for (const f of frame) f(now)
      }
    }
  },
  Number(process.env.SEED || 7919),
)
try {
  await page.goto(process.env.BASE_URL || 'http://localhost:3000')
  const failure = await page.evaluate(() => {
    const click = (key) => document.querySelector('[data-act="' + key + '"]').click()
    click('play')
    click('skipLesson')
    advance(4)
    click('use:bread')
    advance(95)
    const message = document.querySelector('.result p').textContent
    const score = document.querySelector('.result .score').textContent
    click('home')
    return { message, score }
  })
  assert.match(failure.message, /شريطه أحمر/)
  assert.match(failure.score, /0 \/ 4/)
  for (let day = 1; day <= 56; day++) {
    const outcome = await page.evaluate((day) => {
      const get = (sel) => document.querySelector(sel)
      const act = (k) => get('[data-act="' + k + '"]')
      function tap(key) {
        const button = act(key)
        if (!button || button.hidden || button.disabled)
          throw Error(
            'Unavailable ' +
              key +
              ' on day ' +
              day +
              ' ' +
              [...document.querySelectorAll('.plate')].map((el) => el.dataset.food),
          )
        button.click()
        advance(0.1)
      }
      const use = (k) => tap('use:' + k)
      const state = (k) => act('use:' + k).dataset
      const fill = (k) => {
        if (state(k).mode === 'empty') {
          use(k)
          advance(3.1)
        }
        use(k)
      }
      const fry = (k) => {
        if (state(k).state === 'burnt') use(k)
        if (state(k).state === 'idle') {
          use(k)
          advance(2.7)
        }
        use(k)
      }
      tap(day === 1 ? 'play' : 'day:' + day)
      if(act('skipLesson'))tap('skipLesson')
      advance(3.3)
      for (let i = 0; i < 100 && !get('.result'); i++) {
        const guests = [...document.querySelectorAll('.guest:not(.leaving):enabled')].sort(
          (a, b) => Number(a.dataset.id) - Number(b.dataset.id),
        )
        if (!guests.length) {
          advance(1.3)
          continue
        }
        const item = guests[0].dataset.ticket.split(',')[0]
        const spec={aubergine:'loaf',cheese:'loaf',oilbeans:'bowl',alex:'bowl',mint:'tea',sahlab:'tea',stuffed:'falafel',moussaka:'empty',pickles:'empty',shakshuka:'egg'}[item]
        if(spec){
          if(spec==='tea'){
            if(state('tea').mode==='empty'){use('tea');advance(3.1)}
            tap('feature');continue
          }
          const n=['loaf','falafel'].includes(spec)?0:2
          tap('plate:'+n)
          if(!n&&!act('plate:0').dataset.food)use('bread')
          if(spec==='bowl')fill('foul')
          if(['egg','falafel'].includes(spec))fry(spec)
          tap('feature')
          tap('serve:'+n)
          continue
        }
        if (item === 'tea') {
          fill('tea')
          continue
        }
        const ix = item === 'egg' || item === 'bowl' ? 2 : 0
        tap('plate:' + ix)
        if (ix === 0 && !act('plate:0').dataset.food) use('bread')
        if (item === 'bowl' || item.startsWith('foul') || item.startsWith('mix')) fill('foul')
        if (item.startsWith('fries') || item.startsWith('mix')) fry('fries')
        if (item.startsWith('falafel')) fry('falafel')
        if (item === 'egg' || item.startsWith('foulEgg')) fry('egg')
        if (item.includes('T')) fill('tomato')
        if (item.includes('L')) fill('lettuce')
        if (item.includes('H')) use('chili')
        if (item.includes('A')) use('tahini')
        if (act('plate:' + ix).dataset.food !== item)
          throw Error(
            'Dish mismatch ' +
              item +
              ' on ' +
              day +
              ' got ' +
              act('plate:' + ix).dataset.food +
              ' ' +
              get('#toast').textContent,
          )
        tap('serve:' + ix)
      }
      document.getAnimations().forEach((a) => {
        if (a.effect.getTiming().iterations === 1) a.finish()
      })
      return {
        day,
        won: !!get('.won'),
        served: get('#count').textContent,
        progress: JSON.parse(localStorage.getItem('ibrahim.cart.v1')).day,
      }
    }, day)
    console.log(outcome)
    assert.ok(outcome.won)
    assert.equal(outcome.progress, Math.min(day + 1, 56))
    await page.waitForTimeout(75)
  }
  assert.deepEqual(issues, [])
} finally {
  await browser.close()
}
