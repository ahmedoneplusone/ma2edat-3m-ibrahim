import test from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync, readdirSync, existsSync, statSync } from 'node:fs'
import { join } from 'node:path'

// Anything the app fetches over the network must be a purchase or an ad. This
// catches the usual regressions: a remote font, a CDN image, an analytics tag.
const allowed = new Set(['www.w3.org']) // SVG/XML namespaces, never fetched

function files(dir: string, out: string[] = []): string[] {
  if (!existsSync(dir)) return out
  for (const name of readdirSync(dir)) {
    const path = join(dir, name)
    const stat = statSync(path)
    if (stat.isDirectory()) files(path, out)
    else if (/\.(html|css|js|mjs|ts|svg|json|webmanifest)$/.test(name)) out.push(path)
  }
  return out
}

test('no source file reaches for an external host', () => {
  const roots = ['index.html', ...files('src'), ...files('public')]
  const found: string[] = []
  for (const path of roots) {
    if (path.endsWith('.json')) continue
    const text = readFileSync(path, 'utf8')
    for (const match of text.matchAll(/https?:\/\/([a-z0-9.-]+)/gi)) {
      if (!allowed.has(match[1].toLowerCase())) found.push(`${path}: ${match[0]}`)
    }
  }
  assert.deepEqual(found, [])
})

test('the built bundle reaches for no external host', (t) => {
  if (!existsSync('dist')) return t.skip('dist not built')
  const found: string[] = []
  for (const path of files('dist')) {
    const text = readFileSync(path, 'utf8')
    for (const match of text.matchAll(/https?:\/\/([a-z0-9.-]+)/gi)) {
      if (!allowed.has(match[1].toLowerCase())) found.push(`${path}: ${match[0]}`)
    }
  }
  assert.deepEqual(found, [])
})
