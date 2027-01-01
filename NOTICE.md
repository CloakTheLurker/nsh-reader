# Attribution and licensing

## NSH Reader

NSH Reader is a fork of NES Mapper Reader / `nesmapperprogram`.

- Original `nesmapperprogram` © 2008-2019 Shawn M. Crawford (`sleepy`),
  released under the MIT License.
- NSH Reader fork, interface, NSH support and documentation © 2026
  CloakTheLurker and NSH project contributors, released under the MIT License.

The full MIT license terms are in [LICENSE.txt](LICENSE.txt).

## NSH project materials

The NSH (NES Status Header) format specification, registry tables, generated
registry tables and Python `nsh/` tools originate from the NSH project and are
contributed by CloakTheLurker and NSH project contributors.

In this repository that includes:

- `NSH-SPEC.md` (adapted from the NSH project specification)
- `registry/mappers.tsv`, `registry/systems.tsv`, `registry/legacy.tsv` and
  `registry/firmware.tsv`
- `generated/nsh_registry_tables.hpp`
- `nsh/` (Python codec, converters, registry checks and CLI)

These materials are distributed under the repository's MIT License. Copyright
in the upstream NSH project remains with its respective contributors.

## Example ROMs

The files in `examples/` are third-party homebrew ROMs and are **not** covered
by the repository's MIT License. Their own terms are recorded in
[examples/GAME-LICENSES.txt](examples/GAME-LICENSES.txt):

- Chase, LAN Master and Lawn Mower by Shiru — public domain
- Super Tilt Bro. by Sylvain Gadrat — WTFPL
- Zooming Secretary by Alexei "PinWizz" Bespalko and Shiru — CC-BY

## References and thanks

- NESdev Wiki and NESdev BBS — NES 2.0 format, mapper and hardware research
- NintendulatorNRS by NewRisingSun (fork of Quietust's Nintendulator) — mapper
  behavior and board descriptions
- MAME — standalone system machine configurations and ROM layouts
- No-Intro and TOSEC — DAT metadata references
- ROMHacking.net — original hosting of `nesmapperprogram`
- Ben Foster — testing Vs. Unisystem features
