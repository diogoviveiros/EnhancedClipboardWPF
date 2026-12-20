import { Node, mergeAttributes } from '@tiptap/core'

const KNOWN_MACROS = ['date', 'time', 'clipboard']

/**
 * Atomic inline System Macro pill (`{{@date}}`, `{{@time}}`, `{{@clipboard}}`)
 * serializing to `<span data-sc-macro="date" data-sc-format="...">{{@date}}</span>`.
 */
export const SystemMacroChip = Node.create({
  name: 'systemMacroChip',
  group: 'inline',
  inline: true,
  atom: true,
  selectable: true,

  addAttributes() {
    return {
      macro: {
        default: 'date',
        parseHTML: (el) => {
          const value = el.getAttribute('data-sc-macro') || 'date'
          return KNOWN_MACROS.includes(value) ? value : 'date'
        },
        renderHTML: (attrs) => ({ 'data-sc-macro': attrs.macro }),
      },
      format: {
        default: null,
        parseHTML: (el) => el.getAttribute('data-sc-format'),
        renderHTML: (attrs) => (attrs.format ? { 'data-sc-format': attrs.format } : {}),
      },
    }
  },

  parseHTML() {
    return [{ tag: 'span[data-sc-macro]' }]
  },

  renderHTML({ node, HTMLAttributes }) {
    const label = node.attrs.format
      ? `{{@${node.attrs.macro}:${node.attrs.format}}}`
      : `{{@${node.attrs.macro}}}`
    return [
      'span',
      mergeAttributes(HTMLAttributes, { class: 'sc-chip sc-chip-macro' }),
      label,
    ]
  },

  renderText({ node }) {
    return node.attrs.format
      ? `{{@${node.attrs.macro}:${node.attrs.format}}}`
      : `{{@${node.attrs.macro}}}`
  },

  addCommands() {
    return {
      insertMacroChip:
        ({ macro, format } = {}) =>
        ({ editor, chain }) => {
          const node = editor.schema.nodes.systemMacroChip.create({
            macro: KNOWN_MACROS.includes(macro) ? macro : 'date',
            format: format ?? null,
          })
          return chain().insertContent(node).run()
        },
    }
  },
})
