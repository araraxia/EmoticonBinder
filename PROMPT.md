# EmoticonBinder — Next Steps

Use this as the starting prompt for the next work session. See `README.md`
"Status" for the current feature set and "Packaging an installer" for how
to build a release.

## Implemented this session

Packaging is done and verified end-to-end (not just built — actually
installed and uninstalled on this machine):

- `<Version>1.0.0</Version>` and `<ApplicationIcon>` added to
  `EmoticonBinder.App.csproj`.
- `packaging/EmoticonBinder.iss` — Inno Setup script: per-user install to
  `%LocalAppData%\Programs\EmoticonBinder` (no admin needed), Start Menu
  shortcuts for both normal and `--manage` mode, optional desktop shortcut,
  "launch now" checkbox, and — on uninstall — removes the `HKCU...\Run`
  autostart entry (matching `AutostartManager`'s exact key/value) as well
  as the installed files. Settings/data in `%AppData%\EmoticonBinder` are
  deliberately left behind on uninstall.
- `packaging/build-installer.ps1` — one command: reads the version from the
  csproj, runs `dotnet publish` (self-contained, single-file, win-x64), then
  invokes `ISCC.exe` to produce
  `packaging/output/EmoticonBinder-Setup-<version>.exe`.
- Verified via a real silent install/uninstall cycle: files land in the
  right place, both Start Menu shortcuts get created, the installed exe
  runs correctly, the single-instance `Mutex` guard correctly blocks a
  second launch (confirmed by launching the installed exe while a second
  copy was already running — it showed the "already running" dialog
  instead of creating a duplicate tray icon), and uninstall cleans up
  files, shortcuts, and the autostart registry value while leaving
  `%AppData%\EmoticonBinder` (real user settings/data) untouched.
- **Fresh installs now seed `emoticons.json`** from `data/emoticons/emoticons.json`
  (the repo's curated 192-entry set) via Inno Setup's `onlyifdoesntexist`
  file flag on a `[Files]` entry targeting `{userappdata}\EmoticonBinder`.
  Verified with a real install → overwrite-the-data-with-`[]` → reinstall
  cycle: the seed lands on a genuinely fresh install, and a reinstall over
  existing (modified) data leaves it completely untouched.

- **Export/Import File** added to the Manager (`ExportButton_Click`/
  `ImportFileButton_Click` in `ManagerWindow.xaml.cs`): full-fidelity JSON
  round-trip (Text, Tags, favorite, sort order — same shape as
  `data/emoticons/emoticons.json`). Import merges by exact `Text` match
  rather than replacing, so it's safe to re-import an overlapping file.
  Distinct from the pre-existing "Paste Import..." button, which stays
  plain-text/no-tags for quick pasted lists. Verified via build + Core
  tests + a Manager smoke-launch (no error dialog); the actual file-picker
  round-trip wasn't click-tested by hand.

## Backlog

- **Code signing / SmartScreen** — still unsigned, so anyone who isn't you
  will hit a SmartScreen warning on first run. Tradeoffs (do-nothing /
  standard cert ~$100–300/yr / EV cert ~$300–500/yr) are in the "Packaging
  an installer" section of README and were deliberately left undecided —
  revisit if this gets shared beyond a handful of people who already trust
  the source.
- **The installer's icon quality** — `Resources/tray.ico` is a single
  16×16 frame. It's embedded as the exe's `<ApplicationIcon>` now too, so
  it'll look soft wherever Windows wants a larger size (Start Menu tile,
  Explorer, the installer wizard itself). A proper multi-resolution
  `.ico` (16/32/48/256) would fix this across the board — tray icon,
  taskbar, and installer.
- **Settings window's data-directory change still needs a manual restart**
  — carried over, still not blocking.
- **No automated test coverage on the App project** — carried over, same
  reasoning as before (WPF UI/interop code, not easily unit-testable
  without a bigger investment).

## Open questions for next session

- None outstanding — package format, audience, install location, and
  versioning were all decided and implemented.
