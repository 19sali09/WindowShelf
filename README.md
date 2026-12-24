# WindowShelf

**Keep a chat, dashboard, or live preview beside your work, even when you maximize another window.**

WindowShelf reserves a strip along either edge of a Windows display. You can put several apps in that space and switch between them from one slim toolbar. The rest of your desktop stays available for your main task.

[Download for Windows x64](https://github.com/19sali09/WindowShelf/releases/latest) · [Quick start](#quick-start) · [Keyboard shortcuts](#keyboard-shortcuts) · [Build from source](#build-and-test) · [MIT license](LICENSE)

| Home | Settings |
| --- | --- |
| ![WindowShelf Home with the window picker and website field](docs/home.png) | ![Settings with a display selector, left and right edge previews, and panel sizes](docs/settings.png) |

## Quick start

1. Open [Releases](https://github.com/19sali09/WindowShelf/releases/latest) and download the file ending in **win-x64.zip**. The source archives are for building the app yourself.
2. Extract the entire folder somewhere you want to keep it. Run **WindowShelf.exe** with the DLLs beside it.
3. Open **Settings**. Pick a display, choose the left or right edge, then select **Apply**. Start with **9:16** for a portrait dashboard or choose **Custom width** for an exact pixel width.
4. Click **Add window** and pick a resizable app. You can also drag a window into the shelf by its title bar.
5. Maximize your editor or browser. It should fill the remaining desktop while the shelf stays visible.

**Requirements** — Windows 10 version 1703 or later on x64, .NET Framework 4.8 and the [Microsoft WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The Windows build is unsigned.

## Three ways to use it

| What you want | How to set it up |
| --- | --- |
| Keep a single Claude or ChatGPT tab beside your editor | Pull the tab out into a separate browser window. With that window active, press **Ctrl + Alt + D**. You keep your browser sign-in and the rest of your tabs stay where they are. |
| Test a portrait dashboard | Start your dev server, enter `localhost:3000` or your own address on Home, then choose **Open**. Use **Browse HTML files** for a static page. |
| Switch between chat, notes and a preview | Add each window separately. Click a tab in the top row or use **Ctrl + Alt + Left / Right**. Inactive app windows minimize until you select them again. |

The shelf has one embedded web view. For multiple websites at once, add separate browser windows. The 32-pixel toolbar scales with Windows, and each docked app keeps its own title bar.

## Get your space back

- **Release** returns the selected window to its previous position.
- **Pause** temporarily gives the full desktop back. Double-click the tray icon to resume.
- **Close** exits WindowShelf and restores the docked windows.

## Keyboard shortcuts

| Action | Shortcut |
| --- | --- |
| Dock the active window | Ctrl + Alt + D |
| Previous or next tab | Ctrl + Alt + Left or Right |
| Pause or resume | Ctrl + Alt + Space |
| Settings | Ctrl + Alt + comma |

## How it works

WindowShelf uses the Windows appbar API to reserve desktop space. It moves ordinary top-level windows into that space and minimizes inactive tabs. It does not create a virtual display. Full-screen apps, elevated windows and apps with large minimum sizes may not fit. The toolbar belongs to WindowShelf. Docked apps retain their own title bars.

Session restore matches open windows using a hash of the process name and title. It skips ambiguous matches and cannot reopen a closed browser tab. The embedded browser has its own profile. The app stores its settings and browser data under `%LOCALAPPDATA%\WindowShelf`. With restore enabled, the last entered URL can be stored in plain text. Avoid entering secret-bearing URLs. Turn off launch at sign-in before moving or deleting the app.

## Troubleshooting

<details>
<summary>Why is my app missing from Add window?</summary>

Open the main window of the app and make sure it can be resized. Fixed-size dialogs and tool windows are filtered out. Windows may also prevent WindowShelf from moving an app running as administrator.
</details>

<details>
<summary>Why is a window wider than the shelf?</summary>

Some apps enforce a minimum width. Open Settings and choose a wider ratio or Custom width. The shelf accepts widths from 350 physical pixels up to 70% of the display width.
</details>

<details>
<summary>Why did a saved tab disappear after a restart?</summary>

Open the app or browser window with its previous title, then right-click the tray icon and choose **Reconnect saved windows**. WindowShelf skips duplicate matches. Add a renamed window manually.
</details>

<details>
<summary>How do I remove WindowShelf?</summary>

Turn off **Launch at sign-in** in Settings, apply the change and exit WindowShelf. You can then remove the extracted folder. Local settings and the embedded browser profile remain under `%LOCALAPPDATA%\WindowShelf` until you remove them separately.
</details>

## Build and test

Use Windows x64, a .NET SDK (tested with 9), and the .NET Framework 4.8 Developer Pack. The WebView2 SDK version is locked in source control.

```powershell
dotnet restore src --locked-mode
dotnet build src -c Release --no-restore
.\tests\Smoke.ps1
.\Package.ps1
```

The smoke test opens a temporary WebView2 window and checks the picker, settings and toolbar height. It uses a separate temporary profile and leaves the desktop work area alone. Packaging writes a portable ZIP under `artifacts`.

[Release notes](CHANGELOG.md) · [Report a bug](https://github.com/19sali09/WindowShelf/issues/new) · [Contribution guide](CONTRIBUTING.md)

## Contributing

The WinForms host is split into partial classes under `src`. Start with `WindowShelf.cs` for appbar placement, `WindowManager.cs` for window ownership and polling, and `Interface.cs` for the embedded UI bridge. `Dock.html` contains the interface. Only this bundled page receives the command bridge.

Include reproduction steps and display scaling for layout bugs. Before submitting changes, run the smoke test and check moving, pausing and releasing a disposable window. Keep personal settings and profiles out of commits.

## License

WindowShelf source and icon are available under the [MIT license](LICENSE). Microsoft WebView2 is a separate dependency. Its license and notices accompany the Windows package.
