# NSH registry source tables

These two TSV files are copied from the NSH (NES Status Header) format
project and are the source of truth for the NSH keys embedded in the utility:

- `mappers.tsv`: canonical lane 0-6 board keys and loader capabilities.
- `systems.tsv`: lane-5 standalone system profiles for NSH version 2 images.

After changing either table, regenerate the C# lookup tables with:

```sh
python tools/generate_nsh_registry.py
```

The generator writes `src/NshRegistryData.cs`; the app also needs
`src/NshRegistry.cs` (lookup helpers) and `src/NshSupport.cs` (parser/validator).
