# Scrollbox: auto scroll any area in Chrome or Windows

**Draw a box over a feed, article or panel and it scrolls by itself.** Scrollbox is a free, open source auto scroller for hands-free reading and browsing. It comes as a Chrome extension and as a Windows app.

![A box drawn over a reading list, with the small Scrollbox toolbar above it](docs/img/scrollbox.png)

[Website](https://husnain1097.github.io/scrollbox/) · [Download](https://github.com/Husnain1097/scrollbox/releases/latest) · [Privacy](PRIVACY.md) · [Report a problem](https://github.com/Husnain1097/scrollbox/issues)

## What it does

- Scrolls only the area you choose, so the rest of the page can stay still.
- Waits as long as you like between scrolls, from 1 second to 1 hour, fixed or varied.
- Scrolls down or up, by a full screen or less.
- Waits while you type, switch tabs or cover the area.
- Starts, pauses and stops from the keyboard.
- No network requests, account or tracking.

## Which version?

| | Chrome extension | Windows app |
|---|---|---|
| Works in | Normal web pages in Chrome | Most windows that scroll with the mouse wheel |
| Start or pause | Alt+Shift+S | F8 |
| Stop | Alt+Shift+X | F10 |
| Other | Alt+Shift+B draws a box | F9 sends one test scroll |

## Install

**Chrome extension**

1. Download `Scrollbox-Chrome.zip` from the [latest release](https://github.com/Husnain1097/scrollbox/releases/latest) and unzip it. Keep the folder.
2. Open `chrome://extensions` and turn on **Developer mode**.
3. Click **Load unpacked** and choose the `Scrollbox-Chrome` folder.
4. Open a page, click the Scrollbox icon, then **Select area**.

**Windows app** (Windows 10 or 11)

1. Download `Scrollbox-Windows.zip` from the [latest release](https://github.com/Husnain1097/scrollbox/releases/latest) and unzip it.
2. Open `Scrollbox.exe` and click **Select area**.

The app is not signed, so Windows may warn you the first time. The release file is built by GitHub from the source in this repository, and you can also build it yourself.

More detail is in [chrome/README.txt](chrome/README.txt) and [windows/Readme.txt](windows/Readme.txt).

## Good to know

- It scrolls on a timer. It cannot tell how long a video is or when it ends.
- The Chrome version cannot scroll inside embedded frames, on `chrome://` pages or in the Chrome Web Store.
- Some websites and apps do not allow automated scrolling. Check their rules before using it there.

## Build the Windows app

No downloads needed. In PowerShell, from `windows\Source`:

```
.\Build.ps1
```

`.\Build.ps1 -Test` runs the checks and briefly shows test windows.

## License

[MIT](LICENSE). Not affiliated with Google or Microsoft.
