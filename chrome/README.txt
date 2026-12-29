SCROLLBOX FOR CHROME     1.0

INSTALL

1. Extract the ZIP to a permanent folder. Keep the extracted folder while
   the extension is installed.
2. Type chrome://extensions into Chrome's address bar.
3. Turn on Developer mode, click Load unpacked and select the folder that
   directly contains manifest.json.
4. Open the Extensions menu and pin Scrollbox for quick access.

USE

Open a normal web page. Click Scrollbox, choose Select area and drag
over your feed. Put the center of the box over the content you want to
scroll. The outline lets clicks pass through. Test sends one movement.
Start begins the countdown. The small toolbar lets you pause, redraw
or stop. Press Esc to cancel a selection.

Alt + Shift + B     Draw a box
Alt + Shift + S     Start or pause
Alt + Shift + X     Stop and remove the box

Shortcuts may be in use by another extension. Change shortcuts at
chrome://extensions/shortcuts. The toolbar also works without shortcuts.

The default interval is 30 to 45 seconds. Set both ends to the same
number for a fixed delay and disable quick skips. Waits range from 1 to
3600 seconds. When enabled, quick skips choose a 2 to 5 second delay
on 12% of eligible waits. The first wait is always normal. Quick skips
cannot occur twice in a row. Adjust the percentage in Scroll options.

The scroller uses a timer. It cannot see the duration of a video or
tell when playback is paused. The countdown waits while the tab is
hidden, unfocused or a text field has focus. Stop before changing feeds
in the same tab. Refreshing the page clears the selection.

SCROLL METHODS

Automatic targets the nearest vertical scroll panel at the center of
the box. On pages with no such panel it sends a wheel event there.
A vertical feed with CSS snap points can advance by one card at a time.
The site decides how much content moves. Drawing a rectangle doesn't
crop the page.

If the test scroll doesn't move the right feed, redraw over the feed or
open Scroll options. Panel moves a scroll container directly. Wheel
event is for pages with wheel handlers. Some sites ignore synthetic
events. In that case try the Windows version. The distance control
scales the step. One screen uses a full panel height or a full wheel
step. Embedded frames and protected browser pages are unsupported.

PRIVACY AND REMOVAL

Uses activeTab and scripting for the tab where you invoke Scrollbox.
The extension examines element geometry, scroll behavior and focus.
Only preferences are saved to chrome.storage.local. No tracking,
external servers, account actions, page text or video analysis.
This is an independent browser utility.

To uninstall, remove Scrollbox at chrome://extensions and refresh any
page where it was running. You can then delete the extracted folder.
