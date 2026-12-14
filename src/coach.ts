import { type Shift, type Order, type Station, type Cook, baseFood, openings } from './game'
import { recipe } from './recipes'
import { dishes, special, type Dish } from './specials'

export const art: Record<Station,string> = {
  bread:'basket', foul:'pot', egg:'egg', tea:'kettle', fries:'friestwo', falafel:'falafelone',
  tomato:'tomato', lettuce:'lettuce', tahini:'tahini', chili:'chili'
}
export const intro = (day:number) => {
  const dish=special(day)
  if(dish && special(day-1)!==dish)return dishes[dish][2]
  if(day===8)return 'طلب الصدقة على حسابنا، لازم نقدّمه قبل ما اليوم يخلص'
  if(day===10)return 'السواق مستعجل، خلّص طلبه الأول'
  return openings[day]
}
export function unlocked(day:number) {
  const all: Order[]=['foul','fries']
  const additions:Record<number,Order[]>={2:['tea'],3:['foulT'],4:['egg'],5:['mix'],6:['foulEgg'],7:['bowl'],9:['falafel'],11:['foulA'],14:['friesH'],16:['falafelAH'],19:['foulL'],21:['falafelAL'],22:['foulLT']}
  for(let d=2;d<=day;d++){
    if(additions[d])all.push(...additions[d])
    const dish=special(d)
    if(dish && !all.includes(dish))all.push(dish)
  }
  return all
}
export type Step={action:string,text:string,wait?:Station}
const add:Record<Station,string>={
  bread:'افتح رغيف من السلة',foul:'خد كبشة فول',fries:'حط البطاطس في العيش',egg:'خد بيضة مسلوقة',
  falafel:'حط الطعمية في العيش',tea:'دوس على البرّاد وصبّ الشاي',tomato:'حط الطماطم جوّه العيش',
  lettuce:'زوّد خس',tahini:'دوس على الطحينة',chili:'زوّد شطّة'
}
const heat={fries:'اقلي البطاطس',falafel:'اقلي الطعمية',egg:'اسلق البيض'}
function use(g:Shift,key:Station):Step{
  const action='use:'+key
  if(key in g.stoves){
    const state=g.stoves[key as Cook].state
    if(state==='idle')return {action,text:heat[key as Cook]}
    if(state==='burnt')return {action,text:'نضّف الطاسة الأول'}
    if(state==='cooking')return {action,text:'استنى لحد ما الأكل يستوي',wait:key}
  }
  if(key in g.supplies){
    const stock=g.supplies[key as keyof Shift['supplies']]
    if(stock.remaining)return {action,text:key==='tea'?'استنى البخار يطلع':'استنى لحد ما تتملي',wait:key}
    if(!stock.left)return {action,text:key==='tea'?'حط البرّاد على النار':'دوس عشان تملاها تاني'}
  }
  return {action,text:add[key]}
}
// Recompute against real plates. A partial sandwich may already have toppings in any order.
export function nextStep(g:Shift,slot:number):Step|undefined{
  const item=g.guests[slot]?.items[0]
  if(!item||g.approach[slot])return
  const dish=item in dishes?dishes[item as Dish]:undefined
  const feature={action:'feature',text:'دوس على '+dish?.[0]}
  if(item==='tea'||dish?.[1]==='tea')return dish&&g.supplies.tea.left?feature:use(g,'tea')
  const ready=g.plates.indexOf(item)
  if(ready>=0)return {action:'serve:'+ready,text:'دوس على الصح الأخضر للتقديم'}
  const steps=recipe(item)
  let best=-1, missing=steps
  for(const i of [g.selected,(g.selected+1)%3,(g.selected+2)%3]){
    const p=g.plates[i]
    if(p in dishes || p==='bowl' && !dish || p==='egg' && !dish)continue
    if(p && p!=='loaf' && baseFood(p)!==baseFood(dish?.[1]||item) &&
      !(p==='foul' && ['mix','foulEgg'].includes(baseFood(item))) && !(p==='fries'&&baseFood(item)==='mix'))continue
    const have:Station[]=p==='loaf'?['bread']:p?recipe(p):[]
    if(!have.every(k=>steps.includes(k)))continue
    const rest=steps.filter(k=>!have.includes(k))
    if(best<0||rest.length<missing.length){best=i;missing=rest}
  }
  if(best<0)return
  if(best!==g.selected)return {action:'plate:'+best,text:g.plates[best]?'اختار الطبق ده':'اختار طبق فاضي'}
  return missing.length?use(g,missing[0]):dish?feature:undefined
}
