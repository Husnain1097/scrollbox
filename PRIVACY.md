# Privacy

- Scrollbox makes no network requests. It has no account, analytics or tracking.
- **Chrome extension:** runs only in the tab where you start it. It looks at the position and scroll behaviour of page elements, not at page text or videos. Preferences are saved in Chrome's local extension storage.
- **Windows app:** uses window handles, coordinates and a timer. It does not read the screen. Control settings are saved in `%LOCALAPPDATA%\Scrollbox\Settings.xml`.
- The box you draw is forgotten when you stop, refresh the page or quit.
