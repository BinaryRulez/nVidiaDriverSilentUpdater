# Changelog

Pushing a new version to `main` publishes the matching section below as release notes.

## [1.1.0] - 2026-12-27

### Changed
- Updates of the app itself work the same way as in the other BinaryRulez apps. When one is found, click the notification to install it.
- Too late to click? *Install update x.y.z of this app* stays in the right-click menu, next to *Check for updates of this app*.
- If the update has been withdrawn in the meantime, a message says so and the menu entry goes away.

## [1.0.0] - 2026-12-27

### Added
- Looks for a new NVIDIA Game Ready driver at startup and every day, and announces each new version once.
- Installs the driver silently: one click, one Windows permission prompt, nothing else to do. No restart.
- Warning above all windows, bottom right, for the whole update: do not start a game.
- The downloaded driver only runs if it carries a valid NVIDIA signature.
- Window with the graphics card, the installed and latest drivers, and the live log of the update.
- English and French, start with Windows, updates of the app from its menu.
