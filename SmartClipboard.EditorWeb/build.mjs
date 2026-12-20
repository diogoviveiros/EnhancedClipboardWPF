// Builds the fully offline TipTap bundle into SmartClipboard.WinUI/Assets/Editor/
// so MSBuild on Windows has zero Node runtime requirement (ADR-0002).
import { build } from 'esbuild'
import { cp, mkdir } from 'node:fs/promises'
import { fileURLToPath } from 'node:url'
import path from 'node:path'

const here = path.dirname(fileURLToPath(import.meta.url))
const outDir = path.join(here, '..', 'SmartClipboard.WinUI', 'Assets', 'Editor')

await mkdir(outDir, { recursive: true })

const shared = {
  bundle: true,
  target: 'es2020',
  legalComments: 'none',
  logLevel: 'info',
}

await build({
  ...shared,
  entryPoints: [path.join(here, 'src', 'main.js')],
  outfile: path.join(outDir, 'editor.bundle.js'),
  format: 'iife',
  minify: true,
})

await build({
  ...shared,
  entryPoints: [path.join(here, 'src', 'theme.css')],
  outfile: path.join(outDir, 'editor.css'),
  minify: true,
})

await cp(path.join(here, 'index.html'), path.join(outDir, 'index.html'))

console.log('Editor bundle written to', outDir)
