# EmoticonBinder

A Windows utility for picking text-based emoticons via a global hotkey or the
system tray, with a separate management UI for curating them.

## Layout

- `src/EmoticonBinder.Core` — domain model (`Emoticon`), JSON-backed
  repository, and tag/text search/ordering logic. No UI or Windows
  dependencies.
- `src/EmoticonBinder.App` — the WPF app: tray icon, global hotkey
  registration, the picker popup, the manager window, settings (hotkey/data
  directory/autostart), and the Win32 interop for pasting/typing into the
  previously focused window.
- `tests/EmoticonBinder.Core.Tests` — xUnit tests for `EmoticonBinder.Core`.
- `data/emoticons/emoticons.json` — the emoticon set (seeded with a handful
  of examples, meant to be replaced with your real collection via the
  Manager UI). Loaded into memory in full on startup, written back on every
  add/update/delete.
- `%AppData%/EmoticonBinder/settings.json` — machine-local settings: hotkey,
  data directory, launch-on-startup. Created on first run with the resolved
  default data directory (`<repo>/data/emoticons` in development, or
  `%AppData%/EmoticonBinder` for a standalone build outside the repo;
  overridable via the `EMOTICONBINDER_DATA_DIR` environment variable before
  first run). Edit via the tray icon's "Settings..." menu item.

## Running

```
dotnet run --project src/EmoticonBinder.App          # tray + hotkey mode
dotnet run --project src/EmoticonBinder.App -- --manage   # manager window only
```

Default global hotkey is **Ctrl+Alt+E**, configurable from the tray icon's
"Settings..." window. The tray icon also has "Show Picker" and "Manage
Emoticons..." menu items.

To publish a self-contained single-file build:

```
dotnet publish src/EmoticonBinder.App/EmoticonBinder.App.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

WPF apps can't fully single-file their native dependencies, so a handful of
native DLLs (`wpfgfx_cor3.dll`, `PresentationNative_cor3.dll`, etc.) land
alongside `EmoticonBinder.App.exe` in the output folder — ship the whole
folder, not just the exe.

## Packaging an installer

```
pwsh packaging\build-installer.ps1
```

Publishes a self-contained build and feeds it to Inno Setup (`ISCC.exe` —
install from <https://jrsoftware.org/isinfo.php>, it's not part of the .NET
SDK), producing `packaging\output\EmoticonBinder-Setup-<version>.exe`. The
version comes from `<Version>` in `EmoticonBinder.App.csproj` — bump that to
release a new version, nothing else to keep in sync.

The installer runs per-user (no admin/UAC prompt) into
`%LocalAppData%\Programs\EmoticonBinder`, adds Start Menu shortcuts for
normal mode and `--manage` mode, offers an optional desktop shortcut, and on
uninstall removes the `HKCU...\Run` autostart entry along with the installed
files (your emoticon data and `settings.json` in `%AppData%\EmoticonBinder`
are left alone, in case you reinstall). See `packaging/EmoticonBinder.iss`
for the full script.

A brand-new install also seeds `%AppData%\EmoticonBinder\emoticons.json`
from this repo's `data/emoticons/emoticons.json`, via Inno Setup's
`onlyifdoesntexist` file flag — so a first run isn't a blank picker, but an
upgrade or reinstall over an existing install never touches (let alone
overwrites) emoticon data that's already there. Verified with an actual
install → modify-the-data → reinstall cycle, not just read from the docs.

It's unsigned, so anyone who isn't you will hit a Windows SmartScreen
"unknown publisher" warning on first run (click "More info" → "Run
anyway") — see `PROMPT.md` for the code-signing tradeoffs if that becomes
worth fixing.

## Status

Core interaction from the original spec is implemented, with some deliberate
deviations picked up from live feedback along the way:

- Text search-as-you-type filters the emoticon list; Up/Down navigate it
  (always — there's no separate "mode" to enter first). Tags are mouse-only:
  click a tag chip to toggle it as the active filter (single-select — click
  again to clear), shown in a scrollable single-column list on the left. An
  active tag filter and search text combine (AND).
- Enter pastes the selected emoticon into the previously focused window
  (via `SetForegroundWindow` + simulated Ctrl+V); Shift+Enter types it as a
  simulated keystroke macro instead. Both temporarily set the clipboard and
  restore whatever it held beforehand once the paste/type completes.
  Ctrl+C and double-clicking an emoticon both copy to the clipboard and
  (for double-click) close the picker; Escape closes it at any point.
- The picker opens centered on whichever monitor currently has the cursor
  (`PickerWindow.ShowCentered()`), converting physical pixel coordinates
  through that monitor's own DPI (`NativeMethods.GetDpiScaleForPoint`/
  `GetWorkAreaForPoint`) so it's correct on mixed-DPI multi-monitor setups.
- Favorites are pinned to the top of the picker when no search/tag filter
  is narrowing results (`EmoticonSearch.OrderForPicker`).
- Settings (hotkey, data directory, launch-on-startup) are editable from a
  Settings window with modifier/key dropdowns and a folder picker, persisted
  to `%AppData%/EmoticonBinder/settings.json`, and applied live except for
  the data directory (which needs a restart — the Settings window says so).
- Launch-on-startup is implemented via the `HKCU...\Run` registry key
  (`AutostartManager`), synced to the setting on every startup.
- Registering the global hotkey is wrapped in a try/catch for
  `NHotkey.HotkeyAlreadyRegisteredException` — if the configured combo is
  already claimed by another app, EmoticonBinder shows a message and keeps
  running (without a hotkey at startup, or reverting to the previous
  working hotkey if the conflict happens while saving Settings) instead of
  crashing.
- A named `Mutex` in `App.OnStartup` enforces a single running instance
  (across all launch modes, including `--manage`) — a second launch shows a
  message and exits immediately, before it ever opens its own
  `JsonEmoticonRepository` over the same data file.
- The manager window supports add (with a confirmation prompt before
  delete), Move Up/Down buttons for reordering (swaps `SortOrder` with the
  neighbor and persists both), a paste-a-list bulk import dialog ("Paste
  Import...", one emoticon per line, added untagged with sequential
  `SortOrder`), a Save button that force-commits any in-progress cell edit
  and re-persists every row, and per-cell auto-save on row-edit-end.
- **Export**/**Import File** round-trip the full emoticon set — Text, Tags,
  favorite status, sort order — as JSON (the same shape as
  `data/emoticons/emoticons.json`, so an export is also a valid seed file).
  Import merges rather than replaces: it matches candidates against your
  current library by exact `Text`, skips anything already present, and adds
  the rest with a fresh `Id` and `SortOrder` appended after what's already
  there — so re-importing the same file, or one that overlaps your current
  set, is a safe no-op rather than a pile of duplicates.

Known gaps: the Settings window's data-directory change needs a manual
restart (documented in-app, not automated); the App project (WPF UI/interop
code) has no automated test coverage — only `EmoticonBinder.Core` does; the
installer is unsigned, so a SmartScreen warning greets anyone who isn't you.

## Testing

```
dotnet test
```
