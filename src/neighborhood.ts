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
  return `<g><animateTransform attributeName="transform" type="translate" values="40 343;1720 343;1720 343;-290 343;40 343" keyTimes="0;.35;.93;.931;1" dur="18s" repeatCount="indefinite"/>
 <g transform="scale(.835)"><ellipse cx="70" cy="48" rx="122" ry="9" fill="#461a42" opacity=".26"/>
 ${wheel(0)}${wheel(147)}${leg(Math.PI, '#252340')}
 <path d="M0 0L45 -73L69 -13L0 0M45 -65L124 -68L69 -13M147 0L114 -88L102 -96H126" stroke="#154769" stroke-linejoin="round" stroke-width="10" fill="none"/>
 <path d="M0 0L45 -73L69 -13L0 0M45 -65L124 -68L69 -13M147 0L114 -88" stroke="#26e2ea" stroke-width="5" fill="none"/>
 <circle cx="69" cy="-13" r="13" fill="#ecd092" stroke="#302039" stroke-width="5"/>
 <path d="M28 -78H62M102 -96H127" stroke="#38223d" stroke-width="11" stroke-linecap="round"/>
 <g>${move('0 0;0 -2;0 0', 0.455)}
 <path d="M31 -86L39 -147Q60 -170 78 -141L72 -86Z" fill="#159997" stroke="#283044" stroke-width="4"/>
 <path d="M39 -127L72 -122M38 -115L72 -110" stroke="#fbd057" stroke-width="6"/>
 <path d="M57 -138L82 -105L114 -97" stroke="#743831" stroke-width="19" stroke-linejoin="round" stroke-linecap="round" fill="none"/>
 <path d="M57 -138L82 -105L114 -97" stroke="#da8451" stroke-width="12" stroke-linejoin="round" stroke-linecap="round" fill="none"/>
 <path d="M57 -139L70 -120" stroke="#20b5ac" stroke-width="24"/>
 <ellipse cx="60" cy="-176" rx="27" ry="30" fill="#d88750" stroke="#69332a" stroke-width="4"/>
 <path d="M34 -158Q16 -189 41 -202Q67 -222 87 -193L56 -184L49 -159Z" fill="#33213b"/>
 <circle cx="48" cy="-169" r="8" fill="#e89a60"/><path d="M84 -180L95 -171L84 -168" fill="#da8050"/>
 <ellipse cx="77" cy="-179" rx="3" ry="5" fill="#25182b"/><path d="M69 -163q8 7 15 1" stroke="#5d2925" fill="none" stroke-width="3"/>
 <path d="M29 -195Q56 -207 82 -197" stroke="#fff2ca" stroke-width="10" fill="none"/>
 <g transform="translate(54 -206)"><g>${move('-2;1;-2', 1.82, 'rotate')}
 ${seq(3, (j) => seq(6 + j, (i) => `<g transform="translate(${(i - (5 + j) / 2) * 29} ${-39 + j * 15}) rotate(${((i % 3) - 1) * 9})"><ellipse rx="21" ry="12" fill="#ffbf4b" stroke="#9e491b" stroke-width="3"/><path d="M-15 -3Q0 -14 15 -4" fill="none" stroke="#fff2a4" stroke-width="5"/><path d="M-9 2h5m7 2h6" stroke="#b95a21" stroke-width="3"/></g>`))}
 <path d="M-134 -16H134L118 4H-118Z" fill="#d98137" stroke="#74321c" stroke-width="5"/>
 <path d="M-121 -8H121" stroke="#ffe295" stroke-width="8" stroke-dasharray="5 7"/></g></g></g>
 ${leg(0, '#264980')}</g>
 </g>`
}
function walker(dir: number, offset: number, shirt: string, scarf: boolean) {
  const step = scarf ? 0.95 : 0.81
  const limb = (
    back: boolean,
  ) => `<g transform="translate(0 -63)">${move(back ? '25;-25;25' : '-25;25;-25', step, 'rotate')}
 <path d="M0 0v29l-4 29" stroke="${back ? '#32213e' : '#494065'}" fill="none" stroke-width="15" stroke-linejoin="round"/>
 <path d="M-10 58H6" stroke="#332334" stroke-width="10" stroke-linecap="round"/></g>`
  return `<g><animateTransform attributeName="transform" type="translate" from="${dir === 1 ? -130 : 1630} 327" to="${dir === 1 ? 1630 : -130} 327" begin="-${offset}s" dur="${scarf ? 22 : 17}s" repeatCount="indefinite"/>
 <g transform="scale(${dir} 1)"><ellipse rx="37" ry="6" fill="#581d3c" opacity=".24"/>${limb(true)}${limb(false)}
 <g>${move('0 0;0 -4;0 0', step / 2)}
 <path d="M-16 -105Q0 -119 16 -103L${scarf ? '29 -18H-31' : '21 -53H-22'}Z" fill="${shirt}" stroke="#552b50" stroke-width="3"/>
 <ellipse cy="-128" rx="19" ry="23" fill="#b96740"/>
 <circle cx="13" cy="-130" r="2.7" fill="#281735"/>
 <path d="M16 -124l8 -2 -7 -6" fill="#b86741"/>
 ${scarf ? '<path d="M20 -141Q-8 -171 -24 -138L-32 -94Q-9 -85 17 -107Q-8 -114 3 -138Z" fill="#ffb334" stroke="#a45330" stroke-width="3"/>' : '<path d="M-17 -116Q-32 -146 -7 -154Q21 -162 21 -141L-3 -137L-7 -118Z" fill="#38233d"/>'}
 <g transform="translate(-5 -94)">${move('26;-25;26', step, 'rotate')}
 <path d="M0 0V26L8 42" stroke="#b96644" stroke-width="12" fill="none" stroke-linecap="round"/>
 <path d="M0 0v19" stroke="${shirt}" stroke-width="18" stroke-linecap="round"/>
 <g transform="translate(8 42)">${move('-23;23;-23', step, 'rotate')}<path d="M0 0L-14 19L14 19Z" fill="none" stroke="#fdf0c1" stroke-width="3"/><path d="M-17 14H17L14 41H-14Z" fill="#eb9c42" stroke="#a04d2f" stroke-width="3"/><path d="M-11 17v21M1 17v21M11 17v21" stroke="#ffda76" stroke-width="4"/></g></g>
 </g></g></g>`
}
export function traffic() {
  return walker(-1, 4.2, '#da4853', true) + walker(1, 11.65, '#2c7bb3', false) + breadBike()
}
