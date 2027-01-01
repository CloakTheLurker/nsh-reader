"""Pack and unpack NSH version 2 standalone plug-and-play system images."""

from __future__ import annotations

from .header import (
    AUX_ROLE_BY_NAME,
    AUX_ROLE_NONE,
    AUX_ROLE_PROTECTION,
    BOOT_ROLE_BY_NAME,
    BOOT_ROLE_NONE,
    BOOT_ROLE_SOC_INTERNAL,
    HEADER_FLAG_SYSTEM,
    Image,
    PayloadError,
    ROM_MEDIA_BY_NAME,
    ROM_MEDIA_MAX,
    ROM_MEDIA_UNSPECIFIED,
    SYSTEM_FLAG_AUX_ROM,
    SYSTEM_FLAG_BOOT_ROM,
    SYSTEM_HEADER_SIZE,
    VERSION_SYSTEM,
    ConversionError,
    Header,
    build_image,
    parse_image,
)
from .registry import Registry


def _console_choices(rule: str) -> set[int] | None:
    if rule == "any":
        return None
    return {int(part, 0) for part in rule.split(";")}


def _allowed_roles(rule: str, mapping: dict[str, int]) -> set[int]:
    if rule == "any":
        return set(mapping.values())
    return {mapping[name] for name in rule.split(";")}


def _pick_single(values: set[int], description: str) -> int:
    if len(values) == 1:
        return next(iter(values))
    raise ConversionError(
        f"cannot infer {description}; specify it explicitly "
        f"(choices: {', '.join(str(value) for value in sorted(values))})"
    )


def pack_system_image(
    main_rom: bytes | bytearray | memoryview,
    registry: Registry,
    *,
    key: tuple[int, int, int] | None = None,
    mame_config: str | None = None,
    console_type: int | None = None,
    timing: int = 0,
    rom_media: int | None = None,
    boot_rom: bytes | bytearray | memoryview = b"",
    boot_rom_role: int | None = None,
    aux_rom: bytes | bytearray | memoryview = b"",
    aux_rom_role: int | None = None,
) -> bytes:
    """Build an NSH version 2 standalone system image from raw ROM regions."""
    main_bytes = bytes(main_rom)
    boot_bytes = bytes(boot_rom)
    aux_bytes = bytes(aux_rom)
    if not main_bytes:
        raise PayloadError("standalone system image main ROM must not be empty")
    if (key is None) == (mame_config is None):
        raise ConversionError(
            "specify exactly one of a canonical key or a MAME config name"
        )

    if mame_config is not None:
        profile = registry.system_profile_for_mame_config(mame_config)
        if profile is None:
            raise ConversionError(
                f"unknown standalone MAME config {mame_config!r}"
            )
        entry = registry.entry_for_key(
            profile.status, profile.id, profile.variant
        )
        if entry is None:
            raise ConversionError(
                f"system profile {mame_config!r} points to an unknown key"
            )
    else:
        assert key is not None
        entry = registry.entry_for_key(*key)
        if entry is None:
            raise ConversionError(
                "canonical key "
                f"(status={key[0]}, id=0x{key[1]:04X}, variant={key[2]}) "
                "has no registry entry"
            )
        profile = registry.system_profile_for_key(*key)
        if profile is None:
            raise ConversionError(
                f"board {entry.name!r} has no standalone system profile"
            )

    if console_type is None:
        choices = _console_choices(entry.required_console)
        if choices is None:
            raise ConversionError(
                f"board {entry.name!r} accepts any system console type; "
                "specify console_type explicitly"
            )
        console_type = _pick_single(choices, "console_type")

    if rom_media is None:
        if profile.rom_media == "any":
            rom_media = ROM_MEDIA_UNSPECIFIED
        else:
            names = profile.rom_media.split(";")
            values = {ROM_MEDIA_BY_NAME[name] for name in names}
            if ROM_MEDIA_UNSPECIFIED in values:
                rom_media = ROM_MEDIA_UNSPECIFIED
            else:
                rom_media = _pick_single(values, "rom_media")
    if not 0 <= rom_media <= ROM_MEDIA_MAX:
        raise ConversionError(f"invalid rom_media value {rom_media}")

    if boot_bytes:
        if boot_rom_role is None:
            roles = _allowed_roles(profile.boot_rom_roles, BOOT_ROLE_BY_NAME)
            roles.discard(BOOT_ROLE_NONE)
            if roles:
                boot_rom_role = _pick_single(roles, "boot_rom_role")
            else:
                # Only one nonzero boot role exists; use it so the registry
                # profile validator can report the disallowed size/role.
                boot_rom_role = BOOT_ROLE_SOC_INTERNAL
        elif boot_rom_role == BOOT_ROLE_NONE:
            raise ConversionError(
                "boot ROM data was supplied with boot_rom_role none"
            )
    else:
        if boot_rom_role not in (None, BOOT_ROLE_NONE):
            raise ConversionError(
                "boot_rom_role was set but no boot ROM data was supplied"
            )
        boot_rom_role = BOOT_ROLE_NONE

    if aux_bytes:
        if aux_rom_role is None:
            roles = _allowed_roles(profile.aux_rom_roles, AUX_ROLE_BY_NAME)
            roles.discard(AUX_ROLE_NONE)
            if roles:
                aux_rom_role = _pick_single(roles, "aux_rom_role")
            else:
                # Use protection as a deterministic default; the registry
                # profile validator reports that the role/size is not allowed.
                aux_rom_role = AUX_ROLE_PROTECTION
        elif aux_rom_role == AUX_ROLE_NONE:
            raise ConversionError(
                "auxiliary ROM data was supplied with aux_rom_role none"
            )
    else:
        if aux_rom_role not in (None, AUX_ROLE_NONE):
            raise ConversionError(
                "aux_rom_role was set but no auxiliary ROM data was supplied"
            )
        aux_rom_role = AUX_ROLE_NONE

    system_flags = 0
    if boot_bytes:
        system_flags |= SYSTEM_FLAG_BOOT_ROM
    if aux_bytes:
        system_flags |= SYSTEM_FLAG_AUX_ROM

    header = Header(
        status=entry.status,
        mapper_id=entry.id,
        variant=entry.variant,
        prg_rom_size=len(main_bytes),
        timing=timing,
        console_type=console_type,
        version=VERSION_SYSTEM,
        header_size=SYSTEM_HEADER_SIZE,
        header_flags=HEADER_FLAG_SYSTEM,
        system_flags=system_flags,
        rom_media=rom_media,
        boot_rom_role=boot_rom_role,
        aux_rom_role=aux_rom_role,
        boot_rom_size=len(boot_bytes),
        aux_rom_size=len(aux_bytes),
    )
    header.validate()
    registry.validate_system_header(header)
    return build_image(
        header,
        prg=main_bytes,
        boot_rom=boot_bytes,
        aux_rom=aux_bytes,
    )


def parse_system_image(
    data: bytes | bytearray | memoryview,
    registry: Registry | None = None,
) -> Image:
    """Parse a standalone system image and optionally check its profile."""
    image = parse_image(data)
    if not image.header.is_system_image:
        raise ConversionError("file is not a standalone NSH system image")
    if registry is not None:
        registry.validate_system_header(image.header)
    return image
