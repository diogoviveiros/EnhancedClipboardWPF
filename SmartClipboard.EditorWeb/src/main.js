import { Editor } from '@tiptap/core'
import StarterKit from '@tiptap/starter-kit'
import Underline from '@tiptap/extension-underline'
import { TextStyleKit } from '@tiptap/extension-text-style'
import Link from '@tiptap/extension-link'
import Image from '@tiptap/extension-image'
import { Table, TableRow, TableHeader, TableCell } from '@tiptap/extension-table'
import TextAlign from '@tiptap/extension-text-align'
import { VariableChip } from './extensions/variable-chip.js'
import { SystemMacroChip } from './extensions/system-macro-chip.js'
import { ScFontSize } from './extensions/sc-font-size.js'
import { ScIndent } from './extensions/sc-indent.js'
import { createBridge } from './bridge.js'

const MAX_INLINE_IMAGE_BYTES = 2 * 1024 * 1024

/**
 * Boots the TipTap editor and its host bridge. Exported for headless tests;
 * the IIFE bundle auto-initializes against `#editor` and `window.chrome.webview`.
 */
export function createEditorApp({ element, post = () => {} }) {
  const bridge = { current: null }

  const editor = new Editor({
    element,
    extensions: [
      StarterKit.configure({ heading: { levels: [1, 2, 3] } }),
      Underline,
      // TextStyleKit bundles TextStyle/FontFamily/Color/Highlight; the custom
      // 8pt–72pt ScFontSize mark replaces the stock FontSize.
      TextStyleKit.configure({ fontSize: false }),
      ScFontSize,
      Link.configure({
        openOnClick: false,
        protocols: ['http', 'https', 'mailto'],
      }),
      Image.configure({ allowBase64: true }),
      Table.configure({ resizable: false }),
      TableRow,
      TableHeader,
      TableCell,
      TextAlign.configure({ types: ['heading', 'paragraph'] }),
      VariableChip,
      SystemMacroChip,
      ScIndent,
    ],
    editorProps: {
      attributes: {
        class: 'sc-canvas',
        spellcheck: 'true',
      },
      // Pasted local images become base64 data URIs (never file:// paths).
      handlePaste(view, event) {
        const files = [...(event.clipboardData?.files ?? [])]
        const images = files.filter((f) => /^image\/(png|jpeg|gif|webp)$/.test(f.type))
        if (images.length === 0) return false
        for (const file of images) {
          const reader = new FileReader()
          reader.onload = () => {
            const src = String(reader.result)
            if (file.size > MAX_INLINE_IMAGE_BYTES) {
              bridge.current?.emit('warning', {
                code: 'largeImage',
                message: `"${file.name}" is over 2 MB and will bloat this template's HTML.`,
              })
            }
            editor.chain().focus().setImage({ src, alt: file.name || '' }).run()
          }
          reader.readAsDataURL(file)
        }
        return true
      },
      // Clicking a chip reports its name + screen rect so WinUI can anchor
      // the native VariableChipFlyout right next to it.
      handleClick(view, pos) {
        for (const offset of [pos, pos - 1]) {
          if (offset < 0) continue
          const node = view.state.doc.nodeAt(offset)
          if (!node) continue
          if (node.type.name !== 'variableChip' && node.type.name !== 'systemMacroChip') continue
          const kind = node.type.name === 'variableChip' ? 'variable' : 'macro'
          const name =
            node.type.name === 'variableChip' ? node.attrs.name : `@${node.attrs.macro}`
          const dom = view.nodeDOM(offset) ?? view.nodeDOM(pos)
          const rect =
            dom && dom.getBoundingClientRect
              ? dom.getBoundingClientRect()
              : view.coordsAtPos(pos)
          bridge.current?.emit('chipClicked', {
            kind,
            name,
            rect: {
              left: rect.left ?? 0,
              top: rect.top ?? 0,
              width: rect.width ?? 0,
              height: rect.height ?? 0,
            },
          })
        }
        return false
      },
    },
  })

  // TipTap v3 emits `create` on a timeout, so attach the bridge synchronously
  // to avoid dropping host messages that arrive immediately after boot.
  const bridgeInstance = createBridge({ editor, post })
  bridge.current = bridgeInstance
  editor.on('create', () => bridgeInstance.emit('ready'))

  return {
    editor,
    handleHostMessage: (msg) => bridge.current?.handleHostMessage(msg),
  }
}

// Browser entry point: WebView2 posts JSON strings via chrome.webview.
if (typeof window !== 'undefined' && typeof document !== 'undefined') {
  const element = document.getElementById('editor')
  if (element) {
    const webview = window.chrome?.webview
    const post = (message) => webview?.postMessage(message)
    const app = createEditorApp({ element, post })
    webview?.addEventListener('message', (event) => app.handleHostMessage(event.data))

    // WebView2 is a child HWND: WinUI KeyboardAccelerators never see keys
    // while the canvas has focus, so editor-side shortcuts travel over the
    // bridge instead.
    document.addEventListener('keydown', (event) => {
      const key = event.key.toLowerCase()
      if ((event.ctrlKey || event.metaKey) && !event.shiftKey && key === 's') {
        event.preventDefault()
        post(JSON.stringify({ type: 'hotkey', key: 'save' }))
      } else if ((event.ctrlKey || event.metaKey) && event.shiftKey && key === 'x') {
        event.preventDefault()
        post(JSON.stringify({ type: 'hotkey', key: 'insertVariable' }))
      } else if (key === 'escape') {
        post(JSON.stringify({ type: 'hotkey', key: 'cancel' }))
      }
    })
  }
}
