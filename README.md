# NSH Reader

NSH Reader is a Windows utility for reading NES and Famicom ROM headers and
splitting ROMs for EEPROM burning. It supports iNES, NES 2.0 and NSH (NES Status
Header) version 1 and version 2 images.

- **Version:** 0.9
- **Runtime:** .NET Framework 3.5 (WinForms)
- **Original program:** Shawn M. Crawford (`sleepy`)
- **NSH fork:** CloakTheLurker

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

## Project layout

```text
src/        C# WinForms source, project file, resources and power-up icon
build/      Compiled Release executable (NSHReader.exe) and symbols
registry/   NSH mapper and standalone-system source tables
tools/      NSH registry table generator
tests/      Parser, validator and file-tool tests
examples/   Sample NES/NSH homebrew ROMs and license notes
NSH-SPEC.md NSH header layout, validation rules and worked examples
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

The Release build writes `build/NSHReader.exe` and `build/NSHReader.pdb`.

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

- Original `nesmapperprogram` by Shawn M. Crawford (`sleepy`).
- Ben Foster — testing Vs. Unisystem features.
- NESdev Wiki and NESdev BBS — documentation and hardware information.
- ROMHacking.net — original hosting.
- NSH format, registry and reference tools — NSH project contributors.

See [CHANGELOG.md](CHANGELOG.md) for version history.
