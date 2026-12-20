# Design

## Context

See `proposal.md` for motivation. SmartClipboard runs elevated ([ADR-0001](../../../docs/adr/0001-unpackaged-elevated-winui3-with-shared-core.md)) so `SendInput` works across both normal and Administrator processes, and stores captured HTML sanitized with inline base64 images ([ADR-0003](../../../docs/adr/0003-sqlite-storage-with-inline-base64-images.md)).

## Goals / Non-Goals

**Goals:**
- Make Quick-Capture and Auto-Paste deterministic by replacing fixed sleeps with modifier-release checks and `GetClipboardSequenceNumber()` polling.
- Build a byte-accurate UTF-8 `CF_HTML` formatter/extractor in `SmartClipboard.Core` (fixing the legacy WPF crash on plain text and fragile `<html`/`<HTML` substring slicing).
- Restore common clipboard formats reliably without stalling on private OLE objects or exploding memory on huge images.

**Non-Goals:**
- Supporting Windows Clipboard History (`Win + V`) API suppression heuristics beyond standard `ClipboardContentOptions` (`IsAllowedInHistory = false`, `IsRoamable = false`) when writing transient template paste payloads.
- Capturing non-text/non-HTML standalone file drops (cut in ADR-0006).

## Decisions

### 1. Modifier-Release Wait & `SendInput` Discipline (`Win32InputService`)
- **Choice:** Before dispatching synthetic `Ctrl + C` (Quick-Capture) or `Ctrl + V` (Auto-Paste), poll `GetAsyncKeyState` for `VK_LWIN`, `VK_RWIN`, `VK_MENU`, `VK_CONTROL`, and `VK_SHIFT` up to ~300 ms (or explicitly send `KEYEVENTF_KEYUP` only for physically released/stuck virtual modifiers if needed) before injecting clean `Ctrl Down` → `C/V Down` → `C/V Up` → `Ctrl Up` using virtual keys + scan codes.
- **Rationale:** Prevents the classic Windows automation bug where pressing `Win + Alt + C` or `Enter` quickly causes target apps to receive `Win + Alt + Ctrl + C` or `Shift + Ctrl + V`.

### 2. Sequence-Number Quick-Capture Pipeline (`QuickCaptureService`)
- **Choice:**
  1. Snapshot prior clipboard via `ClipboardSnapshotService` (if Clipboard Preservation enabled).
  2. Record `seqBefore = GetClipboardSequenceNumber()`.
  3. Wait for hotkey modifiers to release, dispatch `SendInput(Ctrl + C)`.
  4. Poll `GetClipboardSequenceNumber()` every 15 ms up to 400 ms.
  5. If `seqAfter != seqBefore`: read clipboard (`HTML Format` + `UnicodeText`), set `capturedFromSelection = true`. Else: inspect existing clipboard (`HTML Format` or `UnicodeText`); if non-empty, set `capturedFromSelection = false` (`"Saved from clipboard"`). If empty, show `"Nothing to capture"` toast and exit.
  6. If HTML present: strip `CF_HTML` header (`CfHtmlFormatter.ExtractFragment`), run `InlineImageInliner` (converting Outlook/Word `file:///.../Temp/` images to base64 `data:` URIs), run `HtmlSanitizationService`, and save as `PasteMode.RichHtml`. Otherwise save as `PasteMode.PlainText`.
  7. Generate title from first non-empty line truncated cleanly to ~40 chars.
  8. If `capturedFromSelection` and Clipboard Preservation is enabled, restore the snapshot.
  9. Show `FloatingToastService` toast with **Edit** (opens `TemplateEditorWindow` for the saved ID) and **Undo** (calls `SoftDeleteAsync`).

### 3. UTF-8 Byte-Accurate `CfHtmlFormatter` (`SmartClipboard.Core`)
- **Choice:** Implement `CfHtmlFormatter.WrapFragment(string htmlFragment)` calculating exact UTF-8 byte offsets for `StartHTML`, `EndHTML`, `StartFragment`, `EndFragment` (matching Windows `CF_HTML` Version 0.9 spec), plus `ExtractFragment(string cfHtml)` reading `<!--StartFragment-->`..`<!--EndFragment-->` (with fallback to `<body>` or full string).
- **WinRT Clipboard Write:** Use `Windows.ApplicationModel.DataTransfer.DataPackage` with `ClipboardContentOptions { IsAllowedInHistory = false, IsRoamable = false }` so transient pasted templates and restored snapshots do not spam Windows `Win + V` Clipboard History.

### 4. Clipboard Snapshot & Delayed Restoration (`ClipboardSnapshotService`)
- **Choice:** On STA/UI thread, read up to five common formats via Win32 `OpenClipboard` (with short retry loop on `CLIPBRD_E_CANT_OPEN` when another app holds the clipboard): `CF_UNICODETEXT`, `HTML Format`, `Rich Text Format`, `CF_DIB` / `PNG` (or WinRT `RandomAccessStreamReference` bitmap), and `CF_HDROP` (file path strings). Track cumulative byte size; abort snapshot and return `null` if total exceeds `10 * 1024 * 1024` bytes.
- **Cancellation on Rapid Multi-Paste:** Track a `CancellationTokenSource` per pending restore timer so if the user rapidly pastes a second template (e.g., while Picker is pinned) within the 450 ms window, the first pending restore is cancelled and the original pre-session snapshot is preserved until 450 ms after the *final* paste!

## Risks / Trade-offs

- **Target app holds clipboard lock briefly (`OpenClipboard` fails)** → Retry up to 5 times with 20 ms backoff before reporting failure gracefully.
- **Rapid multi-pasting while Picker is pinned could accidentally restore mid-sequence** → Keeping one active original snapshot per pinned paste burst and resetting the 450 ms timer avoids clobbering subsequent pastes.
- **Some target apps require a short focus settle delay after `SetForegroundWindow`** → Poll `GetForegroundWindow() == targetHwnd` for up to 100 ms (10 ms ticks) before firing `SendInput(Ctrl + V)`.
