import { normalizeFontSize } from './extensions/sc-font-size.js'

const CONTENT_CHANGED_DEBOUNCE_MS = 150

/**
 * Bidirectional JSON bridge between the WinUI host and TipTap
 * (design.md §1). Host → WebView2: loadDocument, execCommand, requestSnapshot,
 * setTheme. WebView2 → host: ready, contentChanged, selectionStateChanged,
 * chipClicked, warning.
 */
export function createBridge({ editor, post }) {
  let contentTimer = null

  const emit = (type, payload = {}) => {
    post(JSON.stringify({ type, ...payload }))
  }

  const emitContentChanged = () => {
    clearTimeout(contentTimer)
    contentTimer = setTimeout(() => {
      if (editor.isDestroyed) return
      emit('contentChanged', {
        html: editor.getHTML(),
        text: editor.getText(),
      })
    }, CONTENT_CHANGED_DEBOUNCE_MS)
  }

  const emitContentChangedNow = () => {
    clearTimeout(contentTimer)
    if (editor.isDestroyed) return
    emit('contentChanged', { html: editor.getHTML(), text: editor.getText() })
  }

  const selectionState = () => {
    const { from, $from } = editor.state.selection
    const parent = $from.parent
    return {
      bold: editor.isActive('bold'),
      italic: editor.isActive('italic'),
      underline: editor.isActive('underline'),
      strike: editor.isActive('strike'),
      highlight: editor.isActive('highlight'),
      link: editor.isActive('link'),
      fontFamily: editor.getAttributes('textStyle').fontFamily ?? null,
      fontSize: normalizeFontSize(editor.getAttributes('textStyle').fontSize),
      color: editor.getAttributes('textStyle').color ?? null,
      highlightColor: editor.getAttributes('highlight').color ?? null,
      blockType: parent.type.name,
      headingLevel: parent.type.name === 'heading' ? parent.attrs.level : 0,
      bulletList: editor.isActive('bulletList'),
      orderedList: editor.isActive('orderedList'),
      align: editor.getAttributes('paragraph').textAlign || editor.getAttributes('heading').textAlign || 'left',
      scIndent: parent.attrs.scIndent ?? 0,
      canUndo: editor.can().undo(),
      canRedo: editor.can().redo(),
      selectionEmpty: from === editor.state.selection.to,
    }
  }

  const commands = {
    bold: () => editor.chain().focus().toggleBold().run(),
    italic: () => editor.chain().focus().toggleItalic().run(),
    underline: () => editor.chain().focus().toggleUnderline().run(),
    strike: () => editor.chain().focus().toggleStrike().run(),
    setFontFamily: (value) => editor.chain().focus().setFontFamily(value).run(),
    setFontSize: (value) => editor.chain().focus().setScFontSize(value).run(),
    unsetFontSize: () => editor.chain().focus().unsetScFontSize().run(),
    setColor: (value) => editor.chain().focus().setColor(value).run(),
    unsetColor: () => editor.chain().focus().unsetColor().run(),
    setHighlight: (value) => editor.chain().focus().setHighlight({ color: value || '#fff22d' }).run(),
    unsetHighlight: () => editor.chain().focus().unsetHighlight().run(),
    setParagraph: () => editor.chain().focus().setParagraph().run(),
    setHeading: (level) => editor.chain().focus().setHeading({ level: Number(level) || 1 }).run(),
    toggleBulletList: () => editor.chain().focus().toggleBulletList().run(),
    toggleOrderedList: () => editor.chain().focus().toggleOrderedList().run(),
    insertLink: ({ href, text }) => {
      const chain = editor.chain().focus().extendMarkRange('link').setLink({ href })
      if (text && editor.state.selection.empty) {
        return chain.insertContent(text).run()
      }
      return chain.run()
    },
    unsetLink: () => editor.chain().focus().extendMarkRange('link').unsetLink().run(),
    insertImageBase64: ({ src, alt }) => editor.chain().focus().setImage({ src, alt: alt || '' }).run(),
    insertVariableChip: ({ name, defaultValue, fieldType, choices, required }) =>
      editor.commands.insertVariableChip({ name, defaultValue, fieldType, choices, required }),
    insertMacroChip: ({ macro, format }) => editor.commands.insertMacroChip({ macro, format }),
    updateVariableChip: ({ name, newName, ...attrs }) => editor.commands.updateVariableChips({ name, newName, ...attrs }),
    align: ({ alignment }) => editor.chain().focus().setTextAlign(alignment).run(),
    indent: () => editor.chain().focus().scIndent().run(),
    outdent: () => editor.chain().focus().scOutdent().run(),
    clearFormatting: () => editor.chain().focus().clearFormatting().run(),
    insertTable: ({ rows = 3, cols = 3 }) =>
      editor.chain().focus().insertTable({ rows: Number(rows), cols: Number(cols), withHeaderRow: true }).run(),
    undo: () => editor.chain().focus().undo().run(),
    redo: () => editor.chain().focus().redo().run(),
  }

  const handlers = {
    loadDocument: ({ html }) => {
      editor.commands.setContent(html || '<p></p>', { emitUpdate: false })
    },
    execCommand: ({ command, value }) => {
      const run = commands[command]
      if (run) run(value ?? {})
    },
    requestSnapshot: () => emitContentChangedNow(),
    setTheme: ({ theme }) => {
      document.documentElement.dataset.theme = theme || 'dark'
    },
  }

  const handleHostMessage = (message) => {
    const msg = typeof message === 'string' ? JSON.parse(message) : message
    const handler = handlers[msg?.type]
    if (handler) handler(msg)
  }

  editor.on('update', emitContentChanged)
  editor.on('selectionUpdate', () => emit('selectionStateChanged', selectionState()))

  return { handleHostMessage, emit, emitContentChangedNow, selectionState }
}
