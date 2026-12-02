# Zajel 1.0.0

[![License: GPL-3.0](https://img.shields.io/badge/license-GPL--3.0-blue.svg)](LICENSE)
[![Platform: Windows](https://img.shields.io/badge/platform-Windows-0078D6?logo=windows&logoColor=white)](#requirements)
[![Size: 63.5 KB](https://img.shields.io/badge/size-63.5%20KB-brightgreen)](#requirements)
[![Release: v1.0.0](https://img.shields.io/badge/release-v1.0.0-orange)](https://github.com/ahmedthebest31/Zajel/releases/latest)
[![Docs: live](https://img.shields.io/badge/docs-live-brightgreen)](https://ahmedthebest31.github.io/Zajel/)

A small cURL GUI for Windows. You type the request into plain boxes, the curl command builds itself as you type, you send it and read the response. It is a black screen, built to be used with a screen reader.

Download Zajel.exe from the latest release, put it in any folder and run it. There is nothing to install: it uses the curl.exe and the .NET Framework that Windows already has. The exe is about 63.5 KB (65,024 bytes).

## Requirements

- Windows 10 version 1803 or newer, or Windows 11. Both ship curl.exe in C:\Windows\System32.
- .NET Framework 4.8. Windows 10 1903 or newer and Windows 11 already have it. On 1803 or 1809, install 4.8 from Microsoft first.

## Running it

1. Download Zajel.exe from the Releases page.
2. Put it in any folder and double-click it.

## Building

Either way you end up with a Zajel.exe.

First way, nothing to download (it uses the compiler that ships with Windows):
1. Double-click build.bat.
2. If it prints "Build finished", Zajel.exe is next to the sources.

Second way, if you have the .NET SDK:
```
dotnet build Zajel.csproj -c Release
```
The result is in bin\Release\Zajel.exe.

## Files

```
Program.cs            Entry point and process setup.
Text.cs               The string table: every label and message the interface shows.
RequestBuilder.cs     Turns what you typed into a curl command: method, URL, params, headers, auth, body, timeout, redirects.
CurlExecutor.cs       Runs curl.exe and reads the status code, headers, body and elapsed time.
CurlImporter.cs       Parses a curl command you paste and fills in method, URL, headers and body.
InputDialog.cs        Small black input window: import a curl command, or set the timeout.
Logger.cs             One log file per session, in a logs folder next to the program.
MainForm.cs           Builds the window and the black theme.
MainForm.Actions.cs   The coloured preview, sending, JSON validation, and the log buttons.
MainForm.Menu.cs      The menu bar and everything it drives: import, save, history, settings, about, and the screen reader announcement.
build.bat             One-command build with the compiler built into Windows.
docs\                 Landing page: HTML, CSS and JavaScript only, no libraries.
README.md             This file.
```

## The window

- Top: the menu bar.
- Below it: method (GET, POST, PUT, PATCH, DELETE, HEAD), the URL box, and the Send button.
- Four tabs:
  * Params: one parameter per line as key=value, added to the URL with proper encoding.
  * Headers: one header per line as Key: Value.
  * Auth: None, Bearer token, or Basic user and password. The Authorization header is added for you.
  * Body: the JSON request body, with a "Format and validate JSON" button.
- curl preview: the command updates with every change. $ is grey, curl is cyan, flags such as -X, -H and -d are yellow, the URL is blue. A Copy command button sits next to it.
- Response area: a status line with the HTTP code and elapsed milliseconds, and the view selector.
  * Simple view: the response body only.
  * Advanced view: curl runs with -v, so you see the connection, TLS, request headers, response headers and body.
- Bottom: the log buttons (New session, Open log, Logs folder, Clear log) and the current log file name.
- A box shows a scrollbar only when its text is bigger than the box. While the text fits, the box stays plain black with no bar, and typing at the end still scrolls the caret into view.

## Menu bar

File:
- New session (Ctrl+N): a new log file named after the URL's domain, or the date and time when there is no URL. It also clears the request history.
- Import curl command (Ctrl+I): a window where you paste a curl command and the program splits it into method, URL, headers and body. It understands -X, -H, -d, --data-binary, @file, -u, -A, -e, -I, -L, --max-time, bundled flags such as -sS, -o out.txt, quotes and broken lines. Any flag it does not support is named in the status line instead of being dropped silently.
- Save response to file (Ctrl+S): saves the response you are looking at as a text or JSON file.
- Open logs folder.
- Exit (Alt+F4).

Edit:
- Copy curl command (Ctrl+Shift+C).
- Copy response (Ctrl+Shift+R).
- Toggle simple and advanced view.
- Clear all fields: empties the inputs and the response, and leaves the method and the view as they are.

History:
- The last 15 requests of the current session, kept in memory only.
- Each line shows the method, the URL, the status code and the time.
- Pick any request to put all of its fields back: method, URL, params, headers, body and auth.
- A new session clears the history.

Settings:
- Request timeout: in seconds, passed to curl as max-time. Zero means no timeout.
- Follow redirects (-L): when on, curl follows redirects by itself.
- Announce the result to the screen reader: when on, the reader says the result as soon as the request finishes, for example "200 OK in 320 ms", without moving the keyboard focus, so you can keep typing.

Help:
- About, a submenu with two items.
- About Zajel: a short note that it is an ultra-lightweight cURL GUI, then the line "Zajel v1.0.0 - Created by Ahmed Samy (@ahmedthebest31)" and the repository address https://github.com/ahmedthebest31/Zajel as plain text. It opens nothing and asks nothing.
- Open GitHub source code: opens https://github.com/ahmedthebest31/Zajel in your default browser.
- Support / Donate: opens https://www.paypal.com/paypalme/ahmedthebest31 in your default browser. There is no dialog. If the browser cannot start, the status line reports it.

## Shortcuts

```
Ctrl+Enter        Send the request
Ctrl+N            New log session
Ctrl+I            Import a curl command
Ctrl+S            Save the response to a file
Ctrl+Shift+C      Copy the curl command
Ctrl+Shift+R      Copy the response
Alt+F4            Exit
```

## Logs and sessions

- Every request is logged automatically to the current session file: the time, method, URL, elapsed time, the full curl command, and a summary of the response.
- Log files live in a logs folder next to the program. If that folder is not writable, they go to %LOCALAPPDATA%\Zajel\logs.
- Each session gets its own file, so each project stays separate.

## Accessibility

- The window title, a logical Tab order, and the result announcement are what the interface leans on. No control explains itself.
- Buttons, tabs and menu items are named by the text printed on them. Text boxes, lists and the response area carry a short name that matches the label next to them, and nothing more.
- The result announcement is raised on the status line that is always on screen, first as a UI Automation notification and then, for readers that do not listen to those, as an MSAA name change event on the same control. The name changes with every result, so the fallback is never dropped as a no-op. The keyboard focus never moves.
- The interface is English.

## The website (docs folder)

- Open docs/index.html in any browser. HTML, CSS and JavaScript only, no library and no CDN.
- The page is in English, black and high contrast. From the top: a header with the main facts (63.5 KB, no runtime, no installer) and two buttons, then a side-by-side size comparison against a typical desktop API client, then the drawing of the window with a coloured curl command, then the features, the shortcuts, the accessibility section, the About block and the GitHub link.
- The comparison quotes 204 MB, the vendor's published Windows installer size for version 12.33.4 of a popular desktop API client. The footnote on the page says that plainly and never names the product. The 63.5 KB is our own exe, 65,024 bytes.
- The Download button points straight at the v1.0.0 asset, https://github.com/ahmedthebest31/Zajel/releases/download/v1.0.0/Zajel.exe.

## Notes and limits

- The body is written to a temp file in %TEMP% and sent to curl with --data-binary, then deleted, so quotes and non-ASCII text survive the command line.
- The code is C# 5, so it builds with the compiler built into Windows and with Roslyn alike.
- Not supported yet: file downloads, custom SSL certificates, and writing the response to a file from inside curl (use "Save response to file" instead).
- Project page: https://github.com/ahmedthebest31/Zajel

## License

Released under the GNU General Public License v3.0. The full text is in LICENSE.
Created by Ahmed Samy (@ahmedthebest31).
