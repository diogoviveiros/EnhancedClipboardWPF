import { Extension } from '@tiptap/core'

/**
 * Overflow toolbar indentation: adds a `data-sc-indent` level to paragraphs
 * and headings, rendered as `margin-left` and preserved through round-trips.
 * Inside lists the native list indentation commands are used instead.
 */
export const ScIndent = Extension.create({
  name: 'scIndent',

  addGlobalAttributes() {
    return [
      {
        types: ['paragraph', 'heading'],
        attributes: {
          scIndent: {
            default: 0,
            parseHTML: (el) => {
              const raw = parseInt(el.getAttribute('data-sc-indent') || '0', 10)
              return Number.isFinite(raw) ? Math.max(0, Math.min(8, raw)) : 0
            },
            renderHTML: (attrs) =>
              attrs.scIndent > 0
                ? {
                    'data-sc-indent': String(attrs.scIndent),
                    style: `margin-left: ${attrs.scIndent * 2}em`,
                  }
                : {},
          },
        },
      },
    ]
  },

  addCommands() {
    return {
      scIndent:
        () =>
        ({ state, commands, dispatch }) => {
          const parent = state.selection.$from.parent
          if (parent.type.name === 'listItem') {
            return commands.sinkListItem('listItem')
          }
          if (parent.type.name !== 'paragraph' && parent.type.name !== 'heading') {
            return false
          }
          return commands.updateAttributes(parent.type.name, {
            scIndent: Math.min(8, (parent.attrs.scIndent ?? 0) + 1),
          })
        },
      scOutdent:
        () =>
        ({ state, commands, dispatch }) => {
          const parent = state.selection.$from.parent
          if (parent.type.name === 'listItem') {
            return commands.liftListItem('listItem')
          }
          if (parent.type.name !== 'paragraph' && parent.type.name !== 'heading') {
            return false
          }
          const current = parent.attrs.scIndent ?? 0
          if (current === 0) return false
          return commands.updateAttributes(parent.type.name, { scIndent: current - 1 })
        },
    }
  },
})
