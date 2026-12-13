import type { Cook, Stove } from './game'

export function panStatus(key: Cook, pan: Stove) {
  switch (pan.state) {
    case 'idle':
      return key === 'egg' ? 'دوس عشان تسلق البيض' : 'دوس عشان تبدأ القلي'
    case 'cooking':
      return key === 'egg' ? 'بيتسلق' : 'بتستوي'
    case 'burnt':
      return 'اتحرقت، دوس عشان تنضّف الطاسة'
    case 'ready':
      return pan.amount > 2
        ? 'جاهز، ' + pan.amount + ' حصص'
        : pan.amount === 2
          ? 'جاهز، حصتين'
          : 'جاهز، آخر حصة'
  }
}
