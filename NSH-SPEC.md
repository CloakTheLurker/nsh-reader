# NSH (NES Status Header) Specification

Status: version 1 cartridge layout is frozen; version 2 standalone
plug-and-play system images are implemented. This document condenses the
format, registry and validation rules from the NSH project specification
in the NesStatusHeader repository, contributed by CloakTheLurker and NSH
project contributors, and describes how NSH Reader applies them.

## 1. Identification and file layout

An NSH file is identified by its magic and version:

- Version 1 is a 32-byte header followed by cartridge data.
- Version 2 is a 48-byte header followed by standalone plug-and-play system
  data.
- All multi-byte integers are unsigned little-endian.
- The primary extension is `.nsh`; `.nes` paths are accepted too.
  Readers identify NSH by content (magic), never by extension.

The magic is `4E 53 48 1A` (`NSH\x1A`), deliberately not `NES\x1A`.

### Version 1 cartridge layout

```text
offset  size  contents
0       32    NSH header
32      ...   payload:
                512-byte trainer if cart_flags bit 2 is set
                PRG ROM (prg_rom_size bytes)
                CHR ROM (chr_rom_size bytes)
                miscellaneous ROM tail (misc_roms > 0 only)
```

### Version 2 standalone system layout

```text
offset  size  contents
0       48    NSH version 2 header
48      ...   payload:
                main system ROM (prg_rom_size bytes)
                SoC boot ROM (boot_rom_size bytes, if present)
                auxiliary ROM (aux_rom_size bytes, if present)
```

Version 2 has no trainer, CHR ROM or miscellaneous ROM tail, and the file
must end exactly after the declared regions.

## 2. Header fields

| Offset | Size | Field | Rule |
|---|---|---|---|
| 0 | 4 | magic | `4E 53 48 1A` |
| 4 | 1 | version | 1 cartridge, 2 standalone system |
| 5 | 1 | header_size | 32 in version 1, 48 in version 2 |
| 6 | 1 | status | Bits 3-0: lane 0-7; bits 7-4 must be zero |
| 7 | 1 | header_flags | Zero in version 1; bit 0 marks version 2 system |
| 8 | 2 | mapper_id | u16; interpretation depends on status |
| 10 | 1 | variant | Board variant inside the mapper |
| 11 | 1 | mapper_flags | Must be zero |
| 12 | 4 | prg_rom_size | Exact PRG ROM / main ROM size in bytes |
| 16 | 4 | chr_rom_size | Exact CHR ROM size in bytes |
| 20 | 1 | prg_ram_sizes | Low nibble: PRG-RAM shift; high nibble: PRG-NVRAM/EEPROM shift |
| 21 | 1 | chr_ram_sizes | Low nibble: CHR-RAM shift; high nibble: CHR-NVRAM shift |
| 22 | 1 | cart_flags | See section 3 |
| 23 | 1 | timing | Bits 1-0: timing mode; bits 7-2 must be zero |
| 24 | 1 | console_type | Folded console type; see section 4 |
| 25 | 1 | console_flags | Vs. hardware/PPU flags only when console_type is 1 |
| 26 | 1 | expansion_device | NES 2.0 default expansion device, 0x00-0x50 |
| 27 | 1 | misc_roms | Bits 1-0: number of miscellaneous ROMs; bits 7-2 zero |
| 28 | 2 | old_mapper | Legacy iNES mapper alias, or 0xFFFF when none |
| 30 | 1 | old_submapper | Legacy submapper alias, or 0xFF when none |
| 31 | 1 | old_format | 0 none, 1 iNES 1.0, 2 NES 2.0 |

### 2.1 Status lanes

| Value | Lane | Meaning of mapper_id / variant |
|---|---|---|
| 0 | Official Nintendo (North America/Europe) | Canonical board ID; shared Nintendo boards stay here and mark Japan in the registry region mask |
| 1 | Official Nintendo (Japan) | Canonical key for Japan-only first-party hardware |
| 2 | Official third-party (Japan) | Canonical licensed third-party board ID |
| 3 | Unlicensed (West/other) | Canonical unlicensed Western/non-Asian board ID |
| 4 | Unlicensed (Asia) | Canonical Asian unlicensed cartridge/multicart board ID |
| 5 | VT-type / plug-and-play (China/Asia) | Canonical VT/famiclone board ID, or version 2 system profile ID |
| 6 | Aftermarket / homebrew | Canonical aftermarket board ID |
| 7 | Legacy escape | Old 12-bit iNES mapper number (0-4095) and submapper (0-15) |

Status values 8-15 are reserved and rejected by version 1 readers. Lanes
0-6 are resolved through the registry by `(status, mapper_id, variant)`.
Lane 7 is the permanent fallback and has no canonical registry row.

A canonical board represents one emulator-visible hardware behavior. Old
iNES numbers are registry aliases, not canonical identities.

### 2.2 RAM sizes

For each nibble of `prg_ram_sizes` and `chr_ram_sizes`:

- `0` means no memory.
- `n` (1-15) means `64 << n` bytes.
- The low nibble is volatile RAM; the high nibble is NVRAM/EEPROM.
- Both nibbles are independent and may both be nonzero.

### 2.3 Legacy alias fields

The legacy alias records where an NSH file came from for audit and reverse
export. The registry, not these bytes, decides canonical identity.

- `old_format = 0`: no alias; `old_mapper = 0xFFFF`, `old_submapper = 0xFF`.
- `old_format = 1`: iNES 1.0; `old_mapper` 0-4095, `old_submapper = 0`.
- `old_format = 2`: NES 2.0; `old_mapper` 0-4095, `old_submapper` 0-15.
- Other `old_format` values are invalid.
- For status 7 (legacy escape), `old_format` must be 1 or 2,
  `old_mapper == mapper_id`, and `old_submapper == variant`.
- Version 2 standalone images must have no legacy alias.

### 2.4 Registry capabilities and lifecycle

NSH Reader embeds the NSH registry tables:

- `registry/mappers.tsv` contains canonical lane 0-6 board entries.
- `registry/systems.tsv` contains lane-5 standalone system profiles.
- `src/NshRegistryData.cs` is generated from these two tables by
  `tools/generate_nsh_registry.py`.

A canonical lane 0-6 entry records `image_role` (`game` or `firmware`),
`handler`, `required_console`, bus/memory/IRQ/audio capabilities,
`misc_rom_size` and `hardwired_mirroring`.

- A `firmware` entry is valid NSH cartridge structure but represents a
  BIOS/firmware/device image, not an ordinary game.
- `misc_rom_size = 0`: the header must declare `misc_roms = 0` and carry no
  miscellaneous tail.
- `misc_rom_size > 0`: the header must declare `misc_roms = 1` and carry a
  tail of exactly that many bytes.
- Lane 7 has no board expectation and preserves a structurally declared
  tail unchanged.
- A `provisional` entry is valid in normal mode with a warning; strict
  validation rejects it.
- Registry IDs and aliases are permanent; corrections allocate a new key
  through `superseded_by` instead of reusing or renumbering an ID.

## 3. Cartridge flags

Byte 22:

| Bit | Mask | Meaning |
|---|---|---|
| 0 | 0x01 | Mirroring: 0 vertical arrangement (mirrored horizontally) or mapper-controlled; 1 horizontal arrangement (mirrored vertically) |
| 1 | 0x02 | Battery-backed NVRAM is present |
| 2 | 0x04 | A 512-byte trainer precedes PRG ROM |
| 3 | 0x08 | Four-screen/alternative nametable RAM is present |
| 4 | 0x10 | Mirroring is hardwired by board wiring rather than mapper-controlled |
| 5-7 | 0xE0 | Must be zero |

Bits 0-3 have the same meanings as NES 2.0 Flags 6 bits 0-3. Bit 4 is
manual-only authoring metadata; the registry `hardwired_mirroring`
capability is the loader's source of truth.

## 4. Timing, console type and peripherals

### 4.1 Timing

| Value | Meaning |
|---|---|
| 0 | RP2C02 (NTSC) |
| 1 | RP2C07 (PAL) |
| 2 | Multiple-region |
| 3 | UA6538 (Dendy) |

### 4.2 Console type

`console_type` folds the NES 2.0 base and extended console fields into one
byte:

| Value | Console |
|---|---|
| 0 | Standard NES/Famicom (HVC) |
| 1 | Nintendo Vs. System |
| 2 | PlayChoice-10 |
| 3 | Famiclone with decimal-mode CPU |
| 4 | NES/Famicom with EPSM module or plug-through cartridge |
| 5 | V.R. Technology VT01 with red/cyan STN palette |
| 6 | V.R. Technology VT02 |
| 7 | V.R. Technology VT03 |
| 8 | V.R. Technology VT09 |
| 9 | V.R. Technology VT32 |
| 10 | V.R. Technology VT369 |
| 11 | UMC UM6578 |
| 12 | Famicom Network System |
| 13 | V.R. Technology VT42xx (version 2 only) |
| 14 | V.R. Technology VT1682 (version 2 only) |
| 15 | V.R. Technology VT4FFX (version 2 only) |
| 16 | NES-clone console (version 2 only) |

Version 1 accepts 0-12. Values 13-16 are version 2 only; values 17-255 are
rejected in both versions.

For `console_type = 1` (Vs.), `console_flags` uses the NES 2.0 byte 13
layout: high nibble 0-6 is the Vs. hardware type and low nibble is the Vs.
PPU type (0, 2-5, 8-11). All other console types require
`console_flags = 0`.

`expansion_device` accepts 0x00-0x50 in version 1; 0x00 means unspecified.

## 5. Payload and validation (version 1)

Let `P = prg_rom_size`, `C = chr_rom_size`, and `T = 512` when
`cart_flags` bit 2 is set, otherwise `T = 0`.

- The file must contain at least `32 + T + P + C` bytes.
- Trainer is at offset 32, PRG follows at `32 + T`, CHR follows at
  `32 + T + P`, and remaining bytes are the miscellaneous ROM tail.
- If `misc_roms == 0`, the file must end exactly at `32 + T + P + C`.
- If `misc_roms > 0`, at least one trailing byte must be present; the exact
  size is checked against the registry entry for lanes 0-6.

A version 1 reader rejects the file if any of these checks fail:

- bad magic, version other than 1, or `header_size` other than 32;
- any reserved field or reserved bit is nonzero;
- status 8-15, mapper/variant out of range for lane 7, or legacy alias
  fields inconsistent with section 2.3;
- `timing > 3`, `console_type > 12`, non-Vs. `console_flags != 0`, invalid
  Vs. flags, `expansion_device > 0x50`, or `misc_roms > 3`;
- a truncated payload, a missing declared miscellaneous ROM, or undeclared
  trailing bytes (there is no padding or truncation override);
- for lanes 0-6, a key with no registry entry, an unsupported variant, or a
  miscellaneous ROM count/size that does not match the board entry;
- in strict mode, a canonical key marked `provisional`.

Firmware entries are structurally valid NSH files but are not games;
NSH Reader displays their firmware role and does not treat them as ordinary
cartridge boards.

## 6. Version 2 standalone plug-and-play systems

Version 2 represents whole standalone VT/Famiclone/plug-and-play ROM sets
such as machines catalogued by MAME. The key identifies the emulator-visible
hardware profile rather than a cartridge board.

### 6.1 Version 2 common constraints

- `version = 2`, `header_size = 48`, `header_flags = 0x01`.
- `status = 5` (VT-type / plug-and-play).
- `mapper_id` and `variant` select a lane-5 canonical key with
  `direct_dispatch = 1` and a matching `systems.tsv` profile.
- `prg_rom_size` is the nonzero main system ROM size in bytes.
- `chr_rom_size`, both RAM-size bytes, `cart_flags`, `console_flags`,
  `expansion_device` and `misc_roms` must be zero.
- `timing` keeps the version 1 meaning.
- `console_type` must be one of: 5 (VT01), 6 (VT02), 7 (VT03), 8 (VT09),
  9 (VT32), 10 (VT369), 11 (UM6578), 13 (VT42xx), 14 (VT1682), 15
  (VT4FFX) or 16 (NES-clone console).
- Legacy alias fields must be empty: `old_format = 0`,
  `old_mapper = 0xFFFF`, `old_submapper = 0xFF`.

### 6.2 Version 2 extended fields

| Offset | Size | Field | Rule |
|---|---|---|---|
| 32 | 1 | system_flags | Bit 0: boot ROM present; bit 1: auxiliary ROM present; bits 2-7 zero |
| 33 | 1 | rom_media | 0 unspecified, 1 parallel NOR, 2 SPI NOR, 3 QSPI NOR, 4 NAND, 5 mask ROM |
| 34 | 1 | boot_rom_role | 0 none, 1 SoC internal boot ROM |
| 35 | 1 | aux_rom_role | 0 none, 1 protection-chip ROM, 2 serial EEPROM dump, 3 other auxiliary ROM |
| 36 | 4 | boot_rom_size | Exact SoC boot ROM size in bytes, or 0 |
| 40 | 4 | aux_rom_size | Exact auxiliary ROM size in bytes, or 0 |
| 44 | 4 | reserved | Must be zero |

Presence consistency is mandatory:

- `system_flags` bit 0 is set if and only if `boot_rom_size > 0` and
  `boot_rom_role = 1`.
- `system_flags` bit 1 is set if and only if `aux_rom_size > 0` and
  `aux_rom_role` is 1-3.
- A zero size requires role 0.

### 6.3 Version 2 registry profile validation

A version 2 reader validates the header and payload, then resolves the key
and checks its `systems.tsv` profile:

- the key exists in lane 5, has `direct_dispatch = 1`, and has no legacy
  alias;
- `console_type` is allowed by the canonical row's `required_console`;
- `rom_media`, boot role/size and auxiliary role/size match the profile's
  semicolon-separated rules (or `any`);
- a provisional key warns in normal mode and fails strict validation.

A version 2 reader rejects bad magic, version/size mismatch, reserved bits
or bytes, invalid console type, invalid media/role, inconsistent presence
flags, missing or disallowed boot/auxiliary ROM, truncated regions,
trailing bytes, unknown registry keys, and profile mismatches.

## 7. Worked examples

### 7.1 Version 1 Color Dreams cartridge

NES 2.0 mapper 11, submapper 0, 128 KiB PRG, 8 KiB CHR, vertical mirroring,
no RAM:

```text
4E 53 48 1A 01 20 03 00   NSH magic, v1, header_size 32, status 3, flags 0
00 00 00 00 00 00 02 00   id 0, variant 0, flags 0, PRG = 0x00020000
00 20 00 00 00 00 00 00   CHR = 0x00002000, RAM sizes 0,0, flags 0
00 00 00 00 0B 00 00 02   HVC/timing/device/misc 0; alias 11, 0, format 2
```

Payload starts at byte 32 with unchanged PRG and CHR data.

### 7.2 Version 2 `vt36x_1mb` system image

Key `5:0x004F:0`, 1 MiB main ROM, 4 KiB internal boot ROM, SPI media, VT369
console, no auxiliary ROM:

```text
4E 53 48 1A 02 30 05 01   magic, v2, header_size 48, status 5, system flag
4F 00 00 00 00 00 10 00   id 0x004F, variant 0, flags 0, main ROM 0x00100000
00 00 00 00 00 00 00 00   no CHR, no cartridge RAM, no cart flags, NTSC
0A 00 00 00 FF FF FF 00   console_type 10 (VT369), no legacy alias
01 02 01 00 00 10 00 00   boot flag, SPI media, soc_internal role, boot 0x1000
00 00 00 00 00 00 00 00   no auxiliary ROM, reserved zero
```

`vt36x_1mb` has a 1 MiB main ROM and 4 KiB boot ROM.

## 8. How NSH Reader applies this specification

- NSH files are detected by magic regardless of `.nsh` or `.nes` extension.
- Both version 1 cartridges and version 2 system images are parsed and
  validated; registry keys are checked against the embedded registry.
- Validation errors and provisional warnings are shown in the Inspector's
  NSH summary and the status footer.
- Version 1 prep strips the 32-byte NSH header and splits PRG/CHR, locating
  PRG after the trainer when present.
- Version 2 standalone systems and invalid NSH images are inspection-only
  and cannot be prepared.
- NSH headers are read-only; the Clean ROM command is available only for
  iNES/NES 2.0 headers.
