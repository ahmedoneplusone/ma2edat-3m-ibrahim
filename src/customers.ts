import { walk, complexion } from './gait'
const reduced = () => matchMedia('(prefers-reduced-motion: reduce)').matches
const aspects = [473 / 500, 388 / 470, 498 / 466, 1, 495 / 508, 430 / 512, 1, 1, 1, 1, 1, 1, 1, 1]
// Mouth centre, smile width and tilt on each original front-view portrait.
const lips = [
  [52, 50, 22, -11],
  [55, 45, 19, -9],
  [49, 41, 19, 10],
  [57, 51, 16, -11],
  [49, 50, 21, 8],
  [51, 51, 18, -6],
  [53, 40, 20, -8],
  [58, 40, 17, -8],
  [52, 40, 19, -9],
  [55, 49, 17, -6],
  [55, 42, 17, -7],
  [54, 42, 16, -10],
  [56, 48, 17, -4],
  [53, 40, 16, -6],
]
const angryEdges = [
  [0, 313, 583, 927, 1208, 1528, 1851, 2142],
  [0, 328, 601, 925, 1200, 1529, 1844, 2142],
]
const joyEdges = [
  [0, 301, 599, 916, 1212, 1536, 1839, 2142],
  [0, 333, 609, 929, 1213, 1543, 1843, 2142],
]
const quarter = new Image()
quarter.src = '/art/quarter.png'
function turn(el: HTMLElement, face: number) {
  const frame = document.createElement('div')
  frame.className = 'quarter'
  const row = Math.floor(face / 7),
    col = face % 7
  const edges = row
    ? [0, 332, 610, 930, 1228, 1546, 1858, 2172]
    : [0, 315, 620, 935, 1248, 1540, 1860, 2172]
  const w = edges[col + 1] - edges[col]
  frame.style.backgroundSize = (2172 / w) * 100 + '% 200%'
  frame.style.backgroundPosition = (edges[col] / (2172 - w)) * 100 + '% ' + row * 100 + '%'
  el.append(frame)
}
const joy = new Image(),
  angry = new Image()
joy.src = '/art/satisfied.png'
angry.src = '/art/annoyed.png'
function expression(face: number, good: boolean) {
  const atlas = good ? joy : angry
  const row = Math.floor(face / 7),
    col = face % 7
  const edges = (good ? joyEdges : angryEdges)[row]
  const w = edges[col + 1] - edges[col]
  const h = (atlas.naturalHeight || 734) / 2
  const span = document.createElement('div')
  span.className = 'expression'
  span.style.backgroundImage = 'url(' + atlas.src + ')'
  span.style.backgroundSize = (edges[7] / w) * 100 + '% 200%'
  span.style.backgroundPosition = (edges[col] / (edges[7] - w)) * 100 + '% ' + row * 100 + '%'
  span.style.aspectRatio = w + '/' + h
  return span
}
export function enterCart(el: HTMLElement, slot: number, id: number, face: number, onStop: () => void) {
  const right = id < 3 ? slot !== 0 : id % 2 === 0
  el.dataset.from = right ? 'right' : 'left'
  const [x, y, width, angle] = lips[face]
  for (const [k, v] of Object.entries({
    mouth: y + '%',
    mx: x + '%',
    mw: width + '%',
    tilt: angle + 'deg',
    skin: complexion(face),
    aspect: String(aspects[face]),
  }))
    el.style.setProperty('--' + k, v)
  if (reduced()) return 0
  const portrait = el.querySelector<HTMLElement>('.person')!
  portrait.insertAdjacentHTML('beforeend', '<span class="speakingMouth"><i></i></span>')
  turn(el, face)
  const duration = walk(el, face, right ? -1 : 1, false, id === 1 ? 380 : 0)
  portrait.addEventListener('animationend', (e) => {
    if (e.animationName === 'faceCart' && !el.classList.contains('leaving')) onStop()
  })
  return (duration + 155) / 1000
}
const fingers =
  '<svg class="fingers" viewBox="0 0 48 32"><path fill="var(--skin)" stroke="#74351d" stroke-width="2" d="M44 27Q25 36 8 25Q1 19 5 15Q0 8 9 9Q8 2 16 5L30 10Q28 1 34 3Q44 8 44 27Z"/><path d="M9 9l13 5M5 15l14 5" stroke="#a35529" stroke-width="2" stroke-linecap="round"/></svg>'
const cup = '<div class="glass"><div class="liquid"></div></div>'
const spoon = '<div class="spoon"><i></i>' + fingers + '</div>'
export function taste(portrait: HTMLElement, meal: string) {
  if (reduced()) return
  portrait.querySelector('.sample')?.remove()
  const sample = document.createElement('div')
  const type = meal.includes('tea.webp')
    ? 'sip'
    : meal.includes('bowl.webp')
      ? 'scoop'
      : meal.includes('egg.webp')
        ? 'eggBite'
        : 'sandwich'
  sample.className = 'sample ' + type
  sample.innerHTML =
    '<div class="portionArt">' +
    (type === 'sip' ? cup : meal) +
    '</div>' +
    fingers +
    (type === 'scoop' ? spoon : '') +
    '<span class="chew"><i></i></span>'
  portrait.append(sample)
  sample.addEventListener('animationend', (e) => {
    if (e.animationName === 'finishMeal') sample.remove()
  })
}
export function leaveCart(el: HTMLElement, meal?: string) {
  if (reduced() || !el.querySelector('.person')) return
  const body = document.createElement('div')
  body.className = 'depart ' + (meal ? 'delighted' : 'disappointed')
  body.dataset.from = el.dataset.from
  body.setAttribute('aria-hidden', 'true')
  body.style.cssText = el.style.cssText
  body.style.left = (el.offsetLeft / el.parentElement!.clientWidth) * 100 + '%'
  const face = Number(el.dataset.face)
  const portrait = el.querySelector('.person')!.cloneNode(true) as HTMLElement
  portrait.querySelectorAll('.speakingMouth,.sample').forEach((e) => e.remove())
  body.append(portrait)
  const reaction = expression(face, !!meal)
  reaction.insertAdjacentHTML(
    'beforeend',
    meal
      ? '<svg class="mood" viewBox="0 0 50 50"><path d="M25 44C-18 16 16 -3 25 14C36 -3 68 16 25 44" fill="#ff4264" stroke="#921a35" stroke-width="3"/><path d="M10 20q1-6 7-6" stroke="white" stroke-width="4" stroke-linecap="round"/></svg>'
      : '<svg class="mood" viewBox="0 0 50 50"><path d="M6 20Q21 21 20 5M30 5Q29 21 45 20M6 30Q21 29 20 45M30 45Q29 29 45 30" stroke="#fff" stroke-width="11" fill="none"/><path d="M6 20Q21 21 20 5M30 5Q29 21 45 20M6 30Q21 29 20 45M30 45Q29 29 45 30" stroke="#ef381d" stroke-width="7" fill="none"/></svg>',
  )
  body.append(reaction)
  turn(body, face)
  if (meal) taste(portrait, meal)
  el.parentElement!.prepend(body)
  walk(body, face, el.dataset.from === 'right' ? -1 : 1, true, meal ? 2020 : 780)
}
