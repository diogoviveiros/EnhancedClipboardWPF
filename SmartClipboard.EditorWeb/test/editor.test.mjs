import { describe, it, expect, beforeEach, afterEach } from 'vitest'
import { deleteSelection } from '@tiptap/pm/commands'
import { createEditorApp } from '../src/main.js'

function setup() {
  const element = document.createElement('div')
  document.body.appendChild(element)
  const posts = []
  const app = createEditorApp({
    element,
    post: (message) => posts.push(JSON.parse(message)),
  })
  return { ...app, posts, element }
}

function posted(posts, type) {
  return posts.filter((p) => p.type === type)
}

function lastPosted(posts, type) {
  const all = posted(posts, type)
  return all[all.length - 1]
}

let app

beforeEach(() => {
  document.body.innerHTML = ''
})

afterEach(() => {
  app?.editor?.destroy()
})

describe('boot and bridge', () => {
  it('posts ready on create and answers requestSnapshot with contentChanged', async () => {
    app = setup()
    await new Promise((resolve) => setTimeout(resolve, 20)) // TipTap v3 emits create async
    expect(posted(app.posts, 'ready').length).toBe(1)

    app.handleHostMessage({ type: 'loadDocument', html: '<p>Snapshot me</p>' })
    app.handleHostMessage({ type: 'requestSnapshot' })

    const snapshot = lastPosted(app.posts, 'contentChanged')
    expect(snapshot).toBeTruthy()
    expect(snapshot.html).toContain('Snapshot me')
    expect(snapshot.text).toContain('Snapshot me')
  })

  it('setTheme switches the canvas theme token', () => {
    app = setup()
    app.handleHostMessage({ type: 'setTheme', theme: 'light-preview' })
    expect(document.documentElement.dataset.theme).toBe('light-preview')
  })

  it('execCommand bold toggles the bold mark', () => {
    app = setup()
    app.handleHostMessage({ type: 'loadDocument', html: '<p>hello</p>' })
    const { editor } = app
    editor.commands.setTextSelection({ from: 2, to: 6 })
    app.handleHostMessage({ type: 'execCommand', command: 'bold' })
    expect(editor.isActive('bold')).toBe(true)
  })
})

describe('real point sizes', () => {
  it('serializes 14pt as font-size: 14pt, never a legacy index', () => {
    app = setup()
    app.editor.commands.setContent('<p>size me</p>')
    app.editor.commands.setTextSelection({ from: 2, to: 9 })
    app.handleHostMessage({ type: 'execCommand', command: 'setFontSize', value: '14' })
    const html = app.editor.getHTML()
    expect(html).toContain('font-size: 14pt')
    expect(html).not.toMatch(/font-size:\s*[1-7](pt)?['"<]/)
  })

  it('clamps sizes to the 8pt–72pt range and normalizes legacy indices', () => {
    app = setup()
    app.editor.commands.setContent('<p>abc</p>')
    app.editor.commands.setTextSelection({ from: 2, to: 4 })
    app.handleHostMessage({ type: 'execCommand', command: 'setFontSize', value: '120' })
    expect(app.editor.getHTML()).toContain('font-size: 72pt')

    app.handleHostMessage({ type: 'execCommand', command: 'setFontSize', value: '2' })
    expect(app.editor.getHTML()).toContain('font-size: 10pt')
  })
})

describe('variable chips', () => {
  it('wraps a text selection into an atomic chip named after the selection', () => {
    app = setup()
    app.editor.commands.setContent('<p>SR Number</p>')
    app.editor.commands.setTextSelection({ from: 1, to: 10 })
    app.handleHostMessage({ type: 'execCommand', command: 'insertVariableChip', value: {} })

    const html = app.editor.getHTML()
    expect(html).toContain('data-sc-var="SR Number"')
    expect(html).toContain('{{$SR Number}}')
  })

  it('chips are atomic: never partially editable, deleted whole in one action', () => {
    app = setup()
    app.editor.commands.setContent('<p><span data-sc-var="Name">{{$Name}}</span>text</p>')
    const { editor } = app
    const chip = editor.state.doc.firstChild.child(0)
    expect(chip.type.name).toBe('variableChip')
    expect(chip.isAtom).toBe(true)

    // Deleting the chip as a node removes it whole — the label can never be
    // partially broken from inside (spec: atomic inline Variable Chip).
    editor.commands.setNodeSelection(1)
    deleteSelection(editor.state, editor.view.dispatch)
    expect(editor.getHTML()).not.toContain('data-sc-var')
    expect(editor.getHTML()).toContain('text')
  })

  it('round-trips chip metadata through HTML serialization', () => {
    app = setup()
    const source =
      '<p><span data-sc-var="Timezone" data-sc-type="dropdown" data-sc-choices="EST|CST|PST" data-sc-default="EST" data-sc-required="true">{{$Timezone}}</span></p>'
    app.handleHostMessage({ type: 'loadDocument', html: source })
    const html = app.editor.getHTML()
    expect(html).toContain('data-sc-var="Timezone"')
    expect(html).toContain('data-sc-type="dropdown"')
    expect(html).toContain('data-sc-choices="EST|CST|PST"')
    expect(html).toContain('data-sc-default="EST"')
    expect(html).toContain('data-sc-required="true"')
  })

  it('updateVariableChip propagates metadata to every linked occurrence', () => {
    app = setup()
    app.editor.commands.setContent(
      '<p><span data-sc-var="Timezone">{{$Timezone}}</span> and <span data-sc-var="Timezone">{{$Timezone}}</span></p>',
    )
    app.handleHostMessage({
      type: 'execCommand',
      command: 'updateVariableChip',
      value: { name: 'Timezone', fieldType: 'dropdown', choices: ['EST', 'CST', 'PST'], defaultValue: 'EST' },
    })
    const html = app.editor.getHTML()
    const occurrences = html.match(/data-sc-type="dropdown"/g) ?? []
    expect(occurrences.length).toBe(2)
    expect(html.match(/data-sc-choices="EST\|CST\|PST"/g) ?? []).toHaveLength(2)
  })

  it('updateVariableChip renames every linked occurrence', () => {
    app = setup()
    app.editor.commands.setContent(
      '<p><span data-sc-var="Tz">{{$Tz}}</span> and <span data-sc-var="Tz">{{$Tz}}</span></p>',
    )
    app.handleHostMessage({
      type: 'execCommand',
      command: 'updateVariableChip',
      value: { name: 'Tz', newName: 'Timezone' },
    })
    const html = app.editor.getHTML()
    expect(html).not.toContain('data-sc-var="Tz"')
    expect(html.match(/data-sc-var="Timezone"/g) ?? []).toHaveLength(2)
    expect(html).toContain('{{$Timezone}}')
  })

  it('plain text extraction keeps raw {{$Name}} tokens', () => {
    app = setup()
    app.editor.commands.setContent(
      '<p>Hi <span data-sc-var="Name">{{$Name}}</span>!</p>',
    )
    expect(app.editor.getText()).toBe('Hi {{$Name}}!')
  })
})

describe('system macro chips', () => {
  it('inserts and round-trips {{@date}} macros', () => {
    app = setup()
    app.editor.commands.setContent('<p>On </p>')
    app.handleHostMessage({
      type: 'execCommand',
      command: 'insertMacroChip',
      value: { macro: 'date' },
    })
    const html = app.editor.getHTML()
    expect(html).toContain('data-sc-macro="date"')
    expect(html).toContain('{{@date}}')
    expect(app.editor.getText()).toContain('{{@date}}')
  })
})

describe('rich HTML fidelity', () => {
  it('round-trips tables, links, lists, inline styles, and base64 images', () => {
    app = setup()
    const source = [
      '<table><tbody><tr><th>H</th></tr><tr><td>C</td></tr></tbody></table>',
      '<p><a href="https://example.com">link</a></p>',
      '<ul><li>item</li></ul>',
      '<p><span style="color: #ff0000">red</span></p>',
      '<p><img src="data:image/png;base64,iVBORw0KGgo=" alt="sig"></p>',
    ].join('')
    app.handleHostMessage({ type: 'loadDocument', html: source })
    const html = app.editor.getHTML()
    expect(html).toContain('<table')
    expect(html).toContain('href="https://example.com"')
    expect(html).toContain('<li>')
    expect(html).toMatch(/color:\s*(#ff0000|rgb\(255, 0, 0\))/)
    expect(html).toContain('data:image/png;base64,iVBORw0KGgo=')
  })
})

describe('selection state sync', () => {
  it('posts selectionStateChanged with active marks and font info', () => {
    app = setup()
    app.handleHostMessage({
      type: 'loadDocument',
      html: '<p><strong>bold text</strong></p>',
    })
    app.editor.commands.setTextSelection({ from: 2, to: 5 })
    const state = lastPosted(app.posts, 'selectionStateChanged')
    expect(state).toBeTruthy()
    expect(state.bold).toBe(true)
    expect(state.italic).toBe(false)
    expect(state.blockType).toBe('paragraph')
  })
})
