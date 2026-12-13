// Standalone Xcode archive and optional input for the original repo's manual iOS workflow.
import { cpSync, readFileSync, writeFileSync, mkdirSync, mkdtempSync, renameSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { resolve, join } from 'node:path'
import { tmpdir } from 'node:os'
const out = resolve('output')
mkdirSync(out, { recursive: true })
const dir = mkdtempSync(join(tmpdir(), 'ibrahim-xcode-'))
const copy = (src, dest) =>
  cpSync(src, join(dir, dest), {
    recursive: true,
    filter: (p) => !['build', 'DerivedData', 'xcuserdata'].includes(p.split('/').pop()),
  })
for (const name of ['App', 'App.xcodeproj', 'CapApp-SPM']) copy('ios/App/' + name, name)
for (const name of ['Package.swift', 'ios', 'LICENSE'])
  copy('node_modules/@capacitor/app/' + name, 'Vendor/app/' + name)
copy('scripts/build-unsigned.sh', 'build-unsigned.sh')
copy('notices', 'Notices')
copy('ios/App/Cart.storekit', 'Cart.storekit')
copy('MONETIZATION.md', 'MONETIZATION.md')
const replace = (p, a, b) => {
  const file = join(dir, p),
    source = readFileSync(file, 'utf8')
  if (!source.includes(a)) throw Error('Cannot find ' + a + ' in ' + p)
  writeFileSync(file, source.replaceAll(a, b))
}
copy('ios/debug.xcconfig', 'debug.xcconfig')
replace('App.xcodeproj/project.pbxproj', '../debug.xcconfig', 'debug.xcconfig')
replace('CapApp-SPM/Package.swift', '../../../node_modules/@capacitor/app', '../Vendor/app')
for (const pkg of ['@capacitor-community/admob', '@capgo/native-purchases']) {
  const vendor = 'Vendor/' + pkg.split('/')[1]
  for (const name of ['Package.swift', 'ios', 'LICENSE'])
    copy('node_modules/' + pkg + '/' + name, vendor + '/' + name)
  replace('CapApp-SPM/Package.swift', '../../../node_modules/' + pkg, '../' + vendor)
}
writeFileSync(
  join(dir, 'README.txt'),
  'Open App.xcodeproj with Xcode 26 or newer. Select scheme App. Resolve Swift packages over the internet. Choose an iPhone simulator to play or configure a signing team for a device. The game assets are included. To package an unsigned IPA on a Mac, run sh build-unsigned.sh in this folder. A device requires a signed build.\n',
)
execFileSync('zip', ['-qr', join(out, 'Ibrahim-Xcode.zip'), '.'], { cwd: dir })
if (process.argv.includes('--workflow')) {
  // This is only a compatibility filename. The build still uses Capacitor and SwiftPM.
  const scheme = 'App.xcodeproj/xcshareddata/xcschemes/'
  replace(scheme + 'App.xcscheme', 'container:App.xcodeproj', 'container:Unity-iPhone.xcodeproj')
  renameSync(join(dir, scheme + 'App.xcscheme'), join(dir, scheme + 'Unity-iPhone.xcscheme'))
  renameSync(join(dir, 'App.xcodeproj'), join(dir, 'Unity-iPhone.xcodeproj'))
  writeFileSync(
    join(dir, 'prepare_on_mac.sh'),
    '#!/bin/sh\nset -eu\ntest -f App/public/index.html\ntest -f Vendor/app/Package.swift\n',
  )
  execFileSync('tar', ['czf', join(out, 'xcode.tar.gz.part00'), '.'], { cwd: dir })
}
