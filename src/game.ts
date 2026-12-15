import {special,dishes,festivals,type Dish} from './specials'
import {newPerks,specs,type Perks} from './equipment'
export {newPerks,type Perks} from './equipment'
export type Filling = 'foul' | 'fries' | 'falafel' | 'egg'
export type Meal = Filling | 'foulEgg' | 'bowl' | 'mix'
export type Sauce = 'tahini' | 'chili'
export const unlock = { tahini: 11, chili: 14, both: 16, lettuce: 19 }
type Sandwich = Exclude<Meal, 'egg' | 'bowl'>
export type Plate = Dish | '' | 'loaf' | Meal | `${Sandwich}${'' | 'A' | 'H' | 'AH'}${'' | 'L'}${'' | 'T'}`
export const baseFood = (item: string) => item.replace(/[AHLT]+$/, '')
export function dress(item: string, topping: 'A' | 'H' | 'L' | 'T') {
  return (baseFood(item) +
    ['A', 'H', 'L', 'T'].filter((k) => item.includes(k) || k === topping).join('')) as Plate
}
export type Order = Exclude<Plate, '' | 'loaf'> | 'tea'
export type Station = Sauce | Filling | 'bread' | 'lettuce' | 'tomato' | 'tea'
export type Cook = 'fries' | 'falafel' | 'egg'
export type Stove = {
  state: 'idle' | 'cooking' | 'ready' | 'burnt'
  remaining: number
  duration: number
  amount: number
}
export type Customer = {
  id: number
  special?: 'gift' | 'driver'
  face: number
  items: Order[]
  patience: number
  max: number
  paid: number
}
export type Event = { kind: string; slot?: number; value?: string | number }
export const days = 56
export const neighborhoods = ['الحسين', 'السيدة زينب', 'العتبة','شبرا','وسط البلد','إمبابة','إسكندرية']
export const district = (day: number) => neighborhoods[Math.floor((day - 1) / 8)]
export const openings: Record<number, string> = {
  1: 'افتح العيش وحط الفول وقدّم السندوتش',
  2: 'دوس على البرّاد لكل كوباية بعد الغليان',
  3: 'حط الطماطم بعد الحشو',
  5: 'للسندوتش المشكّل حط فول وبطاطس مع بعض',
  7: 'لطبق الفول اختار طبق فاضي من غير عيش',
  9: 'اقلي الطعمية وخدها قبل ما تتحرق',
  4: 'اسلق البيض، وبعدها دوس على الحلّة وطبق فاضي هيستقبل البيضة',
  6: 'عيش، بعده فول، وبعده بيضة مسلوقة على نفس الطبق',
  11: 'بعد الحشو دوس على إزازة الطحينة الخضرا',
  14: 'الغطا الأحمر للشطة، حطها بعد الحشو',
  16: 'لو الطلب فيه الإزازتين حط طحينة وشطة',
  13: 'الطلب الكبير فيه سندوتشين',
  19: 'حط الفول في العيش وبعده الخس من الصينية الخضرا',
  20: 'دوس على صينية الخس لما تفضى عشان تملاها',
  21: 'جرّب الخس مع الطحينة',
  22: 'الخس والطماطم ينفعوا مع بعض بأي ترتيب',
  17: 'في العتبة الزحمة بتزيد، جهّز من بدري',
}
const idle = (): Stove => ({ state: 'idle', remaining: 0, duration: 1, amount: 0 })
export function rules(day: number) {
  const total = 5 + Math.floor(Math.min(21, day) / 3.5)
  return {
    total,
    goal: total - (day < 4 ? 1 : 2),
    seconds: day === 1 ? 90 : Math.round(78 + Math.min(day,56) * 1.3),
    patience: Math.max(30, 38 - day * 0.3),
  }
}
export function makeMenu(day: number, random = Math.random): Order[][] {
  if (day === 1) return [['foul'], ['fries'], ['foul'], ['fries'], ['foul']]
  const meals: Order[] = ['foul', 'fries']
  if (day >= 4) meals.push('egg')
  if (day >= 6) meals.push('foulEgg')
  if (day >= 5) meals.push('mix')
  if (day >= 7) meals.push('bowl')
  if (day >= 9) meals.push('falafel', 'falafel')
  const pick = () => meals[Math.floor(random() * meals.length)]
  const first: Record<number, Order> = {
    2: 'tea',
    11: 'foulA',
    14: 'friesH',
    16: 'falafelAH',
    19: 'foulL',
    20: 'friesL',
    21: 'falafelAL',
    22: 'foulLT',
    23: 'friesHL',
    24: 'falafelLT',
    3: 'foulT',
    4: 'egg',
    6: 'foulEgg',
    5: 'mix',
    7: 'bowl',
    9: 'falafel',
  }
  let lastHeavy = -3
  return Array.from({ length: rules(day).total }, (_, i) => {
    const featured=special(day)
    if(featured && i%5===0)return [featured]
    if(featured && i===1)return ['foul']
    if(featured && i===2)return ['fries']
    if (!i && first[day]) return [first[day]]
    if (day >= 11 && first[day] && i < 3) return [i === 1 ? 'foul' : 'fries']
    const main = pick()
    const garnish =
      day >= 3 &&
      !['egg', 'foulEgg', 'bowl'].includes(main) &&
      random() < Math.min(0.45, 0.1 + day * 0.016)
    // Introduce lettuce alone, then allow one other topping. Never stack a complex side order.
    const leafy = day >= unlock.lettuce && !['egg', 'foulEgg', 'bowl'].includes(main) && random() < 0.24
    const veg = leafy ? (day >= 22 && garnish ? 'LT' : 'L') : garnish ? 'T' : ''
    let sauce = ''
    if (
      day >= unlock.tahini &&
      !['egg', 'bowl'].includes(main) &&
      (!leafy || day >= 21) &&
      veg.length < 2 &&
      random() < 0.32
    ) {
      const roll = random()
      sauce =
        day >= unlock.both && !veg && roll < 0.2 ? 'AH' : day >= unlock.chili && roll < 0.55 ? 'H' : 'A'
    }
    const order: Order[] = [(main + sauce + veg) as Order]
    if (veg.length + sauce.length < 2 && !(leafy && day < 21)) {
      if (day >= 13 && !veg && !sauce && (random() < 0.28 || !i)) order.push(pick())
      else if (random() < Math.min(0.46, 0.18 + day * 0.019)) order.push('tea')
    }
    // Leave one lighter ticket between double mains and avoid three complex tickets at once.
    if (order.length > 1) {
      const heavy = order[1] !== 'tea' || main === 'foulEgg' || main === 'mix'
      if (heavy && i - lastHeavy < 2) order.pop()
      else if (heavy) lastHeavy = i
    }
    return order
  })
}
export const isMeal = (p: Plate): p is Exclude<Plate, '' | 'loaf'> => p !== '' && p !== 'loaf'
export class Shift {
  readonly config
  readonly menu: Order[][]
  readonly guests: (Customer | null)[] = [null, null, null]
  readonly approach = [0, 0, 0]
  readonly respawn = [0, 0, 0]
  readonly plates: Plate[] = ['', '', '']
  readonly stoves: Record<Cook, Stove> = { fries: idle(), falafel: idle(), egg: idle() }
  selected = 0
  arrived = 0
  served = 0
  lost = 0
  sales: Record<string,number>={}
  tips=0
  wasted=0
  serviceTime=0
  private waiting=[0,0,0]
  get bestseller(){
    return Object.keys(this.sales).sort((a,b)=>this.sales[b]-this.sales[a])[0] as Order|undefined
  }
  burnt = 0
  lastBurn: Cook | undefined
  missedTea = 0
  coins = 0
  elapsed = 0
  combo = 0
  readonly supplies = {
    tea: { capacity: 2, left: 0, duration: 3, remaining: 0 },
    foul: { capacity: 5, left: 5, duration: 2.5, remaining: 0 },
    lettuce: { capacity: 3, left: 3, duration: 2, remaining: 0 },
    tomato: { capacity: 3, left: 3, duration: 2, remaining: 0 },
  }
  comboLeft = 0
  started = false
  done = false
  get hasUnsavedShift() {
    return this.started && !this.done
  }
  events: Event[] = []
  readonly visitor?: Customer['special']
  perfect=0
  readonly featured?:Dish
  readonly festival?:string
  constructor(
    public day: number,
    public perks: Perks = newPerks(),
    private random = Math.random,
    public endless=false,
    public rush=false,
    // Faces the player has served three times or more. A regular waits a little
    // longer and pays a little more, so the cast the journal tracks matters.
    private regulars: readonly number[] = [],
  ) {
    for(const k of ['tea','foul','tomato','lettuce'] as const){
      const key=k==='tomato'||k==='lettuce'?'greens':k
      const spec=specs(key,perks[key])
      Object.assign(this.supplies[k],spec,{left:k==='tea'?0:spec.capacity})
    }
    if(rush)this.endless=true
    this.config = rules(day)
    this.featured=special(day)
    this.festival=this.endless?undefined:festivals[day]
    this.menu = makeMenu(day, random)
    this.visitor =
      day === 8
        ? 'gift'
        : day === 10
          ? 'driver'
          : day > 10 && !openings[day]
            ? (['gift', 'driver', undefined] as const)[Math.floor(random() * 3)]
            : undefined
    if(this.festival)this.visitor=this.festival==='يوم الخير'?'gift':undefined
    if(this.rush)this.visitor=undefined
    if (this.visitor) this.menu[1] = [this.visitor === 'gift' ? 'foul' : 'fries']
    for (let i = 0; i < 3; i++) this.spawn(i)
    this.events = []
  }
  reserve: 'empty'|'boiling'|'full'='empty'
  reserveTime=0
  expand(){
    if(this.plates.length===3)this.plates.push('')
  }
  get plateOrder(){
    return this.plates.map((_,i)=>(this.selected+i)%this.plates.length)
  }
  boilReserve(){
    if(this.done||this.reserve!=='empty'||this.plates.length!==4)return
    if(!this.started){this.started=true;this.emit('start')}
    this.reserve='boiling'
    this.reserveTime=this.supplies.tea.duration
    this.emit('cook',undefined,'tea')
  }
  private refillFromReserve(){
    const tea=this.supplies.tea
    if(this.reserve==='full'&&!tea.remaining&&!tea.left){
      tea.left=tea.capacity
      this.reserve='empty'
    }
  }
  get wave(){return Math.min(3,1+Math.floor(this.elapsed/20))}
  get stars() {
    if(this.rush)return this.served>=12?3:this.served>=8?2:this.served>=5?1:0
    if(this.endless)return this.served>=20?3:this.served>=10?2:this.served>=5?1:0
    if (this.guests.some((g) => g?.special === 'gift')) return 0
    if (this.served < this.config.goal) return 0
    if (this.served === this.menu.length && this.burnt === 0) return 3
    return this.served >= this.menu.length - 1 ? 2 : 1
  }
  get resultTip() {
    if(this.rush)return 'خدمت '+this.served+' في دقيقة، و٥ / ٨ / ١٢ للنجوم'
    if(this.endless)return 'خدمت '+this.served+' زبون في الوردية المفتوحة'
    if (this.guests.some((g) => g?.special === 'gift')) return 'قدّم طلب الصدقة عشان تكمّل اليوم'
    if (!this.stars && this.lastBurn) {
      const pan = this.lastBurn === 'fries' ? 'البطاطس' : 'الطعمية'
      return 'الأكل اتحرق '+this.burnt.toLocaleString('ar-EG')+' مرة! اقلي '+pan+' على قد الطلب وشيلها أول ما تستوي'
    }
    if (!this.stars && this.missedTea && this.perks.tea < 3)
      return 'فيه زبون مشي مستني الشاي! اغلي الميّه بدري أو طوّر البرّاد'
    if (!this.stars) return this.left <= 0
      ? 'الوقت خلص! حضّر الطاسات من بدري'
      : 'مشي '+this.lost.toLocaleString('ar-EG')+' من الزباين! ابدأ باللي شريطه أحمر'
    if (this.stars === 3) return 'كل الزباين مبسوطة!'
    if (this.served === this.menu.length) return 'لـ ٣ نجوم، شيل الأكل قبل ما يتحرق'
    if (this.burnt) return 'لـ ٣ نجوم، خلّص كل الطلبات من غير حرق'
    return 'لـ ٣ نجوم، قدّم لكل الزباين قبل ما يمشوا'
  }
  get left() {
    return Math.max(0, (this.rush?60:this.config.seconds) - this.elapsed)
  }
  private emit(kind: string, slot?: number, value?: number | string) {
    this.events.push({ kind, slot, value })
  }
  private spawn(i: number) {
    if (this.arrived >= this.menu.length) return
    const id = this.arrived++,
      items = this.menu[id].slice()
    const special = id === 1 || (this.festival==='يوم الخير' && id%5===3) ? this.visitor : undefined
    const face=special==='gift'?13:special==='driver'?12:[6,7,8,0,9,1,10,2,11,3,4,5][(id+this.day-1)%12]
    if(special==='gift')items.splice(0,items.length,'foul')
    if(this.day>=25 && id%5!==0 && !special){
      if(face===6||face===0)items.splice(0,items.length,'foul')
      if(face===8)items.splice(0,items.length,'fries')
      if(face===11||this.festival==='طلبية ورشة'&&id%3===1)items.splice(0,items.length,'foul','fries')
      if(this.festival==='سحور رمضان'&&id%3===1)items.splice(0,items.length,'foulEgg','tea')
    }
    const max =
      this.config.patience * (special === 'driver' ? 0.78 : 1) +
      (items.length - 1) * 4 +
      (items[0].length - baseFood(items[0]).length) * 1.5
    this.waiting[i]=0
    this.guests[i] = {
      id,
      special,
      face,items,
      ...(() => {const patience=Math.max(10,max*(face===10?.92:face===2?1.16:1)-(this.rush?(this.wave-1)*3:this.endless?Math.floor(id/5):0)+(this.regulars.includes(face)?3:0));return {patience,max:patience}})(),
      paid: 0,
    }
    this.emit('arrive', i)
  }
  private leave(i: number) {
    this.guests[i] = null
    this.respawn[i] = this.rush?[0,1.4,.75,.3][this.wave]:this.festival==='زحمة الصبح'?0.6:this.festival==='أتوبيس وقف'&&this.served<8?0.25:2.3
    if(this.endless){
      if(!this.rush&&this.lost>=3)return this.finish()
      if(this.arrived>=this.menu.length-2)this.menu.push(...makeMenu(this.day,this.random))
      return
    }
    if (this.served + this.lost === this.menu.length || this.lost > this.menu.length - this.config.goal)
      this.finish()
  }
  private finish() {
    if (this.done) return
    this.done = true
    this.emit('end')
  }
  // During a lesson only the demonstrated station advances. Arrivals still finish walking.
  tick(dt: number, lesson?: Station | 'freeze') {
    if (this.done) return
    for (let i=0; i<3; i++) {
      if (!this.approach[i]) continue
      this.approach[i] = Math.max(0, this.approach[i] - dt)
      if (!this.approach[i]) this.emit('atCart',i)
    }
    if (!this.started || lesson === 'freeze') return
    for (const [key, stock] of Object.entries(this.supplies)) {
      if (lesson && lesson !== key) continue
      if (stock.remaining <= 0) continue
      stock.remaining = Math.max(0, stock.remaining - dt)
      if (stock.remaining < 1e-6) {
        stock.remaining = 0
        stock.left = stock.capacity
        this.emit('ready', undefined, key)
      }
    }
    if(!lesson&&this.reserve==='boiling'){
      this.reserveTime=Math.max(0,this.reserveTime-dt)
      if(!this.reserveTime){
        this.reserve='full'
        this.refillFromReserve()
        this.emit('ready',undefined,'tea')
      }
    }
    const wave=this.wave
    if (!lesson) this.elapsed += dt
    if(this.rush&&wave!==this.wave)this.emit("wave",undefined,this.wave)
    if ((!this.endless||this.rush) && this.left <= 0) return this.finish()
    if (!lesson && (this.comboLeft = Math.max(0, this.comboLeft - dt)) === 0) this.combo = 0
    for (const key of ['fries', 'falafel', 'egg'] as const) {
      if (lesson && lesson !== key) continue
      const s = this.stoves[key]
      if (lesson && s.state !== 'cooking') continue
      if (s.state === 'cooking' || s.state === 'ready') {
        if (key === 'egg' && s.state === 'ready') continue
        if (s.state === 'ready' && s.remaining > 4 && s.remaining - dt <= 4 && s.remaining - dt > 0)
          this.emit('warning', undefined, key)
        s.remaining -= dt
        if (s.remaining <= 0) {
          if (s.state === 'cooking') {
            s.state = 'ready'
            s.duration = s.remaining = (this.day < 4 ? 15 : 21) + Math.min(2,this.perks[key]) * 10
            s.amount = specs(key,this.perks[key]).capacity
            this.emit('ready', undefined, key)
          } else {
            this.wasted+=s.amount
            s.state = 'burnt'
            s.amount = 0
            this.lastBurn=key
            this.burnt++
            this.combo = 0
            this.emit('burnt', undefined, key)
          }
        }
      }
    }
    if (lesson) return
    for (let i = 0; i < 3 && !this.done; i++) {
      const g = this.guests[i]
      if(g&&!this.approach[i])this.waiting[i]+=dt
      if (!g) {
        if ((this.respawn[i] -= dt) <= 0) this.spawn(i)
      } else if (!this.approach[i] && g.special !== 'gift' && (g.patience -= dt) <= 0) {
        if(g.items.includes('tea')&&!this.supplies.tea.left)this.missedTea++
        this.lost++
        this.combo = 0
        this.emit('lost', i)
        this.leave(i)
      }
    }
  }
  recipient(plate: number) {
    const item = this.plates[plate]
    return isMeal(item) ? this.match(item) : -1
  }
  match(item: Order) {
    let best = -1
    this.guests.forEach((g, i) => {
      if (this.approach[i]) return
      if (g?.special === 'gift' && g.items.includes(item)) best = i
      else if (
        this.guests[best]?.special !== 'gift' &&
        g?.items.includes(item) &&
        (best < 0 || g.patience < this.guests[best]!.patience)
      )
        best = i
    })
    return best
  }
  private sell(item: Order, slot: number, plate = -1) {
    const g = this.guests[slot]!
    g.items.splice(g.items.indexOf(item), 1)
    g.paid += item === 'tea' ? 4 : item.startsWith('mix') ? 14 : 9
    g.paid += 2 * (item.length - baseFood(item).length)
    if (plate >= 0) {
      this.plates[plate] = ''
      this.selected = Math.max(0, this.plates.indexOf('loaf'))
    }
    if(g.special!=='gift')this.sales[item]=(this.sales[item]??0)+1
    this.emit('recipeServed',slot,item)
    this.emit('serve', slot, plate)
    if (g.items.length) {
      g.patience = Math.min(g.max, g.patience + 3)
      return
    }
    this.served++
    this.serviceTime+=this.waiting[slot]
    if (g.special === 'gift') {
      this.emit('gift', slot)
      this.leave(slot)
      return
    }
    this.combo = Math.min(5, this.combo + 1)
    this.comboLeft = 5.5
    const fast=(this.day>1||this.endless) && g.patience/g.max>.87
    if(fast){this.perfect++;this.emit('perfect',slot)}
    const pay = (fast?3:0)+(g.face===11?3:0)+g.paid + Math.ceil((g.patience / g.max) * 5) + (this.combo - 1) * 2
    this.tips+=Math.ceil((g.patience/g.max)*5)+(g.face===11?3:0)
    this.coins += pay + (this.regulars.includes(g.face) ? 2 : 0)
    this.emit('paid', slot, pay)
    this.leave(slot)
  }
  private hint(msg: string) {
    this.emit('hint', undefined, msg)
  }
  plate(i: number) {
    if (this.done) return
    this.selected = i
  }
  serve(i: number) {
    if (this.done) return
    const p = this.plates[i]
    if (isMeal(p)) {
      const target = this.recipient(i)
      if (target >= 0) return this.sell(p, target, i)
      this.hint('كمّل الطلب أو اضغط مطوّل عشان تشيله')
    } else if (!p) this.hint(this.day >= 7 ? 'اختار عيش أو حط فول في الطبق' : 'دوس على سلة العيش')
  }
  canPourFor(i: number) {
    const items = this.guests[i]?.items
    return !this.done && !this.approach[i] && this.supplies.tea.left > 0 && items?.length === 1 && items[0] === 'tea'
  }
  private pourTea(slot: number) {
    this.supplies.tea.left--
    this.refillFromReserve()
    this.sell('tea', slot)
  }
  guest(i: number) {
    const g = this.guests[i]
    if (this.done || !g || this.approach[i]) return
    if (this.canPourFor(i)) return this.pourTea(i)
    const index =
      this.plateOrder.find((i) => {
        const p = this.plates[i]
        return isMeal(p) && g.items.includes(p)
      }) ?? -1
    if (index >= 0) return this.sell(this.plates[index] as Order, i, index)
    this.hint(g.items.includes('tea') ? 'دوس على البرّاد عشان تقدّم الشاي' : 'حضّر الطلب اللي في الصورة')
  }
  discard(i: number) {
    if (this.done || !this.plates[i]) return
    this.wasted++
    this.plates[i] = ''
    this.selected = i
    this.emit('trash', i)
  }
  feature(){
    const dish=this.featured
    if(!dish||this.done)return
    const [,need,hint]=dishes[dish]
    const plate=this.selected
    if(need==='tea'){
      if(!this.supplies.tea.left)return this.use('tea')
      const slot=this.match(dish)
      if(slot<0)return this.hint('استنى طلب '+dishes[dish][0])
      this.supplies.tea.left--
    this.refillFromReserve()
      this.emit('drink',slot,dish)
      this.sell(dish,slot)
      return
    }
    if(this.plates[plate]!==need)return this.hint(hint)
    if(!this.started){this.started=true;this.emit('start')}
    this.plates[plate]=dish
    this.emit('feature',plate,dish)
  }
  use(key: Station) {
    if (this.done) return
    if (!this.started) {
      this.started = true
      this.emit('start')
    }
    if ((key === 'tahini' || key === 'chili') && this.day < unlock[key]) return
    if (key === 'lettuce' && this.day < unlock.lettuce) return
    if (key === 'tea' || key === 'lettuce' || key === 'tomato' || key === 'foul') {
      const stock = this.supplies[key]
      if (stock.left === 0) {
        if (!stock.remaining) {
          stock.remaining = stock.duration
          this.emit('cook', undefined, key)
        }
        return
      }
    }
    if (key === 'tea') {
      const target = this.match('tea')
      if (target >= 0) this.pourTea(target)
      else this.hint('مفيش طلب شاي دلوقتي')
      return
    }
    const indexes = this.plateOrder
    if (key === 'bread') {
      const free = indexes.filter((i) => !this.plates[i]).slice(0, this.plates.includes('loaf') ? 1 : 2)
      if (!free.length) return this.hint('كل الأطباق مشغولة')
      for (const i of free) this.plates[i] = 'loaf'
      this.selected = free[0]
      this.emit('cut', undefined, free.join(','))
      return
    }
    if (key === 'tomato' || key === 'lettuce' || key === 'tahini' || key === 'chili') {
      const code = ({ tomato: 'T', lettuce: 'L', tahini: 'A', chili: 'H' } as const)[key]
      const veg = key === 'tomato' || key === 'lettuce'
      const i = this.selected
      const p = this.plates[i]
      const accepts = (food: Plate) =>
        isMeal(food) && !(food in dishes) && !food.includes(code) &&
        !['bowl', 'egg'].includes(baseFood(food)) && !(veg && baseFood(food) === 'foulEgg')
      if (!accepts(p)) {
        const target = this.plates.findIndex((food) => accepts(food) && this.match(dress(food, code) as Order) >= 0)
        if (target >= 0) return this.emit('hint', target, 'اختار السندوتش المنوّر الأول')
        if (p.includes(code)) return this.hint('الإضافة دي موجودة بالفعل')
        if (isMeal(p)) return this.hint('الإضافة دي محتاجة سندوتش تاني')
        return this.hint(p === 'loaf' ? 'حط الحشو الأول' : 'اختار سندوتش الأول')
      }
      if (veg) this.supplies[key].left--
      this.plates[i] = dress(p, code)
      this.emit(veg ? 'place' : 'drizzle', i, key)
      return
    }
    const stove = key === 'foul' ? null : this.stoves[key]
    if (stove) {
      if (stove.state === 'burnt') {
        Object.assign(stove, idle())
        this.emit('trash')
        return
      }
      if (stove.state === 'idle') {
        stove.state = 'cooking'
        stove.remaining = stove.duration = specs(key,this.perks[key]).duration
        this.emit('cook', undefined, key)
        return
      }
      if (stove.state === 'cooking') return this.hint('لسّه بتستوي')
    }
    if (key === 'egg' && stove) {
      const target = [this.selected].find(
        (i) =>
          this.plates[i] === 'foul' &&
          this.guests.some((g) => g?.items.some((p) => baseFood(p) === 'foulEgg')) &&
          (i === this.selected || this.match('egg') < 0),
      )
      const i = target ?? [this.selected].find((i) => !this.plates[i])
      if (i === undefined) return this.hint('اختار طبق فاضي أو سندوتش فول')
      this.plates[i] = target === undefined ? 'egg' : 'foulEgg'
      this.selected = i
      this.emit('place', i, key)
      if (--stove.amount === 0) Object.assign(stove, idle())
      return
    }
    const opposite = key === 'fries' ? 'foul' : key === 'foul' ? 'fries' : null
    const wantsMix =
      this.day >= 5 && this.guests.some((g) => g?.items.some((p) => baseFood(p) === 'mix'))
    const canMix = (i: number) => opposite && this.plates[i] === opposite && wantsMix
    const wantsBowl = key === 'foul' && (this.match('bowl') >= 0 || !!this.featured && dishes[this.featured][1]==='bowl')
    const i = [this.selected].find(
      (i) => this.plates[i] === 'loaf' || canMix(i) || (wantsBowl && !this.plates[i]),
    )
    if (i === undefined) return this.hint('اختار طبق فيه عيش أو دوس على السلة')
    if (key === 'foul') this.supplies.foul.left--
    this.plates[i] = canMix(i) ? 'mix' : this.plates[i] ? key : 'bowl'
    this.selected = i
    this.emit('place', i, key)
    if (stove && --stove.amount === 0) Object.assign(stove, idle())
  }
}
