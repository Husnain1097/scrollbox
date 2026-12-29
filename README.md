# Scrollbox

Draw a box over a feed or panel and it scrolls by itself on a timer you set. There are two versions:

- **`chrome/`**: Chrome extension. Open `chrome://extensions`, turn on Developer mode, click **Load unpacked** and choose this folder. Details in `chrome/README.txt`.
- **`windows/`**: Windows 10 and 11 app (C#, WPF, .NET Framework 4.8). Details in `windows/Readme.txt`.

## Shortcuts

| | Start or pause | Stop | Other |
|---|---|---|---|
| Chrome | Alt+Shift+S | Alt+Shift+X | Alt+Shift+B draws a box |
| Windows | F8 | F10 | F9 sends one test scroll |

## Build the Windows app

No downloads needed. In PowerShell, from `windows\Source`:

```
.\Build.ps1
```

This writes `windows\Scrollbox.exe`. `.\Build.ps1 -Test` runs the checks and briefly shows test windows.

## Privacy

Neither version reads page text or sends anything over the network. Only your control settings are saved.
