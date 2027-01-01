"""Command line interface for NSH tools."""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from .convert import ines_to_nsh, nsh_to_ines
from .cpp_tables import generated_path_for, render_cpp_tables, write_cpp_tables
from .dat import (
    audit_headered,
    compare_headerless,
    load_dat,
    load_nrs_descriptions,
    summarize_dat,
)
from .header import (
    AUX_ROLE_BY_NAME,
    AUX_ROLE_NAMES,
    BOOT_ROLE_BY_NAME,
    BOOT_ROLE_NAMES,
    MAGIC,
    NshError,
    ROM_MEDIA_BY_NAME,
    ROM_MEDIA_NAMES,
    STATUS_NAMES,
    Status,
    parse_image,
)
from .legacy import INES_MAGIC, parse_ines
from .registry import Registry, load_registry, parse_canonical_key
from .system import pack_system_image


def _read(path: str) -> bytes:
    return Path(path).read_bytes()


def _write_new(path: str, data: bytes, *input_paths: str) -> None:
    out = Path(path)
    resolved = out.resolve()
    for input_path in input_paths:
        if resolved == Path(input_path).resolve():
            raise NshError(
                "refusing to overwrite the input file; choose a new output path"
            )
    out.write_bytes(data)


def _nsh_summary(data: bytes, registry: Registry) -> dict[str, object]:
    image = parse_image(data)
    header = image.header
    summary: dict[str, object] = {
        "format": "NSH",
        "version": header.version,
        "image_kind": "standalone_system" if header.is_system_image else "cartridge",
        "status": header.status,
        "lane": STATUS_NAMES[Status(header.status)],
        "mapper_id": f"0x{header.mapper_id:04X}",
        "variant": header.variant,
        "prg_rom_size": len(image.prg),
        "chr_rom_size": len(image.chr),
        "trainer": len(image.trainer),
        "misc": len(image.misc),
        "timing": header.timing,
        "console_type": header.console_type,
        "legacy_alias": {
            "old_mapper": header.old_mapper,
            "old_submapper": header.old_submapper,
            "old_format": header.old_format,
        },
    }
    if header.is_system_image:
        summary.update(
            {
                "main_rom_size": len(image.prg),
                "boot_rom_size": len(image.boot_rom),
                "aux_rom_size": len(image.aux_rom),
                "system_flags": header.system_flags,
                "rom_media": header.rom_media,
                "rom_media_name": ROM_MEDIA_NAMES[header.rom_media],
                "boot_rom_role": BOOT_ROLE_NAMES[header.boot_rom_role],
                "aux_rom_role": AUX_ROLE_NAMES[header.aux_rom_role],
            }
        )
    if header.status != Status.LEGACY_ESCAPE:
        entry = registry.entry_for_key(header.status, header.mapper_id, header.variant)
        summary["canonical"] = (
            {
                "name": entry.name,
                "family": entry.family,
                "manufacturer": entry.manufacturer,
                "regions": list(entry.region_list),
                "confidence": entry.confidence,
                "image_role": entry.image_role,
            }
            if entry is not None
            else None
        )
        if header.is_system_image and entry is not None:
            profile = registry.system_profile_for_key(
                header.status, header.mapper_id, header.variant
            )
            if profile is not None:
                summary["system_profile"] = {
                    "mame_config": profile.mame_config,
                    "banking": profile.banking,
                    "protection": profile.protection,
                    "rom_media": profile.rom_media,
                    "boot_rom_roles": profile.boot_rom_roles,
                    "boot_rom_sizes": profile.boot_rom_sizes,
                    "aux_rom_roles": profile.aux_rom_roles,
                    "aux_rom_sizes": profile.aux_rom_sizes,
                }
    return summary


def _ines_summary(data: bytes, registry: Registry) -> dict[str, object]:
    header, trainer, prg, chr_data, misc = parse_ines(data)
    payload = trainer + prg + chr_data + misc
    entry = registry.resolve_firmware(payload)
    if entry is None:
        entry = registry.resolve_old(header.mapper, header.submapper, header)
    return {
        "format": f"iNES {header.version}.0",
        "legacy_mapper": header.mapper,
        "legacy_submapper": header.submapper,
        "prg_rom_size": len(prg),
        "chr_rom_size": len(chr_data),
        "trainer": len(trainer),
        "misc": len(misc),
        "registry_lane": STATUS_NAMES[Status(entry.status)] if entry else "Legacy escape",
        "canonical": (
            {
                "status": entry.status,
                "id": f"0x{entry.id:04X}",
                "variant": entry.variant,
                "name": entry.name,
                "image_role": entry.image_role,
            }
            if entry
            else None
        ),
    }


def _cmd_inspect(args: argparse.Namespace, registry: Registry) -> int:
    data = _read(args.file)
    if data[:4] == MAGIC:
        summary = _nsh_summary(data, registry)
    elif data[:4] == INES_MAGIC:
        summary = _ines_summary(data, registry)
    else:
        raise NshError("unrecognized file magic (expected NSH or iNES/NES 2.0)")
    if args.json:
        print(json.dumps(summary, indent=2, sort_keys=True))
    else:
        for key, value in summary.items():
            print(f"{key}: {value}")
    return 0


def _handle_provisional(
    args: argparse.Namespace, label: str, confidence: str
) -> None:
    if confidence != "provisional":
        return
    if getattr(args, "strict", False):
        raise NshError(f"{label} provisional entry is rejected in strict mode")
    print(f"warning: {label} provisional entry", file=sys.stderr)


def _cmd_validate(args: argparse.Namespace, registry: Registry) -> int:
    data = _read(args.file)
    if data[:4] == MAGIC:
        image = parse_image(data)
        summary = _nsh_summary(data, registry)
        if image.header.is_system_image:
            registry.validate_system_header(image.header)
        else:
            registry.validate_cartridge_header(image.header, len(image.misc))
        canonical = summary.get("canonical")
        if isinstance(canonical, dict):
            _handle_provisional(
                args,
                f"NSH key {summary['mapper_id']}/{summary['variant']} "
                f"{canonical['name']!r}:",
                str(canonical["confidence"]),
            )
        role_suffix = (
            ", firmware/BIOS"
            if isinstance(canonical, dict)
            and canonical.get("image_role") == "firmware"
            else ""
        )
        print(
            f"OK: valid NSH, {summary['lane']}, "
            f"id {summary['mapper_id']}{role_suffix}"
        )
        return 0
    if data[:4] == INES_MAGIC:
        header, trainer, prg, chr_data, misc = parse_ines(data)
        payload = trainer + prg + chr_data + misc
        entry = registry.resolve_firmware(payload)
        if entry is None:
            entry = registry.resolve_old(header.mapper, header.submapper, header)
        if entry is not None:
            registry.validate_misc_roms(entry, header.misc_roms, len(misc))
            _handle_provisional(
                args,
                f"iNES mapper {header.mapper}.{header.submapper} "
                f"{entry.name!r}:",
                entry.confidence,
            )
        role_suffix = (
            ", firmware/BIOS"
            if entry is not None and entry.is_firmware
            else ""
        )
        print(
            f"OK: valid iNES {header.version}.0 header, "
            f"mapper {header.mapper}.{header.submapper}{role_suffix}"
        )
        return 0
    raise NshError("unrecognized file magic (expected NSH or iNES/NES 2.0)")


def _cmd_to_nsh(args: argparse.Namespace, registry: Registry) -> int:
    data = _read(args.input)
    if data[:4] == MAGIC:
        raise NshError("input is already an NSH file")
    out = ines_to_nsh(data, registry)
    _write_new(args.output, out, args.input)
    summary = _nsh_summary(out, registry)
    canonical = summary.get("canonical")
    role_suffix = (
        ", firmware/BIOS"
        if isinstance(canonical, dict)
        and canonical.get("image_role") == "firmware"
        else ""
    )
    print(
        f"wrote {args.output}: {summary['lane']}, id {summary['mapper_id']}, "
        f"variant {summary['variant']}{role_suffix}"
    )
    return 0


def _cmd_batch_to_nsh(args: argparse.Namespace, registry: Registry) -> int:
    folder = Path(args.folder)
    if not folder.is_dir():
        raise NshError(f"not a directory: {folder}")
    output_root = Path(args.output_dir) if args.output_dir else None
    if output_root is not None:
        if output_root.exists() and not output_root.is_dir():
            raise NshError(f"output path is not a directory: {output_root}")
        output_root.mkdir(parents=True, exist_ok=True)

    iterator = folder.rglob("*") if args.recursive else folder.iterdir()
    sources = sorted(
        (
            path
            for path in iterator
            if path.is_file() and path.suffix.lower() == ".nes"
        ),
        key=lambda path: str(path).lower(),
    )
    if not sources:
        raise NshError(f"no .nes files found in {folder}")

    converted = 0
    failures: list[tuple[Path, str]] = []
    for source in sources:
        if output_root is not None:
            target = output_root / source.relative_to(folder).with_suffix(".nsh")
            target.parent.mkdir(parents=True, exist_ok=True)
        else:
            target = source.with_suffix(".nsh")
        if target.resolve() == source.resolve():
            print(
                f"error: {source}: refusing to overwrite input file",
                file=sys.stderr,
            )
            failures.append((source, "refusing to overwrite input file"))
            continue
        try:
            data = ines_to_nsh(source.read_bytes(), registry)
            target.write_bytes(data)
        except (NshError, OSError) as exc:
            print(f"error: {source}: {exc}", file=sys.stderr)
            failures.append((source, str(exc)))
            continue
        converted += 1
        print(f"wrote {target}")

    print(
        f"converted {converted} of {len(sources)} .nes files to NSH "
        f"({len(failures)} failed)"
    )
    return 1 if failures else 0


def _cmd_to_ines(args: argparse.Namespace, registry: Registry) -> int:
    data = _read(args.input)
    if data[:4] != MAGIC:
        raise NshError("input is not an NSH file")
    out = nsh_to_ines(data, registry)
    _write_new(args.output, out, args.input)
    header, *_ = parse_ines(out)
    print(
        f"wrote {args.output}: NES 2.0 mapper {header.mapper}.{header.submapper}"
    )
    return 0


def _cmd_pack_system(args: argparse.Namespace, registry: Registry) -> int:
    if bool(args.key) == bool(args.mame_config):
        raise NshError("specify exactly one of --key or --mame-config")
    key = None
    if args.key:
        try:
            key = parse_canonical_key(args.key)
        except ValueError as exc:
            raise NshError(f"invalid --key: {exc}") from exc
    main_rom = _read(args.main_rom)
    boot_rom = _read(args.boot_rom) if args.boot_rom else b""
    aux_rom = _read(args.aux_rom) if args.aux_rom else b""
    media = ROM_MEDIA_BY_NAME[args.media] if args.media else None
    boot_role = BOOT_ROLE_BY_NAME[args.boot_role] if args.boot_role else None
    aux_role = AUX_ROLE_BY_NAME[args.aux_role] if args.aux_role else None
    out = pack_system_image(
        main_rom,
        registry,
        key=key,
        mame_config=args.mame_config,
        console_type=args.console_type,
        timing=args.timing,
        rom_media=media,
        boot_rom=boot_rom,
        boot_rom_role=boot_role,
        aux_rom=aux_rom,
        aux_rom_role=aux_role,
    )
    inputs = [args.main_rom]
    if args.boot_rom:
        inputs.append(args.boot_rom)
    if args.aux_rom:
        inputs.append(args.aux_rom)
    _write_new(args.output, out, *inputs)
    summary = _nsh_summary(out, registry)
    print(
        f"wrote {args.output}: {summary['lane']}, id {summary['mapper_id']}, "
        f"variant {summary['variant']}, standalone system"
    )
    return 0


def _cmd_unpack_system(args: argparse.Namespace, registry: Registry) -> int:
    data = _read(args.input)
    image = parse_image(data)
    if not image.header.is_system_image:
        raise NshError("input is not a standalone NSH system image")
    registry.validate_system_header(image.header)
    if image.boot_rom and not args.boot:
        raise NshError(
            "image has a SoC boot ROM; pass --boot OUTPUT to extract it"
        )
    if args.boot and not image.boot_rom:
        raise NshError("image has no SoC boot ROM to extract")
    if image.aux_rom and not args.aux:
        raise NshError(
            "image has an auxiliary ROM; pass --aux OUTPUT to extract it"
        )
    if args.aux and not image.aux_rom:
        raise NshError("image has no auxiliary ROM to extract")
    _write_new(args.main, image.prg, args.input)
    if args.boot:
        _write_new(args.boot, image.boot_rom, args.input)
    if args.aux:
        _write_new(args.aux, image.aux_rom, args.input)
    print(
        f"wrote {args.main}: {len(image.prg)} bytes main, "
        f"{len(image.boot_rom)} bytes boot, {len(image.aux_rom)} bytes aux"
    )
    return 0


def _cmd_registry(args: argparse.Namespace, registry: Registry) -> int:
    coverage = registry.coverage()
    for key, value in coverage.items():
        print(f"{key}: {value}")
    generated = (
        Path(args.generated)
        if args.generated
        else generated_path_for(registry)
    )
    if not generated.is_file():
        raise NshError(
            f"missing generated C++ registry table: {generated} "
            "(run `python3 -m nsh generate-cpp`)"
        )
    if generated.read_text(encoding="ascii") != render_cpp_tables(registry):
        raise NshError(
            f"generated C++ registry table is out of date: {generated} "
            "(run `python3 -m nsh generate-cpp`)"
        )
    print(f"generated_tables: {generated} (up to date)")
    return 0


def _cmd_generate_cpp(args: argparse.Namespace, registry: Registry) -> int:
    output = (
        Path(args.output)
        if args.output
        else generated_path_for(registry)
    )
    write_cpp_tables(registry, output)
    print(f"wrote {output}")
    return 0


def _cmd_dat_audit(args: argparse.Namespace, registry: Registry) -> int:
    dat = load_dat(args.dat)
    if dat.header_rom_count == 0:
        summary = summarize_dat(dat)
        if args.json:
            print(json.dumps(summary, indent=2, sort_keys=True))
        else:
            print(f"DAT: {summary['name']} ({summary['version']})")
            print(f"games: {summary['games']}, roms: {summary['roms']}")
            print(f"roms with header attribute: 0 (cannot audit headers)")
            print(f"extensions: {summary['extensions']}")
        return 0

    report = audit_headered(
        dat,
        registry,
        descriptions=load_nrs_descriptions(args.nrs_table),
        top=args.top,
    )
    if args.headerless:
        report["headerless_comparison"] = compare_headerless(
            dat, load_dat(args.headerless)
        )

    if args.json:
        print(json.dumps(report, indent=2, sort_keys=True))
        return 0

    info = report["dat"]
    print(f"DAT: {info['name']} ({info['version']})")
    print(
        f"games: {info['games']}, roms: {info['roms']}, "
        f"with header: {info['roms_with_header']}, "
        f"without header: {info['roms_without_header']}"
    )
    print(f"formats: {report['formats']}")
    print(
        f"classified: {report['classified_roms']} / "
        f"{info['roms_with_header']} ({report['classified_percent']}%), "
        f"legacy escape: {report['legacy_escape_roms']}"
    )
    print(f"distinct mapper numbers: {report['distinct_mapper_numbers']}, "
          f"distinct mapper.submapper pairs: "
          f"{report['distinct_mapper_submapper_pairs']}")
    print("lanes:")
    for lane, counts in report["lanes"].items():
        print(
            f"  {lane}: {counts['roms']} ROMs, "
            f"{counts['distinct_pairs']} distinct pairs"
        )
    print(f"confidence among classified ROMs: {report['confidence']}")
    print(f"ROMs with nonzero submapper: {report['nonzero_submapper_roms']}")
    print(f"malformed headers: {report['malformed_header_count']}")
    print(f"size mismatches: {report['size_mismatch_count']}")
    print(
        "unclassified pairs that already have a submapper-0 entry: "
        f"{report['would_map_on_submapper_zero']}"
    )
    print(
        f"registry entries seen: {report['registry_entries_seen']} / "
        f"{len(registry.entries)}"
    )
    if report["top_unclassified"]:
        print(f"top unclassified mapper.submapper pairs:")
        for row in report["top_unclassified"]:
            board = row["board"] or "(no board description)"
            print(
                f"  {row['old_mapper']}.{row['old_submapper']}: "
                f"{row['roms']} ROMs, {board} -- {row['example']}"
            )
    comparison = report.get("headerless_comparison")
    if comparison:
        print("headerless comparison:")
        print(
            f"  common names: {comparison['common_names']}, "
            f"paired single-ROM games: {comparison['paired_single_rom_games']}"
        )
        print(
            f"  headered only: {comparison['headered_only_count']}, "
            f"headerless only: {comparison['headerless_only_count']}"
        )
        print(
            f"  size differences (headered - headerless): "
            f"{comparison['size_difference_counts']}"
        )
    return 0


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(prog="nsh", description="NSH header tools")
    parser.add_argument(
        "--registry",
        default=None,
        help="registry directory (default: ../registry beside the package)",
    )
    sub = parser.add_subparsers(dest="command", required=True)

    inspect = sub.add_parser("inspect", help="show header details")
    inspect.add_argument("file")
    inspect.add_argument("--json", action="store_true")
    inspect.set_defaults(func=_cmd_inspect)

    validate = sub.add_parser("validate", help="validate an NSH or iNES file")
    validate.add_argument("file")
    validate.add_argument(
        "--strict", action="store_true", help="reject provisional registry keys"
    )
    validate.set_defaults(func=_cmd_validate)

    to_nsh = sub.add_parser("to-nsh", help="convert iNES/NES 2.0 to NSH (.nsh)")
    to_nsh.add_argument("input")
    to_nsh.add_argument("output")
    to_nsh.set_defaults(func=_cmd_to_nsh)

    batch_to_nsh = sub.add_parser(
        "batch-to-nsh",
        help="batch convert all .nes files in a folder tree to .nsh",
    )
    batch_to_nsh.add_argument("folder")
    batch_to_nsh.add_argument(
        "--output-dir",
        default=None,
        help="write .nsh files under this directory, preserving relative paths",
    )
    batch_to_nsh.add_argument(
        "--no-recursive",
        dest="recursive",
        action="store_false",
        default=True,
        help="only convert .nes files directly inside the folder",
    )
    batch_to_nsh.set_defaults(func=_cmd_batch_to_nsh)

    to_ines = sub.add_parser("to-ines", help="convert NSH (.nsh) to NES 2.0")
    to_ines.add_argument("input")
    to_ines.add_argument("output")
    to_ines.set_defaults(func=_cmd_to_ines)

    pack_system = sub.add_parser(
        "pack-system",
        help="wrap raw standalone plug-and-play ROM regions in NSH v2",
    )
    pack_system.add_argument("main_rom")
    pack_system.add_argument("output")
    system_source = pack_system.add_mutually_exclusive_group(required=True)
    system_source.add_argument(
        "--key",
        help="canonical lane 5 key in status:id:variant form",
    )
    system_source.add_argument(
        "--mame-config",
        help="MAME machine_config profile from registry/systems.tsv",
    )
    pack_system.add_argument("--console-type", type=int, default=None)
    pack_system.add_argument("--timing", type=int, default=0)
    pack_system.add_argument(
        "--media",
        choices=list(ROM_MEDIA_BY_NAME),
        default=None,
    )
    pack_system.add_argument("--boot-rom", default=None)
    pack_system.add_argument(
        "--boot-role",
        choices=list(BOOT_ROLE_BY_NAME),
        default=None,
    )
    pack_system.add_argument("--aux-rom", default=None)
    pack_system.add_argument(
        "--aux-role",
        choices=list(AUX_ROLE_BY_NAME),
        default=None,
    )
    pack_system.set_defaults(func=_cmd_pack_system)

    unpack_system = sub.add_parser(
        "unpack-system",
        help="extract raw ROM regions from a standalone NSH v2 image",
    )
    unpack_system.add_argument("input")
    unpack_system.add_argument("--main", required=True)
    unpack_system.add_argument("--boot", default=None)
    unpack_system.add_argument("--aux", default=None)
    unpack_system.set_defaults(func=_cmd_unpack_system)

    reg = sub.add_parser("registry-check", help="validate and summarize the registry")
    reg.add_argument(
        "--generated",
        default=None,
        help="generated C++ registry table to verify (default: repo generated header)",
    )
    reg.set_defaults(func=_cmd_registry)

    gen = sub.add_parser("generate-cpp", help="write generated C++ registry tables")
    gen.add_argument(
        "output",
        nargs="?",
        default=None,
        help="output header (default: generated/nsh_registry_tables.hpp)",
    )
    gen.set_defaults(func=_cmd_generate_cpp)

    dat_audit = sub.add_parser(
        "dat-audit", help="audit a DAT file's headers against the NSH registry"
    )
    dat_audit.add_argument("dat")
    dat_audit.add_argument(
        "--headerless",
        default=None,
        help="No-Intro headerless DAT to compare by game name",
    )
    dat_audit.add_argument(
        "--nrs-table",
        default=None,
        help="mapper table used for board descriptions in unclassified rows",
    )
    dat_audit.add_argument("--top", type=int, default=20)
    dat_audit.add_argument("--json", action="store_true")
    dat_audit.set_defaults(func=_cmd_dat_audit)
    return parser


def main(argv: list[str] | None = None) -> int:
    args = build_parser().parse_args(argv)
    try:
        registry = load_registry(args.registry)
        return args.func(args, registry)
    except NshError as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1
