"""Conversion between legacy iNES/NES 2.0 and NSH."""

from __future__ import annotations

from .header import (
    CART_BATTERY,
    CART_FOUR_SCREEN,
    CART_MIRRORING,
    CART_TRAINER,
    ConversionError,
    Header,
    Status,
    build_image,
    parse_image,
)
from .legacy import build_ines, parse_ines
from .registry import MapperEntry, Registry


def ines_to_nsh(
    data: bytes | bytearray | memoryview, registry: Registry
) -> bytes:
    legacy, trainer, prg, chr_data, misc = parse_ines(data)
    payload = trainer + prg + chr_data + misc
    entry: MapperEntry | None = registry.resolve_firmware(payload)
    if entry is None:
        entry = registry.resolve_old(legacy.mapper, legacy.submapper, legacy)
    if entry is not None:
        registry.validate_misc_roms(entry, legacy.misc_roms, len(misc))
        status, mapper_id, variant = entry.key
    else:
        status = int(Status.LEGACY_ESCAPE)
        mapper_id = legacy.mapper
        variant = legacy.submapper

    old_mapper = legacy.mapper
    old_submapper = legacy.submapper
    if legacy.version == 1:
        old_submapper = 0

    header = Header(
        status=status,
        mapper_id=mapper_id,
        variant=variant,
        prg_rom_size=legacy.prg_rom_size,
        chr_rom_size=legacy.chr_rom_size,
        prg_ram_sizes=legacy.prg_ram_sizes,
        chr_ram_sizes=legacy.chr_ram_sizes,
        cart_flags=legacy.cart_flags
        & (CART_MIRRORING | CART_BATTERY | CART_TRAINER | CART_FOUR_SCREEN),
        timing=legacy.timing,
        console_type=legacy.console_type,
        console_flags=legacy.console_flags,
        expansion_device=legacy.expansion_device,
        misc_roms=legacy.misc_roms,
        old_mapper=old_mapper,
        old_submapper=old_submapper,
        old_format=legacy.version,
    )
    return build_image(header, trainer, prg, chr_data, misc)


def nsh_to_ines(
    data: bytes | bytearray | memoryview, registry: Registry
) -> bytes:
    image = parse_image(data)
    header = image.header
    if header.is_system_image:
        raise ConversionError(
            "standalone plug-and-play system images have no iNES/NES 2.0 form"
        )
    if header.status == Status.LEGACY_ESCAPE:
        old_mapper = header.mapper_id
        old_submapper = header.variant
    else:
        entry = registry.entry_for_key(
            header.status, header.mapper_id, header.variant
        )
        if entry is None:
            raise ConversionError(
                "NSH key "
                f"(status={header.status}, id=0x{header.mapper_id:04X}, "
                f"variant={header.variant}) has no registry entry"
            )
        registry.validate_misc_roms(entry, header.misc_roms, len(image.misc))
        if entry.is_firmware:
            raise ConversionError(
                f"board {entry.name!r} is a firmware/BIOS image and has "
                "no NES 2.0 game form"
            )
        alias = registry.alias_for_key(
            header.status, header.mapper_id, header.variant
        )
        if alias is None:
            raise ConversionError(
                f"board {entry.name!r} has no exact legacy iNES/NES 2.0 alias"
            )
        old_mapper = alias.old_mapper
        old_submapper = alias.old_submapper
    return build_ines(
        header,
        image.trainer,
        image.prg,
        image.chr,
        image.misc,
        old_mapper=old_mapper,
        old_submapper=old_submapper,
    )
