const paths: Record<string, string> = {
  play: '<path d="M16 9 Q16 4 21 7 L53 27 Q59 31 53 36 L21 56 Q16 59 16 53Z"/>',
  pause:
    '<rect x="12" y="8" width="14" height="48" rx="5"/><rect x="38" y="8" width="14" height="48" rx="5"/>',
  close: '<path d="M13 13L51 51M13 51L51 13" fill="none" stroke="white" stroke-width="12"/>',
  home: '<path d="M4 29L29 6Q32 3 35 6L60 29Q63 34 56 34H53V55Q53 59 49 59H39V40H25V59H15Q11 59 11 55V34H8Q1 34 4 29"/>',
  gear: '<path fill-rule="evenodd" d="M25 2H39L41 10L46 12L54 9L61 20L55 27V36L61 42L54 54L46 51L41 54L39 62H25L23 54L17 51L10 54L3 42L9 36V27L3 20L10 9L18 12L23 10ZM32 20a12 12 0 1 0 0 24a12 12 0 0 0 0-24"/>',
  retry: '<path d="M20 16A24 24 0 1 1 9 40L20 37A13 13 0 1 0 26 25L34 33H6V5Z"/>',
  clock:
    '<rect x="25" y="2" width="14" height="9" rx="3" fill="#f90"/><circle cx="32" cy="35" r="26" fill="url(#goldPaint)" stroke="#80401a" stroke-width="3"/><circle cx="32" cy="35" r="20"/><path d="M32 20V36L42 40" stroke="#613422" stroke-width="5" fill="none"/>',
  smile:
    '<circle cx="32" cy="32" r="29" fill="url(#goldPaint)" stroke="#91401c" stroke-width="3"/><path stroke="#5b2e1c" stroke-width="6" d="M21 21v6M43 21v6M17 38Q31 57 47 38" fill="none"/>',
  coin: '<circle cx="32" cy="33" r="29" fill="#e58206" stroke="#894011" stroke-width="3"/><circle cx="32" cy="30" r="28" fill="url(#goldPaint)" stroke="#fff389" stroke-width="2"/><circle cx="32" cy="30" r="21" fill="#ffb10a" stroke="#e87e05" stroke-width="3"/><path d="M32 12L38 23L50 26L41 35L43 47L32 41L21 47L23 35L14 26L26 23Z" fill="url(#goldPaint)" stroke="#d76d07" stroke-width="1.6"/>',
  star: '<path d="M28 6Q32-1 36 6L43 20L58 22Q65 23 60 29L49 40L51 55Q52 62 45 59L32 52L18 59Q12 62 13 55L15 40L4 29Q-1 23 6 22L21 20Z" stroke="#9b410e" stroke-width="3" fill="url(#goldPaint)"/><path d="M11 26L25 24L31 10" stroke="#fffdb7" stroke-width="4" fill="none"/>',
  shop: '<path d="M8 24H56V57H8Z" fill="#ffdb85"/><path d="M17 33H33V47H17Z" fill="#28c5db"/><path d="M39 34H51V57H39Z" fill="#99502d"/><path d="M10 6H54L63 23Q62 34 51 29Q44 35 38 29Q32 35 26 29Q20 35 13 29Q2 34 1 23Z" fill="#f03c2c"/><path d="M18 6H27L25 28Q19 34 13 28ZM37 6H46L51 28Q45 34 39 28Z"/>',
  map: '<path d="M3 16L22 8L42 16L61 8V51L42 58L22 50L3 58Z" fill="#ffea99"/><path fill="#ffc157" d="M22 8L42 16V58L22 50Z"/><path d="M9 45L16 29L26 39L40 29" stroke-dasharray="4 6" stroke="#a85427" stroke-width="4" fill="none"/><path fill="#ed3722" d="M43 39Q14 6 43 3Q72 6 43 39"/><circle cx="43" cy="16" r="6"/>',
  check: '<path stroke="#fff" stroke-width="10" fill="none" d="M10 32L25 47L54 16"/>',
  lock: '<path d="M15 28V20a17 17 0 0 1 34 0v8" stroke="white" stroke-width="7" fill="none"/><rect x="7" y="26" width="50" height="34" rx="6"/><path d="M32 39v9" stroke="#693c2e" stroke-width="6"/>',
  hand: '<path stroke="#76380f" stroke-width="3" d="M15 48Q8 37 3 34Q0 25 10 26L19 31V8Q19 0 29 5L31 20Q38 15 42 21Q50 17 53 25Q62 24 60 36L55 51L55 60H21V54Z"/><path stroke="#9dbde1" stroke-width="3" d="M31 21v8M42 22v8M53 26v6"/>',
}
export const defs =
  '<svg width="0" height="0" style="position:absolute"><defs><linearGradient id="goldPaint" x2="0" y2="1"><stop stop-color="#fffea8"/><stop offset=".4" stop-color="#ffed25"/><stop offset="1" stop-color="#ff9400"/></linearGradient></defs></svg>'
export const icon = (name: string) =>
  '<svg class="icon ' +
  name +
  '" viewBox="0 0 64 64" fill="white" stroke-linejoin="round" stroke-linecap="round" aria-hidden="true">' +
  paths[name] +
  '</svg>'
