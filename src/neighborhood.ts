// Profile animation on the street's 1500 x 450 coordinate system.
const seq = (n: number, f: (i: number) => string) => Array.from({ length: n }, (_, i) => f(i)).join('')
const tau = Math.PI * 2
const frame = (f: (phase: number) => string) =>
  Array.from({ length: 25 }, (_, i) => f((i * tau) / 24)).join(';')
function move(values: string, duration: number, type = 'translate') {
  return `<animateTransform attributeName="transform" type="${type}" values="${values}" dur="${duration}s" repeatCount="indefinite"/>`
}
function wheel(x: number) {
  return `<g transform="translate(${x} 0)">
 <circle r="44" stroke="#33283b" stroke-width="9" fill="none"/>
 <circle r="39" stroke="#f3c67f" stroke-width="2" fill="none"/>
 <g>${move('0;360', 0.95, 'rotate')}
 ${seq(8, (i) => `<path d="M0 -39V39" transform="rotate(${22.5 * i})" stroke="#e4e4ee" stroke-width="1.4"/>`)}
 <rect x="-4" y="-38" width="9" height="6" rx="2" fill="#ffb21f"/></g>
 <circle r="7" fill="#f4c65a" stroke="#342438" stroke-width="3"/></g>`
}
// Two-link leg: pick the forward knee at the intersection of thigh and calf circles.
function leg(phase: number, color: string) {
  const ankle = (a: number) => [69 + 21 * Math.cos(a + phase), -13 + 21 * Math.sin(a + phase)]
  const poses = frame((a) => {
    const [x, y] = ankle(a),
      dx = x - 47,
      dy = y + 86
    const k = Math.sqrt((54 * 54) / (dx * dx + dy * dy) - 0.25)
    return `M47 -86 L${(47 + dx / 2 + dy * k).toFixed(2)} ${(-86 + dy / 2 - dx * k).toFixed(2)} L${x.toFixed(2)} ${y.toFixed(2)}`
  })
  return `<path d="M47 -86L90 -53L69 -13" fill="none" stroke="${color}" stroke-width="19" stroke-linecap="round" stroke-linejoin="round">
 <animate attributeName="d" dur="0.91s" values="${poses}" repeatCount="indefinite"/></path>
 <g>${move(
   frame((a) => ankle(a).join(' ')),
   0.91,
 )}<path fill="#372336" stroke="#fff4c9" stroke-width="3" d="M-10 -3Q5 -6 21 2L22 7H-10Z"/></g>`
}
function breadBike() {
  return `<g data-secret="bread"><animateTransform attributeName="transform" type="translate" values="40 343;1720 343;1720 343;-290 343;40 343" keyTimes="0;.35;.93;.931;1" dur="18s" repeatCount="indefinite"/>
 <g transform="scale(.835)"><ellipse cx="70" cy="48" rx="122" ry="9" fill="#461a42" opacity=".26"/>
 ${wheel(0)}${wheel(147)}${leg(Math.PI, '#252340')}
 <path d="M0 0L45 -73L69 -13L0 0M45 -65L124 -68L69 -13M147 0L114 -88L102 -96H126" stroke="#154769" stroke-linejoin="round" stroke-width="10" fill="none"/>
 <path d="M0 0L45 -73L69 -13L0 0M45 -65L124 -68L69 -13M147 0L114 -88" stroke="#26e2ea" stroke-width="5" fill="none"/>
 <circle cx="69" cy="-13" r="13" fill="#ecd092" stroke="#302039" stroke-width="5"/>
 <path d="M28 -78H62M102 -96H127" stroke="#38223d" stroke-width="11" stroke-linecap="round"/>
 <g>${move('0 0;0 -2;0 0', 0.455)}
 <image href="/art/rider.webp" x="24" y="-213" width="103" height="133"/>
 <g transform="translate(70 -210)"><g>${move('-1.2;1;-1.2', 1.82, 'rotate')}
 <image href="/art/tray.webp" x="-95" y="-57" width="190" height="60"/></g></g></g>
 ${leg(0, '#264980')}</g>
 </g>`
}
// A planted foot travels backwards at street speed until toe-off.
// During recovery the heel lifts, with a bent knee and a short forward swing.
function stride(back: boolean, step: number, speed: number) {
  const foot = (a: number) => {
    const u = ((a / tau + (back ? 0.5 : 0)) % 1) * 2
    const span = (speed * step) / 4
    return u < 1
      ? [span * (1 - 2 * u), -5]
      : [-span * Math.cos(Math.PI * (u - 1)), -5 - 15 * Math.sin(Math.PI * (u - 1))]
  }
  const knees = frame((a) => {
    const [x, y] = foot(a),
      dy = y + 63
    const k = Math.sqrt(Math.max(0, 32 ** 2 / (x * x + dy * dy) - 0.25))
    return `M0 -63L${x / 2 + dy * k} ${dy / 2 - 63 - x * k}L${x} ${y}`
  })
  return `<path fill="none" stroke="${back ? '#27203d' : '#40426b'}" stroke-width="15" stroke-linejoin="round">
 <animate attributeName="d" dur="${step}s" values="${knees}" repeatCount="indefinite"/></path>
 <g>${move(
   frame((a) => foot(a).join(' ')),
   step,
 )}
 <path d="M-8 -5H6Q18 -3 15 5H-8Z" stroke="#392337" stroke-width="2" fill="#713f33"/></g>`
}
function walker(dir: number, offset: number, scarf: boolean) {
  const step = scarf ? 0.95 : 0.81,
    duration = scarf ? 22 : 17
  const speed = 1760 / duration
  return `<g><animateTransform attributeName="transform" type="translate" from="${dir === 1 ? -130 : 1630} 359" to="${dir === 1 ? 1630 : -130} 359" begin="-${offset}s" dur="${duration}s" repeatCount="indefinite"/>
 <g transform="scale(${dir} 1)"><ellipse rx="37" ry="6" fill="#581d3c" opacity=".24"/>
 ${stride(true, step, speed)}${stride(false, step, speed)}
 <g>${move('0 0;0 -3;0 0', step / 2)}
 ${scarf ? '<path fill="#bd3840" stroke="#742636" stroke-width="2" d="M-18 -72H19L28 -20Q0 -14 -30 -20Z"/>' : '<rect x="-22" y="-71" width="45" height="23" rx="9" fill="#343351"/>'}
 <image href="/art/${scarf ? 'shopper' : 'neighbor'}.webp" x="-29" y="-168" width="57" height="111"/>
 <g transform="translate(-5 -59)"><g>${move('-14;14;-14', step, 'rotate')}
 <path d="M0 0L-14 19L14 19Z" fill="none" stroke="#fff4c8" stroke-width="3"/>
 <path d="M-17 14H17L14 41H-14Z" fill="#eb9c42" stroke="#925027" stroke-width="3"/>
 <path d="M-11 17v21M1 17v21M11 17v21" stroke="#ffda76" stroke-width="4"/>
 </g><circle r="6" fill="#cf7542"/></g></g></g></g>`
}
export function traffic() {
  return walker(-1, 4.2, true) + walker(1, 11.65, false) + breadBike()
}
