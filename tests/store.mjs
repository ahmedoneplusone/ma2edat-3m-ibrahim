import { chromium } from 'playwright'
import assert from 'node:assert/strict'
const browser = await chromium.launch({ executablePath: process.env.CHROMIUM })
try {
  const page = await browser.newPage({ viewport: { width: 667, height: 375 } })
  const errors = []
  page.on('pageerror', (e) => errors.push(e.message))
  await page.addInitScript(() => {
    window.CapacitorCustomPlatform = { name: 'ios' }
    window.calls = []
    window.owner = !!sessionStorage.mockOwned
    const listeners = {}
    window.Capacitor = {
      PluginHeaders: ['App', 'NativePurchases', 'AdMob'].map((name) => ({
        name,
        methods: [
          'getProduct',
          'getProducts',
          'getUnfinishedTransactions',
          'finishTransaction',
          'getPurchases',
          'restorePurchases',
          'purchaseProduct',
          'requestConsentInfo',
          'initialize',
          'prepareInterstitial',
          'showInterstitial',
          'removeListener',
          'addListener',
        ].map((name) => ({ name, rtype: name === 'addListener' ? 'callback' : 'promise' })),
      })),
      nativeCallback: (_, name, o, cb) => {
        listeners[o.eventName] = cb
        return 1
      },
      nativePromise: async (_, name, o) => {
        window.calls.push(name)
        if (name === 'getProducts')
          return {
            products: o.productIdentifiers.map((identifier, i) => ({
              identifier,
              priceString: ['$0.99', '$1.99', '$3.99'][i],
            })),
          }
        if (name === 'getUnfinishedTransactions')
          return { transactions: JSON.parse(sessionStorage.pending || '[]') }
        if (name === 'finishTransaction') {
          const data = JSON.parse(localStorage.getItem('ibrahim.cart.v1') || '{}')
          if (o.transactionId === 'coin-1' && !data.receipts?.includes(o.transactionId))
            window.badFinish = true
          return
        }
        if (name === 'purchaseProduct' && o.isConsumable) {
          const t = { productIdentifier: o.productIdentifier, transactionId: 'coin-1' }
          sessionStorage.pending = JSON.stringify([t])
          listeners.transactionUpdated(t)
          return t
        }
        if (name === 'getProduct') return { product: { priceString: 'EGP 99.99' } }
        if (name === 'getPurchases')
          return {
            purchases: window.owner ? [{ productIdentifier: 'com.aw.ma2edat3mibrahim.noads' }] : [],
          }
        if (name === 'purchaseProduct') {
          if (!window.allow) throw Error('Cancelled')
          window.owner = true
        }
        if (name === 'restorePurchases') {
          window.owner = true
          sessionStorage.mockOwned = '1'
        }
        if (name === 'requestConsentInfo') return { canRequestAds: true, status: 'NOT_REQUIRED' }
        if (name === 'showInterstitial') setTimeout(() => listeners.interstitialAdDismissed(), 50)
      },
    }
  })
  await page.goto(process.env.BASE_URL || 'http://localhost:3000')
  const tap = (k) =>
    page
      .locator('[data-act="' + k + '"]')
      .last()
      .click({ timeout: 4000 })
  const check = async (name) => {
    await page.waitForTimeout(340)
    const rect = await page.locator('.sheet').boundingBox()
    assert.ok(rect.y >= 0 && rect.y + rect.height <= 375)
    if (process.env.SHOTS) await page.screenshot({ path: process.env.SHOTS + '/' + name + '.png' })
  }
  const saved = () => page.evaluate(() => JSON.parse(localStorage.getItem('ibrahim.cart.v1')))
  await tap('shop')
  await tap('packs')
  await page.waitForSelector('[data-act="coins:400"]', { timeout: 3000 })
  await check('Coins25')
  await tap('coins:400')
  await page.waitForFunction(() => document.getElementById('balance25')?.textContent === '400')
  assert.equal(await page.evaluate(() => !!window.badFinish), false)
  await page.reload()
  await tap('shop')
  assert.equal((await saved()).cash, 400)
  await tap('buy:fries')
  await tap('buy:fries')
  await check('Upgrades25')
  assert.equal((await saved()).cash, 175)
  await page.reload()
  await tap('shop')
  await tap('rush:fries')
  await check('Skip25')
  await tap('skip:fries')
  assert.equal((await saved()).perks.fries, 2)
  assert.equal((await saved()).cash, 167)
  await tap('close')
  await tap('settings')
  await tap('support')
  await page.waitForSelector('#localPrice', { timeout: 3000 })
  await page.waitForTimeout(400)
  assert.equal(await page.locator('#stage').evaluate((el) => el.scrollTop), 0)
  if (process.env.SHOT) await page.screenshot({ path: process.env.SHOT })
  assert.equal(await page.locator('#localPrice').textContent(), 'EGP 99.99')
  await tap('remove')
  await page.waitForFunction(() =>
    document.querySelector('[role=status]').textContent.includes('الشراء'),
  )
  assert.equal(await page.locator('#localPrice').count(), 1)
  const breaks = async () =>
    page.evaluate(async () => {
      const url = performance
        .getEntriesByType('resource')
        .find((e) => e.name.includes('/src/store.ts')).name
      const store = await import(url)
      await store.catalog()
      store.prepareBreak(5, true)
      await new Promise((r) => setTimeout(r, 150))
      await store.nextShift()
      return window.calls.filter((c) => c === 'showInterstitial').length
    })
  assert.equal(await breaks(), 1)
  await page.evaluate(() => {
    window.allow = true
  })
  await tap('remove')
  await page.waitForFunction(() => !document.querySelector('#localPrice'))
  await page.reload()
  await tap('settings')
  await tap('support')
  await tap('restore')
  await page.waitForFunction(() => document.querySelector('[role=status]').textContent.includes('خلاص'))
  await page.evaluate(() => localStorage.removeItem('cart.lastBreak'))
  await page.reload()
  await page.waitForTimeout(300)
  assert.equal(await breaks(), 0)
  assert.deepEqual(errors, [])
  console.log('Mock iOS checkout, cancellation, restore and ad suppression passed')
} finally {
  await browser.close()
}
