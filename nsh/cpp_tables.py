"""Generate C++ registry tables from the checked TSV registry."""

from __future__ import annotations

from pathlib import Path

from .registry import Registry

GENERATED_RELATIVE_PATH = Path("generated") / "nsh_registry_tables.hpp"


def generated_path_for(registry: Registry) -> Path:
    """Return the checked generated C++ table path for a registry."""
    return registry.path.resolve().parent / GENERATED_RELATIVE_PATH


def _cpp_string(value: str) -> str:
    escaped = (
        value.replace("\\", "\\\\")
        .replace('"', '\\"')
        .replace("\n", "\\n")
        .replace("\r", "\\r")
    )
    return f'"{escaped}"'


def render_cpp_tables(registry: Registry) -> str:
    """Render deterministic C++ tables for the registry contents."""
    lines = [
        "/* Generated from registry/mappers.tsv and registry/legacy.tsv. */",
        "/* Do not edit by hand; regenerate with `python3 -m nsh generate-cpp`. */",
        "#ifndef NSH_REGISTRY_TABLES_HPP",
        "#define NSH_REGISTRY_TABLES_HPP",
        "",
        "#include <cstddef>",
        "#include <cstdint>",
        "",
        "namespace nsh_registry {",
        "",
        "struct MapperEntry {",
        "    std::uint8_t status;",
        "    std::uint16_t id;",
        "    std::uint8_t variant;",
        "    const char* name;",
        "    const char* family;",
        "    const char* manufacturer;",
        "    const char* regions;",
        "    const char* confidence;",
        "    const char* image_role;",
        "    const char* handler;",
        "    const char* required_console;",
        "    const char* bus_conflicts;",
        "    const char* prg_memory;",
        "    const char* chr_memory;",
        "    const char* irq;",
        "    const char* audio;",
        "    std::uint64_t misc_rom_size;",
        "    const char* hardwired_mirroring;",
        "    bool direct_dispatch;",
        "    const char* allocated;",
        "    const char* superseded_by;",
        "    bool no_reuse;",
        "};",
        "",
        "struct LegacyAlias {",
        "    std::uint16_t old_mapper;",
        "    std::uint8_t old_submapper;",
        "    std::uint8_t old_format;",
        "    std::uint8_t status;",
        "    std::uint16_t id;",
        "    std::uint8_t variant;",
        "    bool primary;",
        "    const char* confidence;",
        "    const char* match_prg_rom;",
        "    const char* match_chr_rom;",
        "    const char* match_console;",
        "};",
        "",
        "struct FirmwareSignature {",
        "    std::uint8_t status;",
        "    std::uint16_t id;",
        "    std::uint8_t variant;",
        "    const char* source;",
        "    std::uint64_t payload_size;",
        "    const char* payload_sha256;",
        "};",
        "",
        "struct SystemProfile {",
        "    std::uint8_t status;",
        "    std::uint16_t id;",
        "    std::uint8_t variant;",
        "    const char* rom_media;",
        "    const char* boot_rom_roles;",
        "    const char* boot_rom_sizes;",
        "    const char* aux_rom_roles;",
        "    const char* aux_rom_sizes;",
        "    const char* banking;",
        "    const char* protection;",
        "    const char* mame_config;",
        "};",
        "",
        "inline constexpr MapperEntry kMapperEntries[] = {",
    ]
    for entry in sorted(registry.entries.values(), key=lambda item: item.key):
        fields = [
            str(entry.status),
            f"0x{entry.id:04X}",
            str(entry.variant),
            _cpp_string(entry.name),
            _cpp_string(entry.family),
            _cpp_string(entry.manufacturer),
            _cpp_string(entry.regions),
            _cpp_string(entry.confidence),
            _cpp_string(entry.image_role),
            _cpp_string(entry.handler),
            _cpp_string(entry.required_console),
            _cpp_string(entry.bus_conflicts),
            _cpp_string(entry.prg_memory),
            _cpp_string(entry.chr_memory),
            _cpp_string(entry.irq),
            _cpp_string(entry.audio),
            str(entry.misc_rom_size),
            _cpp_string(entry.hardwired_mirroring),
            "true" if entry.direct_dispatch else "false",
            _cpp_string(entry.allocated),
            _cpp_string(entry.superseded_by),
            "true" if entry.no_reuse else "false",
        ]
        lines.append("    {" + ", ".join(fields) + "},")
    lines.extend([
        "};",
        "",
        "inline constexpr LegacyAlias kLegacyAliases[] = {",
    ])
    for alias in sorted(
        registry.aliases,
        key=lambda item: (item.old_mapper, item.old_submapper, item.old_format),
    ):
        fields = [
            str(alias.old_mapper),
            str(alias.old_submapper),
            str(alias.old_format),
            str(alias.status),
            f"0x{alias.id:04X}",
            str(alias.variant),
            "true" if alias.primary else "false",
            _cpp_string(alias.confidence),
            _cpp_string(alias.match_prg_rom),
            _cpp_string(alias.match_chr_rom),
            _cpp_string(alias.match_console),
        ]
        lines.append("    {" + ", ".join(fields) + "},")
    lines.extend([
        "};",
        "",
        "inline constexpr FirmwareSignature kFirmwareSignatures[] = {",
    ])
    for signature in sorted(
        registry.firmware_signatures,
        key=lambda item: (
            item.payload_size,
            item.payload_sha256,
            item.key,
        ),
    ):
        fields = [
            str(signature.status),
            f"0x{signature.id:04X}",
            str(signature.variant),
            _cpp_string(signature.source),
            str(signature.payload_size),
            _cpp_string(signature.payload_sha256),
        ]
        lines.append("    {" + ", ".join(fields) + "},")
    lines.extend([
        "};",
        "",
        "inline constexpr SystemProfile kSystemProfiles[] = {",
    ])
    for profile in sorted(
        registry.system_profiles.values(),
        key=lambda item: item.key,
    ):
        fields = [
            str(profile.status),
            f"0x{profile.id:04X}",
            str(profile.variant),
            _cpp_string(profile.rom_media),
            _cpp_string(profile.boot_rom_roles),
            _cpp_string(profile.boot_rom_sizes),
            _cpp_string(profile.aux_rom_roles),
            _cpp_string(profile.aux_rom_sizes),
            _cpp_string(profile.banking),
            _cpp_string(profile.protection),
            _cpp_string(profile.mame_config),
        ]
        lines.append("    {" + ", ".join(fields) + "},")
    lines.extend([
        "};",
        "",
        "inline constexpr std::size_t kMapperEntryCount =",
        "    sizeof(kMapperEntries) / sizeof(kMapperEntries[0]);",
        "inline constexpr std::size_t kLegacyAliasCount =",
        "    sizeof(kLegacyAliases) / sizeof(kLegacyAliases[0]);",
        "inline constexpr std::size_t kFirmwareSignatureCount =",
        "    sizeof(kFirmwareSignatures) / sizeof(kFirmwareSignatures[0]);",
        "inline constexpr std::size_t kSystemProfileCount =",
        "    sizeof(kSystemProfiles) / sizeof(kSystemProfiles[0]);",
        "",
        "}  // namespace nsh_registry",
        "",
        "#endif  // NSH_REGISTRY_TABLES_HPP",
        "",
    ])
    return "\n".join(lines)


def write_cpp_tables(registry: Registry, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(render_cpp_tables(registry), encoding="ascii", newline="\n")
