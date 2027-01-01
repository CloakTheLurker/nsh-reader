"""Read No-Intro/TOSEC DAT files and audit them against NSH."""

from __future__ import annotations

import os
import re
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from dataclasses import dataclass, field
from pathlib import Path

from .header import NshError, STATUS_NAMES, Status
from .legacy import LegacyError, parse_ines_header
from .registry import Registry


class DatFormatError(NshError):
    """A DAT file is not valid XML or has an unexpected shape."""


@dataclass
class DatRom:
    name: str
    size: int | None
    crc: str
    md5: str
    sha1: str
    sha256: str
    header_hex: str | None
    header_bytes: bytes | None
    status: str | None


@dataclass
class DatGame:
    name: str
    id: str
    category: str
    roms: list[DatRom] = field(default_factory=list)


@dataclass
class DatFile:
    path: Path
    name: str
    version: str
    description: str
    category: str
    games: list[DatGame]

    @property
    def roms(self) -> list[DatRom]:
        return [rom for game in self.games for rom in game.roms]

    @property
    def header_rom_count(self) -> int:
        return sum(1 for rom in self.roms if rom.header_bytes is not None)


def _optional_int(value: str | None) -> int | None:
    if value is None or value == "":
        return None
    try:
        return int(value)
    except ValueError as exc:
        raise DatFormatError(f"ROM size is not an integer: {value!r}") from exc


def _optional_text(element: ET.Element | None, tag: str) -> str:
    if element is None:
        return ""
    child = element.find(tag)
    if child is None or child.text is None:
        return ""
    return child.text.strip()


def load_dat(path: Path | str) -> DatFile:
    """Load a Logiqx-style DAT file (No-Intro or TOSEC)."""
    dat_path = Path(path)
    try:
        text = dat_path.read_bytes().decode("utf-8-sig")
        root = ET.fromstring(text)
    except (OSError, UnicodeDecodeError, ET.ParseError) as exc:
        raise DatFormatError(f"{dat_path}: cannot parse DAT XML: {exc}") from exc
    if root.tag != "datafile":
        raise DatFormatError(f"{dat_path}: root element is not datafile")

    header = root.find("header")
    games: list[DatGame] = []
    for game_el in root.findall("game"):
        name = game_el.get("name", "")
        category = _optional_text(game_el, "category")
        roms: list[DatRom] = []
        for rom_el in game_el.findall("rom"):
            header_hex = rom_el.get("header")
            header_bytes = None
            if header_hex:
                cleaned = header_hex.replace(" ", "")
                try:
                    header_bytes = bytes.fromhex(cleaned)
                except ValueError as exc:
                    raise DatFormatError(
                        f"{dat_path}: game {name!r} has invalid header hex"
                    ) from exc
            roms.append(
                DatRom(
                    name=rom_el.get("name", ""),
                    size=_optional_int(rom_el.get("size")),
                    crc=rom_el.get("crc", ""),
                    md5=rom_el.get("md5", ""),
                    sha1=rom_el.get("sha1", ""),
                    sha256=rom_el.get("sha256", ""),
                    header_hex=header_hex,
                    header_bytes=header_bytes,
                    status=rom_el.get("status"),
                )
            )
        games.append(
            DatGame(
                name=name,
                id=game_el.get("id", ""),
                category=category,
                roms=roms,
            )
        )

    return DatFile(
        path=dat_path,
        name=_optional_text(header, "name") or dat_path.name,
        version=_optional_text(header, "version"),
        description=_optional_text(header, "description"),
        category=_optional_text(header, "category"),
        games=games,
    )


def load_nrs_descriptions(path: Path | str | None = None) -> dict[int, str]:
    """Parse mapper descriptions from reference/nrs-mapper-table.md."""
    if path is None:
        path = Path(__file__).resolve().parent.parent / "reference" / "nrs-mapper-table.md"
    table_path = Path(path)
    if not table_path.is_file():
        return {}
    text = table_path.read_text(encoding="ascii", errors="replace")
    pattern = re.compile(
        r"^\| (\d+) \| (.*?) \| (FULL|PARTIAL|NONE|\?) \| (.*?) \| (yes|) \|$",
        re.M,
    )
    return {int(match.group(1)): match.group(2) for match in pattern.finditer(text)}


def summarize_dat(dat: DatFile) -> dict[str, object]:
    extensions = Counter(
        os.path.splitext(rom.name)[1].lower() or "(none)" for rom in dat.roms
    )
    return {
        "path": str(dat.path),
        "name": dat.name,
        "version": dat.version,
        "category": dat.category,
        "games": len(dat.games),
        "roms": len(dat.roms),
        "roms_with_header": dat.header_rom_count,
        "extensions": dict(sorted(extensions.items())),
    }


def _lane_label(status: int) -> str:
    return f"{status} {STATUS_NAMES[Status(status)]}"


def audit_headered(
    dat: DatFile,
    registry: Registry,
    descriptions: dict[int, str] | None = None,
    top: int = 20,
) -> dict[str, object]:
    """Audit a No-Intro-style headered DAT against the NSH registry."""
    descriptions = descriptions or {}
    total_roms = len(dat.roms)
    header_roms = 0
    non_header_roms = 0
    formats: Counter[str] = Counter()
    lane_roms: Counter[str] = Counter()
    lane_pairs: dict[str, set[tuple[int, int]]] = defaultdict(set)
    confidence: Counter[str] = Counter()
    pair_counts: Counter[tuple[int, int]] = Counter()
    pair_unclassified_counts: Counter[tuple[int, int]] = Counter()
    pair_examples: dict[tuple[int, int], str] = {}
    malformed: list[dict[str, object]] = []
    mismatches: list[dict[str, object]] = []
    mapper_numbers: set[int] = set()
    seen_entries: set[tuple[int, int, int]] = set()
    nonzero_submapper_roms = 0
    mismatch_count = 0

    for game in dat.games:
        for rom in game.roms:
            if rom.header_bytes is None:
                non_header_roms += 1
                continue
            header_roms += 1
            try:
                header = parse_ines_header(rom.header_bytes)
            except LegacyError as exc:
                if len(malformed) < 10:
                    malformed.append(
                        {"game": game.name, "error": str(exc), "header": rom.header_hex}
                    )
                continue

            formats[f"iNES {header.version}.0"] += 1
            mapper_numbers.add(header.mapper)
            pair = (header.mapper, header.submapper)
            pair_counts[pair] += 1
            pair_examples.setdefault(pair, game.name)
            if header.submapper:
                nonzero_submapper_roms += 1
            entry = registry.resolve_old(
                header.mapper, header.submapper, header
            )
            if entry is not None:
                label = _lane_label(entry.status)
                lane_roms[label] += 1
                lane_pairs[label].add(pair)
                confidence[entry.confidence] += 1
                seen_entries.add(entry.key)
            else:
                pair_unclassified_counts[pair] += 1
                lane_roms["legacy_escape"] += 1
                lane_pairs["legacy_escape"].add(pair)

            if rom.size is not None:
                declared = (
                    16
                    + (512 if header.cart_flags & 0x04 else 0)
                    + header.prg_rom_size
                    + header.chr_rom_size
                )
                bad_size = (
                    rom.size != declared
                    if header.misc_roms == 0
                    else rom.size <= declared
                )
                if bad_size:
                    if len(mismatches) < 20:
                        mismatches.append(
                            {
                                "game": game.name,
                                "rom_size": rom.size,
                                "declared_size": declared,
                                "difference": rom.size - declared,
                                "header": rom.header_hex,
                            }
                        )
                    mismatch_count += 1

    lanes: dict[str, dict[str, int]] = {}
    for status in range(7):
        label = _lane_label(status)
        lanes[label] = {
            "roms": lane_roms.get(label, 0),
            "distinct_pairs": len(lane_pairs.get(label, set())),
        }
    lanes["legacy_escape"] = {
        "roms": lane_roms.get("legacy_escape", 0),
        "distinct_pairs": len(lane_pairs.get("legacy_escape", set())),
    }

    unclassified_rows = []
    would_map_pairs = 0
    would_map_roms = 0
    for pair, count in pair_counts.most_common():
        unclassified_count = pair_unclassified_counts.get(pair, 0)
        if unclassified_count == 0:
            continue
        mapper, submapper = pair
        unclassified_rows.append(
            {
                "old_mapper": mapper,
                "old_submapper": submapper,
                "roms": unclassified_count,
                "board": descriptions.get(mapper, ""),
                "example": pair_examples[pair],
            }
        )
        if submapper != 0 and registry.resolve_old(mapper, 0) is not None:
            would_map_pairs += 1
            would_map_roms += unclassified_count

    classified_roms = sum(
        lanes[_lane_label(status)]["roms"] for status in range(7)
    )
    registry_seen = sorted(seen_entries)
    missing_entries = [
        {
            "status": entry.status,
            "id": f"0x{entry.id:04X}",
            "variant": entry.variant,
            "name": entry.name,
        }
        for key, entry in sorted(registry.entries.items())
        if key not in seen_entries
    ]

    return {
        "dat": {
            "path": str(dat.path),
            "name": dat.name,
            "version": dat.version,
            "games": len(dat.games),
            "roms": total_roms,
            "roms_with_header": header_roms,
            "roms_without_header": non_header_roms,
        },
        "formats": dict(sorted(formats.items())),
        "distinct_mapper_numbers": len(mapper_numbers),
        "distinct_mapper_submapper_pairs": len(pair_counts),
        "classified_roms": classified_roms,
        "legacy_escape_roms": lane_roms.get("legacy_escape", 0),
        "classified_percent": round(
            100.0 * classified_roms / header_roms, 2
        )
        if header_roms
        else 0.0,
        "lanes": lanes,
        "confidence": dict(sorted(confidence.items())),
        "nonzero_submapper_roms": nonzero_submapper_roms,
        "malformed_header_count": len(malformed),
        "malformed_headers": malformed,
        "size_mismatch_count": mismatch_count,
        "size_mismatches": mismatches,
        "top_unclassified": unclassified_rows[:top],
        "unclassified_distinct_pairs": len(unclassified_rows),
        "would_map_on_submapper_zero": {
            "pairs": would_map_pairs,
            "roms": would_map_roms,
        },
        "registry_entries_seen": len(registry_seen),
        "registry_entries_not_seen": missing_entries,
    }


def compare_headerless(
    headered: DatFile, headerless: DatFile, max_details: int = 10
) -> dict[str, object]:
    """Compare No-Intro headered and headerless DATs by game name."""
    headered_by_name = {game.name: game for game in headered.games}
    headerless_by_name = {game.name: game for game in headerless.games}
    common = sorted(set(headered_by_name) & set(headerless_by_name))
    size_diffs: Counter[int] = Counter()
    paired = 0
    weird: list[dict[str, object]] = []

    for name in common:
        h_roms = headered_by_name[name].roms
        n_roms = headerless_by_name[name].roms
        if len(h_roms) != 1 or len(n_roms) != 1:
            continue
        h_size = h_roms[0].size
        n_size = n_roms[0].size
        if h_size is None or n_size is None:
            continue
        paired += 1
        diff = h_size - n_size
        size_diffs[diff] += 1
        if diff != 16 and len(weird) < max_details:
            weird.append(
                {
                    "game": name,
                    "headered_size": h_size,
                    "headerless_size": n_size,
                    "difference": diff,
                }
            )

    return {
        "headered_games": len(headered.games),
        "headerless_games": len(headerless.games),
        "common_names": len(common),
        "paired_single_rom_games": paired,
        "headered_only_count": len(set(headered_by_name) - set(headerless_by_name)),
        "headerless_only_count": len(set(headerless_by_name) - set(headered_by_name)),
        "headerless_only_examples": sorted(
            set(headerless_by_name) - set(headered_by_name)
        )[:max_details],
        "size_difference_counts": {
            str(key): value for key, value in size_diffs.most_common()
        },
        "non_16_difference_examples": weird,
    }
