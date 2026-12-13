import { cairo } from './cairo'
import '@fontsource-variable/baloo-bhaijaan-2'
import './style.css'
import { App } from '@capacitor/app'
import { Capacitor } from '@capacitor/core'
import { Mixer, type Settings } from './audio'
import {
  Shift,
  baseFood,
  unlock,
  days,
  district,
  openings,
  newPerks,
  rules,
  type Station,
  type Order,
  type Plate,
  type Cook,
  type Perks,
} from './game'
import { icon, defs } from './icons'

const $ = (id: string) => document.getElementById(id)!
const stage = $('stage'),
  view = $('view'),
  overlay = $('overlay'),
  fx = $('fx')
document.body.insertAdjacentHTML('afterbegin', defs)
const img = (name: string, cls = '') =>
  `<img draggable="false" class="${cls}" src="/art/${name}.webp" alt="">`
const btn = (act: string, label: string, inner: string, cls = '') =>
  `<button data-act="${act}" aria-label="${label}" class="${cls}">${inner}</button>`
const round = (act: string, label: string, symbol: string, cls = '') =>
  btn(act, label, icon(symbol), 'round ' + cls)
const storage = 'ibrahim.cart.v1'
const blank = {
  cash: 0,
  day: 1,
  stars: Array<number>(days).fill(0),
  perks: newPerks(),
  settings: { voice: true, sfx: true, music: true },
}
function load(): typeof blank {
  try {
    return JSON.parse(localStorage.getItem(storage) ?? 'null') ?? blank
  } catch {
    return blank
  }
}
const save = load(),
  audio = new Mixer(save.settings)
function persist() {
  try {
    localStorage.setItem(storage, JSON.stringify(save))
  } catch {
    toast('المساحة مش كفاية لحفظ التقدم')
  }
}
let game: Shift | null = null,
  panel = '',
  page = 0,
  paused = false
let toastTimer = 0,
  holdTimer = 0,
  held = false
function size() {
  const portrait = innerHeight > innerWidth
  const w = portrait ? innerHeight : innerWidth,
    h = portrait ? innerWidth : innerHeight
  const height = Math.min(h, w / 1.76)
  stage.style.width = Math.min(w, height * 2.32) + 'px'
  stage.style.height = height + 'px'
  stage.style.setProperty('--u', height / 100 + 'px')
  stage.style.transform = 'translate(-50%,-50%)' + (portrait ? ' rotate(90deg)' : '')
}
window.addEventListener('resize', size)
size()
function toast(msg: string) {
  $('toast').textContent = msg
  $('toast').className = 'show'
  clearTimeout(toastTimer)
  toastTimer = window.setTimeout(() => ($('toast').className = ''), 1750)
}
function pop(el: HTMLElement) {
  el.animate([{ scale: '1' }, { scale: '1.14', offset: 0.4 }, { scale: '1' }], {
    duration: 280,
    easing: 'ease-out',
  })
}
const gold = (amount: number) =>
  `<div class="counter gold">${icon('coin')}<b id="gold">${amount}</b></div>`
function clear() {
  audio.reset()
  paused = false
  panel = ''
  overlay.replaceChildren()
  fx.replaceChildren()
  clearTimeout(holdTimer)
  $('toast').className = ''
}
function home() {
  clear()
  game = null
  stage.className = 'home'
  $('street').replaceChildren()
  view.innerHTML = `
    <div class="rays"></div>
    <div class="table"></div>
    <div class="hero">${img('chef')}${sparkles()}</div>
    <div class="still pot">${img('pot')}${steam()}</div>
    <div class="still stack">${img('basket')}</div>
    <div class="still tea">${img('tea')}${steam()}</div>
    <div class="brand">${img('logo')}${sparkles()}</div>
    <div class="bar">${round('settings', 'الإعدادات', 'gear')}${gold(save.cash)}</div>
    <div class="actions">
      ${btn('levels', 'المراحل', icon('map') + '<span>المراحل</span>', 'side round')}
      ${btn('play', 'العب', icon('play') + '<div dir="rtl">العب<small>اليوم ' + save.day + '</small></div>', 'playNow green')}
      ${btn('shop', 'التطوير', icon('shop') + '<span>التطوير</span>', 'side round')}
    </div>`
}
function sparkles() {
  return '<i class="spark"></i>'.repeat(5)
}
function steam() {
  return '<div class="steam"><i></i><i></i><i></i></div>'
}
function show(title: string, html: string, cls = '') {
  overlay.innerHTML = `<section class="sheet ${cls}" dir="rtl" role="dialog" aria-label="${title}"><h2>${title}</h2>${html}</section>`
}
const close = () => round('close', 'إغلاق', 'close', 'red exit')
const ratings = (n: number) =>
  `<div class="stars">${[1, 2, 3].map((i) => `<span class="${i <= n ? '' : 'off'}">${icon('star')}</span>`).join('')}</div>`
function levels() {
  panel = 'levels'
  show(
    'المراحل',
    `${close()}<nav>${[0, 1, 2].map((n) => btn('page:' + n, 'الحي ' + (n + 1), district(n * 8 + 1), n === page ? 'active' : '')).join('')}</nav>
  <div class="grid">${Array.from({ length: 8 }, (_, i) => {
    const d = page * 8 + i + 1
    return btn(
      'day:' + d,
      'اليوم ' + d,
      `<b>${d > save.day ? icon('lock') : d}</b>${ratings(save.stars[d - 1])}`,
      d > save.day ? 'locked' : d === save.day ? 'green' : 'blue',
    )
  }).join('')}</div>`,
    'mapbox',
  )
}
const upgrades = [
  ['heat', 'fryer', 'طاسة أسرع', 'وقت أقل للقلي'],
  ['charm', 'tea', 'ضيافة', 'صبر أطول للزباين'],
  ['tips', 'basket', 'عيش طازة', 'بقشيش أكتر'],
] as const
const price = (k: keyof Perks) => [65, 160, 320][save.perks[k]]
function shop() {
  panel = 'shop'
  show(
    'طوّر العربية',
    `${close()}<div class="funds">${icon('coin')} ${save.cash}</div>
  <div class="perks">${upgrades
    .map(
      ([k, art, label, info]) => `<div>
  ${img(art)}<b>${label}</b><small>${info}</small>${ratings(save.perks[k])}
  ${btn('buy:' + k, label, price(k) ? icon('coin') + price(k) : 'تمام', price(k) ? 'green' : 'locked')}</div>`,
    )
    .join('')}</div>`,
    'store',
  )
}
function settings() {
  panel = 'settings'
  show(
    paused ? 'استراحة' : 'الإعدادات',
    `${close()}<div class="options">
    ${(
      [
        ['music', 'الموسيقى'],
        ['voice', 'صوت عم إبراهيم'],
        ['sfx', 'المؤثرات'],
      ] as const
    )
      .map(([k, l]) =>
        btn('toggle:' + k, l, l + `<span class="switch ${save.settings[k] ? 'on' : ''}"></span>`),
      )
      .join('')}
    </div><div class="row">${paused ? round('home', 'الرئيسية', 'home') + round('retry', 'إعادة اليوم', 'retry', 'orange') : ''}
    ${btn('help', 'طريقة اللعب', 'طريقة اللعب', 'blue')}
    ${paused ? round('close', 'كمّل', 'play', 'green') : ''}</div>`,
    'prefs',
  )
}
function help() {
  panel = 'help'
  const tips = [
    ['basket', 'دوس على العيش عشان تحط نص رغيف في كل طبق.'],
    ['fryer', 'اقلي البطاطس أو الطعمية، ودوس تاني لما تستوي.'],
    ['pot', 'اختار الطبق وحط الحشو. الفول لوحده ينفع لطلب طبق فول.'],
    ['tea', 'كل غلوة تكفي كوبايتين. دوس على القدرة أو الصينية الفاضية عشان تملاها.'],
    ['plate', 'دوس على الأكل لتحديده، الصح للتقديم، وضغطة طويلة للمسح.'],
  ]
  show(
    'طريقة اللعب',
    close() + tips.map(([a, t]) => `<div class="tip">${img(a)}${t}</div>`).join(''),
    'how',
  )
}
function pause() {
  if (!game || game.done || paused) return
  stage.classList.remove('strolling')
  paused = true
  audio.reset()
  clearTimeout(holdTimer)
  settings()
}
function summary() {
  const g = game!,
    won = g.stars > 0
  audio.street(false)
  audio.sizzle(false)
  audio.effect(won ? 'win' : 'lose', 0.34)
  audio.say(!won ? 'fail' : g.stars === 3 ? (g.day % 8 === 0 ? 'finale' : 'perfect') : 'win')
  save.cash += g.coins
  save.stars[g.day - 1] = Math.max(save.stars[g.day - 1], g.stars)
  if (won) save.day = Math.max(save.day, Math.min(days, g.day + 1))
  persist()
  panel = 'end'
  const title = won
    ? g.day === days
      ? 'ملك الفول!'
      : g.stars === 3
        ? 'عاش يا معلم!'
        : 'تسلم إيدك!'
    : 'جرّب تاني'
  show(
    title,
    `${won ? img('chef', 'winner') : ''}
    ${ratings(g.stars)}
    <div class="score">${icon('smile')} ${g.served} / ${g.config.total} ${icon('coin')} +${g.coins}</div>
    <p>${!won ? 'الهدف ' + g.config.goal + ' زباين قبل الوقت ما يخلص' : g.stars === 3 ? 'كل الزباين مبسوطة!' : 'خلّص كل الطلبات من غير حرق لـ ٣ نجوم'}</p>
    <div class="row">${round('home', 'الرئيسية', 'home')}${won ? round('retry', 'إعادة', 'retry', 'orange') : ''}
    ${btn(won ? (g.day < days ? 'day:' + (g.day + 1) : 'levels') : 'retry', 'متابعة', won ? (g.day < days ? 'اليوم التالي' : 'المراحل') : 'العب تاني', 'green')}</div>`,
    won ? 'result won' : 'result',
  )
  if (won) confetti()
}
function confetti() {
  for (let i = 0; i < 52; i++) {
    const bit = document.createElement('i')
    bit.className = 'confetti'
    bit.style.left = Math.random() * 100 + '%'
    bit.style.background = ['#ff5a52', '#ffd41a', '#69f1c2', '#48b5ff'][i % 4]
    fx.append(bit)
    bit.animate(
      [
        { transform: 'translateY(-8vh)' },
        { transform: `translate(${Math.random() * 120 - 60}px,110vh) rotate(740deg)` },
      ],
      { duration: 1650 + Math.random() * 1200, delay: Math.random() * 660, fill: 'both' },
    ).onfinish = () => bit.remove()
  }
}
const labels: Record<Station, string> = {
  bread: 'عيش',
  foul: 'فول',
  fries: 'بطاطس',
  tomato: 'طماطم',
  lettuce: 'خس',
  tahini: 'طحينة',
  chili: 'شطة',
  tea: 'شاي',
  falafel: 'طعمية',
  egg: 'بيض',
}
function station(key: Station, art: string) {
  const stove = key === 'fries' || key === 'falafel' || key === 'egg'
  return btn(
    'use:' + key,
    labels[key],
    `${key === 'tea' ? `<div class="kettleBody">${img(art)}${img(art, 'lid')}${['spout', 'rimLeft', 'rimRight'].map((place) => `<div class="vapour ${place}"><i></i><i></i><i></i></div>`).join('')}</div>` : img(art)}${key === 'foul' ? steam() : ''}
  ${key === 'bread' ? '' : stove ? '<div class="slots"><i></i><i></i></div>' : '<div class="timer"></div><div class="stock"></div>'}
  ${key === 'tea' ? '<div class="burner"><i></i><i></i><i></i><i></i><i></i></div>' : ''}
  ${stove ? '<i class="portion"></i><div class="foam"><i></i><i></i><i></i><i></i><i></i></div><div class="timer"></div>' : ''}<div class="tag">${labels[key]}</div>`,
    'station ' + key,
  )
}
let streetUntil = 0
function showStreet(ms: number) {
  streetUntil = performance.now() + ms
  $('street').querySelector('svg')?.setCurrentTime(0)
  stage.classList.add('strolling')
}
const sceneOffset = (() => {
  try {
    const key = 'ibrahim.scene'
    const next = (Number(localStorage.getItem(key) ?? -1) + 1) % 3
    localStorage.setItem(key, String(next))
    return next
  } catch {
    return 0
  }
})()
function start(day: number) {
  clear()
  game = new Shift(day, { ...save.perks })
  audio.start()
  const scene = (Math.floor((day - 1) / 8) + sceneOffset) % 3
  stage.className = 'playing zone' + scene
  $('street').innerHTML = cairo(scene)
  view.innerHTML = `
    <div class="bar"><div class="group">${round('pause', 'استراحة', 'pause')}${gold(0)}</div>
    <button class="day" data-act="street" dir="rtl" aria-label="اتفرّج على الشارع">${district(day)} • يوم ${day}</button>
    <div class="group"><div class="counter">${icon('smile')}<b id="count">0/${game.config.goal}</b></div>
    <div class="counter">${icon('clock')}<b id="time"></b></div></div></div>
    <div class="guests">${[0, 1, 2].map((i) => btn('guest:' + i, 'طلب ' + (i + 1), '', 'guest')).join('')}</div>
    <div class="table"></div>
    <div class="cookHost">${img('host')}</div>
    <div id="plates">${[0, 1, 2].map((i) => '<div class="spot">' + btn('plate:' + i, 'طبق ' + (i + 1), img('plate') + '<div class="food"></div><i class="pin"></i>', 'plate') + btn('serve:' + i, 'قدّم طبق ' + (i + 1), icon('check'), 'sendMeal green') + '</div>').join('')}</div>
    <div class="sauces">${(['tahini', 'chili'] as const)
      .filter((k) => day >= unlock[k])
      .map((k) =>
        btn('use:' + k, labels[k], '<span>' + img(k) + '<b>' + labels[k] + '</b></span>', 'sauce ' + k),
      )
      .join('')}</div>
    <div class="kitchen">
      ${station('bread', 'basket')}
      <div class="prep">${station('foul', 'pot')}${station('fries', 'friesidle')}${day >= 4 ? station('egg', 'eggidle') : ''}${day >= 9 ? station('falafel', 'falafelidle') : ''}${day >= 3 ? station('tomato', 'tomatoes') : ''}${day >= unlock.lettuce ? station('lettuce', 'greens') : ''}</div>
      ${station('tea', 'kettle')}
    </div>
    <div id="call"></div><div id="combo"></div><div id="guide" dir="rtl"></div>`
  update()
  if (!matchMedia('(prefers-reduced-motion: reduce)').matches) showStreet(3100)
  else $('street').querySelector('svg')?.pauseAnimations()
  if (day > 1) {
    const tip =
      game.visitor === 'gift'
        ? 'الراجل طالب صدقة، قدّم له فول على حسابنا'
        : game.visitor === 'driver'
          ? 'السواق مستعجل، ابدأ بقلي البطاطس'
          : (openings[day] ??
            [
              'قدّم للزبون اللي صبره قرب يخلص الأول',
              'كل قلية تكفي سندوتشين',
              'اضغط مطوّل على طبق غلط عشان تفضّيه',
              'قدّم بسرعة ورا بعض عشان تكسب أكتر',
            ][day % 4])
    $('guide').innerHTML = '<b>الهدف ' + game.config.goal + ' زباين • ' + tip + '</b>'
  }
}
const buttons = (selector: string) => Array.from(view.querySelectorAll<HTMLElement>(selector))
function food(p: Plate | Order) {
  if (!p) return ''
  const base = baseFood(p)
  if (!/[AHLT]/.test(p)) return img(base)
  const ribbon = (color: string, offset: number) =>
    `<path transform="translate(0 ${offset})" d="M22 38q4 -10 9 -4t8 -2t9 -2t9 -3t9 -2t9 -3" stroke="${color}" stroke-width="3.1" stroke-linecap="round" fill="none" pathLength="1"/>`
  const sauce = p.includes('A') ? ribbon('#ffedbc', 0) : ''
  const chili = p.includes('H') ? ribbon('#f12b09', p.includes('A') ? 5 : 0) : ''
  return (
    img(base) +
    `<div class="inside ${base}">${p.includes('L') ? img('lettuce', 'leaf') : ''}${p.endsWith('T') ? img('tomato', 'slice') : ''}<svg class="pour" viewBox="0 0 100 60">${sauce}${chili}</svg></div>` +
    (p.includes('A') ? '<i class="condiment tahini">' + img('tahini') + '</i>' : '') +
    (p.includes('H') ? '<i class="condiment chili">' + img('chili') + '</i>' : '')
  )
}
const clock = (t: number) => Math.floor(t / 60) + ':' + String(t % 60).padStart(2, '0')
function update() {
  const g = game!
  $('gold').textContent = String(g.coins)
  $('count').textContent = Math.min(g.config.goal, g.served) + '/' + g.config.goal
  buttons('.guest').forEach((el, i) => {
    const guest = g.guests[i]
    if (!guest) {
      el.className = 'guest leaving'
      return
    }
    if (el.dataset.id !== String(guest.id)) {
      el.dataset.id = String(guest.id)
      el.dataset.ticket = ''
      el.innerHTML =
        img('c' + guest.face, 'person') +
        '<div class="bubble"><div class="ticket"></div><div class="wait"><i></i></div></div>'
      el.className = 'guest arriving'
      if (guest.special) {
        const label = guest.special === 'gift' ? 'صدقة لله' : 'مستعجل'
        el.querySelector('.bubble')!.insertAdjacentHTML(
          'afterbegin',
          '<strong class="visitor ' + guest.special + '">' + label + '</strong>',
        )
        if (guest.special === 'gift') el.querySelector<HTMLElement>('.wait')!.style.display = 'none'
      }
    }
    const ticket = guest.items.join(',')
    if (el.dataset.ticket === ticket) return
    el.dataset.ticket = ticket
    el.querySelector('.ticket')!.innerHTML = guest.items.map((p) => `<span>${food(p)}</span>`).join('')
  })
  buttons('.plate').forEach((el, i) => {
    const p = g.plates[i],
      match = isReady(p)
    el.className = 'plate' + (g.selected === i ? ' selected' : '') + (match ? ' matched' : '')
    el.setAttribute('aria-pressed', String(g.selected === i))
    ;(el.nextElementSibling as HTMLButtonElement).hidden = !match
    if (el.dataset.food !== p) {
      el.dataset.food = p
      el.querySelector('.food')!.innerHTML = food(p)
      if (p) pop(el.querySelector('.food')!)
    }
  })
  buttons('.station').forEach((el) => {
    const key = el.dataset.act!.split(':')[1] as Station
    if (key === 'bread' || key === 'tahini' || key === 'chili') return
    if (key === 'tea' || key === 'foul' || key === 'tomato' || key === 'lettuce') {
      const r = g.supplies[key]
      const mode = r.remaining ? 'loading' : r.left ? 'full' : 'empty'
      if (el.dataset.mode !== mode) pop(el)
      el.dataset.mode = mode
      el.querySelector('.tag')!.textContent =
        key === 'tea'
          ? r.remaining
            ? 'بيغلي'
            : r.left
              ? 'صبّ الشاي'
              : 'اغلي الميّه'
          : r.remaining
            ? 'بيتملّى'
            : r.left
              ? labels[key]
              : 'املأ تاني'
      el.querySelector('.stock')!.innerHTML = Array.from(
        { length: r.capacity },
        (_, i) => '<i class="' + (i < r.left ? 'filled' : '') + '"></i>',
      ).join('')
      el.setAttribute('aria-label', labels[key] + ' ' + r.left + ' / ' + r.capacity)
      return
    }
    const s = g.stoves[key]
    const art =
      s.state === 'ready'
        ? key === 'egg'
          ? 'eggready'
          : key === 'fries' && s.amount === 2
            ? 'friestwo'
            : key + 'one'
        : key + (s.state === 'burnt' ? 'one' : s.state)
    if (el.dataset.art !== art) {
      el.dataset.art = art
      el.querySelector('img')!.src = '/art/' + art + '.webp'
      pop(el)
    }
    el.dataset.amount = String(s.amount)
    el.setAttribute('aria-label', labels[key] + ' ' + s.amount + ' / 2')
    el.dataset.state = s.state
    el.querySelector('.tag')!.textContent =
      s.state === 'burnt'
        ? 'نضّف'
        : s.state === 'cooking'
          ? key === 'egg'
            ? 'بيتسلق'
            : 'بتستوي'
          : labels[key]
  })
  audio.sizzle(
    !paused && !g.done && [g.stoves.fries, g.stoves.falafel].some((s) => s.state === 'cooking'),
  )
  guide()
  progress()
}
function isReady(p: Plate) {
  return p && p !== 'loaf' && game!.match(p) >= 0
}
function guide() {
  const g = game!,
    el = $('guide')
  if (g.day > 1 && !g.started) return
  stage.classList.toggle('lesson', g.day === 1 && !g.done && g.served < 2)
  buttons('.point').forEach((e) => e.classList.remove('point'))
  el.innerHTML = ''
  if (g.day !== 1 || g.done || g.served >= 2) return
  const ready = g.plates.findIndex(isReady)
  let msg = '',
    sel = ''
  if (ready >= 0) {
    msg = 'دوس على الصح الأخضر للتقديم'
    sel = '.sendMeal:not([hidden])'
  } else if (!g.plates.includes('loaf')) {
    msg = 'دوس على العيش'
    sel = '.bread'
  } else if (!g.served) {
    msg = 'حط الفول'
    sel = '.foul'
  } else {
    const st = g.stoves.fries.state
    if (st === 'cooking') {
      msg = 'استنى البطاطس'
    } else {
      msg = st === 'idle' ? 'اقلي البطاطس' : st === 'ready' ? 'حط البطاطس' : 'نضّف القلاية'
      sel = '.fries'
    }
  }
  if (sel) view.querySelector(sel)?.classList.add('point')
  el.innerHTML = '<b>' + msg + '</b>'
}
function progress() {
  view.classList.toggle('speaking', !!audio.voice)
  const cue = audio.voice ? audio.director.current : null
  const line = cue
    ? ((
        {
          burn: 'يا ساتر يااا رب',
          start: 'يلا!',
          paid: 'بالهنا والشفا',
          combo: 'يا ولي النعم',
          lost: 'معلش',
          arrive: 'حاضر',
        } as Record<string, string>
      )[cue] ?? '')
    : ''
  if ($('call').textContent !== line) $('call').textContent = line
  const g = game!,
    time = $('time'),
    t = Math.ceil(g.left)
  if (time.textContent !== clock(t)) {
    time.textContent = clock(t)
    if (t <= 10 && !g.done) {
      audio.effect('tick')
      time.className = 'urgent'
    }
  }
  buttons('.guest').forEach((el, i) => {
    const p = g.guests[i]
    if (!p) return
    const f = p.patience / p.max
    el.classList.toggle('impatient', f < 0.25)
    const meter = el.querySelector<HTMLElement>('.wait i')!
    meter.style.transform = 'scaleX(' + f + ')'
    meter.className = f < 0.25 ? 'danger' : f < 0.5 ? 'slow' : ''
  })
  for (const k of ['fries', 'falafel', 'egg'] as Cook[]) {
    const s = g.stoves[k]
    if (s.state === 'idle' || s.state === 'burnt') continue
    const meter = view.querySelector<HTMLElement>('.' + k + ' .timer')!
    const f = s.remaining / s.duration
    meter.style.setProperty('--pct', (s.state === 'cooking' ? 1 - f : f) * 100 + '%')
    meter.classList.toggle('hot', s.state === 'ready' && f < 0.35)
  }
  for (const key of ['tea', 'foul', 'lettuce', 'tomato'] as const) {
    const r = g.supplies[key]
    if (r.remaining)
      view
        .querySelector<HTMLElement>('.station.' + key + ' .timer')!
        .style.setProperty('--pct', (1 - r.remaining / r.duration) * 100 + '%')
  }
  const c = $('combo')
  c.hidden = g.combo < 2 || !g.comboLeft
  if (!c.hidden) {
    c.style.setProperty('--pct', (g.comboLeft / 5.5) * 100 + '%')
    c.textContent = '×' + g.combo
  }
}
function fly(from: HTMLElement, to: HTMLElement, markup: string, duration = 390) {
  const a = from.getBoundingClientRect(),
    b = to.getBoundingClientRect()
  const item = document.createElement('div')
  item.className = 'flight'
  item.innerHTML = markup
  fx.append(item)
  const rot = innerHeight > innerWidth
  function point(r: DOMRect) {
    const x = r.x + r.width / 2 - innerWidth / 2,
      y = r.y + r.height / 2 - innerHeight / 2
    return rot ? [y, -x] : [x, y]
  }
  const [x, y] = point(a),
    [u, v] = point(b)
  item.animate(
    [
      [x, y, 0.85],
      [(x + u) / 2, (y + v) / 2 - 45, 1.2],
      [u, v, 0.42],
    ].map(([dx, dy, s]) => ({
      transform: `translate(${dx}px,${dy}px) translate(-50%,-50%) scale(${s})`,
    })),
    { duration, easing: 'ease-in-out', fill: 'both' },
  ).onfinish = () => item.remove()
}
function events() {
  const g = game!
  if (!g.events.length) return
  for (const { kind, slot, value } of g.events.splice(0)) {
    const guest = buttons('.guest')[slot ?? 0]
    if (['arrive', 'paid', 'burnt', 'ready'].includes(kind)) {
      const chef = buttons('.cookHost')[0]
      const angle = kind === 'burnt' ? -9 : kind === 'paid' ? 7 : 4
      chef.animate(
        [
          { rotate: '0deg', translate: '0 0' },
          { rotate: angle + 'deg', translate: '0 -5%' },
          { rotate: '0deg', translate: '0 0' },
        ],
        { duration: 490, easing: 'ease-out' },
      )
    }
    switch (kind) {
      case 'cut':
        audio.effect('cut')
        for (const i of String(value).split(','))
          fly(buttons('.bread')[0], buttons('.plate')[+i], img('loaf'), 175)
        pop(buttons('.bread')[0])
        break
      case 'drizzle':
        buttons('.sauce.' + value)[0].animate(
          [
            { transform: 'rotate(0)' },
            { transform: 'translateY(-9%) rotate(-48deg)' },
            { transform: 'rotate(0)' },
          ],
          { duration: 375 },
        )
        audio.effect('place')
        break
      case 'place':
        fly(
          buttons('.station.' + value)[0],
          buttons('.plate')[slot!],
          img(value === 'tomato' || value === 'lettuce' ? value : g.plates[slot!].replace(/T$/, '')),
          215,
        )
        audio.effect(value === 'foul' ? 'scoop' : 'place')
        break
      case 'arrive':
        audio.say('arrive')
        break
      case 'trash':
        audio.effect('trash')
        break
      case 'hint':
        audio.effect('wrong', 0.24)
        toast(String(value))
        break
      case 'serve': {
        const i = Number(value)
        fly(
          i < 0 ? buttons('.station.tea')[0] : buttons('.plate')[i],
          guest,
          i < 0 ? img('tea') : buttons('.plate')[i].querySelector('.food')!.innerHTML,
        )
        audio.effect('serve')
        break
      }
      case 'gift':
        toast('ربنا يبارك لك يا عم إبراهيم')
        if (!g.done) audio.say('paid')
        break
      case 'paid':
        fly(guest, $('gold'), icon('coin') + '+' + value)
        pop($('gold'))
        audio.effect(g.combo >= 3 ? 'combo_3' : 'coin')
        if (!g.done) audio.say(g.combo >= 2 ? 'combo' : 'paid')
        break
      case 'cook':
        if (value === 'tea' || value === 'foul') audio.effect('boil')
        if (value === 'tomato' || value === 'lettuce') audio.effect('cut')
        if (value === 'egg') {
          audio.effect('boil')
          fly(buttons('.egg')[0], buttons('.egg')[0], img('rawEgg'), 400)
        }
        break
      case 'ready':
        audio.effect('ready')
        break
      case 'burnt':
        audio.effect('burnt')
        audio.say('burn')
        toast('اتحرقت! دوس على الطاسة عشان تنضّفها')
        break
      case 'lost':
        audio.effect('huff')
        if (!g.done) audio.say('lost')
        break
      case 'end':
        summary()
        break
    }
  }
  update()
}
function act(action: string) {
  const [a, k] = action.split(':')
  if (a === 'street' && game && !paused && !game.done) {
    if (stage.classList.contains('strolling')) stage.classList.remove('strolling')
    else showStreet(6000)
    return
  }
  stage.classList.remove('strolling')
  if (['plate', 'serve', 'use', 'guest'].includes(a)) {
    if (paused || game?.done || !game) return
    if (a === 'serve') game.serve(+k)
    if (a === 'plate') {
      game.plate(+k)
      audio.effect('button', 0.2)
      $('toast').className = ''
    }
    if (a === 'guest') game.guest(+k)
    if (a === 'use') game.use(k as Station)
    if (game.events.length) events()
    else update()
    return
  }
  audio.effect('button', 0.28)
  switch (a) {
    case 'play':
      start(save.day)
      break
    case 'home':
      home()
      break
    case 'shop':
      shop()
      break
    case 'pause':
      pause()
      break
    case 'retry':
      start(game!.day)
      break
    case 'settings':
      settings()
      break
    case 'help':
      help()
      break
    case 'levels':
      page = Math.floor((save.day - 1) / 8)
      levels()
      break
    case 'page':
      page = +k
      levels()
      break
    case 'day':
      if (+k <= save.day) start(+k)
      else toast('خلّص اليوم اللي قبله الأول')
      break
    case 'toggle': {
      const key = k as keyof Settings
      save.settings[key] = !save.settings[key]
      persist()
      audio.sync()
      if (key === 'voice' && save.settings.voice) audio.say('arrive')
      settings()
      break
    }
    case 'buy': {
      const key = k as keyof Perks,
        cost = price(key)
      if (!cost) return
      if (save.cash < cost) return toast('محتاج ' + (cost - save.cash) + ' عملة كمان')
      save.cash -= cost
      save.perks[key]++
      persist()
      audio.effect('unlock')
      shop()
      $('gold').textContent = String(save.cash)
      break
    }
    case 'close':
      if (panel === 'help') {
        settings()
        break
      }
      if (game?.done) {
        home()
        break
      }
      panel = ''
      overlay.replaceChildren()
      paused = false
      if (game && !game.done) audio.street(true)
      if (game) update()
      break
  }
}
document.addEventListener('contextmenu', (e) => e.preventDefault())
stage.addEventListener('pointerdown', (e) => {
  audio.unlock()
  clearTimeout(holdTimer)
  held = false
  const b = (e.target as HTMLElement).closest('button')
  if (b?.classList.contains('station') && !panel && e.button === 0) {
    act(b.dataset.act!)
    return
  }
  if (!b || !b.classList.contains('plate') || paused) return
  const n = Number(b.dataset.act!.split(':')[1])
  if (!game?.plates[n]) return
  holdTimer = window.setTimeout(() => {
    if (!paused && game) {
      held = true
      game.discard(n)
      events()
    }
  }, 520)
})
for (const evt of ['pointerup', 'pointercancel'])
  window.addEventListener(evt, () => clearTimeout(holdTimer))
stage.addEventListener('click', (e) => {
  const b = (e.target as HTMLElement).closest('button')
  if (!b || (b.classList.contains('station') && e.detail > 0) || held || (panel && !overlay.contains(b)))
    return
  audio.unlock()
  act(b.dataset.act!)
})
function visibility(active: boolean) {
  if (!active) {
    pause()
    audio.reset()
    void audio.ctx?.suspend()
  } else if (audio.ctx) void audio.ctx.resume()
}
document.addEventListener('visibilitychange', () => visibility(!document.hidden))
if (Capacitor.isNativePlatform()) {
  void App.addListener('appStateChange', (state) => visibility(state.isActive))
  if (Capacitor.getPlatform() === 'android')
    void App.addListener('backButton', () => {
      if (panel === 'end') home()
      else if (panel) act('close')
      else if (game) pause()
      else void App.minimizeApp()
    })
}
let last = performance.now(),
  painted = last
function frame(now: number) {
  const dt = Math.min(0.15, (now - last) / 1000)
  last = now
  if (stage.classList.contains('strolling')) {
    if (now < streetUntil) {
      if (now - painted > 80) {
        progress()
        painted = now
      }
      requestAnimationFrame(frame)
      return
    }
    stage.classList.remove('strolling')
  }
  if (game && !paused && !game.done && (game.started || audio.voice || $('call').textContent)) {
    game.tick(dt)
    if (game.events.length) events()
    else if (now - painted > 50) {
      progress()
      painted = now
    }
  }
  requestAnimationFrame(frame)
}
home()
requestAnimationFrame(frame)
for (const name of [
  'c0',
  'c1',
  'c2',
  'c3',
  'c4',
  'c5',
  'c6',
  'c7',
  'c8',
  'c9',
  'c10',
  'c11',
  'plate',
  'fryer',
  'friestwo',
  'foul',
  'fries',
  'kettle',
  'loaf',
]) {
  new Image().src = '/art/' + name + '.webp'
}
