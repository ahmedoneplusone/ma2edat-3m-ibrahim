// Positions in the original portraits, measured from the top of each portrait.
const mouths = [49, 44, 40, 48, 49, 50, 40, 39, 39, 46, 43, 42, 48, 41]
const aspects = [473 / 500, 388 / 470, 498 / 466, 1, 495 / 508, 430 / 512, 1, 1, 1, 1, 1, 1, 1, 1]
const reduced = () => matchMedia('(prefers-reduced-motion: reduce)').matches
const happy =
  '<path d="M25 44C-18 16 16 -3 25 14C36 -3 68 16 25 44" fill="#ff4264" stroke="#921a35" stroke-width="3"/><path d="M10 20q1-6 7-6" stroke="white" stroke-width="4" stroke-linecap="round"/>'
const sad =
  '<circle cx="25" cy="25" r="22" fill="#ffd050" stroke="#924919" stroke-width="3"/><path d="M10 21l9-5m12 0 9 5M16 36q9-10 18 0" fill="none" stroke="#552618" stroke-width="3.5" stroke-linecap="round"/><path d="M11 22Q0 36 11 36Q22 36 11 22" fill="#5adeff" stroke="#1685b7" stroke-width="1.5"/>'

export function enterCart(el: HTMLElement, slot: number, id: number, face: number, onStop: () => void) {
  // The opening group splits across both entrances. Later guests alternate lanes.
  const right = id < 3 ? slot !== 0 : id % 2 === 0
  const from = right ? [340, 235, 130][slot] : [-156, -261, -366][slot]
  const steps = Math.round(Math.abs(from) / 62) + 1
  el.style.setProperty('--from', from + '%')
  el.style.setProperty('--steps', String(steps))
  el.style.setProperty('--walk', steps * 185 + 'ms')
  el.style.setProperty('--mouth', mouths[face] + '%')
  el.style.setProperty('--aspect', String(aspects[face]))
  el.dataset.from = right ? 'right' : 'left'
  el.querySelector('.walker')!.addEventListener('animationend', (e) => {
    if ((e as AnimationEvent).animationName === 'walkIn' && !el.classList.contains('leaving')) onStop()
  })
}

export function leaveCart(el: HTMLElement, meal?: string) {
  if (reduced() || !el.querySelector('.person')) return
  const body = document.createElement('div')
  body.className = 'depart ' + (meal ? 'delighted' : 'disappointed')
  body.setAttribute('aria-hidden', 'true')
  body.style.left = (el.offsetLeft / el.parentElement!.clientWidth) * 100 + '%'
  body.style.setProperty('--mouth', el.style.getPropertyValue('--mouth'))
  body.style.setProperty('--aspect', el.style.getPropertyValue('--aspect'))
  const left = el.dataset.from === 'right'
  const distance = left ? -el.offsetLeft - el.offsetWidth : el.parentElement!.clientWidth - el.offsetLeft
  const steps = Math.ceil(Math.abs(distance / el.offsetWidth) * 1.65)
  body.style.setProperty('--to', (distance / el.offsetWidth) * 100 + '%')
  body.style.setProperty('--steps', String(steps))
  body.style.setProperty('--walk', (meal ? 182 : 226) * steps + 'ms')
  const portrait = el.querySelector('.person')!.cloneNode(true) as HTMLElement
  portrait.querySelector('.sample')?.remove()
  body.append(portrait)
  portrait.insertAdjacentHTML(
    'beforeend',
    '<svg class="mood" viewBox="0 0 50 50">' + (meal ? happy : sad) + '</svg>',
  )
  if (meal) taste(portrait, meal)
  el.parentElement!.prepend(body)
  body.addEventListener('animationend', (e) => {
    if (e.animationName === 'walkOut') body.remove()
  })
}
export function taste(portrait: HTMLElement, meal: string) {
  if (reduced()) return
  portrait.querySelector('.sample')?.remove()
  const bite = document.createElement('div')
  bite.className = 'sample ' + (meal.includes('tea.webp') ? 'sip' : 'bite')
  bite.innerHTML =
    meal +
    '<svg class="fingers" viewBox="0 0 48 32"><path fill="#e99a55" stroke="#74351d" stroke-width="2" d="M44 27Q25 36 8 25Q1 19 5 15Q0 8 9 9Q8 2 16 5L30 10Q28 1 34 3Q44 8 44 27Z"/><path d="M9 9l13 5M5 15l14 5" stroke="#a35529" stroke-width="2" stroke-linecap="round"/></svg>'
  portrait.append(bite)
  bite.addEventListener('animationend', () => bite.remove(), { once: true })
}
