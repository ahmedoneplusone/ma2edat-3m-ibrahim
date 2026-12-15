import {assemble} from './assembly'
import {weather} from './weather'
import {mastery,record,weeklyState,challenges} from './progress'
import {friendship,visits,stories} from './friends'
import {art,intro,unlocked,nextStep,type Step} from './coach'
import './coach.css'
import {dishes,visitors,type Dish} from './specials'
import { falafelURL } from './sandwich'
import {batchArt} from './batches'
import {equipment,benefit,specs,migrate} from './equipment'
import {buyCoins,coinCatalog,recover} from './store'
import {prices,seconds,complete,upgrade,credit,grantReward,remaining,keys,skipCost,extensionCost,type Timers,type Timer} from './economy'
import {iosStore,bootStore,offer,catalog,checkout,prepareBreak,cancelBreak,nextShift,rewardAd} from './store'
import { panStatus } from './stationStatus'
import { describe, recipe } from './recipes'
import { cairo } from './cairo'
import '@fontsource-variable/baloo-bhaijaan-2'
import './style.css'
import './customers.css'
import './festival.css'
import './road.css'
import { enterCart, leaveCart, handOff, advanceVisitors } from './customers'
import { App } from '@capacitor/app'
import { Capacitor } from '@capacitor/core'
import { Mixer, audioLogClear, audioLogEnabled, type Settings } from './audio'
import {
  Shift,
  isMeal,
  baseFood,
  unlock,
  days,
  district,
  openings,
  newPerks,
  rules,
  type Station,
  type Order,
  type Plate,
  type Cook,
  type Perks,
} from './game'
import { icon, defs } from './icons'

const $ = (id: string) => document.getElementById(id)!
const stage = $('stage'),
  view = $('view'),
  overlay = $('overlay'),
  fx = $('fx')
document.body.insertAdjacentHTML('afterbegin', defs)
const img = (name: string, cls = '') =>
  `<img draggable="false" class="${cls}" src="/art/${name}.webp" alt="">`
const btn = (act: string, label: string, inner: string, cls = '') =>
  `<button data-act="${act}" aria-label="${label}" class="${cls}">${inner}</button>`
const round = (act: string, label: string, symbol: string, cls = '') =>
  btn(act, label, icon(symbol), 'round ' + cls)
const storage = 'ibrahim.cart.v1'
const blank = {
  counts:{} as Record<string,number>,
  week:0,weeklyCount:0,prizes:0,
  expanded:false,
  finish:0,
  cash: 0,
  ready: 0,
  rushBest:0,
  best:0,seen:Array<number>(14).fill(0),daily:'',adDay:'',adCount:0,
  timers:{} as Timers,
  receipts:[] as string[],
  day: 1,
  stars: Array<number>(days).fill(0),
  perks: newPerks(),
  levels:{voice:1,music:1,sfx:1,street:1},
  settings: {battery:false,haptics:true,cloud:false, music: true, voice: true, sfx: true, street: true },
}
// Old saves stored the end of a timer as a wall-clock stamp; new ones store the
// seconds left and when they were last settled. Both are accepted here.
function timers(raw: unknown): Timers {
  const out: Timers = {}
  if (!raw || typeof raw !== 'object') return out
  for (const key of keys) {
    const value = (raw as Record<string, unknown>)[key]
    if (typeof value === 'number' && value > 0)
      out[key] = { left: Math.max(0, (value - Date.now()) / 1000), seen: Date.now() }
    else if (
      value &&
      typeof value === 'object' &&
      typeof (value as Timer).left === 'number' &&
      typeof (value as Timer).seen === 'number'
    )
      out[key] = { left: Math.max(0, Math.min((value as Timer).left, 3600)), seen: (value as Timer).seen }
  }
  return out
}
function load(): typeof blank {
  try {
    const saved = JSON.parse(localStorage.getItem(storage) ?? 'null')
    if (!saved) return blank
    const integer = (v: unknown, min: number, max: number) =>
      typeof v === 'number' && Number.isInteger(v) ? Math.max(min, Math.min(max, v)) : min
    return {
      counts:Object.fromEntries(unlocked(days).map(item=>[baseFood(item),integer(saved.counts?.[baseFood(item)],0,999999)])),
      week:integer(saved.week,0,99999),weeklyCount:integer(saved.weeklyCount,0,999),prizes:integer(saved.prizes,0,15),
      expanded:saved.expanded===true,
      finish:integer(saved.finish,0,8),
      timers:timers(saved.timers),
      receipts:Array.isArray(saved.receipts)?saved.receipts.filter((id:unknown)=>typeof id==='string'):[],
      rushBest:integer(saved.rushBest,0,99999),
      best:integer(saved.best,0,999999),daily:typeof saved.daily==='string'?saved.daily:'',
      adDay:typeof saved.adDay==='string'?saved.adDay:'',adCount:integer(saved.adCount,0,999),
      seen:blank.seen.map((_,i)=>integer(saved.seen?.[i],0,999999)),
      cash: integer(saved.cash, 0, Number.MAX_SAFE_INTEGER),
      ready: integer(saved.ready, 0, 99),
      day: saved.day===24 && saved.stars?.[23]>0?25:integer(saved.day, 1, days),
      stars: blank.stars.map((_, i) => integer(saved.stars?.[i], 0, 3)),
      perks:migrate(saved.perks,3),
      levels:Object.fromEntries(Object.keys(blank.levels).map(k=>[k,typeof saved.levels?.[k]==='number'?Math.min(1,Math.max(0,saved.levels[k])):1])) as typeof blank.levels,
      settings: {
        battery:!!saved.settings?.battery,haptics:saved.settings?.haptics!==false,cloud:!!saved.settings?.cloud,
        music: saved.settings?.music !== false,
        voice: saved.settings?.voice !== false,
        sfx: saved.settings?.sfx !== false,
        street: saved.settings?.street ?? saved.settings?.sfx !== false,
      },
    }
  } catch {
    return blank
  }
}
const save = load(),
  audio = new Mixer(save.settings)
audio.levels=save.levels
const native=(window as any).webkit?.messageHandlers?.cart
function syncCloud(){
 if(save.settings.cloud)native?.postMessage({progress:{stars:save.stars,day:save.day,best:save.best,seen:save.seen,perks:save.perks}})
}
window.addEventListener('cartProgress',((e:CustomEvent)=>{
 if(!save.settings.cloud)return
 const {stars,day,best,seen,perks}=e.detail
 const high=(a:number,b:number,cap=Number.MAX_SAFE_INTEGER)=>Number.isSafeInteger(b)?Math.min(cap,Math.max(a,b)):a
 save.day=high(save.day,day,days)
 save.best=high(save.best,best)
 save.stars=save.stars.map((v,i)=>high(v,stars?.[i],3))
 save.seen=save.seen.map((v,i)=>high(v,seen?.[i]))
 for(const k of keys)save.perks[k]=high(save.perks[k],perks?.[k],3)
 persist()
 if(!game&&!panel)home()
}) as EventListener)
overlay.addEventListener('input',e=>{
 const input=e.target as HTMLInputElement
 const key=input.dataset.volume as keyof typeof save.levels
 if(key in save.levels){audio.volume(key,+input.value/100);persist()}
})
function persist() {
  try {
    localStorage.setItem(storage, JSON.stringify(save))
    syncCloud()
    return true
  } catch {
    toast('المساحة مش كفاية لحفظ التقدم')
    return false
  }
}
let game: Shift | null = null,
  panel = '',
  page = 0,
  paused = false
let suggestionTimer = 0,
  toastTimer = 0,
  holdTimer = 0,
  held = false
let platePress: { id: number; x: number; y: number; button: HTMLButtonElement } | undefined
function cancelHold() {
  clearTimeout(holdTimer)
  platePress?.button.classList.remove('discarding')
  platePress = undefined
}
function size() {
  cancelHold()
  const portrait = innerHeight > innerWidth
  const w = portrait ? innerHeight : innerWidth,
    h = portrait ? innerWidth : innerHeight
  const height = Math.min(h, w / 1.76)
  stage.style.width = Math.min(w, height * 2.32) + 'px'
  stage.style.height = height + 'px'
  stage.style.setProperty('--u', height / 100 + 'px')
  stage.style.transform = 'translate(-50%,-50%)' + (portrait ? ' rotate(90deg)' : '')
}
window.addEventListener('resize', size)
size()
// A transient message takes the strip above the sheet, and the sheet's own
// title pill steps aside while it is up: one rule for every sheet, so a toast
// is never drawn over text or over a control.
function toast(msg: string) {
  const el = $('toast')
  const sheet = overlay.querySelector<HTMLElement>('.sheet')
  el.textContent = msg
  el.className = 'show'
  el.style.top = ''
  // Sit just above the sheet's own top border, so the message reads as part of
  // the sheet instead of floating at the screen edge. The pill above the sheet
  // is out of the way while the message is up, so the only thing this can meet
  // is the sheet's decorative rim.
  if (sheet) {
    const gap = 4
    const top = sheet.getBoundingClientRect().top - el.getBoundingClientRect().height - gap
    el.style.top = Math.max(2, top) + 'px'
  } else {
    // No sheet: the play screen has no free strip up top (the header, then the
    // guests' cards), so the message sits at the foot over the counter's
    // decorative label, which steps aside while it is up.
    const h = el.getBoundingClientRect().height
    el.style.top = Math.max(2, window.innerHeight - h - 10) + 'px'
    document.querySelector('.table b')?.classList.add('away')
    $('guide').classList.add('away')
  }
  overlay.querySelector('.sheet h2')?.classList.add('away')
  clearTimeout(toastTimer)
  toastTimer = window.setTimeout(() => {
    el.className = ''
    el.style.top = ''
    overlay.querySelector('.sheet h2.away')?.classList.remove('away')
    document.querySelector('.table b.away')?.classList.remove('away')
    $('guide').classList.remove('away')
  }, 1750)
}
function pop(el: HTMLElement) {
  el.animate([{ scale: '1' }, { scale: '1.14', offset: 0.4 }, { scale: '1' }], {
    duration: 280,
    easing: 'ease-out',
  })
}
// The coin counter is a control, not a label: every place it appears opens the
// coin sheet. The id stays on the number so the balance can still be updated.
const gold = (amount: number) =>
  `<button class="counter gold" data-act="packs" aria-label="رصيدك ${amount} جنيه، افتح شراء الجنيه">${icon('coin')}${icon('coinBack')}<b id="gold">${amount}</b></button>`
// The counter turns over once when the balance changes: the front turns away,
// the back lands face up, holds, and the front comes back. Two things it never
// does: flip on the first paint of a screen, or flip once per coin in a burst.
// A change schedules the flip, and any further change while it is pending just
// resets that one timer, so a batch of coins turns the coin once.
let coinFlipTimer = 0
let coinFlipping = false
function setGold(amount: number) {
  const el = $('gold')
  if (!el) return
  const text = String(amount)
  if (el.dataset.painted !== '1') {
    el.dataset.painted = '1'
    el.textContent = text
    return
  }
  if (el.textContent === text) return
  el.textContent = text
  if (coinFlipping) return
  clearTimeout(coinFlipTimer)
  coinFlipTimer = window.setTimeout(flipCoin, 110)
}
function flipCoin() {
  const counter = $('gold')?.parentElement
  if (!counter || coinFlipping) return
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) return
  coinFlipping = true
  counter.classList.add('flipping')
  window.setTimeout(() => {
    counter.classList.remove('flipping')
    coinFlipping = false
  }, 920)
}
function clear() {
  lastWelcome=-Infinity
  guided=false; step=undefined; idle=0; hinted=false
  cancelBreak()
  clearTimeout(poseTimer)
  reaction?.cancel()
  scoopMotion?.cancel()
  audio.reset()
  paused = false
  panel = ''
  overlay.replaceChildren()
  fx.replaceChildren()
  cancelHold()
  $('toast').className = ''
}
function home() {
  clear()
  // The menu sits on the same street as a shift, so the theme plays here too
  // instead of only inside a shift.
  audio.street(true)
  game = null
  stage.className = 'home'
  $('street').replaceChildren()
  view.innerHTML = `
    <div class="rays"></div>
    <div class="table"></div>
    <div class="hero">${img('chef')}${sparkles()}</div>
    <div class="still pot">${img('pot')}${steam()}</div>
    <div class="still stack">${img('basket')}</div>
    <div class="still tea">${img('tea')}${steam()}</div>
    <div class="brand">${img('logo')}${sparkles()}</div>
    <div class="bar">${round('settings', 'الإعدادات', 'gear')}</div>
    ${gold(save.cash)}
    <button class="journal decorate" data-act="decorate">زينة العربية</button>
    <button class="journal" data-act="journal">دفتر العربية</button>
    <div class="actions">
      ${btn('levels', 'المراحل', icon('map') + '<span>المراحل</span>', 'side round')}
      ${btn('play', 'العب', icon('play') + '<div dir="rtl">العب<small>اليوم ' + save.day + '</small></div>', 'playNow green')}
      ${btn('shop', 'التطوير', icon('shop') + '<span>التطوير</span>' + (save.ready ? '<i class="readyDot" aria-label="تطوير جاهز">' + save.ready + '</i>' : ''), 'side round')}
    </div>`
}
function sparkles() {
  return '<i class="spark"></i>'.repeat(5)
}
function steam() {
  return '<div class="steam"><i></i><i></i><i></i></div>'
}
function show(title: string, html: string, cls = '') {
  // The body is its own scroller so a tall sheet can never push its title off
  // the screen: the pill stays where it is and the page inside scrolls.
  overlay.innerHTML = `<section class="sheet ${cls}" dir="rtl" role="dialog" aria-label="${title}"><h2>${title}</h2><div class="sheetBody">${html}</div></section>`
}
const close = () => round('close', 'إغلاق', 'close', 'red exit')
const ratings = (n: number, reveal = false) =>
  `<div class="stars${reveal ? ' reveal' : ''}" role="img" aria-label="${n} من ٣ نجوم">${[1, 2, 3].map((i) => `<span class="${i <= n ? '' : 'off'}">${icon('star')}</span>`).join('')}</div>`
const today=()=>new Date().toDateString()
// The rewarded ad is capped per calendar day in the player's own timezone, the
// same way the daily bonus works, so it needs no network and does not reset on
// a rolling 24 hours. The stored day is compared as a string, so winding the
// device clock back does not hand out a fresh day either.
const adLimit=5
const dayKey=()=>{const d=new Date();return d.getFullYear()+'-'+String(d.getMonth()+1).padStart(2,'0')+'-'+String(d.getDate()).padStart(2,'0')}
const adLeft=()=>dayKey()>save.adDay?adLimit:Math.max(0,adLimit-save.adCount)
const adDigits=(n:number)=>String(n).replace(/[0-9]/g,d=>'٠١٢٣٤٥٦٧٨٩'[+d])
// One numeral system for player-facing numbers: the journal mixes Arabic-Indic
// digits elsewhere, so every count on that screen goes through the same map.
const ar=(n:number)=>adDigits(n)
function adButton(){
  const left=adLeft()
  return left
    ? btn('adcoins','شوف إعلان','+ ٥٠ جنيه<i class="adLeft">'+adDigits(left)+'/'+adDigits(adLimit)+'</i>','orange')
    : '<button class="orange adOff" disabled>وصلت للحد النهارده</button>'
}
function dailyGoal(){return 2+new Date().getDay()%4}
const finishes=['الأصلي','بحري','الجنينة','ليالي','دهبي']
const required=[0,0,6,18,40]
let previewFinish=0
function trim(id:number){
 if(!id)return ''
 const lamp='<svg viewBox="0 0 40 120"><path d="M20 0V50" stroke="#552411" stroke-width="3"/><path fill="#ffb91b" stroke="#8e3e09" stroke-width="3" d="M20 47L37 65L31 92L20 105L9 92L3 65Z"/><path fill="#fffac0" d="M20 55L28 67L24 88L20 94L16 88L12 67Z"/><path stroke="#92370f" stroke-width="4" d="M3 65H37M8 91H32"/></svg>'
 return '<div class="fringe"></div>'+(id>=2?'<div class="lampPair">'+lamp+lamp+'</div>':'')
}
function decorate(id=save.finish){
 panel='decorate'
 previewFinish=id
 const stars=save.stars.reduce((a,b)=>a+b,0)
 const available=[...finishes,...challenges.map(c=>c.prize)]
 const canWear=(i:number)=>i<5?stars>=required[i]:!!(save.prizes&(1<<(i-5)))
 const allowed=canWear(id)
 show('زينة العربية',close()+'<div class="cartSample" data-finish="'+id+'">'+img('host')+trim(id)+'</div><div class="choices">'+available.map((name,i)=>
 '<button data-act="finish:'+i+'" data-finish="'+i+'" aria-pressed="'+(id===i)+'">'+name+(!canWear(i)?'<span class="need">'+(i<5?icon('star')+ar(required[i]):icon('lock')+challenges[i-5].name)+'</span>':'')+'</button>').join('')+'</div><div class="row"><strong>'+
 (allowed?'معاك '+ar(stars)+' نجمة':id>4?'جايزة تحدّي '+challenges[id-5].name:'فاضل '+ar(required[id]-stars)+' نجمة')+'</strong>'+(allowed?btn('applyFinish','اختيار','اختيار','green'):'')+'</div>','workshop')
}
function friend(i:number){
 panel='friend'
 const {name,left}=friendship(save.seen[i])
 const [who,bio]=visitors[i]
 show(who,close()+'<div class="history"><strong>'+name+'</strong><b>'+bio+'</b>'+stories[i].map((line,j)=>'<p class="'+(save.seen[i]>=visits[j]?'met':'')+'">'+(save.seen[i]>=visits[j]?line:'الحكاية بتتفتح بعد '+visits[j]+' زيارات')+'</p>').join('')+'<strong>'+(left?'فاضل '+left+' على الحكاية الجاية':'♥ من أهل العربية')+'</strong></div>','workshop')
}
function journal(){
 panel='journal'
 const week=weeklyState(save,new Date())
 const pct=Math.round(100*Math.min(1,week.count/week.goal))
 const regular=save.seen.map((n,i)=>[i,n] as const).filter(([,n])=>n>0).sort((a,b)=>b[1]-a[1]).slice(0,4)
 const cards=regular.map(([i,n])=>`<button class="noteFace" data-act="friend:${i}"><i style="background-position:${i%7*100/6}% ${i<7?0:100}%"></i><div><strong>${visitors[i][0]}</strong><small>جالك ${ar(n)} ${n===1?'مرة':'مرات'}</small><em>${friendship(n).name}</em></div></button>`).join('')
 show('دفتر العربية',close()+`<div class="note">
  <section class="noteBlock">
   <h3>زباينك</h3>
   <p class="noteHint">٣ زيارات = زبون دايم: بيستنى أطول وبيزيدك ٢ جنيه على كل طلب.</p>
   <div class="noteFaces">${cards||'<p class="noteEmpty">لسه محدش زارك. ابدأ وردية والزباين هتيجي.</p>'}</div>
  </section>
  <section class="noteBlock">
   <h3>التحديات</h3>
   <div class="noteGoals">
   <div class="noteGoal">
     <div class="noteGoalTop"><strong>${week.name}</strong><span>${ar(week.count)} من ${ar(week.goal)} ${week.unit}</span></div>
     <div class="noteBar" role="progressbar" aria-valuenow="${week.count}" aria-valuemin="0" aria-valuemax="${week.goal}"><i style="width:${pct}%"></i></div>
     <div class="noteGoalFoot"><span>المكافأة: زينة ${week.prize}</span><button class="noteLink" data-act="finish:${5+week.id}">شوفها</button></div>
   </div>
   <div class="noteGoal">
     <div class="noteGoalTop"><strong>تحدّي النهارده</strong><span>${ar(dailyGoal())} طلبات سريعة في وردية واحدة</span></div>
     <div class="noteGoalFoot"><span>${save.daily===today()?'خدت المكافأة النهارده ✓':'المكافأة'}</span><i class="notePrize"><b>٣٠</b><small>جنيه</small></i></div>
   </div>
   </div>
  </section>
  <section class="noteBlock">
   <h3>ورديات زيادة</h3>
   <p class="noteHint">من هنا في أي وقت، من غير ما تكمّل أيام.</p>
   <div class="noteModes">
     <button class="noteMode" data-act="endless"><div class="noteModeText"><strong>وردية مفتوحة</strong><span>لحد ما ٣ زباين يمشوا</span></div><i class="noteScore"><b>${save.best?ar(save.best):'—'}</b><small>أفضل رقم</small></i></button>
     <button class="noteMode" data-act="blitz"><div class="noteModeText"><strong>دقيقة زحمة</strong><span>٣ جولات في دقيقة</span></div><i class="noteScore"><b>${save.rushBest?ar(save.rushBest):'—'}</b><small>أفضل رقم</small></i></button>
   </div>
  </section>
 </div>`,'book')
}
function levels(zoom=false){
 panel='levels'
 const stops=zoom?[[10,69],[22,39],[35,69],[47,31],[59,67],[70,30],[81,66],[92,31]]:
 [[9,63],[22,30],[36,66],[50,30],[64,66],[78,30],[91,63]]
 const line=stops.map(([x,y])=>x*10+','+y*3.5).join(' ')
 const pins=stops.map(([x,y],i)=>{
   const d=(zoom?page*8+i:i*8)+1
   const future=d>save.day
   const state=future?'future':save.day<d+8?'current':''
   const inside=zoom?'<b>'+d+'</b>'+ratings(save.stars[d-1])+(future?'<i class="pinLock">'+icon('lock')+'</i>':''):
     img('lane'+i)+'<b>'+district(d)+'</b>'+(future?'<small class="lockNote">'+icon('lock')+' يوم '+d+'</small>':'')
   const cls=zoom?'dayPin '+(future?'locked':d===save.day?'green':'blue'):'stop '+state
   return '<button style="left:'+x+'%;top:'+y+'%" aria-label="'+(zoom?'اليوم '+d:district(d))+'" class="'+cls+'" data-act="'+(zoom?'day:'+d:'page:'+i)+'">'+inside+'</button>'
 }).join('')
 show(zoom?district(page*8+1):'رحلة العربية',close()+'<div class="route" style="--scene:url(/art/lane'+page+'.webp)"><svg viewBox="0 0 1000 350" preserveAspectRatio="none"><polyline points="'+line+'" fill="none" stroke="#703c20" stroke-width="23"/><polyline points="'+line+'" fill="none" stroke="#ffef94" stroke-dasharray="12 8" stroke-width="12"/></svg>'+pins+(zoom?btn('levels','الأحياء','الأحياء','backRoute'):'')+'</div>','journey')
}
let equipmentPage=0
const price = (k:keyof Perks)=>prices[save.perks[k]]
function settle(){
 if(!complete(save))return false
 save.ready=Math.min(99,save.ready+1)
 persist()
 return true
}
function extension(){
  panel='extension'
  const stars=save.stars.reduce((a,b)=>a+b,0)
  show('توسعة العربية',close()+'<div class="extArt">'+img('plate').repeat(4)+img('kettle')+'</div><div class="history"><b>طبق رابع وبرّاد احتياطي</b><p>دوس على البرّاد الصغير عشان يغلي. لما الكبير يفضى، الصغير هيملّاه تلقائي.</p></div><div class="row">'+(stars>=24?(save.expanded?'<strong>العربية متوسّعة ✓</strong>':btn('expand','وسّع العربية بـ '+extensionCost+' جنيه',icon('coin')+ar(extensionCost),'green priced')):'<strong>فاضل '+(24-stars)+' نجمة على التوسعة</strong>')+'</div>','workshop')
}
// Each upgrade art is drawn to its own canvas, so the visible ink covers a
// different share of the file. Scaling by the ink height makes the three read
// at the same size once the art box is filled.
const artFit: Record<string, number> = { friestwo: 1.04, kettle: 0.99, pot: 1.01 }
function shop() {
  const before = { ...save.perks }
  settle()
  const grew = keys.filter((k) => save.perks[k] > before[k])
  if (save.ready) {
    save.ready = 0
    persist()
  }
  panel = 'shop'
  const cards = keys
    .slice(equipmentPage * 3, equipmentPage * 3 + 3)
    .map((k) => {
      const { art, label } = equipment[k]
      const info = benefit(k, save.perks[k])
      const rank = save.perks[k]
      const time = seconds[rank]
      const running = save.timers[k]
      const buy = running
        ? btn('rush:' + k, 'تسريع ' + label, '', 'orange rush')
        : btn('buy:' + k, label, price(k) ? icon('coin') + price(k) : 'تمام', price(k) ? 'green' : 'locked')
      const chip = `<div class="chip">${icon('clock')}<span>${
        running ? 'تسريع' : time ? clock(time) : rank === 0 ? 'فوري' : 'أعلى مستوى'
      }</span></div>`
      return `<div class="card${grew.includes(k) ? ' pulse' : ''}"><div class="artBox" style="--fit:${artFit[art] ?? 1}">${img(art)}</div><b>${label}</b><small>${info}</small>${ratings(rank)}${buy}${chip}</div>`
    })
    .join('')
  const tabs = ['أساسيات', 'بيض وطعمية وخضار']
    .map((name, i) => btn('gear:' + i, name, name, equipmentPage === i ? 'on' : ''))
    .concat(btn('extension', 'التوسعة', 'التوسعة', 'ext'))
    .join('')
  show(
    'طوّر العربية',
    `${close()}<div class="funds"><span class="buys">${iosStore && keys.some(k=>save.perks[k]<3)?btn('packs','شراء جنيه','+ جنيه','blue packLink'):''}${iosStore?adButton():''}</span><button class="bal" data-act="packs" aria-label="رصيدك ${save.cash} جنيه، افتح شراء الجنيه">${icon('coin')}<b>${save.cash}</b></button></div>
  <div class="seg">${tabs}</div>
  <div class="perks cards">${cards}</div>`,
    'store',
  )
  updateTimers()
}
function updateTimers(){
 for(const key of keys){
   const button=overlay.querySelector<HTMLButtonElement>('[data-act="rush:'+key+'"]')
   if(button)button.textContent=clock(remaining(save,key))
 }
}
let skipKey:keyof Perks='fries'
// A skip that costs a big chunk of the balance asks twice. The first tap arms
// the button, the second one spends; anything cheaper still goes on one tap.
const skipConfirmAt = 100
let skipArmed = 0
function rush(key:keyof Perks){
 if(settle()&&!save.timers[key])return shop()
 if(!save.timers[key])return
 skipKey=key
 panel='rush'
 show('تسريع التطوير',`${close()}<p>${equipment[key].label}</p><p>فاضل <b id="left25" dir="ltr"></b></p>
 <p>الوقت بيعدّي حتى لو قفلت اللعبة. آخر ١٥ ثانية مجانًا.</p>
 <div class="row">${btn('close','استنى','استنى','blue')}${btn('skip:'+key,'خلّص دلوقتي','', 'green')}</div>`,'support')
 refreshRush()
}
let rushTick = -1
function refreshRush(){
 const left=remaining(save,skipKey),cost=skipCost(left,save.perks[skipKey])
 if(left!==rushTick){
   rushTick=left
   if(left>0&&left<=10)audio.effect('tick')
 }
 $('left25').textContent=clock(left)
 const armed=cost>=skipConfirmAt&&Date.now()-skipArmed<=4000
 overlay.querySelector('[data-act^="skip:"]')!.textContent=cost?(armed?'متأكد؟ خلّص بـ ':'خلّص بـ ')+cost+' جنيه':'خلّص مجانًا'
 overlay.querySelector('[data-act^="skip:"]')!.classList.toggle('armed',armed)
}
setInterval(()=>{
 if(panel!=='shop' && panel!=='rush')return
 if(settle() && (panel==='shop'||!save.timers[skipKey])){
   audio.effect('ready')
   shop()
   toast('التطوير جاهز!')
 }else if(panel==='rush')refreshRush()
},500)
// The running countdown is a real clock: recomputed from the stored seconds left
// against Date.now() every second, so it stays right after the app has been in
// the background, and it moves once per second instead of on every poll.
setInterval(()=>{
 if(panel==='shop')updateTimers()
 else if(panel==='rush')refreshRush()
},1000)
async function coinShop(){
 // The sheet can be opened from the store, from the home pill or from the play
 // HUD, so it returns to where it came from instead of always to the store.
 if(panel!=='packs')packsReturn=panel
 if(!packsReturn&&game&&!game.done&&!paused){paused=true;audio.reset();cancelHold()}
 panel='packs'
 show('رصيد العربية',`${close()}<p>رصيدك <b id="balance25">${save.cash}</b> جنيه</p>
 <div id="bundles" class="row"></div>
 <p role="status">بنحمّل الأسعار…</p>
 <div id="retry" class="row"></div>
 <aside class="tipLine">الارباح من هذه اللعبة تستخدم في شراء فول و طعمية لأهل المبرمج <span class="emoji">😂</span></aside>`,'support bundles')
 const host=$('bundles'),status=overlay.querySelector('[role=status]')!,retry=$('retry')
 // The reason comes before the button: the status line sits above the retry in
 // the sheet's own order, so a failure reads top to bottom.
 const fail=(msg:string)=>{status.textContent=msg;retry.innerHTML=btn('packs','حاول تاني','حاول تاني','blue')}
 if(!navigator.onLine){fail('الشراء محتاج نت. اللعبة كلها شغالة من غيره.');return}
 try{
  const offers=await coinCatalog()
  if(!host.isConnected)return
  if(!offers.size)throw Error()
  for(const [n,label] of offers){
    host.insertAdjacentHTML('beforeend',btn('coins:'+n,'شراء '+n+' جنيه',icon('coin')+'<b>'+n+'</b><bdi></bdi>','green'))
    host.lastElementChild!.querySelector('bdi')!.textContent=label
    host.lastElementChild!.setAttribute('aria-label','شراء '+n+' جنيه بسعر '+label)
  }
  status.textContent='تقدر تكسب جنيه باللعب'
 }catch{
  fail('المتجر مش متاح دلوقتي')
 }
}
// A rewarded video pays 50 coins, as often as the player wants. It needs a
// connection, it never blocks play, and a dismissal pays nothing.
async function watchAd(){
  if(busy)return
  if(adLeft()<=0){toast('وصلت للحد النهارده. بكرة يبقى فيه ٥ تاني.');return}
  if(!navigator.onLine){toast('الإعلان محتاج نت. اللعبة كلها شغالة من غيره.');return}
  busy=true
  try{
    const earned=await rewardAd()
    if(!earned){toast('الإعلان ما اكتملش، مفيش جنيه');return}
    const id='ad:'+Date.now()+':'+Math.random().toString(36).slice(2)
    if(grantReward(save,id,50,persist)){
      if(dayKey()>save.adDay){save.adDay=dayKey();save.adCount=0}
      save.adCount++
      persist()
      audio.effect('coin')
      toast('+٥٠ جنيه')
      setGold(save.cash)
      if(panel==='shop')shop()
      else if(panel==='packs')void coinShop()
    }
  }finally{busy=false}
}
async function purchaseCoins(n:number){
 if(panel!=='packs'||busy)return
 busy=true
 const status=overlay.querySelector('[role=status]')!
 if(!navigator.onLine){
  status.textContent='الشراء محتاج نت. جرّب لما الشبكة ترجع.'
  return
 }
 status.textContent='في انتظار تأكيد Apple…'
 try{
   const paid=await buyCoins(n)
   status.textContent=paid?'تمت إضافة '+n+' جنيه':'الشراء لسه ما اتأكدش'
   if(paid)audio.effect('coin')
 }catch{status.textContent='الشراء ما اتأكدش. راجع رصيدك قبل ما تحاول تاني.'}
 finally{busy=false}
}
let busy=false
function support(message=''){
  panel='support'
  const {owned,price}=offer()
  show('اللعب من غير إعلانات',`${close()}
  <p>${owned?'شكرًا لدعمك يا معلم! اللعبة من غير إعلانات.':'كل المراحل مفتوحة باللعب. شيل الإعلانات للأبد بدفعة واحدة، من غير اشتراك.'}</p>
  <div class="row">${owned?'':price && owned===false?btn('remove','إزالة الإعلانات','شيل الإعلانات بـ <bdi id="localPrice"></bdi>','green'):btn('catalog','تحديث السعر','تحديث السعر','blue')}</div>
  <div class="row">${btn('restore','استعادة الشراء','استعادة الشراء','blue')}${btn('privacy','خصوصية الإعلانات','خصوصية الإعلانات','blue')}</div>
  <small role="status">${message}</small>`,'support')
  const el=document.getElementById('localPrice')
  if(el)el.textContent=price
}
async function storeAction(action:string){
  if(busy)return
  busy=true
  let message=''
  if(!navigator.onLine){
    busy=false
    if(panel==='support')support(action==='remove'?'الشراء محتاج نت. اللعبة كلها شغالة من غيره.':'الخدمة دي محتاجة نت. اللعبة كلها شغالة من غيره.')
    return
  }
  try{
    if(action==='catalog'){await catalog()}
    else message=await checkout(action)
  }catch{
    message=action==='remove'?'الشراء ما تمّش. تقدر تكمّل لعب عادي.':'الخدمة مش متاحة دلوقتي. جرّب تاني بعدين.'
  }finally{
    busy=false
    if(panel==='support')support(message)
  }
}
function settings() {
  panel = 'settings'
  show(
    paused ? 'استراحة' : 'الإعدادات',
    `${close()}<div class="options">
    ${(
      [
        ['voice', 'الأصوات والكلام'],
        ['street', 'صوت الشارع'],
        ['music', 'الموسيقى'],
        ['sfx', 'المؤثرات'],
        ['battery','توفير البطارية'],
        ...(native?([['haptics','الاهتزاز'],['cloud','تقدّم iCloud']] as const):[]),
      ] as const
    )
      .map(([k, l]) =>
        `<div><button data-act="toggle:${k}" role="switch" aria-checked="${!!save.settings[k]}">${l}<span class="switch ${save.settings[k] ? 'on' : ''}"></span></button>${k in save.levels?`<input type="range" min="0" max="100" aria-label="مستوى ${l}" data-volume="${k}" value="${100*save.levels[k as keyof typeof save.levels]}">`:''}</div>`,
      )
      .join('')}
    </div>${paused
      ? `<div class="row pauseRow">${btn('close', 'كمّل', 'كمّل', 'green wide')}${round('help', 'طريقة اللعب', 'help')}${round('book:0', 'دفتر الوصفات', 'book')}${round('home', 'الرئيسية', 'home')}${round('retry', 'إعادة اليوم', 'retry', 'orange')}</div>`
      : `<div class="row">${iosStore ? btn('support','اللعب من غير إعلانات','من غير إعلانات','green'):''}${btn('book:0','دفتر الوصفات','الوصفات','blue')}${btn('help', 'طريقة اللعب', 'طريقة اللعب', 'blue')}</div>`}`,
    'prefs' + (paused ? ' paused' : ''),
  )
}
function confirmLeave(action: 'home' | 'retry') {
  panel = 'leave'
  const retry = action === 'retry'
  const label = retry ? 'ابدأ من جديد' : 'اخرج'
  show(
    retry ? 'تعيد اليوم؟' : 'ترجع للرئيسية؟',
    close() +
      '<p>لو ' + (retry ? 'بدأت من جديد' : 'خرجت') +
      '، هتخسر طلبات وفلوس اليوم ده.</p><div class="row">' +
      btn('leave:' + action, label, label, 'red') +
      btn('close', 'كمّل اللعب', 'كمّل اللعب', 'green') + '</div>',
    'leave',
  )
  overlay.querySelector<HTMLButtonElement>('.green')?.focus({ preventScroll: true })
}
function help() {
  panel = 'help'
  const tips = [
    ['basket', 'دوس على العيش عشان تفتح رغيف في طبقين فاضيين.'],
    ['fryer', 'اقلي البطاطس أو الطعمية، ودوس تاني لما تستوي.'],
    ['pot', 'اختار الطبق وحط الحشو. الفول لوحده ينفع لطلب طبق فول.'],
    ['tea', 'كل علامة شاي بكوباية. دوس على القدرة أو الصينية الفاضية عشان تملاها.'],
    ['lettuce', 'الخس والطماطم والصوصات بعد الحشو، بأي ترتيب.'],
    ['plate', 'دوس على الطلب عشان تشوف مكوناته أو تقدّمه لو جاهز.'],
  ]
  show(
    'طريقة اللعب',
    close() + tips.map(([a, t]) => `<div class="tip">${img(a)}${t}</div>`).join(''),
    'how',
  )
}
function explain(slot: number) {
  const guest = game?.guests[slot]
  if (!guest) return
  paused = true
  panel = 'recipe'
  audio.reset()
  cancelHold()
  const rows = guest.items
    .map((item) => {
      const steps = recipe(item)
        .map((key) => `<div>${img(art[key])}<b>${labels[key]}</b></div>`)
        .join('<em>‹</em>')+(item in dishes?`<div>${img(item)}<b>${describe(item)}</b></div>`:'')
      const note =
        item in dishes ? dishes[item as Dish][2] : item === 'tea'
          ? game!.supplies.tea.remaining
            ? 'الميّه بتغلي، استنى لحد ما البخار يطلع'
            : game!.supplies.tea.left
              ? 'الشاي جاهز، دوس على البرّاد عشان تصبّ'
              : 'دوس على البرّاد عشان تغلي الميّه'
          : item === 'egg'
            ? 'اسلق البيض واختار طبق فاضي'
            : item === 'bowl'
              ? 'اختار طبق فاضي من غير عيش'
              : describe(item)
      return `<article><small>${note}</small><div class="recipeSteps">${steps}</div></article>`
    })
    .join('')
  show(
    guest.special === 'gift' ? 'على حسابنا' : 'طلب الزبون',
    close() + rows + '<div class="row">' + btn('close', 'كمّل', 'كمّل', 'green') + '</div>',
    'recipe',
  )
}
// One tap between the home screen and the shift: the day, what wins it and
// what it pays. Nothing is built here, so it adds no loading beat.
function brief(){
  panel='brief'
  const day=save.day, r=rules(day)
  show('اليوم '+ar(day), `${close()}<div class="brief"><b>${district(day)}</b>
  <p>قدّم <strong>${ar(r.goal)}</strong> طلب من ${ar(r.total)} قبل ما الوقت يخلص</p>
  <p>${ar(r.seconds)} ثانية لـ ${ar(r.total)} زبون</p><p>من ٥ جنيه على كل طلب</p>
  <div class="row">${btn('begin','ابدأ اليوم','ابدأ اليوم','green wide')}</div></div>`,'brief')
}
function pause() {
  if (!game || game.done || paused) return
  stage.classList.remove('strolling')
  paused = true
  audio.reset()
  cancelHold()
  settings()
}
let receiptReturn=''
let packsReturn=''
function receipt(){
  const g=game!
  if(!g.done||panel!=='end')return
  receiptReturn=overlay.innerHTML
  panel='receipt'
  const top=g.bestseller
  const lines=[
    ['طلبات كاملة',g.served],['متوسط وقت التقديم',g.served?(g.serviceTime/g.served).toFixed(1)+' ث':'—'],
    ['حصص اتحرقت أو اترمت',g.wasted],['البقشيش',g.tips],['طلبات سريعة',g.perfect],['إجمالي الجنيه',g.coins]
  ]
  show('حساب الوردية',close()+'<div class="popular">'+(top?img(baseFood(top))+'<b>الأكثر مبيعًا: '+describe(top)+' × '+g.sales[top]+'</b>':'<b>مفيش مبيعات المرة دي</b>')+'</div><div class="ledger">'+lines.map(([k,v])=>'<div>'+k+'<strong>'+v+'</strong></div>').join('')+'</div>','workshop')
}
function summary() {
  $('toast').className=''
  const g = game!,
    won = g.stars > 0
  audio.street(false)
  audio.sizzle(false)
  audio.effect(won ? 'win' : 'lose', 0.34)
  audio.say(!won ? (g.stars === 0 ? 'zero' : 'fail') : g.stars === 3 ? (g.day % 8 === 0 ? 'finale' : 'perfect') : 'win')
  const bonus=save.daily!==today() && g.perfect>=dailyGoal()
  if(bonus){save.daily=today();g.coins+=30}
  if(g.rush)save.rushBest=Math.max(g.served,save.rushBest)
  else if(g.endless)save.best=Math.max(g.served,save.best)
  if(!g.endless)prepareBreak(g.day,won && !save.stars[g.day-1] && g.day<days)
  const now=new Date()
  const challenge=weeklyState(save,now)
  const earned=[g.served,g.perfect,Number(won&&!g.burnt&&!g.endless),g.endless?0:g.stars][challenge.id]
  const week=weeklyState(save,now,earned)
  save.week=week.week
  save.weeklyCount=week.count
  save.prizes=week.prizes
  save.cash += g.coins
  if(!g.endless)save.stars[g.day - 1] = Math.max(save.stars[g.day - 1], g.stars)
  if (won && !g.endless) save.day = Math.max(save.day, Math.min(days, g.day + 1))
  persist()
  panel = 'end'
  const title = g.rush?(save.rushBest?"دقيقة زحمة، أفضل رقم "+ar(save.rushBest):"دقيقة زحمة"):g.endless?(save.best?"رقمك القياسي "+ar(save.best):"وردية مفتوحة"):won
    ? g.day === days
      ? 'ملك الفول!'
      : g.stars === 3
        ? 'عاش يا معلم!'
        : 'تسلم إيدك!'
    : 'جرّب تاني'
  show(
    title,
    `${won ? img('chef', 'winner') : ''}
    ${ratings(g.stars, true)}
    <button data-act="receipt" aria-label="حساب الوردية" class="receiptTab">الحساب ‹</button>
    <div class="score">${icon('smile')} ${g.served} / ${g.rush?12:g.endless?'∞':won ? g.config.total : g.config.goal} ${icon('coin')} +${g.coins}</div>
    <p>${week.earned?'كسبت زينة '+week.prize+'!':bonus?'تحدّي اليوم ✓ +٣٠ جنيه':g.resultTip}</p>
    <div class="row">${round('home', 'الرئيسية', 'home')}${won ? round('retry', 'إعادة', 'retry', 'orange') : ''}
    ${g.endless ? btn(g.rush?'blitz':'endless','العب تاني','العب تاني','green') : btn(won ? (g.day < days ? 'day:' + (g.day + 1) : 'levels') : 'retry', won ? 'متابعة' : 'العب تاني', won ? (g.day < days ? 'اليوم التالي' : 'المراحل') : 'العب تاني', 'green')}</div>`,
    won ? 'result won' : 'result',
  )
  if (won && !matchMedia('(prefers-reduced-motion: reduce)').matches) confetti()
}
function confetti() {
  for (let i = 0; i < 52; i++) {
    const bit = document.createElement('i')
    bit.className = 'confetti'
    bit.style.left = Math.random() * 100 + '%'
    bit.style.background = ['#ff5a52', '#ffd41a', '#69f1c2', '#48b5ff'][i % 4]
    view.append(bit)
    bit.animate(
      [
        { transform: 'translateY(-8vh)' },
        { transform: `translate(${Math.random() * 120 - 60}px,110vh) rotate(740deg)` },
      ],
      { duration: 1650 + Math.random() * 1200, delay: Math.random() * 660, fill: 'both' },
    ).onfinish = () => bit.remove()
  }
}
const labels: Record<Station, string> = {
  bread: 'عيش',
  foul: 'فول',
  fries: 'بطاطس',
  tomato: 'طماطم',
  lettuce: 'خس',
  tahini: 'طحينة',
  chili: 'شطة',
  tea: 'شاي',
  falafel: 'طعمية',
  egg: 'بيض',
}
function station(key: Station, art: string) {
  const stove = key === 'fries' || key === 'falafel' || key === 'egg'
  return btn(
    'use:' + key,
    labels[key],
    `${key === 'tea' ? `<div class="kettleBody">${img(art)}${img(art, 'lid')}${['spout', 'rimLeft', 'rimRight'].map((place) => `<div class="vapour ${place}"><i></i><i></i><i></i></div>`).join('')}</div>` : img(art)}${key === 'foul' ? steam() : ''}
  ${key === 'bread' ? '' : stove ? '<svg class="batch" viewBox="0 0 240 240" preserveAspectRatio="xMidYMax meet" aria-hidden="true"></svg><div class="slots"></div>' : '<div class="timer"></div><div class="stock"></div>'}
  ${key === 'tea' ? '<div class="burner"><i></i><i></i><i></i><i></i><i></i></div>' : ''}
  ${stove ? '<div class="foam"><i></i><i></i><i></i><i></i><i></i></div><div class="timer"></div>' : ''}<div class="tag">${labels[key]}</div>`,
    'station ' + key,
  )
}
let streetUntil = 0
let lastSecret=-Infinity
function streetTap(e:PointerEvent){
 if(!game||game.done||paused||guided||!e.isPrimary||!stage.classList.contains('strolling'))return
 const now=performance.now()
 if(now-lastSecret<900)return
 const rot=innerHeight>innerWidth
 const flyout=(text:string)=>{
   const bubble=document.createElement('span')
   bubble.className='hello'
   bubble.dir='rtl'
   bubble.textContent=text
   const pos=rot?e.clientY-innerHeight/2:e.clientX-innerWidth/2
   bubble.style.left=Math.max(18,Math.min(82,50+100*pos/stage.clientWidth))+'%'
   fx.querySelector('.hello')?.remove()
   fx.append(bubble)
   lastSecret=now
   streetUntil=Math.max(streetUntil,now+1800)
   window.setTimeout(()=>bubble.remove(),1650)
 }
 const hits=(el:Element,pad:number)=>{
   const r=el.getBoundingClientRect()
   return e.clientX>=r.left-pad&&e.clientX<=r.right+pad&&e.clientY>=r.top-pad&&e.clientY<=r.bottom+pad
 }
 if(hits(buttons('.cookHost')[0],0)){
   react('paid')
   audio.say('combo')
   flyout('صباح الفل يا معلّم!')
   return
 }
 for(const el of $('street').querySelectorAll<SVGGElement>('[data-secret]')){
   if(!hits(el,el.dataset.secret==='cat'?16:5))continue
   const id=el.dataset.secret
   if(id==='cat'){
     flyout('سمسم بيقول مياو ♥')
     audio.effect('leaf',.4)
   }else if(id==='bread'){
     flyout('عيش سخن يا بلد!')
     audio.effect('clink',.45)
     audio.effect('clink',.3,.17)
   }else{
     flyout('فاضل كرسي يا أسطى!')
     audio.effect('button',.38)
   }
   if(!matchMedia('(prefers-reduced-motion: reduce)').matches){
     const target=el.querySelector('image')||el.querySelector('g')
     target?.animate([{translate:'0 0'},{translate:'0 -11px',offset:.35},{translate:'0 0',offset:.65},{translate:'0 -4px',offset:.8},{translate:'0 0'}],{duration:490})
   }
   return
 }
}
function showStreet(ms: number) {
  streetUntil = performance.now() + ms
  const svg=$('street').querySelector('svg')
  svg?.setCurrentTime(svg.animationsPaused()?4.65:0)
  stage.classList.add('strolling')
}
function start(day: number,endless=false,rush=false) {
  clear()
  settle()
  game = new Shift(day, { ...save.perks }, Math.random,endless,rush, save.seen.map((n,i)=>n>=3?i:-1).filter(i=>i>=0))
  if(save.expanded)game.expand()
  const scene = Math.floor((day - 1) / 8)
  stage.dataset.finish=String(save.finish)
  stage.className = 'playing zone' + scene
  stage.classList.toggle('ramadan',game.festival==='سحور رمضان')
  $('street').innerHTML = cairo(scene,stage.classList.contains('ramadan'),weather(day,new Date().getMonth()))
  const dish=game.featured
  const occasion=game.festival || (rush?'جولة ١ من ٣':endless?'وردية مفتوحة':'يوم '+day)
  view.innerHTML = `
    <div class="bar"><div class="group">${round('pause', 'استراحة', 'pause')}${gold(0)}</div>
    <button class="day" data-act="street" dir="rtl" aria-label="اتفرّج على الشارع">${district(day)}، ${occasion}</button>
    <div class="group"><div class="counter" aria-label="الطلبات المقدَّمة من الهدف"><b id="count">0/${game.config.goal}</b><small>طلب</small></div>
    <div class="counter">${icon('clock')}<b id="time"></b></div></div></div>
    ${trim(save.finish)}<div class="guests">${[0, 1, 2].map((i) => btn('guest:' + i, 'طلب ' + (i + 1), '', 'guest')).join('')}</div>
    <div class="table"><b dir="rtl">يا ولي النعم</b></div>
    <div class="cookHost">${img('host')}</div>
    <div class="cookHost ladleFront" aria-hidden="true">${img('host')}</div>
    ${save.expanded?btn('reserve','البرّاد الاحتياطي',img('kettle')+'<b></b>','reserve'):''}
    <div id="plates">${game.plates.map((_,i) => '<div class="spot">' + btn('plate:' + i, 'طبق ' + (i + 1), img('plate') + '<div class="food"></div><i class="pin"></i>', 'plate') + '</div>').join('')}</div>
    <div class="sauces">${(['tahini', 'chili'] as const)
      .filter((k) => day >= unlock[k])
      .map((k) =>
        btn('use:' + k, labels[k], '<span>' + img(k) + '<b>' + labels[k] + '</b></span>', 'sauce ' + k),
      )
      .join('')}</div>
    <div class="kitchen">
      ${station('foul', 'pot')}
      ${station('bread', 'basket')}
      <div class="prep">${station('fries', 'friesidle')}${day >= 4 ? station('egg', 'eggidle') : ''}${day >= 9 ? station('falafel', 'falafelidle') : ''}${day >= 3 ? station('tomato', 'tomatoes') : ''}${day >= unlock.lettuce ? station('lettuce', 'greens') : ''}</div>
      ${station('tea', 'kettle')}
    </div>
    ${dish?btn('feature',dishes[dish][0],img(dish)+'<b>'+dishes[dish][0]+'</b>','specialty'):''}
    <div id="call"></div><div id="combo"></div><div id="guide" dir="rtl"></div>`
  update()
  if (!save.settings.battery && !matchMedia('(prefers-reduced-motion: reduce)').matches) showStreet(3100)
  else $('street').querySelector('svg')?.pauseAnimations()
  if (day > 1 || endless) {
    const tip = rush?'قدّم ٥ طلبات في دقيقة، والوقت بيبدأ مع أول دوسة':dish?dishes[dish][2]:endless?'الحق الطلبات قبل ما ٣ يمشوا':
      game.visitor === 'gift'
        ? 'الراجل طالب صدقة، قدّم له فول على حسابنا'
        : game.visitor === 'driver'
          ? 'السواق مستعجل، ابدأ بقلي البطاطس'
          : (openings[day] ??
            [
              'قدّم للزبون اللي صبره قرب يخلص الأول',
              'كل قلية تكفي سندوتشين',
              'دوس مطوّل عالطبق عشان تفضّيه، واسحب عشان تلغي',
              'قدّم بسرعة ورا بعض عشان تكسب أكتر',
            ][day % 4])
    $('guide').innerHTML = '<b>'+(endless?'':'الهدف ' + game.config.goal + ' زباين، ') + tip + '</b>'
  }
  introduce()
  if(panel!=='intro')audio.start()
}
const buttons = (selector: string) => Array.from(view.querySelectorAll<HTMLElement>(selector))
function food(p: Plate | Order) {
  if (!p) return ''
  const base = baseFood(p)
  const vegetables = (p.includes('L') ? 'L' : '') + (p.includes('T') ? 'T' : '')
  const baked = base === 'falafel' && vegetables.length > 0
  const filling = baked ? img(base + vegetables) : base === 'falafel'
    ? `<img draggable="false" class="plainFalafel" src="${falafelURL}" alt="">`
    : img(base)
  if (!(baked ? /[AH]/ : /[AHLT]/).test(p)) return filling
  const ribbon = (color: string, offset: number) =>
    `<path transform="translate(0 ${offset})" d="M22 38q4 -10 9 -4t8 -2t9 -2t9 -3t9 -2t9 -3" stroke="${color}" stroke-width="3.1" stroke-linecap="round" fill="none" pathLength="1"/>`
  const sauce = p.includes('A') ? ribbon('#ffedbc', 0) : ''
  const chili = p.includes('H') ? ribbon('#f12b09', p.includes('A') ? 5 : 0) : ''
  return (
    filling +
    `<div class="inside ${base}">${!baked && p.includes('L') ? img('lettuce', 'leaf') : ''}${!baked && p.includes('T') ? img('tomato', 'slice') : ''}<svg class="pour" viewBox="0 0 100 60">${sauce}${chili}</svg></div>` +
    (p.includes('A') ? '<i class="condiment tahini">' + img('tahini') + '</i>' : '') +
    (p.includes('H') ? '<i class="condiment chili">' + img('chili') + '</i>' : '')
  )
}
const clock = (t: number) => Math.floor(t / 60) + ':' + String(t % 60).padStart(2, '0')
function update() {
  const g = game!
  setGold(g.coins)
  $('count').textContent = g.rush?g.served+' / 12':g.endless ? g.served+' / ∞' : Math.min(g.config.goal, g.served) + '/' + g.config.goal
  const recipient = g.recipient(g.selected)
  buttons('.guest').forEach((el, i) => {
    const guest = g.guests[i]
    el.classList.toggle('recipient', recipient === i)
    ;(el as HTMLButtonElement).disabled = !guest
    if (!guest) {
      if (!el.classList.contains('leaving'))
        el.className = 'guest leaving'
      return
    }
    if (el.dataset.id !== String(guest.id)) {
      el.dataset.face=String(guest.face)
      el.dataset.regular=String(save.seen[guest.face]>=3)
      el.dataset.id = String(guest.id)
      el.dataset.ticket = ''
      el.innerHTML =
        '<div class="walker"><i class="pickup"></i></div>' +
        '<div class="bubble"><div class="ticket"></div><div class="wait"><i></i><i></i><i></i></div></div>'
      el.className = 'guest arriving' + (recipient === i ? ' recipient' : '')
      g.approach[i] = enterCart(el, guest.id, guest.face, (key, level) =>
        key==='answer'?acknowledge(guest.face)
        : key === 'finishOrder' ? audio.finishOrder(guest.face)
        : key === 'lost' ? (!g.done ? audio.say('lost') : undefined)
        : key === 'order' || key === 'happy' || key === 'angry'
          ? audio.customer(guest.face, key)
          : audio.effect(key, level))
      if (guest.special) {
        const label = guest.special === 'gift' ? 'صدقة لله' : 'مستعجل'
        el.querySelector('.bubble')!.insertAdjacentHTML(
          'afterbegin',
          '<strong class="visitor ' + guest.special + '">' + label + '</strong>',
        )
        if (guest.special === 'gift') el.querySelector<HTMLElement>('.wait')!.style.display = 'none'
      }
    }
    ;(el as HTMLButtonElement).disabled = g.approach[i] > 0
    if (g.approach[i]) return
    el.dataset.gaze=String(Math.max(-1,Math.min(1,(g.selected/(g.plates.length-1)-.5)*1.4+(1-i)*.68)))
    el.dataset.face = String(guest.face)
    const ticket = guest.items.join(',')
    el.classList.toggle('teaReady', g.canPourFor(i))
    const visitor = guest.special === 'gift' ? 'صدقة لله، ' : guest.special === 'driver' ? 'مستعجل، ' : ''
    const label = visitor + guest.items.map(describe).join('، ') +
      (g.canPourFor(i) ? '، دوس عشان تصبّ الشاي' : recipient === i ? '، الطبق المختار جاهز للزبون ده' : '')
    if (el.getAttribute('aria-label') !== label) el.setAttribute('aria-label', label)
    if (el.dataset.ticket === ticket) return
    el.dataset.ticket = ticket
    el.querySelector('.ticket')!.innerHTML = guest.items.map((p) => `<span class="${['foul','fries','mix','foulEgg','falafel'].includes(baseFood(p)) ? 'sandwich' : ''}" aria-label="${describe(p)}">${food(p)}</span>`).join('')
  })
  buttons('.plate').forEach((el, i) => {
    const p = g.plates[i],
      match = isReady(p)
    el.className = 'plate' + (g.selected === i ? ' selected' : '') + (match ? ' matched' : '')
    el.setAttribute('aria-label', 'طبق ' + (i + 1) + '، ' + describe(p))
    el.setAttribute('aria-pressed', String(g.selected === i))
    if(!p)el.querySelector('.assembly')?.remove()
    if (el.dataset.food !== p) {
      el.dataset.food = p
      el.querySelector('.food')!.innerHTML = food(p)
      if (p) pop(el.querySelector('.food')!)
    }
  })
  buttons('.station').forEach((el) => {
    const key = el.dataset.act!.split(':')[1] as Station
    const gear=key==='bread'?'foul':key==='lettuce'||key==='tomato'?'greens':key
    if(gear in g.perks)el.dataset.rank=String(g.perks[gear as keyof Perks])
    if (key === 'bread' || key === 'tahini' || key === 'chili') return
    if (key === 'tea' || key === 'foul' || key === 'tomato' || key === 'lettuce') {
      const r = g.supplies[key]
      const mode = r.remaining ? 'loading' : r.left ? 'full' : 'empty'
      if (el.dataset.mode !== mode) pop(el)
      el.dataset.mode = mode
      el.querySelector('.tag')!.textContent =
        key === 'tea'
          ? r.remaining
            ? 'بيغلي'
            : r.left
              ? 'صبّ الشاي'
              : 'اغلي الميّه'
          : r.remaining
            ? 'بيتملّى'
            : r.left
              ? labels[key]
              : 'املأ تاني'
      if (el.dataset.stock !== String(r.left)) {
        el.dataset.stock = String(r.left)
        el.dataset.capacity = String(r.capacity)
        if(key==='tomato'||key==='lettuce'){
          el.querySelectorAll('.extraVeg').forEach(node=>node.remove())
          for(let i=3;i<r.left;i++)el.insertAdjacentHTML('beforeend','<span class="extraVeg veg'+i+'">'+img(key)+'</span>')
        }
        el.querySelector('.stock')!.innerHTML = Array.from(
          { length: r.capacity },
          (_, i) => '<i class="' + (i < r.left ? 'filled' : '') + '"></i>',
        ).join('')
      }
      const status = r.left ? r.left + ' من ' + r.capacity : el.querySelector('.tag')!.textContent
      el.setAttribute('aria-label', labels[key] + '، ' + status)
      return
    }
    const s = g.stoves[key]
    const art =
      s.state === 'ready'
        ? key === 'egg'
          ? 'eggready'
          : key === 'fries' && s.amount >= 2
            ? 'friestwo'
            : key + 'one'
        : key + (s.state === 'burnt' ? 'one' : s.state)
    if (el.dataset.art !== art) {
      el.dataset.art = art
      el.querySelector('img')!.src = '/art/' + art + '.webp'
      pop(el)
    }
    const portions=s.state==='cooking'?specs(key,g.perks[key]).capacity:s.amount
    if(el.dataset.amount!==String(s.amount)||el.dataset.state!==s.state||el.dataset.portions!==String(portions)){
      el.dataset.portions=String(portions)
      el.querySelector('.slots')!.innerHTML='<i></i>'.repeat(portions)
      const capacity=specs(key,g.perks[key]).capacity
      el.querySelector('.batch')!.innerHTML=key==='egg'&&s.state==='idle'
        ?Array.from({length:capacity-2},(_,i)=>`<image href="/art/rawEgg.webp" x="${60-i*44}" y="${167-i*13}" width="69" height="78"/>`).join('')
        :batchArt(key,portions,s.state==='cooking')
    }
    el.dataset.amount = String(s.amount)
    el.setAttribute('aria-label', labels[key] + '، ' + panStatus(key, s))
    if (s.state !== 'ready') {
      const meter = el.querySelector<HTMLElement>('.timer')!
      meter.classList.remove('hot')
      meter.textContent = ''
    }
    el.dataset.state = s.state
    el.querySelector('.tag')!.textContent =
      s.state === 'burnt'
        ? 'نضّف'
        : s.state === 'cooking'
          ? key === 'egg'
            ? 'بيتسلق'
            : 'بتستوي'
          : labels[key]
  })
  audio.sizzle(
    !paused && !g.done && [g.stoves.fries, g.stoves.falafel].some((s) => s.state === 'cooking'),
  )
  guide()
  progress()
}
function isReady(p: Plate) {
  return p && p !== 'loaf' && game!.match(p) >= 0
}
let guided=false, step:Step|undefined, idle=0, hinted=false
function rememberLesson(){
  guided=false
  try{localStorage.setItem('cart.lesson.'+game!.day,'done')}catch{}
}
function introduce(){
  const g=game!
  const tip=intro(g.day)
  if(g.endless||!tip)return
  try{if(localStorage.getItem('cart.lesson.'+g.day))return}catch{}
  paused=true
  panel='intro'
  stage.classList.remove('strolling')
  const slot=g.day===8||g.day===10?1:0
  const items=g.guests[slot]!.items
  show('يوم '+g.day.toLocaleString('ar-EG'),'<article><small>'+tip+'</small>'+illustrate(items[0])+'</article><div class="row">'+
    btn('learn','جرّب بنفسك','جرّب بنفسك','green')+btn('skipLesson','تخطّي','تخطّي','blue')+'</div>','recipe lessonCard')
}
function illustrate(item:Order){
  const tiles=recipe(item).map(k=>[art[k],labels[k]])
  if(item in dishes)tiles.push([item,describe(item)])
  if(item==='tea')tiles.push(['tea','صبّ الشاي'])
  if(['bowl','egg','pickles','shakshuka','alex','oilbeans'].includes(item))tiles.unshift(['plate','طبق فاضي'])
  return '<div class="recipeSteps">'+tiles.map(([pic,name])=>'<div>'+img(pic)+'<b>'+name+'</b></div>').join('<em>‹</em>')+'</div>'
}
function book(index=0){
  panel='book'
  const entries=unlocked(save.day)
  for(const guest of game?.guests??[])for(const item of guest?.items??[])if(!entries.includes(item))entries.unshift(item)
  const n=(index+entries.length)%entries.length, item=entries[n]
  const note=item in dishes?dishes[item as Dish][2]:item==='tea'?'اغلي الميّه واستنى البخار، وبعدها صبّ لكل زبون':
    recipe(item).includes('egg')?'اسلق البيض، ولما يستوي دوس تاني عشان تنقله':
    recipe(item).some(k=>k==='fries'||k==='falafel')?'اقلي الأول، ولما تستوي دوس تاني عشان تحطها في العيش':
    item==='bowl'?'حط الفول في طبق من غير عيش':'افتح العيش وحط الحشو قبل أي إضافات'
  const total=save.counts[baseFood(item)]??0
  const badge=mastery(total)
  const medal='<div class="medal rank'+badge.rank+'">'+icon('star')+'<b>'+badge.name+'</b><meter min="0" max="'+badge.target+'" value="'+Math.min(total,badge.target)+'"></meter><b dir="ltr">'+total+(badge.rank<3?' / '+badge.target:' ✓')+'</b></div>'
  show('دفتر الوصفات',close()+medal+'<article><small>'+describe(item)+'</small>'+illustrate(item)+'<p>'+note+'</p><p class="rule">٣ نجوم = كل الطلبات اتقدّمت ومفيش حاجة اتحرقت. نجمتين = طلب واحد ناقص أو أكلة اتحرقت.</p></article><div class="row">'+
    btn('book:'+(n-1),'السابق','السابق','blue')+'<small>'+(n+1)+' / '+entries.length+'</small>'+btn('book:'+(n+1),'التالي','التالي','green')+'</div>','recipe lessonCard')
}
function guide(){
  const g=game!, el=$('guide')
  buttons('.point,.focusStep').forEach(e=>e.classList.remove('point','focusStep'))
  stage.classList.remove('training')
  step=undefined
  if(g.done){el.replaceChildren();return}
  if(guided && g.served>=(g.day===1?2:1)){
    rememberLesson()
    audio.coach('great')
  }
  if(guided){
    const slot=g.day===1?g.served:g.day===8||g.day===10?1:0
    step=nextStep(g,slot)
    if(!step&&!g.approach[slot])rememberLesson()
  }else if(idle>=Math.min(15,5+g.day*.4+g.served)){
    for(const slot of [0,1,2].sort((a,b)=>(g.guests[a]?.patience??Infinity)-(g.guests[b]?.patience??Infinity))){
      step=nextStep(g,slot)
      if(step)break
    }
  }
  hinted=!!step
  if(!guided && !step && !g.started && !el.querySelector('.skipCoach'))return
  el.innerHTML=step?'<b>'+step.text+'</b>':guided?'<b>استنى الزبون يوصل</b>':''
  if(guided)el.innerHTML+=btn('skipLesson','تخطّي الشرح','تخطّي','skipCoach')
  if(!step)return
  if(guided){
    const [act,key]=step.action.split(':')
    const cue=act!=='use'?act:step.wait?key==='tea'?'boil':'wait':
      key==='tea'&&g.supplies.tea.left?'pour':
      key in g.stoves&&g.stoves[key as Cook].state==='ready'?'take':
      key!=='tea'&&key in g.supplies&&!g.supplies[key as keyof Shift['supplies']].left?'refill':key
    audio.coach(cue)
  }
  stage.classList.toggle('training',guided)
  const target=view.querySelector<HTMLElement>('[data-act="'+step.action+'"]')
  target?.classList.add('focusStep')
  if(!step.wait)target?.classList.add('point')
  el.classList.toggle('above',step.action==='feature')
}
function progress() {
  const cue = audio.audibleCue
  view.classList.toggle('speaking', !!cue)
  const line = cue
    ? ((
        {
          streak: 'يا ولي النعم يا كل النعم',
          burn: 'يا ساتر يااا رب',
          start: 'يلا!',
          paid: 'بالهنا والشفا',
          combo: 'يا ولي النعم',
          lost: 'معلش',
          arrive: 'حاضر',
        } as Record<string, string>
      )[cue] ?? '')
    : ''
  if ($('call').textContent !== line) $('call').textContent = line
  const g = game!,
    time = $('time'),
    t = Math.ceil(g.left)
  if(!stage.classList.contains('ramadan'))document.getElementById('sunrise')?.setAttribute('opacity',String(.15*Math.min(1,g.elapsed/g.config.seconds)))
  if(g.endless&&!g.rush)time.textContent='♥ '+(3-g.lost)
  else if (time.textContent !== clock(t)) {
    time.textContent = clock(t)
    if (t <= 10 && !g.done) {
      audio.effect('tick')
      time.className = 'urgent'
    }
  }
  buttons('.guest').forEach((el, i) => {
    const p = g.guests[i]
    if (!p) return
    const f = p.patience / p.max
    el.classList.toggle('impatient', f < 0.25)
    const cells = el.querySelectorAll<HTMLElement>('.wait i')
    const green = Math.max(0, Math.min(1, (f - 0.5) / 0.5))
    const amber = Math.max(0, Math.min(1, (f - 0.25) / 0.25))
    const red = Math.max(0, Math.min(1, f / 0.25))
    cells[0].style.transform = 'scaleX(' + red + ')'
    cells[1].style.transform = 'scaleX(' + amber + ')'
    cells[2].style.transform = 'scaleX(' + green + ')'
  })
  const reserve=buttons('.reserve')[0]
  if(reserve){
    reserve.dataset.state=g.reserve
    const label=g.reserve==='full'?'جاهز':g.reserve==='empty'?'احتياطي':String(Math.ceil(g.reserveTime))
    if(reserve.lastElementChild!.textContent!==label)reserve.lastElementChild!.textContent=label
  }
  for (const k of ['fries', 'falafel', 'egg'] as Cook[]) {
    const s = g.stoves[k]
    if (s.state === 'idle' || s.state === 'burnt') continue
    const meter = view.querySelector<HTMLElement>('.station.' + k + ' .timer')!
    const f = s.remaining / s.duration
    meter.style.setProperty('--pct', (s.state === 'cooking' ? 1 - f : f) * 100 + '%')
    const batch=meter.parentElement!
    if(s.state==='cooking'){
      batch.style.setProperty('--crisp',String(.45+.75*(1-f)))
      batch.style.setProperty('--light',String(.95+.22*f))
    }
    const warning = s.state === 'ready' && s.remaining <= 4 && k !== 'egg'
    meter.classList.toggle('hot', warning)
    const seconds = warning ? String(Math.max(1, Math.ceil(s.remaining))) : ''
    if (meter.textContent !== seconds) meter.innerHTML = seconds ? '<b>' + seconds + '</b>' : ''
  }
  for (const key of ['tea', 'foul', 'lettuce', 'tomato'] as const) {
    const r = g.supplies[key]
    if (r.remaining)
      view
        .querySelector<HTMLElement>('.station.' + key + ' .timer')!
        .style.setProperty('--pct', (1 - r.remaining / r.duration) * 100 + '%')
  }
  const c = $('combo')
  c.hidden = g.combo < 2 || !g.comboLeft
  if (!c.hidden) {
    c.style.setProperty('--pct', (g.comboLeft / 5.5) * 100 + '%')
    if(c.textContent!=='×'+g.combo){
      c.textContent='×'+g.combo
      c.style.filter='hue-rotate('+((g.combo-2)*16)+'deg)'
      pop(c)
    }
  }
}
function fly(from: HTMLElement, to: HTMLElement, markup: string, duration = 390) {
  const a = from.getBoundingClientRect(),
    b = to.getBoundingClientRect()
  const item = document.createElement('div')
  item.className = 'flight'
  item.innerHTML = markup
  fx.append(item)
  const rot = innerHeight > innerWidth
  function point(r: DOMRect) {
    const x = r.x + r.width / 2 - innerWidth / 2,
      y = r.y + r.height / 2 - innerHeight / 2
    return rot ? [y, -x] : [x, y]
  }
  const [x, y] = point(a),
    [u, v] = point(b)
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) {
    item.remove()
    return
  }
  const lift = Math.min(stage.clientHeight * 0.16, Math.hypot(u - x, v - y) * 0.22 + 12)
  const frames = Array.from({ length: 19 }, (_, i) => {
    const t = i / 18,
      h = 4 * t * (1 - t),
      spin = markup.includes('tea.webp') ? 0 : Math.sign(u - x) * 12 * h
    return {
      transform: `translate(${x + (u - x) * t}px,${y + (v - y) * t - lift * h}px) translate(-50%,-50%) rotate(${spin}deg) scale(${0.74 - 0.28 * t + 0.42 * h})`,
      opacity: Math.min(1, (1 - t) * 6),
    }
  })
  item.animate(frames, { duration, easing: 'cubic-bezier(.24,.05,.54,1)', fill: 'both' }).onfinish =
    () => item.remove()
}
let poseTimer = 0
let reaction: Animation | undefined, scoopMotion: Animation | undefined
let lastWelcome=-Infinity
function acknowledge(face:number){
  const g=game
  if(!g||g.done||paused||guided||!g.guests.some(c=>c?.face===face))return
  if(save.seen[face]<3&&face!==12&&face!==13)return
  if(performance.now()-lastWelcome<7000||buttons('.cookHost')[0].dataset.pose)return
  lastWelcome=performance.now()
  audio.say('arrive')
  const hosts=buttons('.cookHost')
  if(matchMedia('(prefers-reduced-motion: reduce)').matches)return
  for(const host of hosts){
    host.dataset.welcome=String(face)
    const greeting=host.animate([{rotate:'0deg'},{rotate:'3deg',translate:'0 1.4%',offset:.32},{rotate:'-1deg',offset:.7},{rotate:'0deg'}],{duration:560})
    greeting.onfinish=()=>delete host.dataset.welcome
  }
}
function react(kind: 'paid' | 'gift' | 'burnt') {
  const chef = buttons('.cookHost')[0],
    front=buttons('.ladleFront')[0],
    portraits=buttons('.cookHost img') as HTMLImageElement[]
  if (chef.dataset.pose === 'shock' && kind === 'paid') return
  const grateful = kind === 'gift',
    shocked = kind === 'burnt'
  const pose = grateful ? 'kind' : shocked ? 'shock' : 'joy'
  chef.dataset.pose = pose
  for(const portrait of portraits)portrait.src='/art/'+pose+'.webp'
  clearTimeout(poseTimer)
  reaction?.cancel()
  scoopMotion?.cancel()
  if (!matchMedia('(prefers-reduced-motion: reduce)').matches) {
    // Anticipation, action, overshoot and recovery are distinct for each pose.
    const motion = grateful
      ? [
          [0, 0, 0],
          [0.2, -2, -1],
          [0.54, 6, 4],
          [0.82, 4, 3],
          [1, 0, 0],
        ]
      : shocked
        ? [
            [0, 0, 0],
            [0.12, -6, -6],
            [0.24, 3, -3],
            [0.38, -2, 0],
            [0.5, 1, -1],
            [1, 0, 0],
          ]
        : [
            [0, 0, 0],
            [0.12, -3, 2],
            [0.34, 4, -5],
            [0.55, -1, 0],
            [0.72, 2, -2],
            [1, 0, 0],
          ]
    const animatePose=(el:HTMLElement)=>el.animate(
      motion.map(([offset, r, y]) => ({
        offset,
        rotate: r + 'deg',
        translate: '0 ' + y + '%',
        easing: 'ease-in-out',
      })),
      { duration: grateful ? 1060 : shocked ? 880 : 670 },
    )
    reaction=animatePose(chef)
    scoopMotion=animatePose(front)
  }
  poseTimer = window.setTimeout(
    () => {
      for(const portrait of portraits)portrait.src='/art/host.webp'
      chef.dataset.pose = ''
    },
    grateful ? 1680 : shocked ? 1780 : 1090,
  )
}
function events() {
  const g = game!
  if (!g.events.length) return
  let drink='tea',fast=false
  for (const { kind, slot, value } of g.events.splice(0)) {
    const guest = buttons('.guest')[slot ?? 0]
    if (kind === 'paid' || kind === 'burnt' || kind === 'gift') react(kind)
    if(save.settings.haptics&&['paid','burnt','ready','gift'].includes(kind))native?.postMessage({style:kind})
    if(kind==='paid'||kind==='gift'){
      const face=Number(guest.dataset.face)
      if(visits.includes(++save.seen[face])&&kind==='paid'&&!g.done)toast('حكاية جديدة مع '+visitors[face][0])
    }
    switch (kind) {
      case 'drink':drink=String(value);break
      case 'feature':
        fly(buttons('.specialty')[0],buttons('.plate')[slot!],img(String(value)),240)
        audio.effect('place')
        break
      case 'wave':
        buttons('.day')[0].textContent='دقيقة زحمة، جولة '+value+' من ٣'
        pop(buttons('.day')[0])
        audio.effect('combo_3')
        if(value===3){audio.finaleMusic();audio.say('streak')}
        else audio.say('start')
        break
      case 'perfect':
        fast=true
        break
      case 'cut':
        audio.effect('cut', .34)
        audio.effect('breadSnap', .62, .055)
        for (const i of String(value).split(','))
          fly(buttons('.bread')[0], buttons('.plate')[+i], img('loaf'), 175)
        pop(buttons('.bread')[0])
        break
      case 'drizzle':
        buttons('.sauce.' + value)[0].animate(
          [
            { transform: 'rotate(0)' },
            { transform: 'translateY(-9%) rotate(-48deg)' },
            { transform: 'rotate(0)' },
          ],
          { duration: 375 },
        )
        assemble(buttons('.plate')[slot!],value as Station)
        audio.effect('squeeze')
        break
      case 'place':
        if(value==='tomato'||value==='lettuce')fly(
          buttons('.station.' + value)[0],
          buttons('.plate')[slot!],
          img(value),
          215,
        )
        else assemble(buttons('.plate')[slot!],value as Station)
        audio.effect(value === 'foul' ? 'scoop' : value === 'lettuce' ? 'leaf' : value === 'tomato' ? 'slice' : value === 'egg' ? 'place' : 'crisp')
        break
      case 'trash':
        audio.effect('trash')
        break
      case 'hint':
        audio.effect('wrong', 0.24)
        if (slot !== undefined) {
          const target = buttons('.plate')[slot]
          target.dataset.suggested = 'true'
          clearTimeout(suggestionTimer)
          suggestionTimer = window.setTimeout(() => delete target.dataset.suggested, 1750)
        }
        toast(String(value))
        break
      case 'recipeServed': {
        const promotion=record(save.counts,value as Order)
        if(promotion)toast('بقيت '+promotion+' في '+describe(baseFood(String(value)) as Order)+'!')
        break
      }
      case 'serve': {
        const i = Number(value)
        if(i<0){
          const kettle=buttons('.station.tea')[0]
          const cup=document.createElement('img')
          cup.src='/art/glass.webp';cup.className='pourCup'
          kettle.append(cup);kettle.classList.add('pouring')
          setTimeout(()=>{cup.remove();if(!kettle.querySelector('.pourCup'))kettle.classList.remove('pouring')},600)
        }
        const meal = i < 0 ? img(drink) : buttons('.plate')[i].querySelector('.food')!.innerHTML
        const target = guest.querySelector<HTMLElement>('.pickup')!
        fly(i < 0 ? buttons('.station.tea')[0] : buttons('.plate')[i], target, meal, 270)
        handOff(guest, meal, !g.guests[slot!])
        audio.effect(i < 0 ? 'pour' : 'serve')
        if (i < 0) audio.effect('glass', .58, .29)
        break
      }
      case 'gift':
        audio.say('paid')
        toast('ربنا يبارك لك يا عم إبراهيم')
        break
      case 'paid':
        if(!g.done){
          const counter=$('gold').parentElement!
          counter.querySelector('.quickPay')?.remove()
          const label=document.createElement('span')
          label.className='quickPay'
          label.dir='rtl'
          label.textContent=fast?'سريع! ':''
          const amount=document.createElement('bdi')
          amount.dir='ltr'
          amount.textContent='+'+(fast?'٣':String(value))
          label.append(amount)
          counter.append(label)
          setTimeout(()=>label.remove(),1100)
        }
        pop($('gold'))
        audio.effect(g.combo >= 3 ? 'combo_3' : 'coin')
        if (!g.done)
          audio.say(
            g.combo >= 4
              ? 'streak'
              : g.combo >= 2
                ? 'combo'
                : 'paid',
          )
        break
      case 'cook':
        if (value === 'tea') audio.effect('kettle', .38)
        if (value === 'fries' || value === 'falafel') audio.effect('oil', .63)
        if (value === 'foul') audio.effect('scoop', .33)
        if (value === 'tomato' || value === 'lettuce') audio.effect('cut')
        if (value === 'egg') {
          audio.effect('boil')
          fly(buttons('.station.egg')[0], buttons('.station.egg')[0], img('rawEgg'), 400)
        }
        break
      case 'ready':
        if (!matchMedia('(prefers-reduced-motion: reduce)').matches) {
          const station = buttons('.station.' + value)[0]
          const shine = document.createElement('i')
          shine.className = 'readyShine'
          station.append(shine)
          shine.animate(
            [
              { opacity: 0, scale: 0.45 },
              { opacity: 1, scale: 1, offset: 0.34 },
              { opacity: 0, scale: 1.34 },
            ],
            { duration: 620 },
          ).onfinish = () => shine.remove()
        }
        audio.effect('ready', .36)
        if (value === 'tea') audio.effect('glass', .55)
        break
      case 'warning':
        audio.effect('tick', 0.3)
        break
      case 'burnt':
        audio.effect('burnt')
        audio.say('burn')
        toast('اتحرقت! دوس على الطاسة عشان تنضّفها')
        break
      case 'lost':
        leaveCart(guest)
        break
      case 'end':
        summary()
        break
    }
  }
  update()
}
function act(action: string) {
  if(busy)return
  const [a, k] = action.split(':')
  if (a === 'street' && game && !paused && !game.done) {
    if (stage.classList.contains('strolling')) stage.classList.remove('strolling')
    else showStreet(12000)
    return
  }
  stage.classList.remove('strolling')
  if(game && !paused && ['plate','use','guest','serve','feature'].includes(a)){
    if(guided && (!step || step.wait || action!==step.action))return
    idle=0
  }
  if(a==='feature'&&game&&!paused&&!game.done){game.feature();events();return}
  if (['plate', 'serve', 'use', 'guest'].includes(a)) {
    if (paused || game?.done || !game) return
    for (const plate of buttons('[data-suggested]')) delete plate.dataset.suggested
    if (a === 'serve') game.serve(+k)
    if (a === 'plate') {
      // The dish card is the control: a card that holds a finished dish sends it
      // to the guest whose order it matches, and a card that does not is a plate
      // to work on.
      if (isMeal(game.plates[+k])) game.serve(+k)
      else {
        game.plate(+k)
        audio.effect('button', 0.2)
        $('toast').className = ''
      }
    }
    if (a === 'guest') {
      const order = game.guests[+k]
      if (!order || game.approach[+k]) return
      if (!game.canPourFor(+k) && !game.plates.some((p) => isMeal(p) && order.items.includes(p)))
        return explain(+k)
      game.guest(+k)
    }
    if (a === 'use') game.use(k as Station)
    if (game.events.length) events()
    else update()
    return
  }
  audio.effect('button', 0.28)
  if ((a === 'home' || a === 'retry') && game?.hasUnsavedShift) return confirmLeave(a)
  switch (a) {
    case 'leave':
      if (panel !== 'leave' || !game) return
      if (k === 'retry') start(game.day,game.endless,game.rush)
      else if (k === 'home') home()
      break
    case 'book':book(+k);break
    case 'learn':
    case 'skipLesson':
      if(panel==='intro')audio.start()
      if(!game)return
      if(a==='skipLesson'){rememberLesson();audio.coach('')}
      else guided=true
      idle=0
      panel=''
      paused=false
      overlay.replaceChildren()
      update()
      break
    case 'decorate':decorate();break
    case 'finish':decorate(+k);break
    case 'applyFinish':
      if(panel==='decorate'&&(previewFinish<5?save.stars.reduce((a,b)=>a+b,0)>=required[previewFinish]:save.prizes&(1<<(previewFinish-5)))){
        save.finish=previewFinish;persist();home()
      }
      break
    case 'friend':friend(+k);break
    case 'receipt':receipt();break
    case 'journal':journal();break
    case 'blitz':start(save.day,true,true);break
    case 'endless':start(Math.max(1,save.day),true);break
    case 'play':
      brief()
      break
    case 'begin':
      start(save.day)
      break
    case 'home':
      home()
      break
    case 'shop':
      shop()
      break
    case 'pause':
      pause()
      break
    case 'retry':
      start(game!.day,game!.endless,game!.rush)
      break
    case 'support':
      support()
      void catalog().then(()=>{if(panel==='support'&&!busy)support()}).catch(()=>{})
      break
    case 'remove':
    case 'restore':
    case 'privacy':
    case 'catalog':
      void storeAction(a)
      break
    case 'settings':
      settings()
      break
    case 'help':
      help()
      break
    case 'levels':
      page = Math.floor((save.day - 1) / 8)
      levels()
      break
    case 'page':
      page = +k
      levels(true)
      break
    case 'day':
      if (panel==='end' && game?.done && +k===game.day+1 && +k<=save.day && iosStore){
        busy=true
        audio.reset()
        void nextShift().finally(()=>{busy=false;start(+k)})
      } else if (+k <= save.day) start(+k)
      else toast('خلّص اليوم اللي قبله الأول')
      break
    case 'toggle': {
      const key = k as keyof Settings
      save.settings[key] = !save.settings[key]
      persist()
      audio.sync()
      if(key==='battery'){
        const svg=$('street').querySelector('svg')
        if(save.settings.battery)svg?.pauseAnimations()
        else svg?.unpauseAnimations()
      }
      if (key === 'voice' && save.settings.voice) audio.say('arrive')
      const control = overlay.querySelector(`[data-act="toggle:${key}"]`)!
      control.setAttribute('aria-checked', String(save.settings[key]))
      control.querySelector('.switch')!.classList.toggle('on', save.settings[key])
      break
    }
    case 'extension':extension();break
    case 'expand':
      if(panel==='extension'&&!save.expanded&&save.stars.reduce((a,b)=>a+b,0)>=24){
        if(save.cash<extensionCost)return toast('فلوسك مش كفاية، كمّل لعب واكسب أكتر')
        save.cash-=extensionCost
        save.expanded=true
        persist()
        audio.effect('unlock')
        extension()
      }
      break
    case 'reserve':
      if(game&&!paused&&!guided){game.boilReserve();events()}
      break
    case 'gear':equipmentPage=Number(k);shop();break
    case 'packs':void coinShop();break
    case 'adcoins':void watchAd();break
    case 'coins':void purchaseCoins(+k);break
    case 'rush':rush(k as keyof Perks);break
    case 'skip':
    case 'buy': {
      const key=k as keyof Perks
      if(a==='skip' ? panel!=='rush'||key!==skipKey : panel!=='shop')return
      if(!price(key))return
      if(a==='skip'){
        const cost=skipCost(remaining(save,key),save.perks[key])
        if(cost>=skipConfirmAt && Date.now()-skipArmed>4000){
          skipArmed=Date.now()
          const button=overlay.querySelector<HTMLButtonElement>('[data-act="skip:'+key+'"]')
          if(button){
            button.textContent='متأكد؟ خلّص بـ '+cost+' جنيه'
            button.classList.add('armed')
          }
          return
        }
        skipArmed=0
      }
      if(!upgrade(save,key,a==='skip'))return toast('فلوسك مش كفاية، كمّل لعب واكسب أكتر')
      persist()
      audio.effect(save.timers[key]?'button':'unlock')
      shop()
      setGold(save.cash)
      break
    }
    case 'close':
      if(panel==='receipt'){panel='end';overlay.innerHTML=receiptReturn;break}
      if(panel==='extension'){shop();break}
      if(panel==='friend'){journal();break}
      if(panel==='intro'){act('skipLesson');break}
      if(panel==='book'){settings();break}
      if(panel==='packs'&&packsReturn==='shop'){shop();break}
      if(panel==='rush'){shop();break}
      if (panel === 'help' || panel==='support') {
        settings()
        break
      }
      if (game?.done) {
        home()
        break
      }
      panel = ''
      overlay.replaceChildren()
      paused = false
      if (game && !game.done) audio.street(true)
      if (game) update()
      break
  }
}
document.addEventListener('contextmenu', (e) => e.preventDefault())
// A ?audiolog link turns the log on for good, then drops the parameter, so the
// stored flag is the only thing that decides.
if (new URLSearchParams(location.search).has('audiolog')) {
  try {
    localStorage.setItem('cart.audioLog', '1')
    history.replaceState(null, '', location.pathname)
  } catch {}
}
let timeTaps = 0
let lastTimeTap = 0
stage.addEventListener('pointerdown', (e) => {
  audio.unlock()
  // Five quick taps on the timer turn the source log on or off. It ships off.
  // The header takes no pointer events, so the tap is matched by position.
  const clock = document.querySelector('#time')?.getBoundingClientRect()
  if (clock && e.clientX >= clock.left && e.clientX <= clock.right && e.clientY >= clock.top && e.clientY <= clock.bottom) {
    const now = performance.now()
    timeTaps = now - lastTimeTap < 600 ? timeTaps + 1 : 1
    lastTimeTap = now
    if (timeTaps >= 5) {
      timeTaps = 0
      try {
        const on = audioLogEnabled()
        localStorage.setItem('cart.audioLog', on ? '0' : '1')
        if (on) audioLogClear()
        toast(on ? 'سجل الأصوات مقفول' : 'سجل الأصوات مفتوح')
      } catch {}
    }
  }
  cancelHold()
  held = false
  const b = (e.target as HTMLElement).closest('button')
  if(!b)streetTap(e)
  if ((b?.classList.contains('station') || b?.classList.contains('sauce')) && !panel && e.button === 0) {
    act(b.dataset.act!)
    return
  }
  if(guided)return
  if(b?.classList.contains('guest')&&!paused&&game){
    const slot=Number(b.dataset.act!.split(':')[1])
    platePress={id:e.pointerId,x:e.clientX,y:e.clientY,button:b}
    holdTimer=window.setTimeout(()=>{held=true;explain(slot)},390)
    return
  }
  if (!b || !b.classList.contains('plate') || paused || e.button !== 0 || !e.isPrimary) return
  const n = Number(b.dataset.act!.split(':')[1])
  if (!game?.plates[n]) return
  const plate = game.plates[n]
  platePress = { id: e.pointerId, x: e.clientX, y: e.clientY, button: b }
  b.classList.add('discarding')
  holdTimer = window.setTimeout(() => {
    cancelHold()
    if (!paused && game && !game.done && game.plates[n] === plate) {
      held = true
      game.discard(n)
      events()
    }
  }, 520)
})
window.addEventListener('pointermove', (e) => {
  if (!platePress || e.pointerId !== platePress.id) return
  if (Math.hypot(e.clientX - platePress.x, e.clientY - platePress.y) > 16) {
    held = true
    cancelHold()
  }
})
window.addEventListener('pointerup', cancelHold)
window.addEventListener('pointercancel', cancelHold)
window.addEventListener('blur', cancelHold)
stage.addEventListener('click', (e) => {
  const b = (e.target as HTMLElement).closest('button')
  if (
    !b ||
    ((b.classList.contains('station') || b.classList.contains('sauce')) && e.detail > 0) ||
    (held && e.detail > 0) ||
    (panel && !overlay.contains(b))
  )
    return
  audio.unlock()
  act(b.dataset.act!)
})
function visibility(active: boolean) {
  if(active)void recover().catch(()=>{})
  if (!active) {
    pause()
    audio.reset()
    void audio.ctx?.suspend()
  } else if (audio.ctx) void audio.ctx.resume()
}
document.addEventListener('visibilitychange', () => visibility(!document.hidden))
if (Capacitor.isNativePlatform()) {
  void App.addListener('appStateChange', (state) => visibility(state.isActive))
  if (Capacitor.getPlatform() === 'android')
    void App.addListener('backButton', () => {
      if (panel === 'end') home()
      else if (panel) act('close')
      else if (game) pause()
      else void App.minimizeApp()
    })
}
let last = performance.now(),
  painted = last
function frame(now: number) {
  if(save.settings.battery&&now-last<32){requestAnimationFrame(frame);return}
  const dt = Math.min(0.15, (now - last) / 1000)
  last = now
  if (stage.classList.contains('strolling')) {
    if (now < streetUntil) {
      if (now - painted > 80) {
        progress()
        painted = now
      }
      requestAnimationFrame(frame)
      return
    }
    stage.classList.remove('strolling')
  }
  if (game && !paused) {
    advanceVisitors(dt)
    if(!guided&&!game.done&&!hinted){
      idle+=dt
      if(idle>=Math.min(15,5+game.day*.4+game.served)){guide();if(!hinted)idle-=1}
    }
  }
  if (game && !paused && !game.done && (game.started || game.approach.some(Boolean) || audio.voice || $('call').textContent)) {
    game.tick(dt,guided?step?.wait??'freeze':undefined)
    if (game.events.length) events()
    else if (now - painted > 50) {
      progress()
      painted = now
    }
  }
  requestAnimationFrame(frame)
}
home()
syncCloud()
bootStore((id,n)=>{
 if(!credit(save,id,n,persist))return false
 setGold(save.cash)
 if($('balance25'))$('balance25').textContent=String(save.cash)
 if(panel==='shop')shop()
 return true
})
requestAnimationFrame(frame)
for (const name of [
  'joy',
  'kind',
  'shock',
  'host',
  'plate',
  'fryer',
  'friestwo',
  'foul',
  'fries',
  'kettle',
  'loaf',
  'falafelL',
  'falafelT',
  'falafelLT',
]) {
  new Image().src = '/art/' + name + '.webp'
}
