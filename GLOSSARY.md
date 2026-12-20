# SmartClipboard

SmartClipboard is a Windows desktop utility for storing, searching, filling, and pasting reusable rich-text and plain-text templates via keyboard-first shortcuts without losing formatting or disturbing the user's clipboard.

## Language

### Core Concepts

**SmartClipboard**:
The standalone Windows template retrieval and pasting application.
_Avoid_: Advanced Paste, EnhancedClipboard, clipboard manager

**Template**:
A saved, reusable content entry consisting of a title, optional tags, a paste mode, and a body that may contain template variables or system macros.
_Avoid_: Snippet, clipboard item, preset, entry

**Paste Mode**:
The authoring and output mode of a template, either Rich Text (preserving hyperlinks, lists, fonts, and inline images) or Plain Text (unformatted text or code).
_Avoid_: Content type, format type

**Tag**:
A user-defined label attached to templates for single-click filtering in the Template Picker and selective export into a Template Pack.
_Avoid_: Category, folder, group

**Pinned Template**:
A template anchored to the top section of the Template Picker, ordered independently above unpinned templates for fast recall.
_Avoid_: Favorite, starred template

### Variables & Macros

**Template Variable**:
A named placeholder (`{{$Name}}`) inside a template that prompts the user for input at paste time; repeated occurrences of the same name share a single input.
_Avoid_: Template input, modifier, placeholder, field, token

**System Macro**:
A built-in dynamic placeholder (`{{@date}}`, `{{@time}}`, `{{@clipboard}}`) resolved automatically at paste time without prompting the user.
_Avoid_: Dynamic variable, smart tag, auto-field

**Variable Chip**:
The atomic visual pill representing a template variable or system macro inside the rich-text editor so it cannot be partially deleted while editing.
_Avoid_: Pill, badge, delimiter

### User Surfaces & Workflows

**Template Picker**:
The keyboard-first floating flyout used to search, filter, reorder, fill variables for, and paste templates into the active application.
_Avoid_: Main window, clipboard popup, dropdown

**Fill Variables View**:
The inline substitution step inside the Template Picker where the user enters values for a template's variables before pasting.
_Avoid_: Input modal, parameter dialog, prompt window

**Template Editor**:
The dedicated window for authoring or refining a template's title, tags, paste mode, body, and variable configurations.
_Avoid_: Web editor, HTML editor, composer

**Quick-Capture**:
The global shortcut workflow that saves the currently highlighted selection—or the current clipboard contents if nothing is highlighted—as a new template without interrupting the active window.
_Avoid_: Smart copy, clip capture

**Clipboard Preservation**:
The behavior of capturing the user's existing clipboard contents before pasting or quick-capturing and restoring them afterward so the user's clipboard remains undisturbed.
_Avoid_: Non-destructive paste, clipboard backup

### Sharing & Migration

**Template Pack**:
A portable, shareable bundle of selected templates exported to or imported from a file for teammate sharing and backup.
_Avoid_: Backup file, snippet bundle, export archive
