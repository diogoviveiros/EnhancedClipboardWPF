import { Node, mergeAttributes } from '@tiptap/core'

/**
 * Atomic inline Variable Chip: renders as a Fluent pill `{{$Name}}` and
 * serializes to `<span data-sc-var="Name" ...>{{$Name}}</span>`.
 * `atom: true` guarantees the chip can never be partially edited or broken
 * by a single backspace inside its label (variable-chip-authoring spec).
 */
export const VariableChip = Node.create({
  name: 'variableChip',
  group: 'inline',
  inline: true,
  atom: true,
  selectable: true,

  addAttributes() {
    return {
      name: {
        default: 'Variable',
        parseHTML: (el) => el.getAttribute('data-sc-var') || 'Variable',
        renderHTML: (attrs) => ({ 'data-sc-var': attrs.name }),
      },
      defaultValue: {
        default: null,
        parseHTML: (el) => el.getAttribute('data-sc-default'),
        renderHTML: (attrs) =>
          attrs.defaultValue ? { 'data-sc-default': attrs.defaultValue } : {},
      },
      fieldType: {
        default: 'single',
        parseHTML: (el) => el.getAttribute('data-sc-type') || 'single',
        renderHTML: (attrs) => ({ 'data-sc-type': attrs.fieldType }),
      },
      choices: {
        default: [],
        parseHTML: (el) =>
          (el.getAttribute('data-sc-choices') || '').split('|').filter(Boolean),
        renderHTML: (attrs) =>
          attrs.choices && attrs.choices.length > 0
            ? { 'data-sc-choices': attrs.choices.join('|') }
            : {},
      },
      required: {
        default: false,
        parseHTML: (el) => el.hasAttribute('data-sc-required'),
        renderHTML: (attrs) => (attrs.required ? { 'data-sc-required': 'true' } : {}),
      },
    }
  },

  parseHTML() {
    return [{ tag: 'span[data-sc-var]' }]
  },

  renderHTML({ node, HTMLAttributes }) {
    return [
      'span',
      mergeAttributes(HTMLAttributes, { class: 'sc-chip sc-chip-variable' }),
      `{{$${node.attrs.name}}}`,
    ]
  },

  // Plain-text extraction (Copy to Clipboard, previews) keeps the raw token.
  renderText({ node }) {
    return `{{$${node.attrs.name}}}`
  },

  addCommands() {
    return {
      /**
       * Inserts a chip at the cursor, or converts the current text selection
       * into a chip named after the selected text (Ctrl+Shift+X behavior).
       */
      insertVariableChip:
        (attrs = {}) =>
        ({ editor, chain }) => {
          const selectionText = editor.state.selection.empty
            ? ''
            : editor.state.doc.textBetween(
                editor.state.selection.from,
                editor.state.selection.to,
              )
          const name = (attrs.name || selectionText || 'Variable').trim() || 'Variable'
          const node = editor.schema.nodes.variableChip.create({
            name,
            defaultValue: attrs.defaultValue ?? null,
            fieldType: attrs.fieldType ?? 'single',
            choices: attrs.choices ?? [],
            required: attrs.required ?? false,
          })
          return chain().insertContent(node).run()
        },

      /**
       * Applies updated metadata to every chip sharing `name` (linked
       * occurrences stay in sync when the flyout edits one of them).
       * `newName` optionally renames the variable across all occurrences.
       */
      updateVariableChips:
        ({ name, newName, ...attrs }) =>
        ({ state, tr, dispatch }) => {
          if (!dispatch) return true
          let changed = false
          state.doc.descendants((node, pos) => {
            if (node.type.name === 'variableChip' && node.attrs.name === name) {
              tr.setNodeMarkup(pos, undefined, { ...node.attrs, ...attrs, name: newName ?? name })
              changed = true
            }
          })
          if (changed) dispatch(tr)
          return changed
        },
    }
  },
})
