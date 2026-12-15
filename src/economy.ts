import type { Perks } from './game'
export const packs = [150, 400, 900] as const
export const packId = (amount: number) => 'com.aw.ma2edat3mibrahim.coins' + amount
export const prices = [65, 160, 320]
// The cart expansion is one permanent step (a fourth plate and the reserve
// kettle), so it is priced above a single station rank and below a wall.
export const extensionCost = 400
export const seconds = [0, 90, 300]
// A running timer keeps the seconds it has left plus the moment it was last
// settled, so progress is measured from the last known point instead of being
// read off the wall clock: setting the phone clock back cannot rewind a timer,
// and setting it forward cannot finish one that has not actually waited.
export type Timer = { left: number; seen: number }
export type Timers = Partial<Record<keyof Perks, Timer | number>>
type Wallet = { cash: number; perks: Perks; timers: Timers }
import {keys} from './equipment'
export {keys}
function read(timer: Timer | number | undefined, now: number): Timer | undefined {
  if (timer === undefined || timer === null) return
  if (typeof timer === 'number') return timer > 0 ? { left: Math.max(0, (timer - now) / 1000), seen: now } : undefined
  return timer
}
export function remaining(w: Wallet, key: keyof Perks, now = Date.now()) {
  const timer = read(w.timers[key], now)
  if (!timer) return 0
  const gap = Math.max(0, (now - timer.seen) / 1000)
  return Math.max(0, Math.ceil(timer.left - gap))
}
// Skipping a wait is a convenience purchase, priced off the ladder the player is on:
// under 2:00 -> 50, up to 3:30 -> 100, above that -> 150, and every rank above the
// first adds a flat fee so deep upgrades never get cheap to rush. The last 15
// seconds stay free so a player is never asked to pay for a wait that is nearly over.
export const skipBands = [50, 100, 150] as const
export const rankFee = 50
export function skipCost(left: number, rank: number) {
  if (left <= 15) return 0
  const band = left < 120 ? skipBands[0] : left <= 210 ? skipBands[1] : skipBands[2]
  return band + rankFee * Math.max(0, rank - 1)
}
export function complete(w: Wallet, now = Date.now()) {
  let changed = false
  for (const key of keys) {
    const timer = read(w.timers[key], now)
    if (!timer) continue
    const left = remaining(w, key, now)
    // While a timer is running its stored anchor is left alone: rewriting it
    // with the rounded-up remaining and a fresh stamp made every poll restart
    // the countdown at the same whole second, so it never moved.
    if (left > 0) continue
    delete w.timers[key]
    w.perks[key] = Math.min(3, w.perks[key] + 1)
    changed = true
  }
  return changed
}
export function upgrade(w: Wallet, key: keyof Perks, skip: boolean, now = Date.now()) {
  if (!keys.includes(key) || w.perks[key] >= 3 || !!w.timers[key] !== skip) return false
  const rank = w.perks[key]
  const cost = skip ? skipCost(remaining(w, key, now), rank) : prices[rank]
  if (w.cash < cost) return false
  w.cash -= cost
  if (skip || !seconds[rank]) {
    delete w.timers[key]
    w.perks[key]++
  } else w.timers[key] = { left: seconds[rank], seen: now }
  return true
}
// A rewarded ad pays a flat amount once per completed view. The id is the view's
// own id, so a retried callback cannot pay twice and a dismissal pays nothing.
export function grantReward(
  wallet: { cash: number; receipts: string[] },
  id: string,
  amount: number,
  write: () => boolean,
) {
  if (!id || amount <= 0) return false
  if (wallet.receipts.includes(id)) return true
  wallet.cash += amount
  wallet.receipts.push(id)
  if (write()) return true
  wallet.receipts.pop()
  wallet.cash -= amount
  return false
}
// Commit the receipt and coins together before allowing StoreKit to finish.
export function credit(
  wallet: { cash: number; receipts: string[] },
  id: string,
  amount: number,
  write: () => boolean,
) {
  if (!id || !packs.some((n) => n === amount)) return false
  if (wallet.receipts.includes(id)) return true
  wallet.cash += amount
  wallet.receipts.push(id)
  if (write()) return true
  wallet.receipts.pop()
  wallet.cash -= amount
  return false
}
