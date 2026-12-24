# WindowShelf

I wanted to try out a 9:16 dashboard before getting a separate monitor for it. I had plenty of room on my 32-inch screen, and I wanted the dashboard to stay visible even with my editor maximized.

So I made WindowShelf. It reserves a strip down one side of the screen. When you maximize a window, it fills the space that's left.

Originally that strip was just for the dashboard. Then I wanted to keep a Claude tab there too, so I added a way to dock regular windows and switch between them from a thin bar at the top.

**[Download WindowShelf for Windows x64](https://github.com/19sali09/WindowShelf/releases/latest)**

Grab the ZIP ending in `win-x64.zip`, extract the whole folder and run `WindowShelf.exe`. There's no installer.

<p>
  <img src="docs/home.png" width="42%" alt="WindowShelf home screen with Add window and a website address field">
  <img src="docs/settings.png" width="42%" alt="Choosing a monitor, screen edge and aspect ratio">
</p>

## Try it

Drag a window onto the shelf, then maximize something else. You can also click **Add** to pick from your open windows.

For a single Chrome tab, drag it out of Chrome first so it gets its own window. Press **Ctrl + Alt + D** with that window active. That way you stay signed in and your other tabs stay where they are.

For a local project, type `localhost:3000` (or whatever port you're using) into **Home**. In **Settings** you can pick a monitor, switch sides or set the width in pixels.

## Shortcuts

| Keys | Action |
| --- | --- |
| Ctrl + Alt + D | Dock the active window |
| Ctrl + Alt + ← or → | Switch tabs |
| Ctrl + Alt + Space | Pause or resume the shelf |
| Ctrl + Alt + comma | Open settings |

**Release** puts one window back. Closing WindowShelf puts them all back. If you minimized it, double-click the tray icon to bring it back.

## A few things to know

Some apps only shrink so far. If one sticks out, try a wider shelf. Full-screen games can cover it too.

WindowShelf can reconnect to windows you already have open. It can't reopen closed browser tabs. The built-in browser has its own sign-in, and restoring your workspace saves the last address locally in plain text.

If something looks off on your setup, [open an issue](https://github.com/19sali09/WindowShelf/issues/new) and tell me which app you tried, your screen resolution and your Windows scaling.

<details>
<summary>Requirements, local files and building from source</summary>

You'll need 64-bit Windows 10 (1703 or later) or Windows 11, .NET Framework 4.8 and the [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The executable is unsigned.

Settings and browser data live in `%LOCALAPPDATA%\WindowShelf`. Turn off **Launch at sign-in** before moving or removing the folder you extracted.

## Build and test

Use Windows x64, a .NET SDK (tested with 9), and the .NET Framework 4.8 Developer Pack. The WebView2 SDK version is locked in source control.

```powershell
dotnet restore src --locked-mode
dotnet build src -c Release --no-restore
.\tests\Smoke.ps1
.\Package.ps1
```

The smoke test opens a temporary WebView2 window and checks the picker, settings and toolbar height. It uses a separate temporary profile and leaves the desktop work area alone. Packaging writes a portable ZIP under `artifacts`.

</details>
