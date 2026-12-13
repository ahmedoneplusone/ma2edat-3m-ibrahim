import type { Cook } from './game'

// All positions are in the original square pan artwork's normalized coordinates.
function eggs(n: number, cooking: boolean) {
  const layout = [
    [],
    [[119, 109, -15]],
    [
      [86, 111, 14],
      [150, 111, -10],
    ],
    [
      [118, 83, 10],
      [82, 117, 20],
      [151, 117, -16],
    ],
    [
      [94, 85, -16],
      [144, 85, 12],
      [71, 118, 21],
      [127, 121, -12],
    ],
  ][n]
  const r = n > 2 ? 24 : 29
  const foam = cooking
    ? Array.from(
        { length: 25 },
        (_, i) =>
          `<circle cx="${48 + ((i * 47) % 143)}" cy="${76 + ((i * 29) % 70)}" r="${2 + (i % 5)}" fill="#dffaff44" stroke="#edffffbb" stroke-width="1.4"/>`,
      ).join('')
    : ''
  return `<defs>
 <clipPath id="waterLine"><path d="M43 97 Q46 49 119 52 Q198 55 195 99 C193 165 44 166 43 97Z"/></clipPath>
 <radialGradient id="boiledShell" cx=".28" cy=".25" r=".82">
 <stop stop-color="${cooking ? '#ffebbb' : '#fffffb'}"/><stop offset=".55" stop-color="${cooking ? '#e79052' : '#fff2cf'}"/><stop offset="1" stop-color="${cooking ? '#a44f28' : '#b7a583'}"/></radialGradient>
 <linearGradient id="water" x2="0" y2="1"><stop stop-color="#164657"/><stop offset=".6" stop-color="#57a6b9"/><stop offset="1" stop-color="#a7e4ee"/></linearGradient>
 </defs><g clip-path="url(#waterLine)"><ellipse cx="119" cy="109" rx="78" ry="50" fill="url(#water)"/>
 ${layout.map(([x, y, a]) => `<g class="shell" transform="translate(${x} ${y}) rotate(${a}) scale(${r / 25})"><path d="M0 -31C26 -31 39 32 0 32S-26 -31 0 -31Z" fill="url(#boiledShell)" stroke="#75402a77" stroke-width="1.6"/><ellipse cx="-10" cy="-14" rx="4" ry="7" fill="#ffffff8c" transform="rotate(24)"/></g>`).join('')}
 <path d="M40 114Q72 129 113 121T199 117V163H40Z" fill="#61c3d142" stroke="#dfffff88" stroke-width="1.6"/>${foam}</g>`
}
export function batchArt(key: Cook, n: number, cooking: boolean) {
  if (!n) return ''
  if (key === 'egg') return eggs(n, cooking)
  if (key === 'falafel') {
    const bubbles = cooking
      ? Array.from({ length: 60 }, (_, i) => {
          const a = i * 2.4,
            r = Math.sqrt((i + 1) / 60)
          return `<circle cx="${116 + 80 * r * Math.cos(a)}" cy="${145 + 57 * r * Math.sin(a)}" r="${2 + (i % 4)}" fill="#fbc0674a" stroke="#fff5d8bb" stroke-width="1.4"/>`
        }).join('')
      : ''
    const points = [
      [],
      [[115, 144]],
      [
        [78, 139],
        [152, 150],
      ],
      [
        [108, 116],
        [77, 161],
        [151, 160],
      ],
      [
        [82, 113],
        [143, 120],
        [76, 154],
        [138, 159],
      ],
    ][n]
    return `<defs><clipPath id="patty"><ellipse cx="81" cy="138" rx="37" ry="33"/></clipPath></defs>
 <ellipse cx="116" cy="148" rx="83" ry="61" fill="#302015"/>
 ${points.map(([x, y], i) => `<g class="patty" transform="translate(${x} ${y}) rotate(${i * 17 - 20}) scale(${n > 2 ? 0.86 : 1}) translate(-81 -138)"><ellipse cx="81" cy="141" rx="38" ry="35" fill="#140c07"/><g clip-path="url(#patty)"><image x="${cooking ? -34 : 0}" y="${cooking ? 36 : 0}" href="/art/${cooking ? 'falafelidle' : 'falafelone'}.webp" width="240" height="240"/></g></g>`).join('')}${bubbles}`
  }
  if (n < 3) return ''
  const sticks = [
    [103, 100, -20],
    [148, 117, 33],
    [120, 136, -8],
    [83, 148, 15],
    [131, 90, 13],
    [88, 120, 39],
    [149, 150, -20],
    [114, 163, 23],
  ]
  return (
    `<defs><linearGradient id="fry" x2="0" y2="1"><stop stop-color="#fff496"/><stop offset=".4" stop-color="#ffbd3e"/><stop offset="1" stop-color="#bd5109"/></linearGradient></defs>` +
    sticks
      .slice(0, (n - 2) * 4)
      .map(
        ([x, y, a]) =>
          `<g transform="translate(${x} ${y}) rotate(${a})"><rect x="-32" y="-4" rx="3" width="64" height="13" fill="#53260399"/><rect x="-32" y="-7" rx="3" width="64" height="12" fill="url(#fry)" stroke="#883e13" stroke-width="1"/></g>`,
      )
      .join('')
  )
}
