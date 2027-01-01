# Changelog

## 0.9 — January 1st, 2027

- Added NSH (NES Status Header) v1 cartridge analysis and validation.
- Added NSH v2 standalone system image inspection and profile validation.
- Added NSH v1 header removal and PRG/CHR splitting (normal and 8 KiB Vs.
  chunks).
- Included the end-user NSH Python tools (`nsh/`) for inspection, validation,
  conversion, batch conversion, standalone system packing/unpacking and
  registry checks.
- Added a folder library scanner showing format, validation status,
  mapper/board, sizes and error details for `.nes` and `.nsh` files, with
  double-click / Open in Inspector handoff.
- Added a tabbed workspace with **Inspector** and **Library** views; Library
  is the default first tab.
- Redesigned the interface with a ROMVault-inspired sidebar and readable
  information grids, with color-coded validation status in the footer.
- Added a dark mode option under View > Dark Mode (`Ctrl+Shift+D`), with
  the selected theme remembered between sessions.
- Added embedded NSH registry tables and a registry table generator.
- Added NSH v2 NES-clone console type (16) and updated the embedded registry
  tables to 492 mapper entries and 105 standalone system profiles, including
  the SH6578 and `nes_clone_afbm7800` profiles.
- Added parser/validator tests.
- Added `NSH-SPEC.md` with the NSH v1/v2 layout, lanes, validation rules and
  worked examples adapted from the NesStatusHeader repository.
- Added the `examples/` folder with sample NES/NSH homebrew ROMs and their
  license notes.
- NSH headers are read-only; Clean Rom remains for iNES/NES 2.0 only.
- Renamed the program to **NSH Reader** and the repository to `nsh-reader`.
- Moved source files to `src/` and Release build output to `build/`.
- Moved the EPROM burning/prep controls into their own **EPROM Burning** tab.
- Fixed library grid information disappearing on hover by replacing the
  owner-drawn list with a themed grid control.
- Fixed dark mode contrast for disabled checkbox, radio and button labels,
  plus menu text and checkmarks.
- Wired File > Exit so it closes the application.
- Removed the program subtitle from the main window header.
- Updated the About dialog to show its text as a plain label rather than in a
  text box, with the project description, repository link and license details.
- Increased the NSH summary font size for readability.
- Replaced the application icon with a generic power-up icon.
- Removed repository images and the About box photo.
- Removed the tracked Release build from the repository; Windows binaries
  are distributed through GitHub Releases.
- Clarified attribution and licensing notes in `NOTICE.md`, `LICENSE.txt`,
  `README.md` and the About dialog for NSH project contributors and
  third-party example ROMs.

## Previous nesmapperprogram releases

### 2.0 — February 19th, 2017

- Added support for NES 2.0 headers.
- Added 8 KiB split option for Vs. Unisystem ROMs.
- Open sourced, added license.
- Optimized code.

### 1.1 — January 29th, 2017

- ROM is now analyzed automatically.
- Updated mapper analysis with more mappers.
- Fixed bug in CHR extraction.
- Fixed Auto Split ROMs to recalculate when switching between Auto and Manual.
- Fixed many bugs in GUI and button functionality when changing values
  manually.
- Revised/optimized several algorithms.
- Improved error handling and messages.
- GUI cleaned up and prettified.

### 1.0 — December 22nd, 2008

- Initial release.
