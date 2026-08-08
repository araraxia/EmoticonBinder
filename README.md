# EmoticonBinder

A Windows utility for picking text-based emoticons via a global hotkey or the
system tray, with a separate management UI for curating them.

## Layout

- `src/EmoticonBinder.Core` — domain model (`Emoticon`), JSON-backed
  repository, and tag/text search logic. No UI or Windows dependencies.
- `src/EmoticonBinder.App` — the WPF app: tray icon, global hotkey
  registration, the picker popup, and the manager window.
- `tests/EmoticonBinder.Core.Tests` — xUnit tests for `EmoticonBinder.Core`.
- `data/emoticons/emoticons.json` — the emoticon set (seeded with a handful
  of examples). Loaded into memory in full on startup, written back on every
  add/update/delete. Override the location with the `EMOTICONBINDER_DATA_DIR`
  environment variable; otherwise it resolves to `<repo>/data/emoticons` in
  development or `%AppData%/EmoticonBinder` for a standalone build.

## Running

```
dotnet run --project src/EmoticonBinder.App          # tray + hotkey mode
dotnet run --project src/EmoticonBinder.App -- --manage   # manager window only
```

Default global hotkey is **Ctrl+Alt+E** (registered in `App.xaml.cs`). The
tray icon also has "Show Picker" and "Manage Emoticons..." menu items.

## Status

Scaffolding is in place and builds/tests pass, but the picker's keyboard
interaction only covers part of the intended spec so far:

- Done: text search-as-you-type, Escape to close, Enter/Ctrl+C copy the
  selected emoticon to the clipboard.
- Not yet implemented: Tab/Shift+Tab to cycle tag filters, Space to toggle a
  tag, arrow-key navigation through results, Enter pasting into the
  previously focused app, Shift+Enter typing it as a macro, and restoring
  focus to the prior window. These need Win32 focus-tracking and
  `SendInput`-based keystroke injection, which isn't wired up yet.
- The manager window supports add/delete and commits cell edits (text, tags,
  favorite, sort order) back to the repository on row-edit-end, but has no
  drag-to-reorder for sort order yet.

## Testing

```
dotnet test
```
