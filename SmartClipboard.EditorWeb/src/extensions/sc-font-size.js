import { FontSize } from '@tiptap/extension-text-style'

// Legacy HTML font-size indices (1–7) mapped to real point sizes so old
// clipboard/WPF content normalizes instead of rendering as opaque indices.
const LEGACY_INDEX_PT = { 1: 8, 2: 10, 3: 12, 4: 14, 5: 18, 6: 24, 7: 36 }

export const MIN_PT = 8
export const MAX_PT = 72

/** Normalizes `14`, `"14"`, `"14pt"`, `"18.6667px"`, legacy index `"3"` → `"14pt"`. */
export function normalizeFontSize(value) {
  if (value === null || value === undefined || value === '') return null
  const text = String(value).trim().toLowerCase()
  if (/^[1-7]$/.test(text)) return `${LEGACY_INDEX_PT[text]}pt`
  const pt = parseFloat(text)
  if (!Number.isFinite(pt)) return null
  if (text.endsWith('px')) return `${clamp(Math.round(pxToPt(pt)))}pt`
  if (text.endsWith('pt')) return `${clamp(Math.round(pt))}pt`
  // Bare number: treat as point size.
  return `${clamp(Math.round(pt))}pt`
}

function pxToPt(px) {
  return (px * 72) / 96
}

function clamp(pt) {
  return Math.min(MAX_PT, Math.max(MIN_PT, pt))
}

/**
 * Custom FontSize mark (8pt–72pt) built on the text-style FontSize mark:
 * always stores and serializes real CSS points (`font-size: 14pt`), never
 * legacy 1–7 indices (rich-html-tiptap-editor spec).
 */
export const ScFontSize = FontSize.extend({
  addCommands() {
    return {
      setScFontSize:
        (value) =>
        ({ chain }) => {
          const pt = normalizeFontSize(value)
          if (!pt) return false
          return chain().setMark('textStyle', { fontSize: pt }).run()
        },
      unsetScFontSize:
        () =>
        ({ chain }) =>
          chain().setMark('textStyle', { fontSize: null }).removeEmptyTextStyle().run(),
    }
  },
})
