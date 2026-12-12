import { traffic } from './neighborhood'
// Separate scenery layers leave the middle of the serving window bright and open.
const repeat = (n: number, draw: (i: number) => string) =>
  Array.from({ length: n }, (_, i) => draw(i)).join('')
function seqGoods(w: number) {
  return repeat(
    12,
    (i) =>
      `<rect x="${(i * w) / 12 + 2}" y="${333 + (i % 3) * 4}" width="${w / 14}" height="19" rx="4" fill="${['#e34436', '#e7ac22', '#4ad1c3'][i % 3]}"/>`,
  )
}
function block(x: number, y: number, w: number, color: string, shade: string, shop: string) {
  return `<g transform="translate(${x} ${y})">
 <rect width="${w}" height="460" rx="7" fill="${color}"/>
 <path d="M35 0h${w - 35}v34h-76v33h-46v-19H35ZM0 164h93v43h-25v32H0Z" fill="url(#brick)" opacity=".72"/>
 <path fill="${shade}" d="M0 0h35v450H0z"/>
 ${repeat(
   3,
   (j) => `<g transform="translate(0 ${j * 94})">
 ${repeat(
   3,
   (i) => `<g transform="translate(${(w * (i + 0.17)) / 3} 14)">
 <rect width="43" height="64" rx="5" fill="#854557"/><rect x="4" y="4" width="36" height="58" rx="4" fill="#376387"/>
 <path d="M4 4h17v58H4z" fill="#20a6a6"/><path stroke="#146580" stroke-width="3" d="M6 14h13m-13 7h13m-13 7h13m-13 7h13m-13 7h13"/>
 </g>`,
 )}
 <path fill="#793a4a" opacity=".35" d="M0 78h${w}v22L0 87z"/>
 <rect x="-5" y="69" width="${w + 10}" height="15" rx="6" fill="#ffdda0"/>
 <path stroke="#753951" stroke-width="4" d="M0 49h${w}${repeat(13, () => 'm-14 0v21v-21')}"/>
 </g>`,
 )}
 <g transform="translate(24 98) rotate(-20)"><path d="M0 8v31" stroke="#48456b" stroke-width="7"/><ellipse rx="25" ry="17" fill="#d6d4ef" stroke="#777aa5" stroke-width="4"/><path d="M0 0l24 -15" stroke="#66588d" stroke-width="4"/></g>
 <rect x="0" y="270" width="${w}" height="120" fill="#5f4162"/>
 <path d="M4 343h${w - 8}m-${w - 8} 18h${w - 8}" stroke="#ba754b" stroke-width="6"/>
 ${seqGoods(w)}
 <rect x="-4" y="251" width="${w + 8}" height="47" rx="6" fill="#00747e" stroke="#ffcb61" stroke-width="5"/>
 <text x="${w / 2}" y="285" text-anchor="middle" fill="#fff9cf" font-size="32">${shop}</text>
 ${repeat(9, (i) => `<path d="M${(i * w) / 9} 300h${w / 9 + 1}l8 30q-11 18 -${w / 9 + 1} 0z" fill="${i % 2 ? '#fff2c6' : '#f44147'}"/>`)}
 </g>`
}
export function cairo(zone: number) {
  const sky = [
    ['#38c7ff', '#ffedbb'],
    ['#ff8491', '#ffda78'],
    ['#382383', '#d377cc'],
  ][zone]
  return `<svg viewBox="0 0 1500 450" preserveAspectRatio="none">
 <defs><pattern id="brick" width="46" height="24" patternUnits="userSpaceOnUse"><rect width="46" height="24" fill="#e59568"/><path fill="#ac5141" d="M1 1h44v10H1zM0 13h20v10H0zM22 13h24v10H22z"/></pattern><linearGradient id="dawn" x2="0" y2="1"><stop stop-color="${sky[0]}"/><stop offset="1" stop-color="${sky[1]}"/></linearGradient></defs>
 <rect width="1500" height="450" fill="url(#dawn)"/>
 <circle cx="905" cy="109" r="50" fill="#fff8bb"/>
 <path fill="#fff" opacity=".72" d="M372 119q-12-27 38-32 22-81 90-20 39-7 42 24 58 0 50 28Z"/>
 <g opacity=".42">${repeat(14, (i) => `<g transform="translate(${240 + 77 * i} ${155 + ((i * 59) % 135)})"><rect width="87" height="235" fill="#a67799"/>${repeat(5, (j) => `<path d="M8 ${15 + j * 31}h69" stroke="#ffd6a1" stroke-width="15" stroke-dasharray="13 8"/>`)}</g>`)}</g>
 <g transform="translate(637 157)" fill="#297c91"><path d="M0 131q-15-55 66-91 76 31 66 91z"/><rect y="131" width="132" height="100" fill="#ffcd88"/><path d="M153 190V25l13-59 13 59v165z"/><path d="M144 55h44m-44 32h44" stroke="#ffd698" stroke-width="12"/></g>
 <path d="M0 345H1500V450H0Z" fill="#b28790"/><path d="M0 348H1500" stroke="#ffdd93" stroke-width="13"/>
 <g transform="translate(295 75) scale(.72)">${block(0, 0, 197, '#ffbc77', '#ef8260', 'عصير قصب')}</g>
 <g transform="translate(1040 55) scale(.78)">${block(0, 0, 202, '#ffa963', '#e36854', 'مخبز')}</g>
 ${block(135, -48, 188, '#ffb15e', '#db6956', 'بقالة')}${block(-70, -11, 213, '#f78856', '#be5655', '')}
 ${block(1180, -25, 213, '#ffa075', '#d05a56', 'كشري')}${block(1380, -64, 195, '#ffd182', '#ff8966', '')}
 <path d="M0 18Q550 227 1500 2M0 0Q750 178 1500 38" stroke="#614564" stroke-width="4" fill="none"/>
 ${repeat(19, (i) => {
   const t = (i + 1) / 20
   return `<g transform="translate(${1100 * t + 400 * t * t} ${18 + 418 * t - 434 * t * t}) rotate(${18 - i * 2})"><path d="M-12 0h24l-11 32Z" fill="${['#fa3940', '#ffca12', '#15c49a', '#ff6b93'][i % 4]}"/><circle r="4" fill="#fff3b0"/></g>`
 })}
 <path d="M-10 60Q173 155 348 82" stroke="#6a4051" stroke-width="3" fill="none"/>
 ${repeat(5, (i) => `<path transform="translate(${13 + 60 * i} ${70 + 16 * i - 2 * i * i})" d="M0 0h35l12 14 -11 11 -5 -4v27H3V20l-7 6 -9-13Z" fill="${['#2bd4c9', '#fff9df', '#fe4967', '#ffcb19', '#5191ff'][i]}"/>`)}
 <path d="M0 51Q243 173 643 21M900 0Q1140 148 1500 50" stroke="#4b405b" stroke-width="3" fill="none"/>
 <g transform="translate(1250 117) rotate(-6)"><rect width="85" height="48" rx="5" fill="#ebd9ba" stroke="#804c48" stroke-width="4"/><circle cx="28" cy="24" r="19" fill="#817079"/><path stroke="#705953" stroke-width="3" d="M51 13h25m-25 8h25m-25 8h25"/></g>
 <path d="M0 359H1500" stroke="#ffe8ac" stroke-width="16" stroke-dasharray="37 44" opacity=".5"/>
 <g class="bus"><rect x="0" y="275" width="196" height="84" rx="20" fill="#fff4d9" stroke="#693c59" stroke-width="5"/><path d="M0 332h196" stroke="#1e9ae0" stroke-width="9"/>${repeat(4, (i) => `<rect x="${10 + i * 46}" y="284" width="39" height="35" rx="6" fill="#305476"/>`)}${[34, 160].map((x) => `<circle cx="${x}" cy="357" r="17" fill="#342c4d"/><circle cx="${x}" cy="357" r="8" fill="#beadc5"/>`).join('')}</g>
 ${traffic()}
 </svg>`
}
