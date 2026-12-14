# Changelog

All notable changes to Broken Hub. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.4] - 2026-12-14

### Added
- **All the tools in one window**: a side menu with every tool. Broken Space Finder 1.2 and Broken Opener 0.2 open inside the Hub like pages, with the Hub's language, and keep working while you switch between them. A file double-clicked in Explorer goes to the open page.
- Tools that must keep running without the Hub (Screen Resizer, Microphone) or need administrator rights (Disk Resizer) open in their own windows with one click. Older versions without plug-in support do too.
- Clicking a tool that isn't installed offers to install it, then opens it: installing only the Hub is enough.
- Right-click a tool: open in its own window, close, GitHub page.

### Changed
- GitHub's answers are kept for half an hour, so opening the Hub often no longer runs into GitHub's request limit. Refresh always asks again. When GitHub can't be reached, the last known versions are shown.
- The window opens larger, and the side menu shrinks to icons when the window is narrow.

## [1.3] - 2026-12-14

### Added
- Broken Opener: opens ISO, BIN, MDF, NRG, RAR, 7z and other downloads, and finds the setup inside. It is still in beta, so it shows up with "Preview versions" turned on.
- **Broken Hub updates itself**: when a new version is out it appears at the top of the list; one click downloads, verifies and installs it, then reopens the Hub. New tools arrive with a new Hub version, so you no longer miss them.
- Tools that only have a preview release say so instead of "No release on GitHub yet".

### Fixed
- The window got 31 pixels taller every time it was minimized or maximized and restored.

## [1.2] - 2026-11-06

### Changed
- Logo, name and the language / About buttons sit in a fixed header at the top, in the same place in every Broken app. They no longer move when you switch pages, and content always starts at the top instead of being centred vertically.
- New design, the same across the whole Broken family: a soft colour background, glass cards and buttons, and the window frame in the same style (no white Windows title bar; minimize / maximize / close are drawn by the app). Snapping, resizing from the edges, shadow and rounded corners still work. Dialogs use the same frame.

## [1.1] - 2026-11-06

### Added
- Broken Microphone: use a phone or tablet as the computer's microphone.

### Fixed
- The setup's last page showed an unrelated warning about deleting files.

## [1.0] - 2026-11-05

First release.

### Added
- One window for every Broken tool (Screen Resizer, Disk Resizer, Space Finder): installed version, latest version on GitHub, running state and whether it needs administrator rights.
- **Install / Update**: downloads the setup from the GitHub release, verifies it against `SHA256SUMS.txt`, runs it silently and deletes it. **Update all** when more than one update is available.
- **Open**, **Uninstall** (the tool's own uninstaller) and **GitHub** for each tool.
- **Preview versions** toggle to include pre-releases.
- Taskbar progress while downloading, Turkish and English, dark theme, one running copy, installer and portable ZIP — same as the rest of the Broken family.
[1.1]: https://github.com/HErkanuzun/BrokenHub/releases/tag/v1.1
