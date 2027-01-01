# NSH registry source tables

These TSV files are copied from the NSH (NES Status Header) format project
and are the source of truth for the NSH keys used by the utility and the
Python tools. The tables are contributed by CloakTheLurker and NSH project
contributors; see `NOTICE.md` for attribution and licensing notes.

- `mappers.tsv`: canonical lane 0-6 board keys and loader capabilities.
- `systems.tsv`: lane-5 standalone system profiles for NSH version 2 images.
- `legacy.tsv`: old iNES mapper/submapper aliases used by the Python
  converter (`to-nsh` / `to-ines`).
- `firmware.tsv`: exact firmware/BIOS payload signatures used by the Python
  converter.

After changing any table, keep the generated tables in sync:

```sh
python -m nsh generate-cpp
python tools/generate_nsh_registry.py
```

The Python generator writes `generated/nsh_registry_tables.hpp` (checked by
`python -m nsh registry-check`). The C# generator writes
`src/NshRegistryData.cs`; the app also needs `src/NshRegistry.cs` (lookup
helpers) and `src/NshSupport.cs` (parser/validator).
