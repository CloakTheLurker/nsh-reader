# Changelog

## 0.9

- Added NSH v2 NES-clone console type (16) and updated the embedded registry
  tables to 492 mapper entries and 105 standalone system profiles, including
  the SH6578 and `nes_clone_afbm7800` profiles.

- Renamed the program to **NSH Reader** and the repository to `nsh-reader`.
- Moved source files to `src/` and Release build output to `build/`.
- Added NSH (NES Status Header) v1 cartridge analysis and validation.
- Added NSH v2 standalone system image inspection and profile validation.
- Added embedded NSH registry tables and a registry table generator.
- Added NSH v1 header removal and PRG/CHR splitting (normal and 8 KiB Vs.
  chunks).
- NSH headers are read-only; Clean Rom remains for iNES/NES 2.0 only.
- Added parser/validator tests.
- Replaced the application icon with a generic power-up icon.
- Removed repository images and the About box photo.
- Redesigned the interface with a ROMVault-inspired sidebar and readable
  information grids, with color-coded validation status in the footer.
- Added a tabbed workspace with **Inspector** and **Library** views; Library
  is the default first tab.
- Added a folder library scanner showing format, validation status,
  mapper/board, sizes and error details for `.nes` and `.nsh` files, with
  double-click / Open in Inspector handoff.
- Fixed library grid information disappearing on hover by replacing the
  owner-drawn list with a themed grid control.
- Removed the program subtitle from the main window header.
- Updated the About dialog to show its text as a plain label rather than in a
  text box, with the project description, repository link and license details.
- Added `NSH-SPEC.md` with the NSH v1/v2 layout, lanes, validation rules and
  worked examples adapted from the NesStatusHeader repository.
- Added the `examples/` folder with sample NES/NSH homebrew ROMs and their
  license notes.
- Moved the EPROM burning/prep controls into their own **EPROM Burning** tab.
- Increased the NSH summary font size for readability.
- Added a dark mode option under View > Dark Mode (`Ctrl+Shift+D`), with
  the selected theme remembered between sessions.
- Fixed dark mode contrast for disabled checkbox, radio and button labels,
  plus menu text and checkmarks.
- Wired File > Exit so it closes the application.

## Previous nesmapperprogram releases

### 2.0 — February 19th, 2017

- Optimized code.
- Added support for NES 2.0 headers.
- Added 8 KiB split option for Vs. Unisystem ROMs.
- Open sourced, added license.

### 1.1 — January 29th, 2017

- GUI cleaned up and prettified.
- ROM is now analyzed automatically.
- Fixed bug in CHR extraction.
- Revised/optimized several algorithms.
- Fixed many bugs in GUI and button functionality when changing values
  manually.
- Fixed Auto Split ROMs to recalculate when switching between Auto and Manual.
- Updated mapper analysis with more mappers.
- Improved error handling and messages.

### 1.0 — December 22nd, 2008

- Initial release.
