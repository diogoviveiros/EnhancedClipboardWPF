// Fails the build if any built asset references an external network URL.
// Allowed: the WebView2 virtual host and inert XML/SVG namespace strings.
import { readFile } from 'node:fs/promises'
import { fileURLToPath } from 'node:url'
import path from 'node:path'

const here = path.dirname(fileURLToPath(import.meta.url))
const outDir = path.join(here, '..', 'SmartClipboard.WinUI', 'Assets', 'Editor')
const files = ['index.html', 'editor.bundle.js', 'editor.css']

const allowed = [
  'https://editor.smartclipboard.local',
  'http://www.w3.org', // XML/SVG namespace identifiers, never fetched
  'https://prosemirror.net', // inert doc link inside ProseMirror error messages
]

let failed = false
for (const file of files) {
  const text = await readFile(path.join(outDir, file), 'utf8')
  const urls = text.match(/https?:\/\/[^\s"'()<>`]+/g) ?? []
  const offenders = [...new Set(urls)].filter((u) => !allowed.some((a) => u.startsWith(a)))
  if (offenders.length > 0) {
    failed = true
    console.error(`${file}: external URLs found:\n  ${offenders.join('\n  ')}`)
  }
}

if (failed) {
  process.exit(1)
}
console.log('Offline verification passed: zero external CDN/network URLs.')
