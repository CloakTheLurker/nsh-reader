"""Canonical NSH mapper registry and legacy iNES alias table."""

from __future__ import annotations

import csv
import hashlib
from dataclasses import dataclass
from datetime import date
from pathlib import Path

from .header import (
    AUX_ROLE_BY_NAME,
    AUX_ROLE_NAMES,
    BOOT_ROLE_BY_NAME,
    BOOT_ROLE_NAMES,
    Header,
    NshError,
    ROM_MEDIA_BY_NAME,
    ROM_MEDIA_NAMES,
    SYSTEM_CONSOLE_TYPES,
    Status,
    VERSION_SYSTEM,
)

MAPPER_COLUMNS = [
    "status",
    "id",
    "variant",
    "name",
    "family",
    "manufacturer",
    "regions",
    "confidence",
    "evidence",
    "notes",
    "image_role",
    "handler",
    "required_console",
    "bus_conflicts",
    "prg_memory",
    "chr_memory",
    "irq",
    "audio",
    "misc_rom_size",
    "hardwired_mirroring",
    "direct_dispatch",
    "allocated",
    "superseded_by",
    "no_reuse",
]
LEGACY_COLUMNS = [
    "old_mapper",
    "old_submapper",
    "old_format",
    "status",
    "id",
    "variant",
    "primary",
    "confidence",
    "evidence",
    "notes",
    "match_prg_rom",
    "match_chr_rom",
    "match_console",
]
FIRMWARE_COLUMNS = [
    "status",
    "id",
    "variant",
    "source",
    "payload_size",
    "payload_sha256",
    "notes",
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
    "notes",
]
CONFIDENCE_VALUES = {"confirmed", "provisional"}
IMAGE_ROLE_VALUES = {"game", "firmware"}
BUS_CONFLICT_VALUES = {"none", "and", "board"}
PRG_MEMORY_VALUES = {"rom", "rom+ram", "board"}
CHR_MEMORY_VALUES = {"rom", "ram", "either", "board"}
IRQ_VALUES = {"none", "yes", "board"}
AUDIO_VALUES = {
    "none",
    "board",
    "fds",
    "lpc",
    "vrc6",
    "vrc7",
    "n163",
    "ym2413",
    "cassette",
    "pcm",
    "um5100",
}
HARDWIRED_MIRRORING_VALUES = {"yes", "no", "board"}
PROVISIONAL_LOAD_POLICY = "warn"


def parse_canonical_key(value: str) -> tuple[int, int, int] | None:
    """Parse a `status:id:variant` key, or return None for an empty string."""
    value = value.strip()
    if not value:
        return None
    parts = value.split(":")
    if len(parts) != 3:
        raise ValueError(f"expected status:id:variant, got {value!r}")
    status, ident, variant = (int(part, 0) for part in parts)
    if not 0 <= status <= 6:
        raise ValueError(f"status {status} is outside 0-6")
    if not 0 <= ident <= 0xFFFF:
        raise ValueError(f"id 0x{ident:X} is outside 0-0xFFFF")
    if not 0 <= variant <= 0xFF:
        raise ValueError(f"variant {variant} is outside 0-255")
    return (status, ident, variant)


def _valid_console_rule(value: str) -> bool:
    if value == "any":
        return True
    if not value:
        return False
    try:
        values = [int(part, 0) for part in value.split(";")]
    except ValueError:
        return False
    return all(0 <= item <= max(SYSTEM_CONSOLE_TYPES) for item in values)


def _valid_rom_rule(value: str) -> bool:
    if value in ("any", "zero", "nonzero"):
        return True
    try:
        return int(value, 0) >= 0
    except ValueError:
        return False


def _valid_name_rule(value: str, allowed: set[str]) -> bool:
    if value == "any":
        return True
    if not value:
        return False
    parts = value.split(";")
    return all(part in allowed for part in parts) and len(parts) == len(set(parts))


def _parse_name_rule(value: str) -> set[str] | None:
    if value == "any":
        return None
    return set(value.split(";"))


def _valid_size_rule(value: str) -> bool:
    if not value:
        return False
    try:
        sizes = [int(part, 0) for part in value.split(";")]
    except ValueError:
        return False
    return all(size >= 0 for size in sizes) and len(sizes) == len(set(sizes))


def _parse_size_rule(value: str) -> set[int]:
    return {int(part, 0) for part in value.split(";")}


def _parse_console_rule(value: str) -> set[int] | None:
    if value == "any":
        return None
    return {int(part, 0) for part in value.split(";")}


def _rom_rule_matches(rule: str, actual: int) -> bool:
    if rule == "any":
        return True
    if rule == "zero":
        return actual == 0
    if rule == "nonzero":
        return actual > 0
    return actual == int(rule, 0)


def _rom_rules_overlap(first: str, second: str) -> bool:
    if first == "any" or second == "any" or first == second:
        return True
    if first in ("zero", "nonzero") and second in ("zero", "nonzero"):
        return False
    if first == "zero":
        return int(second, 0) == 0
    if second == "zero":
        return int(first, 0) == 0
    if first == "nonzero":
        return int(second, 0) > 0
    if second == "nonzero":
        return int(first, 0) > 0
    return int(first, 0) == int(second, 0)


def _aliases_overlap(first: "LegacyAlias", second: "LegacyAlias") -> bool:
    if not _rom_rules_overlap(first.match_prg_rom, second.match_prg_rom):
        return False
    if not _rom_rules_overlap(first.match_chr_rom, second.match_chr_rom):
        return False
    first_consoles = _parse_console_rule(first.match_console)
    second_consoles = _parse_console_rule(second.match_console)
    if first_consoles is None or second_consoles is None:
        return True
    return bool(first_consoles & second_consoles)


def _alias_matches_header(alias: "LegacyAlias", legacy_header: object) -> bool:
    if not _rom_rule_matches(alias.match_prg_rom, int(legacy_header.prg_rom_size)):
        return False
    if not _rom_rule_matches(alias.match_chr_rom, int(legacy_header.chr_rom_size)):
        return False
    consoles = _parse_console_rule(alias.match_console)
    if consoles is not None and int(legacy_header.console_type) not in consoles:
        return False
    return True


class RegistryError(NshError):
    """The registry files violate the registry rules."""


@dataclass(frozen=True)
class MapperEntry:
    status: int
    id: int
    variant: int
    name: str
    family: str
    manufacturer: str
    regions: str
    confidence: str
    evidence: str
    notes: str
    image_role: str
    handler: str
    required_console: str
    bus_conflicts: str
    prg_memory: str
    chr_memory: str
    irq: str
    audio: str
    misc_rom_size: int
    hardwired_mirroring: str
    direct_dispatch: bool
    allocated: str
    superseded_by: str
    no_reuse: bool

    @property
    def key(self) -> tuple[int, int, int]:
        return (self.status, self.id, self.variant)

    @property
    def superseded_by_key(self) -> tuple[int, int, int] | None:
        return parse_canonical_key(self.superseded_by)

    @property
    def status_enum(self) -> Status:
        return Status(self.status)

    @property
    def is_firmware(self) -> bool:
        return self.image_role == "firmware"

    @property
    def region_list(self) -> tuple[str, ...]:
        return tuple(part for part in self.regions.split(";") if part)


@dataclass(frozen=True)
class LegacyAlias:
    old_mapper: int
    old_submapper: int
    old_format: int
    status: int
    id: int
    variant: int
    primary: bool
    confidence: str
    evidence: str
    notes: str
    match_prg_rom: str
    match_chr_rom: str
    match_console: str

    @property
    def key(self) -> tuple[int, int, int]:
        return (self.status, self.id, self.variant)


@dataclass(frozen=True)
class FirmwareSignature:
    status: int
    id: int
    variant: int
    source: str
    payload_size: int
    payload_sha256: str
    notes: str

    @property
    def key(self) -> tuple[int, int, int]:
        return (self.status, self.id, self.variant)


@dataclass(frozen=True)
class SystemProfile:
    status: int
    id: int
    variant: int
    rom_media: str
    boot_rom_roles: str
    boot_rom_sizes: str
    aux_rom_roles: str
    aux_rom_sizes: str
    banking: str
    protection: str
    mame_config: str
    notes: str

    @property
    def key(self) -> tuple[int, int, int]:
        return (self.status, self.id, self.variant)


def _parse_int(value: str, field: str, path: Path, line: int) -> int:
    try:
        return int(value, 0)
    except ValueError as exc:
        raise RegistryError(
            f"{path.name}:{line}: {field} is not an integer: {value!r}"
        ) from exc


def _read_tsv(path: Path, expected_columns: list[str]) -> list[tuple[int, dict[str, str]]]:
    if not path.is_file():
        raise RegistryError(f"missing registry file: {path}")
    with path.open("r", encoding="ascii", newline="") as handle:
        reader = csv.DictReader(handle, delimiter="\t")
        if reader.fieldnames != expected_columns:
            raise RegistryError(
                f"{path.name}: expected columns {expected_columns}, "
                f"got {reader.fieldnames}"
            )
        rows: list[tuple[int, dict[str, str]]] = []
        for line, row in enumerate(reader, start=2):
            if None in row or any(value is None for value in row.values()):
                raise RegistryError(f"{path.name}:{line}: wrong number of columns")
            cleaned = {key: value.strip() for key, value in row.items()}
            rows.append((line, cleaned))
    return rows


class Registry:
    def __init__(self, path: Path) -> None:
        self.path = path
        self.entries: dict[tuple[int, int, int], MapperEntry] = {}
        self.aliases: list[LegacyAlias] = []
        self.alias_by_old: dict[tuple[int, int], LegacyAlias] = {}
        self.aliases_by_old: dict[tuple[int, int], list[LegacyAlias]] = {}
        self.aliases_by_key: dict[tuple[int, int, int], list[LegacyAlias]] = {}
        self.system_profiles: dict[tuple[int, int, int], SystemProfile] = {}
        self.system_by_mame_config: dict[str, SystemProfile] = {}
        self.firmware_signatures: list[FirmwareSignature] = []
        self.firmware_by_size: dict[int, list[FirmwareSignature]] = {}
        self._load()

    def _load(self) -> None:
        mapper_path = self.path / "mappers.tsv"
        legacy_path = self.path / "legacy.tsv"

        for line, row in _read_tsv(mapper_path, MAPPER_COLUMNS):
            status = _parse_int(row["status"], "status", mapper_path, line)
            ident = _parse_int(row["id"], "id", mapper_path, line)
            variant = _parse_int(row["variant"], "variant", mapper_path, line)
            if not 0 <= status <= 6:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: canonical status must be 0-6"
                )
            if not 0 <= ident <= 0xFFFF:
                raise RegistryError(f"{mapper_path.name}:{line}: id out of range")
            if not 0 <= variant <= 0xFF:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: variant out of range"
                )
            if row["confidence"] not in CONFIDENCE_VALUES:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: confidence must be confirmed "
                    "or provisional"
                )
            for required in (
                "name",
                "family",
                "manufacturer",
                "regions",
                "evidence",
                "image_role",
                "handler",
                "required_console",
                "bus_conflicts",
                "prg_memory",
                "chr_memory",
                "irq",
                "audio",
                "misc_rom_size",
                "hardwired_mirroring",
                "direct_dispatch",
                "allocated",
                "no_reuse",
            ):
                if not row[required]:
                    raise RegistryError(
                        f"{mapper_path.name}:{line}: {required} must not be empty"
                    )
            if row["image_role"] not in IMAGE_ROLE_VALUES:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: image_role must be game "
                    f"or firmware, got {row['image_role']!r}"
                )
            if any(ch.isspace() for ch in row["handler"]):
                raise RegistryError(
                    f"{mapper_path.name}:{line}: handler must not contain whitespace"
                )
            if not _valid_console_rule(row["required_console"]):
                raise RegistryError(
                    f"{mapper_path.name}:{line}: invalid required_console "
                    f"{row['required_console']!r}"
                )
            if row["bus_conflicts"] not in BUS_CONFLICT_VALUES:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: invalid bus_conflicts "
                    f"{row['bus_conflicts']!r}"
                )
            if row["prg_memory"] not in PRG_MEMORY_VALUES:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: invalid prg_memory "
                    f"{row['prg_memory']!r}"
                )
            if row["chr_memory"] not in CHR_MEMORY_VALUES:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: invalid chr_memory "
                    f"{row['chr_memory']!r}"
                )
            if row["irq"] not in IRQ_VALUES:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: invalid irq {row['irq']!r}"
                )
            if row["audio"] not in AUDIO_VALUES:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: invalid audio {row['audio']!r}"
                )
            if row["hardwired_mirroring"] not in HARDWIRED_MIRRORING_VALUES:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: invalid hardwired_mirroring "
                    f"{row['hardwired_mirroring']!r}"
                )
            misc_rom_size = _parse_int(
                row["misc_rom_size"], "misc_rom_size", mapper_path, line
            )
            if misc_rom_size < 0:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: misc_rom_size must be >= 0"
                )
            if row["direct_dispatch"] not in ("0", "1"):
                raise RegistryError(
                    f"{mapper_path.name}:{line}: direct_dispatch must be 0 or 1"
                )
            try:
                date.fromisoformat(row["allocated"])
            except ValueError as exc:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: allocated must be YYYY-MM-DD "
                    f"({row['allocated']!r})"
                ) from exc
            if row["no_reuse"] != "1":
                raise RegistryError(
                    f"{mapper_path.name}:{line}: no_reuse must be 1 for "
                    "allocated canonical entries"
                )
            try:
                superseded_by_key = parse_canonical_key(row["superseded_by"])
            except ValueError as exc:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: invalid superseded_by: {exc}"
                ) from exc
            entry = MapperEntry(
                status=status,
                id=ident,
                variant=variant,
                name=row["name"],
                family=row["family"],
                manufacturer=row["manufacturer"],
                regions=row["regions"],
                confidence=row["confidence"],
                evidence=row["evidence"],
                notes=row["notes"],
                image_role=row["image_role"],
                handler=row["handler"],
                required_console=row["required_console"],
                bus_conflicts=row["bus_conflicts"],
                prg_memory=row["prg_memory"],
                chr_memory=row["chr_memory"],
                irq=row["irq"],
                audio=row["audio"],
                misc_rom_size=misc_rom_size,
                hardwired_mirroring=row["hardwired_mirroring"],
                direct_dispatch=row["direct_dispatch"] == "1",
                allocated=row["allocated"],
                superseded_by=row["superseded_by"],
                no_reuse=row["no_reuse"] == "1",
            )
            if entry.key in self.entries:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: duplicate canonical key "
                    f"{entry.key}"
                )
            if superseded_by_key is not None and superseded_by_key == entry.key:
                raise RegistryError(
                    f"{mapper_path.name}:{line}: superseded_by points to itself"
                )
            self.entries[entry.key] = entry

        for key, entry in self.entries.items():
            target = entry.superseded_by_key
            if target is None:
                continue
            if target not in self.entries:
                raise RegistryError(
                    f"mappers.tsv: superseded_by target {entry.superseded_by!r} "
                    f"for key {key} does not exist"
                )
            seen = {key}
            current = target
            while current is not None:
                if current in seen:
                    raise RegistryError(
                        f"mappers.tsv: superseded_by cycle involving {key}"
                    )
                seen.add(current)
                current = self.entries[current].superseded_by_key

        primary_keys: set[tuple[int, int, int]] = set()
        for line, row in _read_tsv(legacy_path, LEGACY_COLUMNS):
            old_mapper = _parse_int(
                row["old_mapper"], "old_mapper", legacy_path, line
            )
            old_submapper = _parse_int(
                row["old_submapper"], "old_submapper", legacy_path, line
            )
            old_format = _parse_int(
                row["old_format"], "old_format", legacy_path, line
            )
            status = _parse_int(row["status"], "status", legacy_path, line)
            ident = _parse_int(row["id"], "id", legacy_path, line)
            variant = _parse_int(row["variant"], "variant", legacy_path, line)
            if not 0 <= old_mapper <= 0xFFF:
                raise RegistryError(
                    f"{legacy_path.name}:{line}: old_mapper must be 0-4095"
                )
            if not 0 <= old_submapper <= 0x0F:
                raise RegistryError(
                    f"{legacy_path.name}:{line}: old_submapper must be 0-15"
                )
            if old_format not in (1, 2):
                raise RegistryError(
                    f"{legacy_path.name}:{line}: old_format must be 1 or 2"
                )
            if old_format == 1 and old_submapper != 0:
                raise RegistryError(
                    f"{legacy_path.name}:{line}: iNES 1.0 alias must use "
                    "submapper 0"
                )
            key = (status, ident, variant)
            if key not in self.entries:
                raise RegistryError(
                    f"{legacy_path.name}:{line}: alias points to unknown key "
                    f"{key}"
                )
            if row["primary"] not in ("0", "1"):
                raise RegistryError(
                    f"{legacy_path.name}:{line}: primary must be 0 or 1"
                )
            if row["confidence"] not in CONFIDENCE_VALUES:
                raise RegistryError(
                    f"{legacy_path.name}:{line}: confidence must be confirmed "
                    "or provisional"
                )
            if not row["evidence"]:
                raise RegistryError(
                    f"{legacy_path.name}:{line}: evidence must not be empty"
                )
            if not _valid_rom_rule(row["match_prg_rom"]):
                raise RegistryError(
                    f"{legacy_path.name}:{line}: invalid match_prg_rom "
                    f"{row['match_prg_rom']!r}"
                )
            if not _valid_rom_rule(row["match_chr_rom"]):
                raise RegistryError(
                    f"{legacy_path.name}:{line}: invalid match_chr_rom "
                    f"{row['match_chr_rom']!r}"
                )
            if not _valid_console_rule(row["match_console"]):
                raise RegistryError(
                    f"{legacy_path.name}:{line}: invalid match_console "
                    f"{row['match_console']!r}"
                )
            primary = row["primary"] == "1"
            if primary and key in primary_keys:
                raise RegistryError(
                    f"{legacy_path.name}:{line}: more than one primary alias "
                    f"for key {key}"
                )
            if primary:
                primary_keys.add(key)
            alias = LegacyAlias(
                old_mapper=old_mapper,
                old_submapper=old_submapper,
                old_format=old_format,
                status=status,
                id=ident,
                variant=variant,
                primary=primary,
                confidence=row["confidence"],
                evidence=row["evidence"],
                notes=row["notes"],
                match_prg_rom=row["match_prg_rom"],
                match_chr_rom=row["match_chr_rom"],
                match_console=row["match_console"],
            )
            old_key = (old_mapper, old_submapper)
            existing = self.aliases_by_old.setdefault(old_key, [])
            for other in existing:
                if _aliases_overlap(other, alias):
                    raise RegistryError(
                        f"{legacy_path.name}:{line}: overlapping legacy alias "
                        f"for mapper {old_mapper} submapper {old_submapper}"
                    )
            existing.append(alias)
            self.alias_by_old.setdefault(old_key, alias)
            self.aliases.append(alias)
            self.aliases_by_key.setdefault(key, []).append(alias)

        systems_path = self.path / "systems.tsv"
        if systems_path.is_file():
            media_names = set(ROM_MEDIA_NAMES.values())
            boot_role_names = set(BOOT_ROLE_NAMES.values())
            aux_role_names = set(AUX_ROLE_NAMES.values())
            for line, row in _read_tsv(systems_path, SYSTEM_COLUMNS):
                status = _parse_int(row["status"], "status", systems_path, line)
                ident = _parse_int(row["id"], "id", systems_path, line)
                variant = _parse_int(
                    row["variant"], "variant", systems_path, line
                )
                key = (status, ident, variant)
                entry = self.entries.get(key)
                if entry is None:
                    raise RegistryError(
                        f"{systems_path.name}:{line}: system profile points "
                        f"to unknown key {key}"
                    )
                if status != Status.VT_ASIA:
                    raise RegistryError(
                        f"{systems_path.name}:{line}: standalone system "
                        "profiles must be in status lane 5"
                    )
                if not entry.direct_dispatch:
                    raise RegistryError(
                        f"{systems_path.name}:{line}: standalone system key "
                        f"{key} must have direct_dispatch=1"
                    )
                if key in self.system_profiles:
                    raise RegistryError(
                        f"{systems_path.name}:{line}: duplicate system "
                        f"profile for key {key}"
                    )
                if not _valid_name_rule(row["rom_media"], media_names):
                    raise RegistryError(
                        f"{systems_path.name}:{line}: invalid rom_media rule "
                        f"{row['rom_media']!r}"
                    )
                if not _valid_name_rule(row["boot_rom_roles"], boot_role_names):
                    raise RegistryError(
                        f"{systems_path.name}:{line}: invalid boot_rom_roles "
                        f"{row['boot_rom_roles']!r}"
                    )
                if not _valid_size_rule(row["boot_rom_sizes"]):
                    raise RegistryError(
                        f"{systems_path.name}:{line}: invalid boot_rom_sizes "
                        f"{row['boot_rom_sizes']!r}"
                    )
                if not _valid_name_rule(row["aux_rom_roles"], aux_role_names):
                    raise RegistryError(
                        f"{systems_path.name}:{line}: invalid aux_rom_roles "
                        f"{row['aux_rom_roles']!r}"
                    )
                if not _valid_size_rule(row["aux_rom_sizes"]):
                    raise RegistryError(
                        f"{systems_path.name}:{line}: invalid aux_rom_sizes "
                        f"{row['aux_rom_sizes']!r}"
                    )
                for required in (
                    "banking",
                    "protection",
                    "mame_config",
                ):
                    if not row[required]:
                        raise RegistryError(
                            f"{systems_path.name}:{line}: {required} "
                            "must not be empty"
                        )
                if any(ch.isspace() for ch in row["mame_config"]):
                    raise RegistryError(
                        f"{systems_path.name}:{line}: mame_config must not "
                        "contain whitespace"
                    )
                if row["mame_config"] in self.system_by_mame_config:
                    raise RegistryError(
                        f"{systems_path.name}:{line}: duplicate mame_config "
                        f"{row['mame_config']!r}"
                    )
                profile = SystemProfile(
                    status=status,
                    id=ident,
                    variant=variant,
                    rom_media=row["rom_media"],
                    boot_rom_roles=row["boot_rom_roles"],
                    boot_rom_sizes=row["boot_rom_sizes"],
                    aux_rom_roles=row["aux_rom_roles"],
                    aux_rom_sizes=row["aux_rom_sizes"],
                    banking=row["banking"],
                    protection=row["protection"],
                    mame_config=row["mame_config"],
                    notes=row["notes"],
                )
                self.system_profiles[key] = profile
                self.system_by_mame_config[profile.mame_config] = profile

        firmware_path = self.path / "firmware.tsv"
        if firmware_path.is_file():
            seen_signatures: set[tuple[int, str]] = set()
            for line, row in _read_tsv(firmware_path, FIRMWARE_COLUMNS):
                status = _parse_int(row["status"], "status", firmware_path, line)
                ident = _parse_int(row["id"], "id", firmware_path, line)
                variant = _parse_int(
                    row["variant"], "variant", firmware_path, line
                )
                key = (status, ident, variant)
                entry = self.entries.get(key)
                if entry is None:
                    raise RegistryError(
                        f"{firmware_path.name}:{line}: firmware signature "
                        f"points to unknown key {key}"
                    )
                if not entry.is_firmware:
                    raise RegistryError(
                        f"{firmware_path.name}:{line}: firmware signature "
                        f"target {key} must have image_role firmware"
                    )
                if not row["source"]:
                    raise RegistryError(
                        f"{firmware_path.name}:{line}: source must not be empty"
                    )
                payload_size = _parse_int(
                    row["payload_size"], "payload_size", firmware_path, line
                )
                if payload_size <= 0:
                    raise RegistryError(
                        f"{firmware_path.name}:{line}: payload_size must be > 0"
                    )
                digest = row["payload_sha256"].lower()
                if len(digest) != 64 or any(
                    ch not in "0123456789abcdef" for ch in digest
                ):
                    raise RegistryError(
                        f"{firmware_path.name}:{line}: payload_sha256 must be "
                        "64 lowercase hex digits"
                    )
                signature_key = (payload_size, digest)
                if signature_key in seen_signatures:
                    raise RegistryError(
                        f"{firmware_path.name}:{line}: duplicate firmware "
                        f"signature {payload_size}:{digest}"
                    )
                seen_signatures.add(signature_key)
                signature = FirmwareSignature(
                    status=status,
                    id=ident,
                    variant=variant,
                    source=row["source"],
                    payload_size=payload_size,
                    payload_sha256=digest,
                    notes=row["notes"],
                )
                self.firmware_signatures.append(signature)
                self.firmware_by_size.setdefault(payload_size, []).append(
                    signature
                )

        for key, entry in self.entries.items():
            has_primary = key in primary_keys
            if not entry.direct_dispatch and not has_primary:
                raise RegistryError(
                    f"mappers.tsv: canonical key {key} has no primary alias "
                    "and direct_dispatch is 0"
                )

    def entry_for_key(
        self, status: int, mapper_id: int, variant: int
    ) -> MapperEntry | None:
        return self.entries.get((status, mapper_id, variant))

    def resolve_old(
        self, mapper: int, submapper: int, legacy_header: object | None = None
    ) -> MapperEntry | None:
        candidates = self.aliases_by_old.get((mapper, submapper), [])
        if not candidates:
            return None
        if legacy_header is not None:
            matches = [
                alias
                for alias in candidates
                if _alias_matches_header(alias, legacy_header)
            ]
            if len(matches) > 1:
                raise RegistryError(
                    f"ambiguous legacy alias for mapper {mapper} "
                    f"submapper {submapper}"
                )
            return self.entries.get(matches[0].key) if matches else None
        if len(candidates) == 1:
            return self.entries.get(candidates[0].key)
        unconditional = [
            alias
            for alias in candidates
            if alias.match_prg_rom == "any"
            and alias.match_chr_rom == "any"
            and alias.match_console == "any"
        ]
        if len(unconditional) == 1:
            return self.entries.get(unconditional[0].key)
        return None

    def alias_for_key(
        self, status: int, mapper_id: int, variant: int
    ) -> LegacyAlias | None:
        aliases = self.aliases_by_key.get((status, mapper_id, variant), [])
        if not aliases:
            return None
        for alias in aliases:
            if alias.primary:
                return alias
        # Prefer NES 2.0 aliases over iNES 1.0, then the lowest old number.
        return sorted(
            aliases,
            key=lambda item: (0 if item.old_format == 2 else 1, item.old_mapper),
        )[0]

    def resolve_firmware(
        self, payload: bytes | bytearray | memoryview
    ) -> MapperEntry | None:
        """Resolve a known firmware/BIOS payload by exact size and SHA-256."""
        candidates = self.firmware_by_size.get(len(payload), [])
        if not candidates:
            return None
        digest = hashlib.sha256(payload).hexdigest()
        for signature in candidates:
            if signature.payload_sha256 == digest:
                return self.entries.get(signature.key)
        return None

    def validate_misc_roms(
        self,
        entry: MapperEntry,
        misc_roms: int,
        misc_size: int,
    ) -> None:
        """Check a cartridge header's miscellaneous ROM tail against the board."""
        expected = entry.misc_rom_size
        if expected == 0:
            if misc_roms != 0 or misc_size != 0:
                raise RegistryError(
                    f"board {entry.name!r} expects no miscellaneous ROM "
                    f"(header declares {misc_roms}, payload has "
                    f"{misc_size} trailing bytes)"
                )
            return
        if misc_roms != 1:
            raise RegistryError(
                f"board {entry.name!r} requires exactly one "
                f"{expected}-byte miscellaneous ROM (header declares "
                f"{misc_roms})"
            )
        if misc_size != expected:
            raise RegistryError(
                f"board {entry.name!r} requires a {expected}-byte "
                f"miscellaneous ROM (payload has {misc_size} bytes)"
            )

    def validate_cartridge_header(
        self,
        header: Header,
        misc_size: int,
    ) -> MapperEntry | None:
        """Validate a version 1 NSH cartridge against the registry."""
        if header.status == Status.LEGACY_ESCAPE:
            return None
        entry = self.entry_for_key(header.status, header.mapper_id, header.variant)
        if entry is None:
            raise RegistryError(
                "NSH header uses a canonical key with no registry entry: "
                f"(status={header.status}, id=0x{header.mapper_id:04X}, "
                f"variant={header.variant})"
            )
        self.validate_misc_roms(entry, header.misc_roms, misc_size)
        return entry

    def system_profile_for_key(
        self, status: int, mapper_id: int, variant: int
    ) -> SystemProfile | None:
        return self.system_profiles.get((status, mapper_id, variant))

    def system_profile_for_mame_config(
        self, mame_config: str
    ) -> SystemProfile | None:
        return self.system_by_mame_config.get(mame_config)

    def validate_system_header(
        self, header: Header
    ) -> tuple[MapperEntry, SystemProfile]:
        """Check a version 2 system header against its registry profile."""
        if not header.is_system_image:
            raise RegistryError("header is not a standalone system image")
        entry = self.entry_for_key(header.status, header.mapper_id, header.variant)
        if entry is None:
            raise RegistryError(
                "system image key "
                f"(status={header.status}, id=0x{header.mapper_id:04X}, "
                f"variant={header.variant}) has no registry entry"
            )
        profile = self.system_profile_for_key(
            header.status, header.mapper_id, header.variant
        )
        if profile is None:
            raise RegistryError(
                f"board {entry.name!r} has no standalone system profile"
            )

        console_allowed = _parse_console_rule(entry.required_console)
        if (
            console_allowed is not None
            and header.console_type not in console_allowed
        ):
            raise RegistryError(
                f"board {entry.name!r} does not accept console_type "
                f"{header.console_type}"
            )

        media_rule = _parse_name_rule(profile.rom_media)
        if media_rule is not None:
            media_name = ROM_MEDIA_NAMES.get(header.rom_media)
            if media_name not in media_rule:
                raise RegistryError(
                    f"board {entry.name!r} does not accept rom_media "
                    f"{media_name or header.rom_media}"
                )

        boot_roles = _parse_name_rule(profile.boot_rom_roles)
        boot_role_name = BOOT_ROLE_NAMES.get(header.boot_rom_role)
        if (
            boot_roles is not None
            and boot_role_name not in boot_roles
        ):
            raise RegistryError(
                f"board {entry.name!r} does not accept boot_rom_role "
                f"{boot_role_name or header.boot_rom_role}"
            )
        if header.boot_rom_size not in _parse_size_rule(profile.boot_rom_sizes):
            raise RegistryError(
                f"board {entry.name!r} does not accept boot_rom_size "
                f"{header.boot_rom_size}"
            )

        aux_roles = _parse_name_rule(profile.aux_rom_roles)
        aux_role_name = AUX_ROLE_NAMES.get(header.aux_rom_role)
        if aux_roles is not None and aux_role_name not in aux_roles:
            raise RegistryError(
                f"board {entry.name!r} does not accept aux_rom_role "
                f"{aux_role_name or header.aux_rom_role}"
            )
        if header.aux_rom_size not in _parse_size_rule(profile.aux_rom_sizes):
            raise RegistryError(
                f"board {entry.name!r} does not accept aux_rom_size "
                f"{header.aux_rom_size}"
            )
        return entry, profile

    def coverage(self) -> dict[str, int]:
        return {
            "canonical_entries": len(self.entries),
            "legacy_aliases": len(self.aliases),
            "lanes": len({entry.status for entry in self.entries.values()}),
            "system_profiles": len(self.system_profiles),
            "firmware_signatures": len(self.firmware_signatures),
        }

    def provisional_keys(self) -> list[tuple[int, int, int]]:
        return sorted(
            key
            for key, entry in self.entries.items()
            if entry.confidence == "provisional"
        )


def load_registry(path: Path | str | None = None) -> Registry:
    if path is None:
        path = Path(__file__).resolve().parent.parent / "registry"
    return Registry(Path(path))
