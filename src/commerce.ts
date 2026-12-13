// A missed break expires with its results screen. Never carry ad debt forward.
export class Breaks {
  private count = 0
  private token = 0
  private ready = 0
  private last = 0
  constructor(private storage: Pick<Storage, 'getItem' | 'setItem'>) {
    try {
      this.last = Number(storage.getItem('cart.lastBreak')) || 0
    } catch {}
  }
  cancel() {
    this.ready = 0
    this.token++
  }
  async prepare(day: number, firstWin: boolean, load: () => Promise<void>) {
    this.cancel()
    const token = this.token
    if (!firstWin || day < 5 || day % 5 || this.count >= 2 || Date.now() - this.last < 600000) return
    try {
      await load()
      if (this.token === token) this.ready = Date.now()
    } catch {
      /* No inventory or network. Continue instantly. */
    }
  }
  take(online: boolean, freeTier: boolean) {
    const allowed = online && freeTier && this.ready > 0 && Date.now() - this.ready < 1800000
    this.cancel()
    if (!allowed) return false
    this.count++
    this.last = Date.now()
    try {
      this.storage.setItem('cart.lastBreak', String(this.last))
    } catch {}
    return true
  }
}
