import { baseFood, type Order, type Plate, type Station } from './game'

const ingredients: Record<string, Station[]> = {
  foul: ['bread', 'foul'],
  fries: ['bread', 'fries'],
  falafel: ['bread', 'falafel'],
  mix: ['bread', 'foul', 'fries'],
  foulEgg: ['bread', 'foul', 'egg'],
  egg: ['egg'],
  bowl: ['foul'],
  tea: ['tea'],
}
const names: Record<string, string> = {
  foul: 'ساندوتش فول',
  fries: 'ساندوتش بطاطس',
  falafel: 'ساندوتش طعمية',
  mix: 'فول وبطاطس',
  foulEgg: 'فول بالبيض',
  bowl: 'طبق فول',
  egg: 'بيضة مسلوقة',
  tea: 'كوباية شاي',
  loaf: 'عيش مفتوح',
}
const toppings = [
  ['L', 'lettuce', 'خس'],
  ['T', 'tomato', 'طماطم'],
  ['A', 'tahini', 'طحينة'],
  ['H', 'chili', 'شطة'],
] as const
export function describe(p: Plate | Order) {
  if (!p) return 'طبق فاضي'
  return [names[baseFood(p)], ...toppings.filter(([code]) => p.includes(code)).map((a) => a[2])].join(
    ' + ',
  )
}
export function recipe(p: Order): Station[] {
  return [...ingredients[baseFood(p)], ...toppings.filter(([code]) => p.includes(code)).map((a) => a[1])]
}
