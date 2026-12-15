import type { Perks } from './game'
export const packs = [150, 400, 900] as const
export const packId = (amount: number) => 'com.aw.ma2edat3mibrahim.coins' + amount
export const prices = [65, 160, 320]
export const seconds = [0, 90, 300]
export type Timers = Partial<Record<keyof Perks, number>>
type Wallet = { cash: number; perks: Perks; timers: Timers }
import {keys} from './equipment'
export {keys}
export function remaining(w: Wallet, key: keyof Perks, now = Date.now()) {
  return Math.max(0, Math.ceil(((w.timers[key] ?? 0) - now) / 1000))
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
    if (w.timers[key] && !remaining(w, key, now)) {
      delete w.timers[key]
      w.perks[key] = Math.min(3, w.perks[key] + 1)
      changed = true
    }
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
  } else w.timers[key] = now + seconds[rank] * 1000
  return true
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
