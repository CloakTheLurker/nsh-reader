"""NSH version 1 cartridge and version 2 standalone system codec."""

from __future__ import annotations

from dataclasses import dataclass
from enum import IntEnum

MAGIC = b"NSH\x1a"
EXTENSION = ".nsh"
VERSION = 1
VERSION_SYSTEM = 2
HEADER_SIZE = 32
SYSTEM_HEADER_SIZE = 48
TRAINER_SIZE = 512

HEADER_FLAG_SYSTEM = 0x01
HEADER_FLAGS_RESERVED = 0xFE

CART_MIRRORING = 0x01
CART_BATTERY = 0x02
CART_TRAINER = 0x04
CART_FOUR_SCREEN = 0x08
CART_HARDWIRED_MIRRORING = 0x10
CART_RESERVED = 0xE0

CONSOLE_HVC = 0
CONSOLE_VS = 1
CONSOLE_PC10 = 2
CONSOLE_MAX = 12
# Version 2 system images extend the folded console type for standalone
# V.R. Technology SoCs that have no NES 2.0 extended-console number.
CONSOLE_VT42XX = 13
CONSOLE_VT1682 = 14
CONSOLE_VT4FFX = 15
CONSOLE_NES_CLONE = 16
SYSTEM_CONSOLE_TYPES = frozenset(
    {5, 6, 7, 8, 9, 10, 11, CONSOLE_VT42XX, CONSOLE_VT1682, CONSOLE_VT4FFX,
     CONSOLE_NES_CLONE}
)

SYSTEM_FLAG_BOOT_ROM = 0x01
SYSTEM_FLAG_AUX_ROM = 0x02
SYSTEM_FLAGS_RESERVED = 0xFC

ROM_MEDIA_UNSPECIFIED = 0
ROM_MEDIA_PARALLEL = 1
ROM_MEDIA_SPI = 2
ROM_MEDIA_QSPI = 3
ROM_MEDIA_NAND = 4
ROM_MEDIA_MASK = 5
ROM_MEDIA_MAX = 5
ROM_MEDIA_NAMES = {
    ROM_MEDIA_UNSPECIFIED: "unspecified",
    ROM_MEDIA_PARALLEL: "parallel",
    ROM_MEDIA_SPI: "spi",
    ROM_MEDIA_QSPI: "qspi",
    ROM_MEDIA_NAND: "nand",
    ROM_MEDIA_MASK: "mask",
}
ROM_MEDIA_BY_NAME = {value: key for key, value in ROM_MEDIA_NAMES.items()}

BOOT_ROLE_NONE = 0
BOOT_ROLE_SOC_INTERNAL = 1
BOOT_ROLE_MAX = 1
BOOT_ROLE_NAMES = {
    BOOT_ROLE_NONE: "none",
    BOOT_ROLE_SOC_INTERNAL: "soc_internal",
}
BOOT_ROLE_BY_NAME = {value: key for key, value in BOOT_ROLE_NAMES.items()}

AUX_ROLE_NONE = 0
AUX_ROLE_PROTECTION = 1
AUX_ROLE_SEEPROM = 2
AUX_ROLE_OTHER = 3
AUX_ROLE_MAX = 3
AUX_ROLE_NAMES = {
    AUX_ROLE_NONE: "none",
    AUX_ROLE_PROTECTION: "protection",
    AUX_ROLE_SEEPROM: "seeprom",
    AUX_ROLE_OTHER: "other",
}
AUX_ROLE_BY_NAME = {value: key for key, value in AUX_ROLE_NAMES.items()}

VS_HARDWARE_MAX = 6
VS_PPU_VALID = frozenset({0, 2, 3, 4, 5, 8, 9, 10, 11})
MAX_EXPANSION_DEVICE = 0x50


class NshError(Exception):
    """Base class for NSH errors."""


class HeaderError(NshError):
    """The header is malformed or uses an unsupported value."""


class PayloadError(NshError):
    """The payload does not match the header."""


class ConversionError(NshError):
    """A conversion cannot be represented in the target format."""


class Status(IntEnum):
    NINTENDO_NA_EU = 0
    NINTENDO_JAPAN = 1
    LICENSED_THIRD_PARTY_JAPAN = 2
    UNLICENSED_WEST_OTHER = 3
    UNLICENSED_ASIA = 4
    VT_ASIA = 5
    AFTERMARKET = 6
    LEGACY_ESCAPE = 7


STATUS_NAMES = {
    Status.NINTENDO_NA_EU: "Official Nintendo (North America/Europe)",
    Status.NINTENDO_JAPAN: "Official Nintendo (Japan)",
    Status.LICENSED_THIRD_PARTY_JAPAN: "Official third-party (Japan)",
    Status.UNLICENSED_WEST_OTHER: "Unlicensed (West/other)",
    Status.UNLICENSED_ASIA: "Unlicensed (Asia)",
    Status.VT_ASIA: "VT-type / plug-and-play (China/Asia)",
    Status.AFTERMARKET: "Aftermarket / homebrew",
    Status.LEGACY_ESCAPE: "Legacy escape",
}


@dataclass
class Header:
    status: int = 0
    mapper_id: int = 0
    variant: int = 0
    prg_rom_size: int = 0
    chr_rom_size: int = 0
    prg_ram_sizes: int = 0
    chr_ram_sizes: int = 0
    cart_flags: int = 0
    timing: int = 0
    console_type: int = 0
    console_flags: int = 0
    expansion_device: int = 0
    misc_roms: int = 0
    old_mapper: int = 0xFFFF
    old_submapper: int = 0xFF
    old_format: int = 0
    version: int = VERSION
    header_size: int = HEADER_SIZE
    header_flags: int = 0
    # Version 2 standalone system extension.
    system_flags: int = 0
    rom_media: int = ROM_MEDIA_UNSPECIFIED
    boot_rom_role: int = BOOT_ROLE_NONE
    aux_rom_role: int = AUX_ROLE_NONE
    boot_rom_size: int = 0
    aux_rom_size: int = 0

    @property
    def status_enum(self) -> Status:
        return Status(self.status)

    @property
    def has_trainer(self) -> bool:
        return bool(self.cart_flags & CART_TRAINER)

    @property
    def has_battery(self) -> bool:
        return bool(self.cart_flags & CART_BATTERY)

    @property
    def hardwired_mirroring(self) -> bool:
        return bool(self.cart_flags & CART_HARDWIRED_MIRRORING)

    @property
    def is_legacy_escape(self) -> bool:
        return self.status == Status.LEGACY_ESCAPE

    @property
    def is_system_image(self) -> bool:
        return (
            self.version == VERSION_SYSTEM
            and bool(self.header_flags & HEADER_FLAG_SYSTEM)
        )

    def _validate_common(self) -> None:
        if not 0 <= self.status <= 7:
            raise HeaderError(f"status must be 0-7, got {self.status}")
        if not 0 <= self.mapper_id <= 0xFFFF:
            raise HeaderError(f"mapper_id out of range: {self.mapper_id}")
        if not 0 <= self.variant <= 0xFF:
            raise HeaderError(f"variant out of range: {self.variant}")
        if not 0 <= self.prg_rom_size <= 0xFFFFFFFF:
            raise HeaderError(f"prg_rom_size out of range: {self.prg_rom_size}")
        if not 0 <= self.chr_rom_size <= 0xFFFFFFFF:
            raise HeaderError(f"chr_rom_size out of range: {self.chr_rom_size}")
        if not 0 <= self.prg_ram_sizes <= 0xFF:
            raise HeaderError("prg_ram_sizes out of range")
        if not 0 <= self.chr_ram_sizes <= 0xFF:
            raise HeaderError("chr_ram_sizes out of range")
        if not 0 <= self.cart_flags <= 0xFF:
            raise HeaderError("cart_flags out of range")
        if self.cart_flags & CART_RESERVED:
            raise HeaderError("reserved cart_flags bits are set")
        if not 0 <= self.timing <= 3:
            raise HeaderError(f"timing must be 0-3, got {self.timing}")
        if not 0 <= self.console_flags <= 0xFF:
            raise HeaderError("console_flags out of range")
        if not 0 <= self.misc_roms <= 3:
            raise HeaderError(f"misc_roms must be 0-3, got {self.misc_roms}")

    def _validate_cartridge_fields(self) -> None:
        if not 0 <= self.console_type <= CONSOLE_MAX:
            raise HeaderError(
                f"console_type must be 0-{CONSOLE_MAX}, got {self.console_type}"
            )
        if self.console_type == CONSOLE_VS:
            hw = (self.console_flags >> 4) & 0x0F
            ppu = self.console_flags & 0x0F
            if hw > VS_HARDWARE_MAX:
                raise HeaderError(f"invalid Vs. hardware type {hw}")
            if ppu not in VS_PPU_VALID:
                raise HeaderError(f"invalid Vs. PPU type {ppu}")
        elif self.console_flags != 0:
            raise HeaderError("console_flags must be zero for non-Vs. consoles")
        if not 0 <= self.expansion_device <= MAX_EXPANSION_DEVICE:
            raise HeaderError(
                f"expansion_device must be 0x00-0x{MAX_EXPANSION_DEVICE:02X}, "
                f"got 0x{self.expansion_device:02X}"
            )

        if self.status == Status.LEGACY_ESCAPE:
            if self.mapper_id > 0xFFF:
                raise HeaderError("legacy escape mapper_id must be 0-4095")
            if self.variant > 0x0F:
                raise HeaderError("legacy escape variant must be 0-15")
            if self.old_format not in (1, 2):
                raise HeaderError("legacy escape requires old_format 1 or 2")
            if self.old_format == 1 and self.old_submapper != 0:
                raise HeaderError("iNES 1.0 legacy escape requires submapper 0")
            if self.old_mapper != self.mapper_id:
                raise HeaderError("legacy escape old_mapper must match mapper_id")
            if self.old_submapper != self.variant:
                raise HeaderError("legacy escape old_submapper must match variant")
        else:
            if self.old_format == 0:
                if self.old_mapper != 0xFFFF or self.old_submapper != 0xFF:
                    raise HeaderError(
                        "old_format 0 requires old_mapper 0xFFFF and "
                        "old_submapper 0xFF"
                    )
            elif self.old_format == 1:
                if self.old_mapper > 0xFFF:
                    raise HeaderError("iNES 1.0 old_mapper must be 0-4095")
                if self.old_submapper != 0:
                    raise HeaderError("iNES 1.0 old_submapper must be 0")
            elif self.old_format == 2:
                if self.old_mapper > 0xFFF:
                    raise HeaderError("NES 2.0 old_mapper must be 0-4095")
                if self.old_submapper > 0x0F:
                    raise HeaderError("NES 2.0 old_submapper must be 0-15")
            else:
                raise HeaderError(f"invalid old_format {self.old_format}")

    def _validate_system_fields(self) -> None:
        if self.header_flags & HEADER_FLAGS_RESERVED:
            raise HeaderError("reserved header_flags bits are set")
        if self.header_flags != HEADER_FLAG_SYSTEM:
            raise HeaderError(
                "version 2 header_flags must set the standalone system flag"
            )
        if self.status != Status.VT_ASIA:
            raise HeaderError(
                "standalone system images must use status 5 "
                "(VT-type / plug-and-play)"
            )
        if self.old_format != 0:
            raise HeaderError("standalone system images must not carry a legacy alias")
        if self.prg_rom_size == 0:
            raise HeaderError("standalone system image must have a main ROM")
        if self.chr_rom_size != 0:
            raise HeaderError("standalone system images must have chr_rom_size 0")
        if self.prg_ram_sizes != 0 or self.chr_ram_sizes != 0:
            raise HeaderError(
                "standalone system images must have cartridge RAM size bytes 0"
            )
        if self.cart_flags != 0:
            raise HeaderError("standalone system images must have cart_flags 0")
        if self.console_type not in SYSTEM_CONSOLE_TYPES:
            raise HeaderError(
                f"console_type {self.console_type} is not defined for "
                "version 2 standalone system images"
            )
        if self.console_flags != 0:
            raise HeaderError("console_flags must be zero for standalone systems")
        if self.expansion_device != 0:
            raise HeaderError(
                "expansion_device must be zero for standalone systems"
            )
        if self.misc_roms != 0:
            raise HeaderError("misc_roms must be zero for standalone systems")

        if not 0 <= self.system_flags <= 0xFF:
            raise HeaderError("system_flags out of range")
        if self.system_flags & SYSTEM_FLAGS_RESERVED:
            raise HeaderError("reserved system_flags bits are set")
        if not 0 <= self.rom_media <= ROM_MEDIA_MAX:
            raise HeaderError(f"rom_media must be 0-{ROM_MEDIA_MAX}")
        if not 0 <= self.boot_rom_size <= 0xFFFFFFFF:
            raise HeaderError("boot_rom_size out of range")
        if not 0 <= self.aux_rom_size <= 0xFFFFFFFF:
            raise HeaderError("aux_rom_size out of range")
        if not 0 <= self.boot_rom_role <= BOOT_ROLE_MAX:
            raise HeaderError(f"boot_rom_role must be 0-{BOOT_ROLE_MAX}")
        if not 0 <= self.aux_rom_role <= AUX_ROLE_MAX:
            raise HeaderError(f"aux_rom_role must be 0-{AUX_ROLE_MAX}")

        has_boot = bool(self.system_flags & SYSTEM_FLAG_BOOT_ROM)
        if has_boot != (self.boot_rom_size > 0):
            raise HeaderError(
                "system_flags boot-ROM bit must match boot_rom_size"
            )
        if self.boot_rom_size > 0:
            if self.boot_rom_role != BOOT_ROLE_SOC_INTERNAL:
                raise HeaderError(
                    "a boot ROM payload requires boot_rom_role soc_internal"
                )
        elif self.boot_rom_role != BOOT_ROLE_NONE:
            raise HeaderError(
                "boot_rom_role must be none when boot_rom_size is zero"
            )

        has_aux = bool(self.system_flags & SYSTEM_FLAG_AUX_ROM)
        if has_aux != (self.aux_rom_size > 0):
            raise HeaderError(
                "system_flags auxiliary-ROM bit must match aux_rom_size"
            )
        if self.aux_rom_size > 0:
            if self.aux_rom_role == AUX_ROLE_NONE:
                raise HeaderError(
                    "an auxiliary ROM payload requires a nonzero aux_rom_role"
                )
        elif self.aux_rom_role != AUX_ROLE_NONE:
            raise HeaderError(
                "aux_rom_role must be none when aux_rom_size is zero"
            )

    def validate(self) -> None:
        if self.version not in (VERSION, VERSION_SYSTEM):
            raise HeaderError(f"unsupported NSH version {self.version}")
        self._validate_common()
        if self.header_flags < 0 or self.header_flags > 0xFF:
            raise HeaderError("header_flags out of range")

        if self.version == VERSION:
            if self.header_size != HEADER_SIZE:
                raise HeaderError(
                    f"header_size must be {HEADER_SIZE} in version 1, "
                    f"got {self.header_size}"
                )
            if self.header_flags != 0:
                raise HeaderError("header_flags must be zero in version 1")
            if (
                self.system_flags != 0
                or self.rom_media != ROM_MEDIA_UNSPECIFIED
                or self.boot_rom_role != BOOT_ROLE_NONE
                or self.aux_rom_role != AUX_ROLE_NONE
                or self.boot_rom_size != 0
                or self.aux_rom_size != 0
            ):
                raise HeaderError(
                    "standalone system extension fields must be zero "
                    "in version 1"
                )
            self._validate_cartridge_fields()
            return

        if self.header_size != SYSTEM_HEADER_SIZE:
            raise HeaderError(
                f"header_size must be {SYSTEM_HEADER_SIZE} in version 2, "
                f"got {self.header_size}"
            )
        self._validate_system_fields()


@dataclass
class Image:
    header: Header
    trainer: bytes
    prg: bytes
    chr: bytes
    misc: bytes
    boot_rom: bytes = b""
    aux_rom: bytes = b""


def pack_header(header: Header) -> bytes:
    header.validate()
    size = HEADER_SIZE if header.version == VERSION else SYSTEM_HEADER_SIZE
    out = bytearray(size)
    out[0:4] = MAGIC
    out[4] = header.version
    out[5] = header.header_size
    out[6] = header.status & 0x0F
    out[7] = header.header_flags
    out[8:10] = header.mapper_id.to_bytes(2, "little")
    out[10] = header.variant
    out[11] = 0
    out[12:16] = header.prg_rom_size.to_bytes(4, "little")
    out[16:20] = header.chr_rom_size.to_bytes(4, "little")
    out[20] = header.prg_ram_sizes
    out[21] = header.chr_ram_sizes
    out[22] = header.cart_flags
    out[23] = header.timing & 0x03
    out[24] = header.console_type
    out[25] = header.console_flags
    out[26] = header.expansion_device
    out[27] = header.misc_roms & 0x03
    out[28:30] = header.old_mapper.to_bytes(2, "little")
    out[30] = header.old_submapper
    out[31] = header.old_format
    if header.version == VERSION_SYSTEM:
        out[32] = header.system_flags
        out[33] = header.rom_media
        out[34] = header.boot_rom_role
        out[35] = header.aux_rom_role
        out[36:40] = header.boot_rom_size.to_bytes(4, "little")
        out[40:44] = header.aux_rom_size.to_bytes(4, "little")
        # bytes 44..47 are reserved and remain zero
    return bytes(out)


def _parse_common_header(raw: bytes) -> Header:
    return Header(
        status=raw[6],
        mapper_id=int.from_bytes(raw[8:10], "little"),
        variant=raw[10],
        prg_rom_size=int.from_bytes(raw[12:16], "little"),
        chr_rom_size=int.from_bytes(raw[16:20], "little"),
        prg_ram_sizes=raw[20],
        chr_ram_sizes=raw[21],
        cart_flags=raw[22],
        timing=raw[23],
        console_type=raw[24],
        console_flags=raw[25],
        expansion_device=raw[26],
        misc_roms=raw[27],
        old_mapper=int.from_bytes(raw[28:30], "little"),
        old_submapper=raw[30],
        old_format=raw[31],
        version=raw[4],
        header_size=raw[5],
        header_flags=raw[7],
    )


def parse_header(data: bytes | bytearray | memoryview) -> Header:
    if len(data) < HEADER_SIZE:
        raise HeaderError("file is shorter than the 32-byte NSH header")
    raw = bytes(data[:HEADER_SIZE])
    if raw[0:4] != MAGIC:
        raise HeaderError("not an NSH file (bad magic)")
    version = raw[4]
    if version == VERSION:
        if raw[5] != HEADER_SIZE:
            raise HeaderError(f"header_size must be {HEADER_SIZE}, got {raw[5]}")
        if raw[6] & 0xF0:
            raise HeaderError("reserved status bits are set")
        if raw[7] != 0:
            raise HeaderError("header_flags must be zero in version 1")
        if raw[11] != 0:
            raise HeaderError("mapper_flags must be zero in version 1")
        if raw[22] & CART_RESERVED:
            raise HeaderError("reserved cart_flags bits are set")
        if raw[23] & 0xFC:
            raise HeaderError("reserved timing bits are set")
        if raw[27] & 0xFC:
            raise HeaderError("reserved misc_roms bits are set")
        header = _parse_common_header(raw)
        header.validate()
        return header

    if version == VERSION_SYSTEM:
        if len(data) < SYSTEM_HEADER_SIZE:
            raise HeaderError(
                "file is shorter than the 48-byte NSH system header"
            )
        raw = bytes(data[:SYSTEM_HEADER_SIZE])
        if raw[5] != SYSTEM_HEADER_SIZE:
            raise HeaderError(
                f"header_size must be {SYSTEM_HEADER_SIZE} in version 2, "
                f"got {raw[5]}"
            )
        if raw[6] & 0xF0:
            raise HeaderError("reserved status bits are set")
        if raw[7] & HEADER_FLAGS_RESERVED:
            raise HeaderError("reserved header_flags bits are set")
        if raw[11] != 0:
            raise HeaderError("mapper_flags must be zero in version 2")
        if raw[22] & CART_RESERVED:
            raise HeaderError("reserved cart_flags bits are set")
        if raw[23] & 0xFC:
            raise HeaderError("reserved timing bits are set")
        if raw[27] & 0xFC:
            raise HeaderError("reserved misc_roms bits are set")
        if any(raw[44:48]):
            raise HeaderError("reserved system header bytes are set")
        header = _parse_common_header(raw)
        header.system_flags = raw[32]
        header.rom_media = raw[33]
        header.boot_rom_role = raw[34]
        header.aux_rom_role = raw[35]
        header.boot_rom_size = int.from_bytes(raw[36:40], "little")
        header.aux_rom_size = int.from_bytes(raw[40:44], "little")
        header.validate()
        return header

    raise HeaderError(f"unsupported NSH version {version}")


def split_payload(
    data: bytes | bytearray | memoryview, header: Header
) -> tuple[bytes, bytes, bytes, bytes, bytes, bytes]:
    """Split a validated NSH file into trainer, PRG, CHR, misc, boot and aux."""
    header.validate()
    if len(data) < header.header_size:
        raise PayloadError("file is shorter than the declared header")

    if header.is_system_image:
        pos = header.header_size
        main_end = pos + header.prg_rom_size
        if len(data) < main_end:
            raise PayloadError(
                "system ROM is truncated: header declares "
                f"{header.prg_rom_size} bytes, "
                f"{max(0, len(data) - pos)} present"
            )
        main_rom = bytes(data[pos:main_end])
        pos = main_end

        boot_end = pos + header.boot_rom_size
        if len(data) < boot_end:
            raise PayloadError(
                "SoC boot ROM is truncated: header declares "
                f"{header.boot_rom_size} bytes, "
                f"{max(0, len(data) - pos)} present"
            )
        boot_rom = bytes(data[pos:boot_end])
        pos = boot_end

        aux_end = pos + header.aux_rom_size
        if len(data) < aux_end:
            raise PayloadError(
                "auxiliary ROM is truncated: header declares "
                f"{header.aux_rom_size} bytes, "
                f"{max(0, len(data) - pos)} present"
            )
        aux_rom = bytes(data[pos:aux_end])
        pos = aux_end
        if len(data) != pos:
            raise PayloadError(
                f"{len(data) - pos} undeclared trailing bytes after system payload"
            )
        return b"", main_rom, b"", b"", boot_rom, aux_rom

    pos = header.header_size
    if header.has_trainer:
        end = pos + TRAINER_SIZE
        if len(data) < end:
            raise PayloadError("declared 512-byte trainer is truncated")
        trainer = bytes(data[pos:end])
        pos = end
    else:
        trainer = b""

    prg_end = pos + header.prg_rom_size
    if len(data) < prg_end:
        raise PayloadError(
            f"PRG ROM is truncated: header declares {header.prg_rom_size} bytes, "
            f"{max(0, len(data) - pos)} present"
        )
    prg = bytes(data[pos:prg_end])
    pos = prg_end

    chr_end = pos + header.chr_rom_size
    if len(data) < chr_end:
        raise PayloadError(
            f"CHR ROM is truncated: header declares {header.chr_rom_size} bytes, "
            f"{max(0, len(data) - pos)} present"
        )
    chr_data = bytes(data[pos:chr_end])
    misc = bytes(data[chr_end:])

    if header.misc_roms == 0 and misc:
        raise PayloadError(
            f"{len(misc)} undeclared trailing bytes after CHR ROM"
        )
    if header.misc_roms > 0 and not misc:
        raise PayloadError("misc_roms is nonzero but the miscellaneous tail is empty")
    return trainer, prg, chr_data, misc, b"", b""


def parse_image(data: bytes | bytearray | memoryview) -> Image:
    header = parse_header(data)
    trainer, prg, chr_data, misc, boot_rom, aux_rom = split_payload(data, header)
    return Image(
        header=header,
        trainer=trainer,
        prg=prg,
        chr=chr_data,
        misc=misc,
        boot_rom=boot_rom,
        aux_rom=aux_rom,
    )


def build_image(
    header: Header,
    trainer: bytes = b"",
    prg: bytes = b"",
    chr: bytes = b"",
    misc: bytes = b"",
    boot_rom: bytes = b"",
    aux_rom: bytes = b"",
) -> bytes:
    header.validate()
    if header.is_system_image:
        if trainer or chr or misc:
            raise PayloadError(
                "standalone system images cannot carry trainer, CHR or misc data"
            )
        if len(prg) != header.prg_rom_size:
            raise PayloadError(
                f"system ROM length {len(prg)} does not match header size "
                f"{header.prg_rom_size}"
            )
        if header.has_trainer:
            raise PayloadError("standalone system images cannot set the trainer flag")
        if len(boot_rom) != header.boot_rom_size:
            raise PayloadError(
                f"SoC boot ROM length {len(boot_rom)} does not match header size "
                f"{header.boot_rom_size}"
            )
        if len(aux_rom) != header.aux_rom_size:
            raise PayloadError(
                f"auxiliary ROM length {len(aux_rom)} does not match header size "
                f"{header.aux_rom_size}"
            )
        return pack_header(header) + prg + boot_rom + aux_rom

    if boot_rom or aux_rom:
        raise PayloadError(
            "system ROM regions supplied for a version 1 cartridge image"
        )
    if header.has_trainer:
        if len(trainer) != TRAINER_SIZE:
            raise PayloadError(
                f"trainer flag is set but trainer is {len(trainer)} bytes, "
                f"expected {TRAINER_SIZE}"
            )
    elif trainer:
        raise PayloadError("trainer data supplied but trainer flag is clear")
    if len(prg) != header.prg_rom_size:
        raise PayloadError(
            f"PRG length {len(prg)} does not match header size "
            f"{header.prg_rom_size}"
        )
    if len(chr) != header.chr_rom_size:
        raise PayloadError(
            f"CHR length {len(chr)} does not match header size "
            f"{header.chr_rom_size}"
        )
    if header.misc_roms == 0 and misc:
        raise PayloadError("miscellaneous data supplied but misc_roms is zero")
    if header.misc_roms > 0 and not misc:
        raise PayloadError("misc_roms is nonzero but no miscellaneous data was supplied")
    return pack_header(header) + trainer + prg + chr + misc
