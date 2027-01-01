# NSH Reader

NSH Reader is a Windows utility for reading NES and Famicom ROM headers and
splitting ROMs for EEPROM burning. It supports iNES, NES 2.0 and NSH (NES Status
Header) version 1 and version 2 images.

- **Version:** 0.9
- **Runtime:** .NET Framework 3.5 (WinForms)
- **Original program:** Shawn M. Crawford (`sleepy`), MIT License
- **NSH fork:** CloakTheLurker (NSH project contributor)
- **NSH project materials:** format specification, registry tables and Python
  `nsh` tools contributed by CloakTheLurker and NSH project contributors

## Features

- ROMVault-inspired split layout: action sidebar, header preview, prep controls
  and aligned information grids with clear validation status.
- Light and dark themes, selectable from **View > Dark Mode** or with
  `Ctrl+Shift+D`; the choice is remembered between sessions.
- Read NES ROM information from iNES, NES 2.0 and NSH headers.
- **Library tab (default):** scan a selected folder for `.nes` and `.nsh` files, with
  optional subfolder recursion, then review format, validation status,
  mapper/board, PRG/CHR/header sizes and error details in a clear grid.
  Double-click a row (or use **Open in Inspector**) to load it into the
  Inspector tab.
- **Inspector tab:** file/header details and a larger NSH summary view.
- **EPROM Burning tab:** header stripping and PRG/CHR split controls for
  preparing valid NSH v1 or iNES cartridges.
- Parse and validate the 32-byte NSH version 1 cartridge header and the 48-byte
  NSH version 2 standalone system header.
- Resolve NSH lane/board keys against the embedded NSH registry.
- Show PRG/CHR sizes, RAM sizes, mirroring, battery, trainer, timing, console
  type, expansion device, miscellaneous ROM data and legacy alias fields.
- Validate reserved fields, payload layout, registry keys, miscellaneous ROM
  tails and version 2 system profile rules.
- Remove an iNES header or a 32-byte NSH header and output a raw `.bin`.
- Split PRG/CHR into `.prg.bin` and `.chr.bin` files for EPROM burning.
- Split Vs. Unisystem ROMs into 8 KiB chunks.
- Clean iNES/NES 2.0 headers by blanking bytes 7 through 15. NSH headers are
  read-only and are never modified by the clean command.

## NSH support

NSH files use the `NSH\x1A` magic. Files are detected by content, so both
`.nsh` and `.nes` paths work. See [NSH-SPEC.md](NSH-SPEC.md) for the format
layout, status lanes, validation rules and worked header examples.

- **Analysis:** shows the NSH lane, canonical board/key, handler, legacy alias,
  exact PRG/CHR sizes, RAM sizes, cartridge flags, timing, console type,
  expansion device, miscellaneous ROM count/tail, and version 2 system profile
  details.
- **Validation:** checks reserved bits/bytes, legacy alias rules, Vs. flags,
  payload size/truncation/trailing bytes, registry keys, miscellaneous ROM
  count and exact tail size, and version 2 profile console/media/ROM rules.
  Provisional registry entries remain valid with a warning.
- **Prep for EPROM burning:** valid NSH version 1 cartridges can strip the
  32-byte NSH header to `.bin` and split PRG/CHR (normal or 8 KiB Vs. chunks).
  Trainer bytes are skipped when locating PRG/CHR. Invalid NSH files and
  version 2 system images are inspection-only.

## NSH Python tools (end users)

The `nsh/` package provides the NSH codec, registry checks, converters and
command-line tools. It needs **Python 3.10 or newer** and uses only the
standard library. The package is part of the NSH project, contributed by
CloakTheLurker and NSH project contributors. Run the commands from the
repository root:

```sh
python -m nsh inspect game.nsh
python -m nsh validate game.nsh
python -m nsh validate --strict game.nsh
python -m nsh to-nsh old.nes new.nsh
python -m nsh batch-to-nsh roms-folder --output-dir converted
python -m nsh to-ines game.nsh game.nes
python -m nsh pack-system mainrom.bin system.nsh --mame-config vt36x_1mb --boot-rom internal.bin
python -m nsh unpack-system system.nsh --main mainrom.bin --boot internal.bin
python -m nsh registry-check
python -m nsh generate-cpp
```

`to-ines` exports only when the board has an exact NES 2.0 alias; firmware,
misc-tail mismatches and version 2 system images are refused with a named
error. `batch-to-nsh` converts `.nes` files recursively by default (`--no-recursive`
stops at the selected folder). `registry-check` verifies the tables and the
checked-in `generated/nsh_registry_tables.hpp`; `generate-cpp` rewrites that
header.

## Project layout

```text
src/        C# WinForms source, project file, resources and power-up icon
nsh/        Python codec, converters, registry checks and CLI (Python 3.10+)
registry/   NSH mapper, legacy alias, firmware and standalone-system TSV tables
generated/  Generated C++ registry tables checked by the Python tools
tools/      C# registry table generator
tests/      Parser, validator and file-tool tests
examples/   Sample NES/NSH homebrew ROMs and license notes
NSH-SPEC.md NSH header layout, validation rules and worked examples
LICENSE.txt MIT License
NOTICE.md   Attribution and licensing notes
CHANGELOG.md
```

The NSH registry tables embedded in `src/NshRegistryData.cs` are generated from
`registry/mappers.tsv` and `registry/systems.tsv`:

```sh
python tools/generate_nsh_registry.py
```

## Building

Build the WinForms application with Visual Studio 2022 MSBuild (or the
matching Visual Studio Build Tools):

```sh
MSBuild src/NSHReader.csproj /p:Configuration=Release
```

The Release build writes local ignored output to `build/NSHReader.exe` and
`build/NSHReader.pdb`. Prebuilt Windows binaries are attached to the GitHub
Releases page.

## Testing

The parser/validator tests target .NET 8 while the WinForms application still
targets .NET Framework 3.5:

```sh
dotnet run --project tests/NshTests/NshTests.csproj
```

## Example

For example, prepping `Dig Dug (J).nes` with Auto Split outputs:

```text
Remove 16 Bytes NES Header: Dig Dug (J).nes.bin (24576 bytes)
CHR dump: Dig Dug (J).nes.chr.bin (8192 bytes)
PRG dump: Dig Dug (J).nes.prg.bin (16384 bytes)
```

It is best to use the Auto Split option unless you already know the PRG and
CHR sizes, since the automatic split uses the sizes declared by the ROM header.

For an NSH version 1 cartridge, the same operation removes the 32-byte NSH
header and locates PRG/CHR after the optional 512-byte trainer.

## Credits

- Original `nesmapperprogram` by Shawn M. Crawford (`sleepy`) — MIT License.
- NSH Reader fork, NSH support, NSH format specification, registry tables and
  Python `nsh` tools by CloakTheLurker and NSH project contributors — MIT
  License.
- Example homebrew ROMs retain their own licenses; see
  [examples/GAME-LICENSES.txt](examples/GAME-LICENSES.txt).
- Ben Foster — testing Vs. Unisystem features.
- NESdev Wiki and NESdev BBS — documentation and hardware information.
- NewRisingSun's NintendulatorNRS and Quietust's Nintendulator — mapper
  behavior and board reference material.
- MAME — standalone system machine configurations and ROM layouts.
- No-Intro and TOSEC — DAT metadata references.
- ROMHacking.net — original hosting.

See [LICENSE.txt](LICENSE.txt) for license terms and [NOTICE.md](NOTICE.md)
for full attribution and example-ROM licensing notes. See
[CHANGELOG.md](CHANGELOG.md) for version history.
