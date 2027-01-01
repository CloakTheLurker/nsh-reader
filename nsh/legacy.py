"""iNES 1.0 / NES 2.0 legacy header reader and NES 2.0 exporter."""

from __future__ import annotations

from dataclasses import dataclass

from .header import (
    CONSOLE_MAX,
    CONSOLE_VS,
    CART_BATTERY,
    CART_HARDWIRED_MIRRORING,
    CART_TRAINER,
    ConversionError,
    Header,
    MAX_EXPANSION_DEVICE,
    NshError,
    TRAINER_SIZE,
)

INES_MAGIC = b"NES\x1a"
INES_HEADER_SIZE = 16
MAX_MAPPER = 0xFFF
MAX_SUBMAPPER = 0x0F


class LegacyError(NshError):
    """The legacy iNES/NES 2.0 image is malformed or unsupported."""


@dataclass
class LegacyHeader:
    version: int
    mapper: int
    submapper: int
    prg_rom_size: int
    chr_rom_size: int
    prg_ram_sizes: int
    chr_ram_sizes: int
    cart_flags: int
    timing: int
    console_type: int
    console_flags: int
    expansion_device: int
    misc_roms: int


def decode_ines_size(value12: int, unit: int) -> int:
    """Decode a 12-bit NES 2.0 PRG/CHR size field into bytes."""
    if (value12 >> 8) == 0x0F:
        exponent = (value12 >> 2) & 0x3F
        multiplier = (value12 & 0x03) * 2 + 1
        return (1 << exponent) * multiplier
    return value12 * unit


def encode_ines_size(size: int, unit: int) -> int:
    """Encode an exact byte size as a 12-bit NES 2.0 size field.

    Raises ConversionError when the size has no NES 2.0 representation.
    """
    if size < 0:
        raise ConversionError(f"negative ROM size {size}")
    if size == 0:
        return 0
    if size % unit == 0:
        units = size // unit
        if units <= 0xEFF:
            return units
    odd = size
    exponent = 0
    while odd % 2 == 0:
        odd //= 2
        exponent += 1
    if odd not in (1, 3, 5, 7) or exponent > 63:
        raise ConversionError(
            f"ROM size {size} bytes has no NES 2.0 size encoding "
            f"(not a multiple of {unit} bytes and not 2^E * 1/3/5/7)"
        )
    return 0xF00 | (exponent << 2) | ((odd - 1) // 2)


def parse_ines_header(
    data: bytes | bytearray | memoryview,
) -> LegacyHeader:
    """Parse a 16-byte iNES 1.0/NES 2.0 header without its payload."""
    if len(data) < INES_HEADER_SIZE:
        raise LegacyError("file is shorter than the 16-byte iNES header")
    raw = bytes(data[:INES_HEADER_SIZE])
    if raw[0:4] != INES_MAGIC:
        raise LegacyError("not an iNES/NES 2.0 file (bad magic)")

    version = 2 if (raw[7] & 0x0C) == 0x08 else 1
    cart_flags = raw[6] & 0x0F

    if version == 2:
        if raw[12] & 0xFC:
            raise LegacyError("reserved NES 2.0 timing bits are set")
        if raw[14] & 0xFC:
            raise LegacyError("reserved NES 2.0 miscellaneous ROM bits are set")
        if raw[15] & 0x80:
            raise LegacyError("NES 2.0 byte 15 high bit is set")
        if raw[15] > MAX_EXPANSION_DEVICE:
            raise LegacyError(
                f"NES 2.0 expansion device 0x{raw[15]:02X} is above "
                f"0x{MAX_EXPANSION_DEVICE:02X}"
            )

        mapper = ((raw[6] >> 4) & 0x0F) | (raw[7] & 0xF0) | ((raw[8] & 0x0F) << 8)
        submapper = (raw[8] >> 4) & 0x0F
        prg_value = raw[4] | ((raw[9] & 0x0F) << 8)
        chr_value = raw[5] | (((raw[9] >> 4) & 0x0F) << 8)
        prg_size = decode_ines_size(prg_value, 16 * 1024)
        chr_size = decode_ines_size(chr_value, 8 * 1024)
        if prg_size > 0xFFFFFFFF or chr_size > 0xFFFFFFFF:
            raise LegacyError("NES 2.0 ROM size exceeds the NSH v1 32-bit size")
        prg_ram_sizes = raw[10]
        chr_ram_sizes = raw[11]
        timing = raw[12] & 0x03
        misc_roms = raw[14] & 0x03
        expansion_device = raw[15]

        base = raw[7] & 0x03
        if base == 3:
            console_type = raw[13] & 0x0F
            if not 3 <= console_type <= CONSOLE_MAX:
                raise LegacyError(
                    f"support for NES 2.0 extended console type {console_type} "
                    "is not defined"
                )
            console_flags = 0
        else:
            console_type = base
            if base == CONSOLE_VS:
                console_flags = raw[13]
            elif raw[13] != 0:
                raise LegacyError(
                    "NES 2.0 byte 13 must be zero for this console type"
                )
            else:
                console_flags = 0
    else:
        mapper = ((raw[6] >> 4) & 0x0F) | (raw[7] & 0xF0)
        submapper = 0
        prg_size = raw[4] * 16 * 1024
        chr_size = raw[5] * 8 * 1024
        prg_ram_sizes = 0x70 if (cart_flags & CART_BATTERY) else 0
        chr_ram_sizes = 0x07 if chr_size == 0 else 0
        timing = 0
        expansion_device = 0
        misc_roms = 0
        base = raw[7] & 0x03
        if base > 2:
            raise LegacyError("iNES 1.0 header has invalid console bits 3")
        console_type = base
        console_flags = 0

    return LegacyHeader(
        version=version,
        mapper=mapper,
        submapper=submapper,
        prg_rom_size=prg_size,
        chr_rom_size=chr_size,
        prg_ram_sizes=prg_ram_sizes,
        chr_ram_sizes=chr_ram_sizes,
        cart_flags=cart_flags,
        timing=timing,
        console_type=console_type,
        console_flags=console_flags,
        expansion_device=expansion_device,
        misc_roms=misc_roms,
    )


def parse_ines(
    data: bytes | bytearray | memoryview,
) -> tuple[LegacyHeader, bytes, bytes, bytes, bytes]:
    """Parse an iNES 1.0/NES 2.0 image and return header and payload parts."""
    header = parse_ines_header(data)
    cart_flags = header.cart_flags
    prg_size = header.prg_rom_size
    chr_size = header.chr_rom_size
    misc_roms = header.misc_roms
    pos = INES_HEADER_SIZE
    if cart_flags & CART_TRAINER:
        end = pos + TRAINER_SIZE
        if len(data) < end:
            raise LegacyError("declared 512-byte trainer is truncated")
        trainer = bytes(data[pos:end])
        pos = end
    else:
        trainer = b""

    prg_end = pos + prg_size
    if len(data) < prg_end:
        raise LegacyError(
            f"PRG ROM is truncated: header declares {prg_size} bytes, "
            f"{max(0, len(data) - pos)} present"
        )
    prg = bytes(data[pos:prg_end])
    pos = prg_end

    chr_end = pos + chr_size
    if len(data) < chr_end:
        raise LegacyError(
            f"CHR ROM is truncated: header declares {chr_size} bytes, "
            f"{max(0, len(data) - pos)} present"
        )
    chr_data = bytes(data[pos:chr_end])
    misc = bytes(data[chr_end:])

    if misc_roms == 0 and misc:
        raise LegacyError(f"{len(misc)} undeclared trailing bytes after CHR ROM")
    if misc_roms > 0 and not misc:
        raise LegacyError("miscellaneous ROM count is nonzero but tail is empty")

    return header, trainer, prg, chr_data, misc


def build_ines(
    header: Header,
    trainer: bytes = b"",
    prg: bytes = b"",
    chr: bytes = b"",
    misc: bytes = b"",
    old_mapper: int | None = None,
    old_submapper: int | None = None,
) -> bytes:
    """Export an NSH image as NES 2.0.

    old_mapper/old_submapper must be supplied by the caller (from the
    registry alias or from a legacy-escape header).
    """
    header.validate()
    if header.is_system_image:
        raise ConversionError(
            "standalone plug-and-play system images have no iNES/NES 2.0 form"
        )
    if old_mapper is None or old_submapper is None:
        raise ConversionError("a legacy mapper alias is required for export")
    if not 0 <= old_mapper <= MAX_MAPPER:
        raise ConversionError(f"legacy mapper {old_mapper} is outside 0-4095")
    if not 0 <= old_submapper <= MAX_SUBMAPPER:
        raise ConversionError(
            f"legacy submapper {old_submapper} is outside 0-15"
        )
    if header.hardwired_mirroring:
        raise ConversionError(
            "cart_flags bit 4 (hardwired mirroring) has no NES 2.0 form"
        )

    if header.has_trainer:
        if len(trainer) != TRAINER_SIZE:
            raise ConversionError(
                f"trainer flag is set but trainer is {len(trainer)} bytes"
            )
    elif trainer:
        raise ConversionError("trainer data supplied but trainer flag is clear")
    if len(prg) != header.prg_rom_size:
        raise ConversionError(
            f"PRG length {len(prg)} does not match header size "
            f"{header.prg_rom_size}"
        )
    if len(chr) != header.chr_rom_size:
        raise ConversionError(
            f"CHR length {len(chr)} does not match header size "
            f"{header.chr_rom_size}"
        )
    if header.misc_roms == 0 and misc:
        raise ConversionError("miscellaneous data supplied but misc_roms is zero")
    if header.misc_roms > 0 and not misc:
        raise ConversionError("misc_roms is nonzero but no miscellaneous data was supplied")

    prg_value = encode_ines_size(header.prg_rom_size, 16 * 1024)
    chr_value = encode_ines_size(header.chr_rom_size, 8 * 1024)

    if header.console_type <= 2:
        base = header.console_type
        byte13 = header.console_flags if header.console_type == CONSOLE_VS else 0
    else:
        base = 3
        byte13 = header.console_type

    out = bytearray(INES_HEADER_SIZE)
    out[0:4] = INES_MAGIC
    out[4] = prg_value & 0xFF
    out[5] = chr_value & 0xFF
    out[6] = ((old_mapper & 0x0F) << 4) | (header.cart_flags & 0x0F)
    out[7] = (old_mapper & 0xF0) | 0x08 | base
    out[8] = ((old_submapper & 0x0F) << 4) | ((old_mapper >> 8) & 0x0F)
    out[9] = (((chr_value >> 8) & 0x0F) << 4) | ((prg_value >> 8) & 0x0F)
    out[10] = header.prg_ram_sizes
    out[11] = header.chr_ram_sizes
    out[12] = header.timing & 0x03
    out[13] = byte13
    out[14] = header.misc_roms & 0x03
    out[15] = header.expansion_device
    return bytes(out) + trainer + prg + chr + misc
