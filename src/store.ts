import { packs, packId } from './economy'
import type { Transaction } from '@capgo/native-purchases'
import { Capacitor } from '@capacitor/core'
import { NativePurchases as apple, PURCHASE_TYPE } from '@capgo/native-purchases'
import { AdMob, InterstitialAdPluginEvents as Event } from '@capacitor-community/admob'
import { Breaks } from './commerce'

const productIdentifier = 'com.aw.ma2edat3mibrahim.noads'
const productType = PURCHASE_TYPE.INAPP
const demo = 'ca-app-pub-3940256099942544/4411468910'
const adId = import.meta.env.VITE_IOS_INTERSTITIAL || demo
const demoReward = 'ca-app-pub-3940256099942544/5224354917'
const rewardId = import.meta.env.VITE_IOS_REWARDED || demoReward
const breaks = new Breaks({
  getItem: (k) => localStorage.getItem(k),
  setItem: (k, v) => localStorage.setItem(k, v),
})
export const iosStore =
  import.meta.env.VITE_ENABLE_COMMERCE === 'true' && Capacitor.getPlatform() === 'ios' && Capacitor.isPluginAvailable('NativePurchases')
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
let grant: (id: string, amount: number) => boolean = () => false
const offered = new Map<number, string>()
export async function coinCatalog() {
  const { products } = await apple.getProducts({ productType, productIdentifiers: packs.map(packId) })
  offered.clear()
  for (const amount of packs) {
    const item = products.find((p) => p.identifier === packId(amount))
    if (item?.priceString) offered.set(amount, item.priceString)
  }
  return offered
}
async function deliver(t: Transaction) {
  if (!t?.transactionId || t.revocationDate) return false
  const amount = packs.find((n) => packId(n) === t.productIdentifier)
  if (amount) {
    if (!grant(t.transactionId, amount)) return false
  } else if (t.productIdentifier === productIdentifier) {
    await refresh()
    if (!owned) return false
  } else return false
  await apple.finishTransaction({ transactionId: t.transactionId }).catch(() => {})
  return true
}
export async function buyCoins(amount: number) {
  if (!offered.has(amount)) return false
  const t = await apple.purchaseProduct({
    productIdentifier: packId(amount),
    productType,
    isConsumable: true,
    quantity: 1,
    autoAcknowledgePurchases: false,
  })
  return t.productIdentifier === packId(amount) && deliver(t)
}
export async function recover() {
  if (!iosStore) return
  const result = await apple.getUnfinishedTransactions({ includeUnverified: false })
  for (const t of result.transactions) await deliver(t)
}
export function bootStore(onCredit: typeof grant) {
  if (!iosStore) return
  grant = onCredit
  void apple
    .addListener('transactionUpdated', (t) => {
      if (t.revocationDate) void refresh().catch(() => {})
      else void deliver(t).catch(() => {})
    })
    .catch(() => {})
  void recover().catch(() => {})
  // Prices are fetched when the shop is opened, never at boot, so a launch with
  // no connection never reaches for the network.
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
    await deliver(await apple.purchaseProduct({ productIdentifier, productType, isConsumable: false }))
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
// A rewarded video that pays a flat amount. Resolves true only when the player
// actually earned the reward; a dismissal rejects and pays nothing. It never
// touches the interstitial queue, and it needs a connection.
export async function rewardAd(): Promise<boolean> {
  if (!iosStore || !Capacitor.isPluginAvailable('AdMob') || !navigator.onLine) return false
  try {
    const info = await AdMob.requestConsentInfo()
    if (!info.canRequestAds || info.status === 'REQUIRED') return false
    if (!initialized) {
      await AdMob.initialize()
      initialized = true
    }
    await AdMob.prepareRewardVideoAd({ adId: rewardId, isTesting: rewardId === demoReward, npa: true })
    const item = await AdMob.showRewardVideoAd()
    return !!item
  } catch {
    return false
  }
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
