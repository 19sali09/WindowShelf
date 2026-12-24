# WindowShelf

I wanted to see how a dashboard would look on a vertical monitor before I bought one. I've got a 32" 4K screen, so I figured I could use a bit of it for a 9:16 preview. The part I couldn't get right with Windows Snap was keeping that space free whenever I maximised my editor.

WindowShelf tells Windows to leave one side of the screen alone. You pick the monitor and how much space to give it.

I ended up wanting Claude there as well. That's why you can drag in a regular window and switch between apps using the little bar at the top.

[Download for Windows x64](https://github.com/19sali09/WindowShelf/releases/latest) · Extract the ZIP and run `WindowShelf.exe`. Keep the DLLs next to it.

<p>
  <img src="docs/home.png" width="42%" alt="WindowShelf home screen with Add window and a website address field">
  <img src="docs/settings.png" width="42%" alt="Choosing a monitor, screen edge and aspect ratio">
</p>

## How I use it

For Claude, I pull the tab out of Chrome so it's in its own window, then press `Ctrl + Alt + D`. That keeps me signed in and leaves the rest of my tabs where they are.

For the dashboard, I put the dev server address in Home (`localhost:3000` for example) and pick 9:16 in Settings. If an app won't fit, you can set the width in pixels instead.

| Shortcut | What it does |
| --- | --- |
| Ctrl + Alt + D | Dock the active window |
| Ctrl + Alt + Left or Right | Switch tabs |
| Ctrl + Alt + Space | Get the full screen back or bring the shelf back |
| Ctrl + Alt + comma | Open settings |

Click Release to put one window back where it was. Closing WindowShelf puts them all back.

<details>
<summary>Setup and a couple of quirks</summary>

You'll need 64-bit Windows 10 (1703 or later) or Windows 11, .NET Framework 4.8 and the [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). The app is unsigned.

Full-screen games can cover the shelf. Restore workspace looks for windows that are already open, so it can't bring back a browser tab you've closed.

The built-in browser has its own sign-in. With Restore workspace on, the last address you entered is saved in plain text under `%LOCALAPPDATA%\WindowShelf`. Turn off Launch at sign-in before moving the app folder.

If a window ends up in the wrong place, [let me know](https://github.com/19sali09/WindowShelf/issues/new) which app it was and what resolution and scaling you're using.

</details>

<details>
<summary>Building it yourself</summary>

I used the .NET 9 SDK and the .NET Framework 4.8 Developer Pack on Windows. From the repo folder, run the following in PowerShell.

```powershell
dotnet restore src --locked-mode
dotnet build src -c Release --no-restore
.\tests\Smoke.ps1
.\Package.ps1
```

The test opens a temporary window. The ZIP goes in `artifacts`.

</details>
