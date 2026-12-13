import { Capacitor } from '@capacitor/core'
import { NativePurchases as apple, PURCHASE_TYPE } from '@capgo/native-purchases'
import { AdMob, InterstitialAdPluginEvents as Event } from '@capacitor-community/admob'
import { Breaks } from './commerce'

const productIdentifier = 'com.aw.ma2edat3mibrahim.noads'
const productType = PURCHASE_TYPE.INAPP
const demo = 'ca-app-pub-3940256099942544/4411468910'
const adId = import.meta.env.VITE_IOS_INTERSTITIAL || demo
const breaks = new Breaks({
  getItem: (k) => localStorage.getItem(k),
  setItem: (k, v) => localStorage.setItem(k, v),
})
export const iosStore =
  Capacitor.getPlatform() === 'ios' && Capacitor.isPluginAvailable('NativePurchases')
let owned: boolean | undefined
let price = ''
let initialized = false
let version = 0
export const offer = () => ({ owned, price })
async function refresh() {
  const stamp = ++version
  const { purchases } = await apple.getPurchases({ productType, onlyCurrentEntitlements: true })
  if (stamp !== version) return
  owned = purchases.some((t) => t.productIdentifier === productIdentifier && !t.revocationDate)
  if (owned) breaks.cancel()
}
export async function catalog() {
  await refresh()
  if (!owned && !price)
    price = (await apple.getProduct({ productIdentifier, productType })).product.priceString
}
export function bootStore() {
  if (!iosStore) return
  void apple
    .addListener('transactionUpdated', () => {
      void refresh().catch(() => {})
    })
    .catch(() => {})
  void catalog().catch(() => {})
}
export async function checkout(action: string) {
  breaks.cancel()
  if (action === 'privacy') {
    const info = await AdMob.requestConsentInfo()
    if (info.privacyOptionsRequirementStatus === 'REQUIRED') await AdMob.showPrivacyOptionsForm()
    else if (info.status === 'REQUIRED' && info.isConsentFormAvailable) await AdMob.showConsentForm()
    else return 'مفيش اختيارات إضافية متاحة دلوقتي'
    return ''
  }
  if (action === 'restore') await apple.restorePurchases()
  else if (action === 'remove' && price && owned === false)
    await apple.purchaseProduct({ productIdentifier, productType, isConsumable: false })
  await refresh()
  return owned
    ? 'خلاص، اللعبة من غير إعلانات'
    : action === 'restore'
      ? 'ملقيناش شراء سابق على الحساب ده'
      : 'الشراء لسه ما اتأكدش'
}
export function prepareBreak(day: number, first: boolean) {
  breaks.cancel()
  if (
    !iosStore ||
    !navigator.onLine ||
    owned !== false ||
    !price ||
    !Capacitor.isPluginAvailable('AdMob')
  )
    return
  void breaks.prepare(day, first, async () => {
    const info = await AdMob.requestConsentInfo()
    if (!info.canRequestAds || info.status === 'REQUIRED') throw Error('Consent unavailable')
    if (!initialized) {
      await AdMob.initialize()
      initialized = true
    }
    await AdMob.prepareInterstitial({ adId, isTesting: adId === demo, npa: true })
  })
}
export function cancelBreak() {
  breaks.cancel()
}
export async function nextShift() {
  if (!breaks.take(navigator.onLine, owned === false)) return
  const handles = []
  try {
    let finish!: () => void
    const done = new Promise<void>((resolve) => {
      finish = resolve
    })
    handles.push(await AdMob.addListener(Event.Dismissed, finish))
    handles.push(await AdMob.addListener(Event.FailedToShow, finish))
    if (owned !== false || !navigator.onLine || document.hidden) return
    await AdMob.showInterstitial()
    await done
  } catch {
    /* Skip a failed presentation. */
  } finally {
    for (const h of handles) void h.remove().catch(() => {})
  }
}
