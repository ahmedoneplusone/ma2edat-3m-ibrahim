import io, sys, re

def patch(path, pairs):
    with io.open(path, encoding='utf-8') as f:
        src = f.read()
    for i, (old, new) in enumerate(pairs):
        n = src.count(old)
        if n != 1:
            print('FAIL %s pair %d count=%d' % (path, i, n))
            print('---OLD---')
            print(old[:300])
            sys.exit(1)
        src = src.replace(old, new)
    with io.open(path, 'w', encoding='utf-8') as f:
        f.write(src)
    print('patched', path, len(pairs))

def replace_span(path, start_marker, end_marker, new):
    with io.open(path, encoding='utf-8') as f:
        src = f.read()
    i = src.index(start_marker)
    j = src.index(end_marker, i) + len(end_marker)
    src = src[:i] + new + src[j:]
    with io.open(path, 'w', encoding='utf-8') as f:
        f.write(src)
    print('span replaced', path)

M = 'src/main.ts'
patch(M, [
    # --- numerals: one system in the journal
    (
        "const adDigits=(n:number)=>String(n).replace(/[0-9]/g,d=>'٠١٢٣٤٥٦٧٨٩'[+d])",
        "const adDigits=(n:number)=>String(n).replace(/[0-9]/g,d=>'٠١٢٣٤٥٦٧٨٩'[+d])\n// One numeral system for player-facing numbers: the journal mixes Arabic-Indic\n// digits elsewhere, so every count on that screen goes through the same map.\nconst ar=(n:number)=>adDigits(n)",
    ),
    ("رقمي ${save.best}", "رقمي ${ar(save.best)}"),
    ("رقمي ${save.rushBest}", "رقمي ${ar(save.rushBest)}"),
    ("${week.count}/${week.goal}", "${ar(week.count)}/${ar(week.goal)}"),
    ("'تحدّي اليوم · '+dailyGoal()+' طلبات", "'تحدّي اليوم · '+ar(dailyGoal())+' طلبات"),
    ("<strong>${name} · ${save.seen[i]}</strong>", "<strong>${name} · ${ar(save.seen[i])}</strong>"),
    # --- confetti lands behind the sheet, not over its text
    ("    fx.append(bit)", "    view.append(bit)"),
    # --- locked day pins: number and stars stay visible, the lock is a badge
    (
        "   const inside=zoom?'<b>'+(future?icon('lock'):d)+'</b>'+ratings(save.stars[d-1]):",
        "   const inside=zoom?'<b>'+d+'</b>'+ratings(save.stars[d-1])+(future?'<i class=\"pinLock\">'+icon('lock')+'</i>':''):",
    ),
    # --- goal card between home and the shift
    (
        "function pause() {",
        """// One tap between the home screen and the shift: the day, what wins it and
// what it pays. Nothing is built here, so it adds no loading beat.
function brief(){
  panel='brief'
  const day=save.day, r=rules(day)
  show('اليوم '+ar(day), `${close()}<div class="brief"><b>${district(day)}</b>
  <p>قدّم <strong>${ar(r.goal)}</strong> طلب من ${ar(r.total)} قبل ما الوقت يخلص</p>
  <p>${ar(r.seconds)} ثانية · ${ar(r.total)} زبون · جنيه على كل طلب</p>
  <div class="row">${btn('begin','ابدأ اليوم','ابدأ اليوم','green wide')}</div></div>`,'brief')
}
function pause() {""",
    ),
    (
        """    case 'play':
      start(save.day)
      break""",
        """    case 'play':
      brief()
      break
    case 'begin':
      start(save.day)
      break""",
    ),
    # --- locked decorations say what unlocks them
    (
        """'<button data-act="finish:'+i+'" data-finish="'+i+'" aria-pressed="'+(id===i)+'">'+name+(!canWear(i)?' 🔒':'')+'</button>'""",
        """'<button data-act="finish:'+i+'" data-finish="'+i+'" aria-pressed="'+(id===i)+'">'+name+(!canWear(i)?'<span class="need">'+(i<5?icon('star')+ar(required[i]):icon('lock')+challenges[i-5].name)+'</span>':'')+'</button>'""",
    ),
    # --- patience meter in three zones
    (
        """'<div class="bubble"><div class="ticket"></div><div class="wait"><i></i></div></div>'""",
        """'<div class="bubble"><div class="ticket"></div><div class="wait"><i></i><i></i><i></i></div></div>'""",
    ),
    (
        """    const meter = el.querySelector<HTMLElement>('.wait i')!
    meter.style.transform = 'scaleX(' + f + ')'
    meter.className = f < 0.25 ? 'danger' : f < 0.5 ? 'slow' : ''""",
        """    const cells = el.querySelectorAll<HTMLElement>('.wait i')
    const green = Math.max(0, Math.min(1, (f - 0.5) / 0.5))
    const amber = Math.max(0, Math.min(1, (f - 0.25) / 0.25))
    const red = Math.max(0, Math.min(1, f / 0.25))
    cells[0].style.transform = 'scaleX(' + red + ')'
    cells[1].style.transform = 'scaleX(' + amber + ')'
    cells[2].style.transform = 'scaleX(' + green + ')'""",
    ),
    # --- coin sheet: no footnote, message above the retry, joke line at the foot
    (
        """ show('رصيد العربية',`${close()}<p>رصيدك <b id="balance25">${save.cash}</b> جنيه</p>
 <div id="bundles" class="row"></div>
 <p role="status">بنحمّل الأسعار…</p><small>شراء اختياري بفلوس حقيقية. الرصيد على الجهاز ده بس.</small>`,'support bundles')
 const host=$('bundles'),status=overlay.querySelector('[role=status]')!
 if(!navigator.onLine){
  status.textContent='الشراء محتاج نت. اللعبة كلها شغالة من غيره.'
  host.innerHTML=btn('packs','حاول تاني','حاول تاني','blue')
  return
 }""",
        """ show('رصيد العربية',`${close()}<p>رصيدك <b id="balance25">${save.cash}</b> جنيه</p>
 <div id="bundles" class="row"></div>
 <p role="status">بنحمّل الأسعار…</p>
 <div id="retry" class="row"></div>
 <aside class="tipLine">الارباح من هذه اللعبة تستخدم في شراء فول و طعمية لأهل المبرمج 😂</aside>`,'support bundles')
 const host=$('bundles'),status=overlay.querySelector('[role=status]')!,retry=$('retry')
 // The reason comes before the button: the status line sits above the retry in
 // the sheet's own order, so a failure reads top to bottom.
 const fail=(msg:string)=>{status.textContent=msg;retry.innerHTML=btn('packs','حاول تاني','حاول تاني','blue')}
 if(!navigator.onLine){fail('الشراء محتاج نت. اللعبة كلها شغالة من غيره.');return}""",
    ),
    (
        """ }catch{
  status.textContent='المتجر مش متاح دلوقتي'
  host.innerHTML=btn('packs','حاول تاني','حاول تاني','blue')
 }""",
        """ }catch{
  fail('المتجر مش متاح دلوقتي')
 }""",
    ),
])

I = 'src/icons.ts'
patch(I, [
    (
        "  lock: ",
        """  help: '<circle cx="32" cy="30" r="25" fill="none" stroke="white" stroke-width="7"/><path d="M23 23q1-9 9.5-9t9.5 9q0 7-9 9v7" fill="none" stroke="white" stroke-width="7"/><circle cx="33" cy="50" r="4"/>',
  book: '<path d="M6 11h17q8 0 8 8v37q0-7-8-7H6Z"/><path d="M58 11H41q-8 0-8 8v37q0-7 8-7h17Z"/>',
  lock: """,
    ),
])

# --- pause menu hierarchy (the source wraps this row over several lines)
replace_span(
    M,
    '    </div><div class="row">${paused ? round(\'home\'',
    "    'prefs',",
    '''    </div>${paused
      ? `<div class="row pauseRow">${btn('close', 'كمّل', 'كمّل', 'green wide')}${round('help', 'طريقة اللعب', 'help')}${round('book:0', 'دفتر الوصفات', 'book')}${round('home', 'الرئيسية', 'home')}${round('retry', 'إعادة اليوم', 'retry', 'orange')}</div>`
      : `<div class="row">${iosStore ? btn('support','اللعب من غير إعلانات','من غير إعلانات','green'):''}${btn('book:0','دفتر الوصفات','الوصفات','blue')}${btn('help', 'طريقة اللعب', 'طريقة اللعب', 'blue')}</div>`}`,
    'prefs' + (paused ? ' paused' : ''),''',
)
