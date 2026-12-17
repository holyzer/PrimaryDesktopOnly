# PrimaryDesktopOnly

[中文说明 (README_ZH.md)](./README_ZH.md)

A tiny (~25 KB), zero-dependency native Windows tray utility that makes **`Win + D`** show/restore the desktop on **only one monitor** (primary monitor by default), leaving all windows on secondary monitors completely untouched.

## Why?

On Windows 10/11, pressing `Win + D` minimizes windows across **every** connected monitor. If you keep reference docs, chat apps, terminals, or videos on a secondary screen while needing quick access to your primary desktop, native `Win + D` disrupts your entire workspace.

**PrimaryDesktopOnly** solves this cleanly without installing AutoHotkey, .NET Desktop Runtime, Windhawk, or paid multi-monitor suites.

## Features

- **Zero external dependencies**: Single ~25 KB native executable compiled against built-in Windows .NET Framework 4.x.
- **Three target monitor modes** (persisted across restarts):
  - **Primary Monitor Only** (default)
  - **Monitor Under Cursor**
  - **Monitor of Active Window**
- **Per-monitor independent restore state**: Pressing `Win + D` a second time restores previously minimized windows in their original Z-order and maximized/normal states.
- **No Start Menu pop-up**: Uses a `WH_KEYBOARD_LL` hook with `VK_LCONTROL` menu-masking on `Win` key release so Windows 11 Start Menu / Search never pops up accidentally.
- **Mixed-DPI & Windows 11 ready**:
  - `PerMonitorV2` DPI-aware manifest + native `MonitorFromWindow` (`HMONITOR`) detection.
  - Filters out DWM-cloaked UWP/virtual-desktop ghost windows, IME status bars, tool overlays, and system shells.
  - Handles elevated (UIPI) windows gracefully without locking the restore state.
  - Automatically resets hook key state and re-hooks after screen lock/unlock (`Win + L`).
- **Unobtrusive tray icon**: Double-click to toggle, right-click to switch mode, pause/resume interception, toggle start-with-Windows, or exit.
- **Does not interfere** with `Win + Ctrl + D`, `Win + Shift + D`, or any other `Win` shortcuts.

## Quick Start

1. Download `PrimaryDesktopOnly.exe` from the [Releases](../../releases) page.
2. Double-click to run (a dual-monitor icon appears in the system tray).
3. Press **`Win + D`** — only the primary monitor switches to desktop; press **`Win + D`** again to restore.
4. Right-click the tray icon to switch monitor mode or enable **Start with Windows**.

## Build from Source

Requires only Windows with built-in .NET Framework 4.x (`csc.exe`, pre-installed on Windows 10/11):

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

## CLI Options

```powershell
# Inspect detected eligible windows and their monitor classification
.\PrimaryDesktopOnly.exe --list

# Enable / disable auto-start shortcut in Startup folder
.\PrimaryDesktopOnly.exe --enable-autostart
.\PrimaryDesktopOnly.exe --disable-autostart
```

## Automated End-to-End Verification

On a dual-monitor Windows machine, you can run the real `SendInput` `Win + D` verification suite (creates temporary test windows, verifies minimize/restore/secondary-preserved/no-start-menu, then cleans up):

```powershell
powershell -ExecutionPolicy Bypass -File test_verify.ps1
```

## Known Limitation (Windows UIPI)

When the currently focused window is running **as Administrator** (e.g., elevated Terminal or Task Manager), Windows UIPI prevents a standard-privilege keyboard hook from intercepting keystrokes or minimizing that elevated window. If you need `Win + D` interception while an elevated window has focus, run `PrimaryDesktopOnly.exe` as Administrator (or double-click its tray icon).

## License

[MIT](./LICENSE)
