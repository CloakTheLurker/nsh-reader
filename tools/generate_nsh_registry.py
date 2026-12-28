#!/usr/bin/env python3
"""Generate NshRegistryData.cs from the NSH mapper and standalone system tables."""

from __future__ import annotations

import csv
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
REGISTRY = ROOT / "registry"
OUTPUT = ROOT / "src" / "NshRegistryData.cs"

MAPPER_COLUMNS = [
    "status",
    "id",
    "variant",
    "name",
    "family",
    "manufacturer",
    "regions",
    "confidence",
    "image_role",
    "handler",
    "required_console",
    "misc_rom_size",
    "hardwired_mirroring",
    "direct_dispatch",
]

SYSTEM_COLUMNS = [
    "status",
    "id",
    "variant",
    "rom_media",
    "boot_rom_roles",
    "boot_rom_sizes",
    "aux_rom_roles",
    "aux_rom_sizes",
    "banking",
    "protection",
    "mame_config",
]


def cs_string(value: str) -> str:
    escaped = (
        value.replace("\\", "\\\\")
        .replace('"', '\\"')
        .replace("\r", "\\r")
        .replace("\n", "\\n")
    )
    return f'"{escaped}"'


def parse_int(value: str) -> int:
    return int(value.strip(), 0)


def read_rows(filename: str, required: list[str]) -> list[dict[str, str]]:
    path = REGISTRY / filename
    with path.open("r", encoding="ascii", newline="") as handle:
        reader = csv.DictReader(handle, delimiter="\t")
        if reader.fieldnames is None or any(
            column not in reader.fieldnames for column in required
        ):
            raise SystemExit(f"{filename}: missing required columns")
        rows = []
        for row in reader:
            rows.append({key: (value or "").strip() for key, value in row.items()})
    return rows


def main() -> None:
    mappers = read_rows("mappers.tsv", MAPPER_COLUMNS)
    systems = read_rows("systems.tsv", SYSTEM_COLUMNS)

    lines = [
        "// Generated from registry/mappers.tsv and registry/systems.tsv.",
        "// Do not edit by hand; run tools/generate_nsh_registry.py.",
        "namespace NshReader",
        "{",
        "    internal static class NshRegistryData",
        "    {",
        "        internal static readonly NshRegistryEntry[] MapperEntries = new NshRegistryEntry[]",
        "        {",
    ]
    for row in sorted(
        mappers,
        key=lambda item: (
            parse_int(item["status"]),
            parse_int(item["id"]),
            parse_int(item["variant"]),
        ),
    ):
        fields = [
            str(parse_int(row["status"])),
            str(parse_int(row["id"])),
            str(parse_int(row["variant"])),
            cs_string(row["name"]),
            cs_string(row["family"]),
            cs_string(row["manufacturer"]),
            cs_string(row["regions"]),
            cs_string(row["confidence"]),
            cs_string(row["image_role"]),
            cs_string(row["handler"]),
            cs_string(row["required_console"]),
            str(parse_int(row["misc_rom_size"])),
            cs_string(row["hardwired_mirroring"]),
            "true" if row["direct_dispatch"] == "1" else "false",
        ]
        lines.append("            new NshRegistryEntry(" + ", ".join(fields) + "),")
    lines.extend(
        [
            "        };",
            "",
            "        internal static readonly NshSystemProfile[] SystemProfiles = new NshSystemProfile[]",
            "        {",
        ]
    )
    for row in sorted(
        systems,
        key=lambda item: (
            parse_int(item["status"]),
            parse_int(item["id"]),
            parse_int(item["variant"]),
        ),
    ):
        fields = [
            str(parse_int(row["status"])),
            str(parse_int(row["id"])),
            str(parse_int(row["variant"])),
            cs_string(row["rom_media"]),
            cs_string(row["boot_rom_roles"]),
            cs_string(row["boot_rom_sizes"]),
            cs_string(row["aux_rom_roles"]),
            cs_string(row["aux_rom_sizes"]),
            cs_string(row["banking"]),
            cs_string(row["protection"]),
            cs_string(row["mame_config"]),
        ]
        lines.append("            new NshSystemProfile(" + ", ".join(fields) + "),")
    lines.extend(
        [
            "        };",
            "    }",
            "}",
            "",
        ]
    )
    OUTPUT.write_text("\n".join(lines), encoding="ascii", newline="\r\n")
    print(
        f"wrote {OUTPUT.name}: {len(mappers)} mapper entries, "
        f"{len(systems)} system profiles"
    )


if __name__ == "__main__":
    main()
