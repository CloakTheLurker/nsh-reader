# nesmapperprogram
Program to read NES ROMs based on iNES, NES 2.0 or NSH (NES Status Header) and Split ROMs for EEPROM Burning

NES Mapper Reader / Rom Fixer / Rom Splitter
Programmed by: Shawn M. Crawford [sleepy]
Original Last Update: February 19th, 2017
Latest Version: 2.1 (NSH fork)
Coded in C#, Requires .NET 3.5

NSH support (version 2.1 fork) adds NSH header analysis, validation and NSH v1 cartridge splitting.

----

<img width="632" height="616" alt="image" src="https://github.com/user-attachments/assets/b0488fb8-e226-40c1-98c4-8eba5723b5dd" />

This utility will:

    read NES ROM info based on the iNES Header (mapper, mirroring, etc)
    read NES ROM info based on the NES 2.0 Header
    read NES ROM info based on the NSH (NES Status Header) version 1 and version 2 headers
    validate NSH headers, payload layout, miscellaneous ROM rules and registry keys
    clean a rom header by blanking out bytes 7 - 15 (iNES / NES 2.0 only)
    remove the iNES header (to prep for burning to eprom)
    remove the 32-byte NSH header and split NSH v1 PRG/CHR for EPROM burning
    output the relevant BIN as a non-headered ROM
    output the relevant CHR/PRG bin files to burn with eprom burner for dev carts
    output the relevant CHR/PRG bin files to burn with eprom burner for Vs. Unisystem

It’s best to use the auto split option unless you know the PRG and CHR are incorrect sizes, since this info is based on the iNES header.

Example: Dig Dug (J).nes - see attached screen nesprog2.png
Results after Prep:
Remove 16 Bytes NES Header: Dig Dug (J).nes.bin (24576 bytes)
CHR dump: Dig Dug (J).nes.chr.bin (8192 bytes)
PRG dump: Dig Dug (J).nes.prg.bin (16384 bytes)

## NSH (NES Status Header) support

NSH files use the `NSH\x1A` magic and a 32-byte version 1 cartridge header or a
48-byte version 2 standalone system header. This fork detects NSH by content,
so `.nsh` and `.nes` paths are both accepted.

- **Analysis:** shows the NSH lane, canonical board/key, legacy alias, exact
  PRG/CHR sizes, RAM sizes, cartridge flags, timing, console type, expansion
  device, miscellaneous ROM count/tail, and version 2 system profile details.
- **Validation:** checks reserved bits/bytes, legacy alias rules, Vs. flags,
  payload size/truncation/trailing bytes, registry keys, miscellaneous ROM
  count and exact tail size, and version 2 profile console/media/ROM rules.
  Provisional registry entries remain valid with a warning.
- **Prep for EPROM burning:** valid NSH version 1 cartridges can strip the
  32-byte NSH header to `.bin` and split PRG/CHR (normal or 8 KiB Vs. chunks).
  Trainer bytes are skipped when locating PRG/CHR. Invalid NSH files and
  version 2 system images are inspection-only.
- **Read-only headers:** NSH headers are never modified by the clean command;
  clean remains for iNES/NES 2.0 headers only.

The NSH registry tables embedded in `NshRegistryData.cs` are generated from
`registry/mappers.tsv` and `registry/systems.tsv`:

```sh
python tools/generate_nsh_registry.py
```

The parser/validator tests target .NET 8 (the WinForms application still
targets .NET Framework 3.5):

```sh
dotnet run --project tests/NshTests/NshTests.csproj
```

The WinForms project builds with Visual Studio 2022 MSBuild (or the matching
Visual Studio build tools).

Requires .Net 3.5 Framework

 ----
2.1 (NSH fork)
* Added NSH (NES Status Header) v1 cartridge analysis and validation
* Added NSH v2 standalone system image inspection and profile validation
* Added NSH v1 header removal and PRG/CHR splitting (normal and 8 KiB Vs. chunks)
* Added embedded NSH registry tables and NSH parser/validator tests
* NSH headers are read-only; Clean Rom remains for iNES/NES 2.0 only
----
2.0 February 19th, 2017
* Optimized code
* Added support for NES 2.0 Headers
* Added 8kb split option for Vs. Unisystem ROMs
* Open sourced, added GPL license

 ----
1.1 January 29th, 2017
* GUI cleaned up and prettified
* Now auto analyzes ROM
* Fix bug in CHR extraction
* Revised/Optimized several algorithms in code
* Fix many bugs in gui and button functionality when changing values manually
* Fix autosplit ROMs to recalculate if switching between auto and manual
* Updated Mapper analysis with more mappers.
* Updated error handling
* Updated messages

 ----
1.0  December 22nd, 2008
* initial release

 ----
Thanks:
* Ben Foster - testing Vs. Unisystem features
* http://nesdev.com/ - NESDEV Wiki and NESDEV BBS for docs and information
* http://romhacking.net/ - hosting


