"""The menu kit: one sheet, one title banner, one close button, one set of buttons, tabs, cards and switches, and every
line of Arabic the menus built from it need. All of it uses the web game's own CSS values (src/style.css, 1em = 3.9
design units on a sheet) and font, drawn at 4 px per design unit with real transparency.

No .meta files are written: the repository leaves pictures to ArtImport.
Pieces that change size (Kit/sheet, card, title, btn_*, tab_*, bar_*) are nine-slices; ArtImport sets their borders.
Usage: python3 Tools/art/gen_kit.py <baloo-bhaijaan-2 arabic woff2> <latin woff2>
"""
import base64, html, math, os, sys
from playwright.sync_api import sync_playwright

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art", "Kit"))
FONT = "".join("@font-face{font-family:B;src:url(data:font/woff2;base64,%s);font-weight:400 800;unicode-range:%s}" % (
    base64.b64encode(open(f, "rb").read()).decode(), r) for f, r in zip(sys.argv[1:3], ("U+0600-06FF,U+200C-200F,U+FE70-FEFF", "U+0000-05FF,U+2000-200B,U+2010-2BFF")))

CSS = FONT + """
*{box-sizing:border-box;margin:0}body{background:transparent;font-family:B;font-weight:800;color:#fff}
.b{position:absolute;display:flex;align-items:center;justify-content:center;white-space:nowrap}
.green{--t:#b5fc39;--m:#79dc09;--b:#46b700;--l:#278200}.blue{--t:#5ce0ff;--m:#19b4f2;--b:#0878c9;--l:#075394}
.red{--t:#ff9980;--m:#fa493d;--b:#dc241d;--l:#a62421}.orange{--t:#ffdf5a;--m:#ffad14;--b:#fb7806;--l:#ce400a}
.grey{--t:#c6bab3;--m:#ac9a8c;--b:#90776e;--l:#614b4b}
.btn{border:2.6px solid #ffdb6b;border-radius:99px;background:linear-gradient(var(--t),var(--m) 48%,var(--b) 52%,var(--b));
 box-shadow:0 0 0 2px #703514,0 3.7px 0 2px #7e270b,inset 0 2.6px 2.2px #fff7,inset 0 -5px 2.2px var(--l)}
.sheet{border:3.9px solid #ffcf55;border-radius:23px;background:linear-gradient(#fffbdd,#ffde92);
 box-shadow:0 0 0 3.1px #802f0a,0 7.2px 0 2.7px #832f0a,inset 0 3.9px 1.2px #fff,inset 0 -4.7px 1.6px #f99a25}
.title{background:linear-gradient(#ff7252,#f6331e 50%,#d62612 52%,#f33b23);border:2.5px solid #ffdb52;border-radius:99px;
 box-shadow:0 0 0 2.3px #902007,0 3.8px 1px #752207b0,inset 0 2.2px #ffac66}
.card{background:#fff6d9;border-radius:11px;box-shadow:inset 0 2px 4px #b8884758,0 0 0 1px #e6c98a}
.dim{background:#ecd6aa;border-radius:11px;box-shadow:inset 0 2px 4px #a5783a55}
.tab{border-radius:12px;background:#efd9b0;box-shadow:inset 0 1.5px 3px #a5783a66}
.tabon{border-radius:12px;background:linear-gradient(#9cea22,#5fc704 50%,#46a900 52%,#51b600);box-shadow:0 0 0 1.4px #2f7a04,inset 0 2px 1.5px #fff8}
.track{border-radius:9px;background:#d9c39a;box-shadow:inset 0 1.5px 2px #8a632f88}
.fill{border-radius:9px;background:linear-gradient(#a6ee35,#5dc403);box-shadow:inset 0 1px 1px #fff9}
.knob{border-radius:50%;background:radial-gradient(circle at 35% 30%,#fff,#ffe9ae);border:2px solid #a65a1b;box-shadow:0 1.5px 2px #651c0e8c}
.sw{border:1.9px solid #673a1c;border-radius:30px;background:#b29982;box-shadow:inset 0 2px 4px #58061166}.sw.on{background:#68cd0b}
.sw:before{content:'';position:absolute;top:1.6px;left:1.9px;height:19px;width:19px;border-radius:50%;background:#fff;box-shadow:0 1.5px 2px #651c0e8c}.sw.on:before{left:auto;right:1.9px}
.chip{border-radius:99px;background:linear-gradient(#43211c,#823913);border:1.6px solid #ffcf55}
.ring{border-radius:99px;border:3px solid #ffb600;box-shadow:0 0 0 1.8px #713210,inset 0 0 0 1px #713210}
.w{padding:3px 5px 5px;line-height:1.32}
.wt{font-size:27px;text-shadow:0 2.2px #911608}.wb{font-size:16px;text-shadow:0 1.7px 1px #0007}.ws{font-size:12.5px;text-shadow:0 1.3px 1px #0007}
.h{font-size:16px;color:#713212}.n{font-size:13.5px;color:#713212}.s{font-size:12px;color:#8d5a34}.g{font-size:13px;color:#00725f}.r{font-size:13px;color:#c02d12}
.tl{font-size:13px;color:#a4693c}
.st{font-size:19px;color:#5a2410}
.guide{font-size:12.5px;line-height:1.25;color:#2b1a10;background:#fff8e6;border:2px solid #2b1a10;border-radius:12px;padding:4px 10px 5px;text-align:center;white-space:pre}
.guide:before{content:'';position:absolute;bottom:-9.5px;left:50%;margin-left:-3px;border:7px solid transparent;border-top:10px solid #2b1a10;border-bottom:0;border-left-width:4px}
.guide:after{content:'';position:absolute;bottom:-5.5px;left:50%;margin-left:-1px;border:4.6px solid transparent;border-top:7px solid #fff8e6;border-bottom:0;border-left-width:2.4px}
svg{width:58%;height:58%;filter:drop-shadow(0 1.6px .6px #0005)}
"""
S = 'fill="none" stroke="#fff" stroke-width="3.4" stroke-linecap="round" stroke-linejoin="round"'
ICON = {
    "shop": '<path fill="#fff" d="M4.500 3h15l2.300 6.200a2.600 2.600 0 0 1-4.900 1.200 2.600 2.600 0 0 1-4.900 0 2.600 2.600 0 0 1-4.900 0 2.600 2.600 0 0 1-4.900-1.200ZM4.800 13.500h2.400v4h5v-4h7V21H4.800Z"/>',
    "plus": f'<path {S} stroke-width="5" d="M12 5V19M5 12H19"/>',
    "close": f'<path {S} stroke-width="4.6" d="M6 6 18 18M18 6 6 18"/>',
    "home": '<path fill="#fff" d="M12 2.6 1.8 11.4a1 1 0 0 0 .7 1.8H4.6V20.4a1 1 0 0 0 1 1H9.6V15.4H14.4V21.4H18.4a1 1 0 0 0 1-1V13.2H21.5a1 1 0 0 0 .7-1.8Z"/>',
    "retry": f'<path {S} d="M5 12.5a7.2 7.2 0 1 0 2.4-5.3"/><path fill="#fff" d="M3.2 3.2 10.8 5.2 5 11Z"/>',
    "play": '<path fill="#fff" stroke="#fff" stroke-width="2" stroke-linejoin="round" d="M7 4.5 19 12 7 19.5Z"/>',
    "gift": '<path fill="#fff" d="M3 8h18v4H3zM4.5 13.5h6.2V21H4.5zM13.3 13.5h6.2V21h-6.2z"/><path fill="none" stroke="#fff" stroke-width="2.4" d="M12 8C9 8 6.5 7 6.8 4.9 7.2 2.6 11 3 12 8c1-5 4.8-5.4 5.2-3.1C17.5 7 15 8 12 8Z"/>',
}
W = {}
def words(style, **kw):
    for k, v in kw.items(): W[k] = (style, v)
words("wt", t_today="هدية النهارده", t_notebook="دفتر العربية", t_settings="الإعدادات", t_pause="استراحة", t_leave="تخرج من الوردية؟", t_retry="تبدأ من جديد؟",
      t_decorate="زينة العربية", t_skip="تسريع التطوير", t_shop="طوّر العربية")
words("wb", b_take="خد هديتك", b_claim="خد", b_continue="كمّل اللعب", b_leave="اخرج", b_retry="ابدأ من جديد", b_wear="ركّبها", b_worn="متركبة", b_wait="استنى", b_finish="خلّص دلوقتي",
      b_play="العب", b_prize="شوف الجايزة", b_done="تمام", b_resume="كمّل", b_max="أعلى مستوى")
words("ws", b_recipes="الوصفات", b_help="طريقة اللعب", b_privacy="سياسة الخصوصية", tw_friends="زباينك", tw_goals="التحديات", tw_ach="الإنجازات", tw_recipes="الوصفات", locked="لسه",
      fin_0="الأصلي", fin_1="بحري", fin_2="الجنينة", fin_3="ليالي", fin_4="دهبي", fin_5="النيل", fin_6="الورد", fin_7="الفيروز", fin_8="الشمس")
words("n", tb_friends="زباينك", tb_goals="التحديات", tb_ach="الإنجازات", tb_recipes="الوصفات", day="يوم", set_music="الموسيقى", set_voice="الأصوات والكلام", set_sfx="المؤثرات", set_street="صوت الشارع",
      set_battery="توفير البطارية", set_haptics="الاهتزاز", set_cloud="حفظ iCloud", visits="زيارات", visit="زيارة", stars="نجمة", have="معاك", need="محتاج", cost="بـ", best="أفضل رقم")
words("h", h_tasks="مهام النهارده", h_weekly="تحدّي الأسبوع", h_daily="تحدّي النهارده", h_endless="وردية مفتوحة", h_rush="دقيقة زحمة")
words("s", gift_back="خدت هديتك، ارجع بكرة لهدية أكبر", gift_note="ادخل كل يوم والهدية تكبر", s_endless="كمّل لحد ما 3 زباين يمشوا", s_rush="3 جولات في دقيقة واحدة",
      s_nofriends="لسه محدش زارك، ابدأ وردية والزباين هتيجي", s_friends="دوس على الزبون عشان تعرف حكايته", s_prize="الجايزة زينة جديدة للعربية", s_time="الوقت بيعدّي حتى لو قفلت اللعبة",
      s_leave="هتخسر طلبات وفلوس اليوم ده", s_locked_prize="بتكسبها من تحدّي الأسبوع", daily_reward="المكافأة 30 جنيه")
words("g", claimed="اتاخدت")
words("wt", t_rush="دقيقة زحمة", t_endless="وردية مفتوحة")
words("wb", b_again="العب تاني"); words("ws", b_receipt="الحساب")
words("h", h_served="طلبات اتقدّمت", h_best="أفضل رقم"); words("n", h_stars="بالنجوم", h_prizes="تحدّي الأسبوع")
for i in range(2, 6): W[f"daily_goal_{i}"] = ("n", f"قدّم {i} طلبات سريعة في وردية واحدة")
words("n", weekly_0="قدّم 35 طلب", weekly_1="قدّم 15 طلب سريع", weekly_2="3 أيام من غير ما حاجة تتحرق", weekly_3="اجمع 9 نجوم")
words("n", task_serve_15="أكّل 15 زبون", task_serve_25="أكّل 25 زبون", task_combo_3="اعمل كومبو 3 ورا بعض", task_combo_4="اعمل كومبو 4 ورا بعض", task_stars3_1="خلّص يوم بـ3 نجوم",
      task_stars3_2="خلّص يومين بـ3 نجوم", task_taameya_8="قدّم 8 طعمية", task_eggs_10="قدّم 10 بيضات", task_noangry_1="خلّص يوم من غير زعلان", task_coins_60="اكسب 60 جنيه", task_coins_120="اكسب 120 جنيه")
words("n", ach_serve_50="أكّل 50 زبون", ach_serve_250="أكّل 250 زبون", ach_serve_1000="أكّل 1000 زبون", ach_combo_4="كومبو 4 ورا بعض", ach_combo_5="كومبو 5 ورا بعض", ach_stars_10="10 أيام بـ3 نجوم",
      ach_stars_40="40 يوم بـ3 نجوم", ach_hood_2="افتح السيدة زينب", ach_hood_3="افتح العتبة", ach_all_56="خلّص الـ56 يوم", ach_tea_50="صب 50 كوباية شاي", ach_streak_7="هدية 7 أيام ورا بعض")

FIN = ["#992810", "#08699e", "#09704e", "#773168", "#9c5311", "#263994", "#a3296b", "#086c74", "#b53a16"]
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "gen_guide.py"), encoding="utf-8").read()
exec(src[src.index("LINES = {"):src.index("}", src.index("LINES = {")) + 1])

# lessons, recipes, help, receipt and results: one voice, one spelling (سندوتش), Latin digits like the rest of the game
LESSON = {1:"افتح العيش وحط الفول وقدّم السندوتش",12:"البيض ينفع لوحده في العيش، وبالطحينة كمان",2:"اغلي البرّاد، ولما يصفّر خد كوباية الشاي وقدّمها",3:"حط الطماطم بعد الحشو",4:"اسلق البيض، ولما يستوي نزّله في الطبق الكبير وخد منه",5:"حط الفول والبيض في نفس العيش، بأي ترتيب",
    6:"لطبق الفول اختار طبق فاضي من غير عيش",7:"اقلي الطعمية، ولما تستوي دوس عليها تنزل في الطبق الكبير",8:"طلب الصدقة على حسابنا، لازم نقدّمه قبل ما اليوم يخلص",9:"حط الفول والطعمية في نفس العيش، بأي ترتيب",10:"السواق مستعجل، خلّص طلبه الأول",
    11:"بعد الحشو دوس على إزازة الطحينة",13:"الطلب ممكن يبقى فيه حاجتين، قدّمهم واحدة ورا التانية",14:"الإزازة الحمرا شطة، حطها بعد الحشو",16:"لو الطلب فيه الإزازتين حط طحينة وشطة",17:"في العتبة الزحمة بتزيد، جهّز من بدري",
    19:"حط الفول في العيش وبعده الخس",20:"لما الصينية تفضى دوس عليها عشان تتملي",21:"جرّب الخس مع الطحينة",22:"الخس والطماطم ينفعوا مع بعض بأي ترتيب"}
SPECIAL = {"aubergine":("باذنجان مقلي","عيش وبعده باذنجان",25),"cheese":("جبنة قديمة","عيش وبعده جبنة",28),"pickles":("مخلّل","اختار طبق فاضي ودوس مخلّل",31),"mint":("شاي بالنعناع","اغلي البرّاد ودوس نعناع بدل الشاي",34),
    "oilbeans":("فول بالزيت الحار","طبق فول وبعده زيت حار",37),"shakshuka":("شكشوكة","بيضة في طبق وبعدها شكشوكة",40),"stuffed":("طعمية محشية","سندوتش طعمية وبعده الحشوة",43),"moussaka":("مسقعة","اختار طبق فاضي ودوس مسقعة",46),
    "alex":("فول إسكندراني","طبق فول وبعده خلطة إسكندرية",49),"sahlab":("سحلب","اغلي البرّاد ودوس سحلب بدل الشاي",53)}
for k, (n, t, d) in SPECIAL.items(): LESSON[d] = t; W["note_" + k] = ("n", t); W["nm_" + k] = ("h", n); W["st_" + k] = ("n", n); W["sp_" + k] = ("wb", n)
for d, t in LESSON.items(): W[f"les_{d}"] = ("h", t); W[f"t_day_{d}"] = ("wt", f"يوم {d}")
words("n", st_bread="عيش", st_foul="فول", st_fries="بطاطس", st_egg="بيض", st_falafel="طعمية", st_tomato="طماطم", st_lettuce="خس", st_tahini="طحينة", st_shatta="شطة", st_tea="البرّاد", st_pour="خد الكوباية", st_plate="طبق", st_cheese="جبنة",
      note_bread="افتح العيش وحط الحشو قبل أي إضافات", note_egg="اسلق البيض ونزّله في الطبق الكبير، ومنه للعيش أو لطبق فاضي", note_fried="اقلي، ونزّلها في الطبق الكبير، ومنه للعيش", note_bowl="حط الفول في طبق من غير عيش",
      note_tea="اغلي الميّه، ولما البرّاد يصفّر قدّم كوباية لكل زبون", note_tea_wait="الميّه بتغلي، استنى لما البرّاد يصفّر", note_tea_ready="الشاي نزل على الترابيزة، دوس على الكوباية وقدّمها", note_tea_empty="دوس على البرّاد عشان تغلي الميّه",
      mst_0="بتتعلّم", mst_1="صنايعي", mst_2="أسطى", mst_3="معلّم")
words("h", nm_foul="سندوتش فول", nm_fries="سندوتش بطاطس", nm_falafel="سندوتش طعمية", nm_mix="سندوتش فول وطعمية", nm_foulEgg="سندوتش فول بالبيض", nm_eggs="سندوتش بيض", nm_egg="بيض مسلوق", nm_bowl="طبق فول", nm_tea="كوباية شاي", nm_loaf="عيش",
      nm_L="+ خس", nm_T="+ طماطم", nm_A="+ طحينة", nm_H="+ شطة")
words("wt", t_book="دفتر الوصفات", t_help="طريقة اللعب", t_order="طلب الزبون", t_gift="على حسابنا", t_receipt="حساب الوردية", t_expand="توسعة العربية")
words("wb", b_try="جرّب بنفسك", b_skip="تخطّي", b_next="التالي", b_prev="السابق", b_minute="دقيقة زيادة", b_double="ضاعف الفلوس", g_goal="الهدف", g_few="طلبات", g_many="طلب")
words("ws", b_expand="وسّع العربية", tw_basic="أساسيات", tw_more="بيض وطعمية وخضار"); words("n", tb_basic="أساسيات", tb_more="بيض وطعمية وخضار")
words("n", help_0="دوس على العيش عشان تفتح رغيف في طبق فاضي", help_1="اقلي البطاطس والطعمية واسلق البيض، ودوس تاني ينزلوا في الأطباق الكبيرة", help_2="اختار الطبق وحط الحشو. الفول لوحده ينفع طبق فول",
      help_3="اغلي البرّاد، ولما يصفّر خد كوبايات الشاي من على الترابيزة", help_4="الخس والطماطم والصوصات بعد الحشو، بأي ترتيب", help_5="لما الأكل يخلص دوس عليه تاني عشان يتملي", help_6="دوس على الطلب عشان تشوف مكوناته أو تقدّمه لو جاهز")
words("n", rc_0="طلبات كاملة", rc_1="متوسط وقت التقديم", rc_2="حصص اتحرقت أو اترمت", rc_3="البقشيش", rc_4="طلبات سريعة", rc_5="إجمالي الفلوس", rc_top="أكتر حاجة اتباعت", rc_empty="مفيش مبيعات المرة دي", rc_sec="ثانية")
words("h", rt_gift="قدّم طلب الصدقة عشان تكمّل اليوم", rt_burn_fries="البطاطس اتحرقت! شيلها أول ما تستوي", rt_burn_falafel="الطعمية اتحرقت! شيلها أول ما تستوي", rt_tea="زبون مشي مستني الشاي! اغلي الميّه بدري", rt_timeout="الوقت خلص! حضّر الطاسات من بدري",
      rt_lost="فيه زباين مشيوا! ابدأ باللي شريطه أحمر", rt_perfect="كل الزباين مبسوطة!", rt_all_burn="لـ 3 نجوم، شيل الأكل قبل ما يتحرق", rt_no_burn="لـ 3 نجوم، من غير زعل ومن غير حرق", rt_serve_all="لـ 3 نجوم، ولا زبون يمشي زعلان",
      x_what="طبق رابع، والبرّاد يغلي دور زيادة"); words("n", x_how="ينفع تغلي البرّاد تاني والشاي لسه على الترابيزة")
words("n", lk_0="الحكاية بتتفتح بعد أول زيارة", lk_1="الحكاية بتتفتح بعد 3 زيارات", lk_2="الحكاية بتتفتح بعد 7 زيارات", fl_1="فاضل زيارة واحدة على الحكاية الجاية", fl_2="فاضل زيارتين على الحكاية الجاية", fl_3="فاضل 3 زيارات على الحكاية الجاية", fl_4="فاضل 4 زيارات على الحكاية الجاية")

words("tl", tea_0="كوباية واحدة، ويغلي أسرع", tea_1="برّاد أكبر يصبّ كوبايتين", tea_2="كوبايتين، ويغلي أسرع كمان", tea_3="كوبايتين وغليان سريع",); words("n", c_free="تقدر تكسب نفس العملات من اللعب", c_soon="الشراء لسه مقفول في نسخة التجربة")
words("wt", t_coins="عملات العربية"); words("wb", pr_150="$0.99", pr_400="$1.99", pr_900="$3.99"); words("ws", c_best="أوفر")
# the goal card, the stamps a day ends on and why a day was lost
words("tl", gl_today="النهارده مطلوب منك"); W["gl_today"] = ("n", "النهارده مطلوب منك")
words("st", gl_coins_a="اجمع", gl_coins_b="جنيه", gl_dishes_a="قدّم", gl_dishes_few="طلبات", gl_dishes_many="طلب", gl_likes_a="فرّح", gl_likes_few="زباين", gl_likes_many="زبون")
words("h", gl_guests_a="هييجي لك", gl_guests_few="زباين", gl_guests_many="زبون", gl_clock_a="معاك", gl_clock_b="ثانية", gl_no_burn="من غير ما أي أكل يتحرق", gl_no_bin="من غير ما ترمي أي أكل", gl_no_loss="من غير ما زبون يمشي زعلان",
      rt_fast="مكافأة الطلبات السريعة: 30 جنيه", rt_combo="قدّم الطلبات ورا بعض، الكومبو بيزوّد الفلوس", rt_short="قرّبت! فاضل لك حاجة بسيطة على الهدف", rt_likes="قدّم الطلب والقلب لسه عليه عشان يتحسب", rt_rule_burn="النهارده ممنوع أي أكل يتحرق!", rt_rule_bin="النهارده ممنوع ترمي أكل!", rt_rule_loss="النهارده ممنوع زبون يمشي زعلان!",
      gl_likes_how="قدّم الطلب قبل ما القلب اللي عليه يختفي")
words("wt", end_day="خلصنا النهارده!", end_time="الوقت خلص!", end_rule="يا خسارة!")
LINES.update({"take_pan": "استوى! دوس عليه\nينزل في الطبق الكبير", "dish_fries": "خد بطاطس\nمن الطبق الكبير", "dish_falafel": "خد طعمية\nمن الطبق الكبير", "dish_egg": "خد بيضة\nمن الطبق الكبير"})

# one clear sentence for every step of a lesson, and why a tap was refused
words("st", ls_bread="دوس على السبت وهات عيش", ls_foul="حط الفول في العيش", ls_bowl="حط الفول في طبق فاضي، من غير عيش", ls_egg="حط البيض في الحلة يتسلق", ls_fries="حط البطاطس في الطاسة", ls_taameya="حط الطعمية في الطاسة",
      ls_take="البيض استوى! دوس على الحلة ينزل في الطبق الكبير", ls_take_pan="استوى! دوس على الطاسة ينزل في الطبق الكبير", ls_dish_fries="خد بطاطس من الطبق الكبير", ls_dish_falafel="خد طعمية من الطبق الكبير", ls_dish_egg="خد بيضة من الطبق الكبير",
      ls_wait="استنى لما يستوي", ls_wait_fill="استنى لما يتملي", ls_wait_tea="الميّه بتغلي، استنى لما البرّاد يصفّر", ls_pick="اختار الطبق ده وكمّله", ls_plate="دوس على طبق فاضي",
      ls_serve="الطلب جاهز! دوس على الطبق وقدّمه", ls_tea="الشاي جاهز! دوس على الكوباية وقدّمها", ls_boil_tea="دوس على البرّاد واغلي الميّه", ls_tomato="حط الطماطم في السندوتش", ls_lettuce="حط الخس في السندوتش",
      ls_tahini="حط الطحينة على السندوتش", ls_shatta="حط الشطة على السندوتش", ls_feature="دوس على أكلة النهارده", ls_discard="ده مش مطلوب، اضغط مطوّل وامسحه", ls_refill="خلص! دوس عليه يتملي",
      ls_clean="اتحرق! دوس عليه ونضّفه", ls_done="عاش يا بطل! كمّل لوحدك")
words("wb", no_bread="هات عيش الأول", no_fit="مفيش سندوتش محتاجها دلوقتي", no_plate="مفيش طبق فاضي", no_tea="محدش طالب شاي دلوقتي", no_boil="الشاي على الترابيزة، خد كوباية", no_room="الطبق الكبير مليان", no_done="لسه بيستوي", no_want="محدش طالب ده دلوقتي")
LINES.update({"clean": "اتحرق! دوس عليه\nونضّفه", "wait_fill": "استنى لما\nيتملي", "refill": "خلص! دوس عليه\nيتملي", "bowl": "حط الفول في الطبق\nمن غير عيش"})

def item(name, cls, w=0, h=0, inner="", pad=8, style=""):
    size = f"width:{w}px;height:{h}px;" if w else ""
    return name, pad, f'<div class="b {cls}" style="{size}{style}" dir="rtl">{inner}</div>'
items = [item("sheet", "sheet", 120, 120, pad=14), item("card", "card", 48, 40, pad=3), item("card_dim", "dim", 48, 40, pad=3), item("title", "title", 90, 45, pad=8),
         item("tab_off", "tab", 60, 30, pad=3), item("tab_on", "tabon", 60, 30, pad=3), item("bar", "track", 30, 11, pad=2), item("bar_fill", "fill", 30, 11, pad=2),
         item("pill", "", 30, 11, pad=2, style="border-radius:99px;background:#fff"), item("knob", "knob", 21, 21, pad=4), item("switch_on", "sw on", 46, 26, pad=3), item("switch_off", "sw", 46, 26, pad=3), item("chip", "chip", 60, 26, pad=3),
         item("ring", "ring", 70, 38, pad=4), item("dot", "", 14, 14, pad=2, style="border-radius:50%;background:#ff3b2f;border:2px solid #fff")]
for c in "green blue red orange grey".split(): items.append(item("btn_" + c, "btn " + c, 90, 38, pad=8))
for n, c in (("close", "red"), ("home", "blue"), ("retry", "orange"), ("play", "green"), ("gift", "orange"), ("plus", "green"), ("shop", "blue")):
    items.append(item("round_" + n, "btn " + c, 40, 40, f'<svg viewBox="0 0 24 24">{ICON[n]}</svg>', pad=8))
items.append(item("lock", "", 18, 20, '<svg style="width:100%;height:100%" viewBox="0 0 18 20"><path fill="none" stroke="#fff6cc" stroke-width="2.6" d="M5 9V6a4 4 0 0 1 8 0v3"/><rect x="2.5" y="8.5" width="13" height="10" rx="2.5" fill="#fff6cc"/></svg>', pad=2))
for i, c in enumerate(FIN): items.append(item(f"finish_{i}", "", 146, 32, pad=2, style=f"border-radius:99px;background:{c};border:2px solid #fff6cc"))
# the awning over the big preview on the decoration screen: striped for the star designs, dotted for the weekly prizes,
# as the cart itself wears them (Web/cart-fringe-N), drawn here because that art is 13 units tall and would blur
def awning(i, w=452, n=11):
    c, k = FIN[i], w / n
    s = "".join(f'<path fill="{c}" d="M{x*k} 0H{(x+1)*k}V15a{k/2} 14 0 0 1-{k} 0Z"/>' + (f'<circle cx="{(x+.5)*k}" cy="15" r="4.6" fill="#fff3c4"/>' if i > 4 else
        f'<path fill="#fff3c4" d="M{(x+.5)*k} 0H{(x+1)*k}V15a{k/2} 14 0 0 1-{k/2} 14Z"/>') for x in range(n))
    return f'<svg style="width:100%;height:100%;filter:drop-shadow(0 2px 1.5px #0006)" viewBox="0 0 {w} 32"><clipPath id="c"><path d="M12 0H{w-12}a12 12 0 0 1 12 12V32H0V12A12 12 0 0 1 12 0Z"/></clipPath><g clip-path="url(#c)">{s}<path fill="#fff" opacity=".28" d="M0 0H{w}V4H0Z"/></g></svg>'
for i in range(1, 9): items.append(item(f"awning_{i}", "", 452, 32, awning(i), pad=4))
for k, (s, v) in W.items(): items.append(item("w_" + k, "w " + s, inner=html.escape(v), pad=0))
for k, v in LINES.items(): items.append(item("guide_" + k, "guide", inner=html.escape(v), pad=10))

os.makedirs(ROOT, exist_ok=True)
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
    pg = b.new_page(viewport={"width": 560, "height": 260}, device_scale_factor=4)
    pg.set_content(f"<style>{CSS}</style><div id=r style='position:absolute;left:30px;top:30px'></div>")
    pg.evaluate("document.fonts.load('800 20px B','عA').then(()=>document.fonts.ready)")
    for name, pad, h in items:
        r = pg.evaluate("h=>{r.innerHTML=h;const b=r.firstChild.getBoundingClientRect();return [b.x,b.y,b.width,b.height]}", h)
        w, hh = math.ceil(r[2]) + 2 * pad, math.ceil(r[3]) + 2 * pad
        f = os.path.join(ROOT, name + ".png")
        pg.screenshot(path=f, omit_background=True, clip=dict(x=r[0] - pad, y=r[1] - pad, width=w, height=hh))
    b.close()
# the preview's street with him behind the counter: the game's own two pictures, his whole face in the open
from PIL import Image, ImageDraw
A = os.path.join(ROOT, "..", "Web"); K = 3; PW, PH = 440, 252
st = Image.open(os.path.join(A, "street.png")).convert("RGBA"); st = st.resize((round(st.width * PH * K / st.height), PH * K), Image.LANCZOS)
sc = st.crop(((st.width - PW * K) // 2, 0, (st.width + PW * K) // 2, PH * K))
def put(name, h, cx, bottom):
    a = Image.open(os.path.join(A, name + ".png")).convert("RGBA"); a = a.crop(a.getchannel("A").getbbox())
    a = a.resize((round(a.width * h * K / a.height), round(h * K)), Image.LANCZOS); sc.alpha_composite(a, (round(cx * K - a.width / 2), round(bottom * K) - a.height)) if bottom <= PH else sc.paste(a, (round(cx * K - a.width / 2), round(bottom * K) - a.height), a)
put("host", 262, 220, 304); put("pot", 88, 92, 222); put("basket", 62, 350, 222)
m = Image.new("L", (PW * K * 2, PH * K * 2), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, PW * K * 2 - 1, PH * K * 2 - 1), 12 * K * 2, fill=255)
sc.putalpha(m.resize(sc.size, Image.LANCZOS)); sc.save(os.path.join(ROOT, "finish_scene.png"))
print(len(items), "kit pieces")
