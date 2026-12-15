export const equipment = {
  fries: {
    label: 'البطاطس',
    art: 'friestwo',
    base: 2,
    times: [3.5, 3.2, 3, 1.85],
    unit: 'حصص',
    action: 'القلي',
  },
  tea: {
    label: 'برّاد الشاي',
    art: 'kettle',
    base: 2,
    times: [3, 3, 3, 1.8],
    unit: 'كوبايات',
    action: 'الغليان',
  },
  foul: {
    label: 'قدرة الفول',
    art: 'pot',
    base: 5,
    times: [2.5, 2.5, 2.5, 1.4],
    unit: 'حصص',
    action: 'الملء',
  },
  egg: {
    label: 'حلّة البيض',
    art: 'eggready',
    base: 2,
    times: [4.2, 3.9, 3.6, 2.5],
    unit: 'بيضات',
    action: 'السلق',
  },
  falafel: {
    label: 'الطعمية',
    art: 'falafelone',
    base: 2,
    times: [4.2, 3.9, 3.6, 2.5],
    unit: 'حصص',
    action: 'القلي',
  },
  greens: {
    label: 'طماطم وخس',
    art: 'tomatoes',
    base: 3,
    times: [2, 2, 2, 1],
    unit: 'لكل صينية',
    action: 'الملء',
  },
} as const
export type Gear = keyof typeof equipment
export type Perks = Record<Gear, number>
export const keys = Object.keys(equipment) as Gear[]
export function newPerks(rank = 0): Perks {
  return { fries: rank, tea: rank, foul: rank, egg: rank, falafel: rank, greens: rank }
}
export function specs(k: Gear, rank: number) {
  const item = equipment[k]
  return { capacity: item.base + Math.min(2, rank), duration: item.times[rank] }
}
export function benefit(k: Gear, rank: number) {
  const item = equipment[k]
  const curr = specs(k, rank)
  if (rank === 3) return curr.capacity + ' ' + item.unit + '، بتاخد ' + curr.duration + ' ث'
  const next = specs(k, rank + 1)
  if (rank === 2) return item.action + ' من ' + curr.duration + ' لـ ' + next.duration + ' ث'
  return 'من ' + curr.capacity + ' لـ ' + next.capacity + ' ' + item.unit
}
export function migrate(values: Record<string, unknown> | undefined, max: number) {
  const legacy = { fries: 'heat', egg: 'heat', falafel: 'heat', tea: 'charm', foul: 'tips', greens: '' }
  const result = newPerks()
  for (const key of keys) {
    const value = values?.[key] ?? values?.[legacy[key]]
    if (typeof value === 'number' && Number.isInteger(value))
      result[key] = Math.max(0, Math.min(max, value))
  }
  return result
}
