SCROLLBOX   /   Windows 10 and 11
Version 1.0  •  Portable desktop app for .NET Framework 4.8

GET STARTED

1. Extract the ZIP. Open Scrollbox.exe. The app is unsigned and runs as a
   regular user. It has no installer and does not need a browser extension.
2. Leave your feed visible behind Scrollbox. Click Select area. Drag a
   rectangle over the scrollable part of the window, keeping its center
   over the feed. Escape or right-click cancels. The minimum is 50 × 50 px.
3. Click Test once. Scrollbox minimizes. Click the selected window if
   necessary. A test expires after five seconds if the window isn't active.
   Check that ONE scroll does what you expect.
4. Press F8 to start. The first wait is always a regular interval.
   Press F8 to pause or resume. F10 stops and brings back the controls.
   Restoring the app from the taskbar also pauses a running timer.

If a test doesn't move the feed, open the gear, turn on Scroll at the
pointer, and keep your mouse over the feed INSIDE the rectangle. Try again
with F9. Increase wheel ticks if the page needs a bigger movement. A single
wheel tick isn't guaranteed to equal one video in every app.

CONTROLS

F8    Start, pause or resume
F9    Send one test scroll. This pauses a running timer.
F10   Stop, reset the timer and return to the control panel

If another app has reserved a shortcut, the panel shows its alternative.
A dash means the corresponding hotkey couldn't be registered. The controls
remain available from the taskbar. On some keyboards you also need Fn.

TIME AND MOVEMENT

The two fields set a random wait in seconds, initially 30 to 45. Use equal
values for a fixed delay. The allowed range is 1 to 3600. Each scroll
sends 1 to 8 wheel ticks, down or up. One tick is the default.

Quick skips give eligible intervals a 12% chance of lasting only 2 to 5
seconds. Two quick skips cannot happen back to back. Use the switch to
turn them off, or use the gear to set a chance from 1 to 50 percent.
The gear also controls the click-through outline and countdown badge.
Very small boxes show the outline only.

HOW THE BOX WORKS

The box selects where Windows receives a wheel action. It cannot clip
what the target app redraws. The feed or whole page may move according
to the target app's scroll behavior. The center mode sends a wheel message
to the window under the center without moving the mouse. Pointer mode
uses normal wheel input and waits for your pointer to be inside the box.

Scrollbox holds the countdown when the selected window loses focus, the
scroll point is covered by another window, or modifier keys or mouse
buttons are held down. It resumes after those conditions clear. Moving or
resizing the selected window can require drawing the box again. Use F10
before changing tabs, pages or panels in the same window. The scroller
cannot tell one browser tab from another. Keep the box over your feed,
away from address bars and controls that can change values on wheel input.

PRIVACY

Scrollbox uses window handles, coordinates and a timer. It doesn't read
screen pixels, page text, videos or account data. It doesn't log in, click
buttons, follow accounts, send feedback or make network requests. Timing
doesn't depend on playback or video length. A paused video won't pause
the timer, so use F8 when you need to stop.

Only control settings are saved in %LOCALAPPDATA%\Scrollbox\Settings.xml.
The selected rectangle and target window are forgotten when you quit.
To remove the app, close it and delete the extracted folder. You can
also remove that settings file.

SOURCE AND CHECKS

Source contains C# and WPF files, the application manifest and icon, and a
build script. No NuGet dependencies or SDK downloads are required. From
a PowerShell prompt in Source, run .\Build.ps1 to rebuild the executable,
or .\Build.ps1 -Test for checks. Tests briefly show a local selector and
a test window and only direct wheel messages to that window. Tests write
their results and renders into a temporary ScrollboxCheck folder. When
Windows reports no foreground window on a noninteractive test desktop,
only the test build substitutes the test thread's own active window.
The distributed application always requires the real foreground window.
