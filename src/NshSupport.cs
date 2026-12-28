using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace NshReader
{
    /// <summary>
    /// Constants and display names for the NSH (NES Status Header) format.
    /// See docs/SPEC.md in the NSH project for the byte layout.
    /// </summary>
    public static class NshFormat
    {
        public const int Version1 = 1;
        public const int Version2 = 2;
        public const int HeaderSizeV1 = 32;
        public const int HeaderSizeV2 = 48;
        public const int TrainerSize = 512;
        public const int MaxExpansionDevice = 0x50;

        public const int HeaderFlagSystem = 0x01;
        public const int CartMirroring = 0x01;
        public const int CartBattery = 0x02;
        public const int CartTrainer = 0x04;
        public const int CartFourScreen = 0x08;
        public const int CartHardwiredMirroring = 0x10;

        public const int SystemConsoleVt42xx = 13;
        public const int SystemConsoleVt1682 = 14;
        public const int SystemConsoleVt4ffx = 15;
        public const int SystemConsoleNesClone = 16;

        public static readonly string[] StatusNames = new string[]
        {
            "Official Nintendo (North America/Europe)",
            "Official Nintendo (Japan)",
            "Official third-party (Japan)",
            "Unlicensed (West/other)",
            "Unlicensed (Asia)",
            "VT-type / plug-and-play (China/Asia)",
            "Aftermarket / homebrew",
            "Legacy escape"
        };

        public static readonly string[] ConsoleNames = new string[]
        {
            "Standard NES/Famicom (HVC)",
            "Nintendo Vs. System",
            "PlayChoice-10",
            "Famiclone with decimal-mode CPU",
            "NES/Famicom with EPSM module or plug-through cartridge",
            "V.R. Technology VT01 (red/cyan STN palette)",
            "V.R. Technology VT02",
            "V.R. Technology VT03",
            "V.R. Technology VT09",
            "V.R. Technology VT32",
            "V.R. Technology VT369",
            "UMC UM6578",
            "Famicom Network System",
            "V.R. Technology VT42xx (version 2 only)",
            "V.R. Technology VT1682 (version 2 only)",
            "V.R. Technology VT4FFX (version 2 only)",
            "NES-clone console (version 2 only)"
        };

        public static readonly string[] TimingNames = new string[]
        {
            "RP2C02 (NTSC)",
            "RP2C07 (PAL)",
            "Multiple-region",
            "UA6538 (Dendy)"
        };

        public static readonly string[] RomMediaNames = new string[]
        {
            "unspecified",
            "parallel",
            "spi",
            "qspi",
            "nand",
            "mask"
        };

        public static readonly string[] BootRoleNames = new string[]
        {
            "none",
            "soc_internal"
        };

        public static readonly string[] AuxRoleNames = new string[]
        {
            "none",
            "protection",
            "seeprom",
            "other"
        };

        public static readonly string[] OldFormatNames = new string[]
        {
            "none",
            "iNES 1.0",
            "NES 2.0"
        };

        public static bool HasMagic(byte[] data)
        {
            return data != null &&
                data.Length >= 4 &&
                data[0] == 0x4E &&
                data[1] == 0x53 &&
                data[2] == 0x48 &&
                data[3] == 0x1A;
        }

        public static string StatusName(int status)
        {
            if (status >= 0 && status < StatusNames.Length)
            {
                return StatusNames[status];
            }
            return "Invalid (" + status.ToString(CultureInfo.InvariantCulture) + ")";
        }

        public static string ConsoleName(int consoleType)
        {
            if (consoleType >= 0 && consoleType < ConsoleNames.Length)
            {
                return ConsoleNames[consoleType];
            }
            return "Invalid (" + consoleType.ToString(CultureInfo.InvariantCulture) + ")";
        }

        public static string TimingName(int timing)
        {
            if (timing >= 0 && timing < TimingNames.Length)
            {
                return TimingNames[timing];
            }
            return "Invalid (" + timing.ToString(CultureInfo.InvariantCulture) + ")";
        }

        public static string RomMediaName(int romMedia)
        {
            if (romMedia >= 0 && romMedia < RomMediaNames.Length)
            {
                return RomMediaNames[romMedia];
            }
            return "invalid(" + romMedia.ToString(CultureInfo.InvariantCulture) + ")";
        }

        public static string BootRoleName(int role)
        {
            if (role >= 0 && role < BootRoleNames.Length)
            {
                return BootRoleNames[role];
            }
            return "invalid(" + role.ToString(CultureInfo.InvariantCulture) + ")";
        }

        public static string AuxRoleName(int role)
        {
            if (role >= 0 && role < AuxRoleNames.Length)
            {
                return AuxRoleNames[role];
            }
            return "invalid(" + role.ToString(CultureInfo.InvariantCulture) + ")";
        }

        public static string OldFormatName(int oldFormat)
        {
            if (oldFormat >= 0 && oldFormat < OldFormatNames.Length)
            {
                return OldFormatNames[oldFormat];
            }
            return "invalid(" + oldFormat.ToString(CultureInfo.InvariantCulture) + ")";
        }

        /// <summary>
        /// Decode one NSH/NES 2.0 RAM size nibble. 0 means no memory;
        /// n (1-15) means 64 &lt;&lt; n bytes.
        /// </summary>
        public static long DecodeRamSize(int nibble)
        {
            int value = nibble & 0x0F;
            if (value == 0)
            {
                return 0;
            }
            return 64L << value;
        }

        public static bool IsSystemConsoleType(int consoleType)
        {
            return consoleType == 5 ||
                consoleType == 6 ||
                consoleType == 7 ||
                consoleType == 8 ||
                consoleType == 9 ||
                consoleType == 10 ||
                consoleType == 11 ||
                consoleType == 13 ||
                consoleType == 14 ||
                consoleType == 15 ||
                consoleType == SystemConsoleNesClone;
        }

        public static string FormatKey(int status, int mapperId, int variant)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "({0}, 0x{1:X4}, {2})",
                status,
                mapperId,
                variant);
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes > 0 && (bytes % 1024) == 0)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} bytes ({1} KiB)",
                    bytes,
                    bytes / 1024);
            }
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} bytes",
                bytes);
        }
    }

    /// <summary>
    /// Parsed NSH version 1 cartridge or version 2 standalone system header.
    /// </summary>
    public sealed class NshHeader
    {
        public byte[] RawHeader = new byte[0];
        public int Version;
        public int HeaderSize;
        public int Status;
        public int HeaderFlags;
        public int MapperId;
        public int Variant;
        public int MapperFlags;
        public long PrgRomSize;
        public long ChrRomSize;
        public int PrgRamSizes;
        public int ChrRamSizes;
        public int CartFlags;
        public int Timing;
        public int ConsoleType;
        public int ConsoleFlags;
        public int ExpansionDevice;
        public int MiscRoms;
        public int OldMapper;
        public int OldSubmapper;
        public int OldFormat;

        // Version 2 system extension.
        public int SystemFlags;
        public int RomMedia;
        public int BootRomRole;
        public int AuxRomRole;
        public long BootRomSize;
        public long AuxRomSize;

        public bool IsSystemImage
        {
            get
            {
                return Version == NshFormat.Version2 &&
                    (HeaderFlags & NshFormat.HeaderFlagSystem) != 0;
            }
        }

        public bool HasTrainer
        {
            get { return (CartFlags & NshFormat.CartTrainer) != 0; }
        }

        public bool HasBattery
        {
            get { return (CartFlags & NshFormat.CartBattery) != 0; }
        }

        public bool HasFourScreen
        {
            get { return (CartFlags & NshFormat.CartFourScreen) != 0; }
        }

        public bool HasHardwiredMirroring
        {
            get { return (CartFlags & NshFormat.CartHardwiredMirroring) != 0; }
        }

        public bool LegacyEscape
        {
            get { return Status == 7; }
        }
    }

    /// <summary>
    /// Result of validating an NSH image header, payload layout and registry key.
    /// </summary>
    public sealed class NshValidationResult
    {
        public bool IsNsh;
        public NshHeader Header;
        public NshRegistryEntry Entry;
        public NshSystemProfile SystemProfile;
        public bool LayoutValid;

        public long FileLength;
        public long TrainerOffset = -1;
        public long PrgOffset = -1;
        public long ChrOffset = -1;
        public long MiscOffset = -1;
        public long MiscSize = -1;
        public long BootOffset = -1;
        public long AuxOffset = -1;

        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();

        public bool IsValid
        {
            get { return IsNsh && Errors.Count == 0; }
        }

        public bool CanPrepCartridge
        {
            get
            {
                return IsValid &&
                    Header != null &&
                    Header.Version == NshFormat.Version1 &&
                    !Header.IsSystemImage;
            }
        }
    }

    /// <summary>
    /// NSH parser and validator matching docs/SPEC.md and the NSH registry rules.
    /// </summary>
    public static class NshFormatValidator
    {
        private static readonly int[] ValidVsPpuTypes = new int[] { 0, 2, 3, 4, 5, 8, 9, 10, 11 };

        public static NshValidationResult AnalyzeFile(string path)
        {
            long length;
            byte[] prefix;
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                length = stream.Length;
                int prefixLength = (int)Math.Min(48L, length);
                prefix = new byte[prefixLength];
                int read = 0;
                while (read < prefixLength)
                {
                    int chunk = stream.Read(prefix, read, prefixLength - read);
                    if (chunk <= 0)
                    {
                        break;
                    }
                    read += chunk;
                }
            }
            return Analyze(prefix, length);
        }

        public static NshValidationResult Analyze(byte[] data)
        {
            return Analyze(data, data == null ? 0L : data.LongLength);
        }

        private static NshValidationResult Analyze(byte[] prefix, long fileLength)
        {
            NshValidationResult result = new NshValidationResult();
            result.FileLength = fileLength;
            result.IsNsh = NshFormat.HasMagic(prefix);
            if (!result.IsNsh)
            {
                result.Errors.Add("not an NSH file (bad magic; expected NSH 1A)");
                return result;
            }
            if (fileLength < NshFormat.HeaderSizeV1 || prefix == null || prefix.Length < NshFormat.HeaderSizeV1)
            {
                result.Errors.Add("file is shorter than the 32-byte NSH header");
                return result;
            }

            NshHeader header = ParseCommonHeader(prefix);
            int version = header.Version;
            if (version == NshFormat.Version1)
            {
                header.RawHeader = CopyBytes(prefix, 0, NshFormat.HeaderSizeV1);
            }
            else if (version == NshFormat.Version2)
            {
                if (fileLength < NshFormat.HeaderSizeV2 || prefix.Length < NshFormat.HeaderSizeV2)
                {
                    result.Header = header;
                    header.RawHeader = CopyBytes(prefix, 0, NshFormat.HeaderSizeV1);
                    result.Errors.Add("file is shorter than the 48-byte NSH system header");
                    ValidateHeader(result);
                    return result;
                }
                header.RawHeader = CopyBytes(prefix, 0, NshFormat.HeaderSizeV2);
                header.SystemFlags = prefix[32];
                header.RomMedia = prefix[33];
                header.BootRomRole = prefix[34];
                header.AuxRomRole = prefix[35];
                header.BootRomSize = ReadUInt32(prefix, 36);
                header.AuxRomSize = ReadUInt32(prefix, 40);
            }
            else
            {
                header.RawHeader = CopyBytes(prefix, 0, Math.Min(NshFormat.HeaderSizeV1, prefix.Length));
            }
            result.Header = header;

            ValidateHeader(result);
            SplitPayload(result);
            ValidateRegistry(result);
            return result;
        }

        private static NshHeader ParseCommonHeader(byte[] data)
        {
            NshHeader header = new NshHeader();
            header.Version = data[4];
            header.HeaderSize = data[5];
            header.Status = data[6];
            header.HeaderFlags = data[7];
            header.MapperId = ReadUInt16(data, 8);
            header.Variant = data[10];
            header.MapperFlags = data[11];
            header.PrgRomSize = ReadUInt32(data, 12);
            header.ChrRomSize = ReadUInt32(data, 16);
            header.PrgRamSizes = data[20];
            header.ChrRamSizes = data[21];
            header.CartFlags = data[22];
            header.Timing = data[23];
            header.ConsoleType = data[24];
            header.ConsoleFlags = data[25];
            header.ExpansionDevice = data[26];
            header.MiscRoms = data[27];
            header.OldMapper = ReadUInt16(data, 28);
            header.OldSubmapper = data[30];
            header.OldFormat = data[31];
            return header;
        }

        private static void ValidateHeader(NshValidationResult result)
        {
            NshHeader header = result.Header;
            if (header == null)
            {
                return;
            }
            if (header.Version != NshFormat.Version1 && header.Version != NshFormat.Version2)
            {
                AddError(result, "unsupported NSH version " + header.Version.ToString(CultureInfo.InvariantCulture));
                return;
            }
            if ((header.Status & 0xF0) != 0)
            {
                AddError(result, "reserved status bits are set");
            }
            if (header.MapperFlags != 0)
            {
                AddError(result, "mapper_flags must be zero");
            }
            if (header.Version == NshFormat.Version1)
            {
                ValidateCartridgeHeader(result, header);
            }
            else
            {
                ValidateSystemHeader(result, header);
            }
        }

        private static void ValidateCartridgeHeader(NshValidationResult result, NshHeader header)
        {
            if (header.HeaderSize != NshFormat.HeaderSizeV1)
            {
                AddError(result, string.Format(
                    CultureInfo.InvariantCulture,
                    "header_size must be 32 in version 1, got {0}",
                    header.HeaderSize));
            }
            if (header.HeaderFlags != 0)
            {
                AddError(result, "header_flags must be zero in version 1");
            }
            if (header.Status < 0 || header.Status > 7)
            {
                AddError(result, string.Format(
                    CultureInfo.InvariantCulture,
                    "status must be 0-7, got {0}",
                    header.Status));
            }
            if ((header.CartFlags & 0xE0) != 0)
            {
                AddError(result, "reserved cart_flags bits are set");
            }
            if ((header.Timing & 0xFC) != 0)
            {
                AddError(result, "reserved timing bits are set");
            }
            if ((header.MiscRoms & 0xFC) != 0)
            {
                AddError(result, "reserved misc_roms bits are set");
            }
            if (header.ConsoleType < 0 || header.ConsoleType > 12)
            {
                AddError(result, string.Format(
                    CultureInfo.InvariantCulture,
                    "console_type must be 0-12 in version 1, got {0}",
                    header.ConsoleType));
            }
            if (header.ConsoleType == 1)
            {
                int hardware = (header.ConsoleFlags >> 4) & 0x0F;
                int ppu = header.ConsoleFlags & 0x0F;
                if (hardware > 6)
                {
                    AddError(result, "invalid Vs. hardware type " + hardware.ToString(CultureInfo.InvariantCulture));
                }
                if (!IsValidVsPpu(ppu))
                {
                    AddError(result, "invalid Vs. PPU type " + ppu.ToString(CultureInfo.InvariantCulture));
                }
            }
            else if (header.ConsoleFlags != 0)
            {
                AddError(result, "console_flags must be zero for non-Vs. consoles");
            }
            if (header.ExpansionDevice > NshFormat.MaxExpansionDevice)
            {
                AddError(result, string.Format(
                    CultureInfo.InvariantCulture,
                    "expansion_device must be 0x00-0x50, got 0x{0:X2}",
                    header.ExpansionDevice));
            }

            if (header.Status == 7)
            {
                if (header.MapperId > 0xFFF)
                {
                    AddError(result, "legacy escape mapper_id must be 0-4095");
                }
                if (header.Variant > 0x0F)
                {
                    AddError(result, "legacy escape variant must be 0-15");
                }
                if (header.OldFormat != 1 && header.OldFormat != 2)
                {
                    AddError(result, "legacy escape requires old_format 1 (iNES 1.0) or 2 (NES 2.0)");
                }
                else
                {
                    if (header.OldFormat == 1 && header.OldSubmapper != 0)
                    {
                        AddError(result, "iNES 1.0 legacy escape requires old_submapper 0");
                    }
                    if (header.OldMapper != header.MapperId)
                    {
                        AddError(result, "legacy escape old_mapper must match mapper_id");
                    }
                    if (header.OldSubmapper != header.Variant)
                    {
                        AddError(result, "legacy escape old_submapper must match variant");
                    }
                }
            }
            else
            {
                if (header.OldFormat == 0)
                {
                    if (header.OldMapper != 0xFFFF || header.OldSubmapper != 0xFF)
                    {
                        AddError(result, "old_format 0 requires old_mapper 0xFFFF and old_submapper 0xFF");
                    }
                }
                else if (header.OldFormat == 1)
                {
                    if (header.OldMapper > 0xFFF)
                    {
                        AddError(result, "iNES 1.0 old_mapper must be 0-4095");
                    }
                    if (header.OldSubmapper != 0)
                    {
                        AddError(result, "iNES 1.0 old_submapper must be 0");
                    }
                }
                else if (header.OldFormat == 2)
                {
                    if (header.OldMapper > 0xFFF)
                    {
                        AddError(result, "NES 2.0 old_mapper must be 0-4095");
                    }
                    if (header.OldSubmapper > 0x0F)
                    {
                        AddError(result, "NES 2.0 old_submapper must be 0-15");
                    }
                }
                else
                {
                    AddError(result, "invalid old_format " + header.OldFormat.ToString(CultureInfo.InvariantCulture));
                }
            }
        }

        private static void ValidateSystemHeader(NshValidationResult result, NshHeader header)
        {
            if (header.HeaderSize != NshFormat.HeaderSizeV2)
            {
                AddError(result, string.Format(
                    CultureInfo.InvariantCulture,
                    "header_size must be 48 in version 2, got {0}",
                    header.HeaderSize));
            }
            if ((header.HeaderFlags & 0xFE) != 0)
            {
                AddError(result, "reserved header_flags bits are set");
            }
            if ((header.HeaderFlags & NshFormat.HeaderFlagSystem) == 0)
            {
                AddError(result, "version 2 header_flags must set the standalone system flag");
            }
            if (header.Status != 5)
            {
                AddError(result, "standalone system images must use status 5 (VT-type / plug-and-play)");
            }
            if ((header.CartFlags & 0xE0) != 0)
            {
                AddError(result, "reserved cart_flags bits are set");
            }
            if (header.CartFlags != 0)
            {
                AddError(result, "standalone system images must have cart_flags 0");
            }
            if ((header.Timing & 0xFC) != 0)
            {
                AddError(result, "reserved timing bits are set");
            }
            if ((header.MiscRoms & 0xFC) != 0)
            {
                AddError(result, "reserved misc_roms bits are set");
            }
            if (header.MiscRoms != 0)
            {
                AddError(result, "misc_roms must be zero for standalone systems");
            }
            if (header.OldFormat != 0 ||
                header.OldMapper != 0xFFFF ||
                header.OldSubmapper != 0xFF)
            {
                AddError(result, "standalone system images must not carry a legacy alias");
            }
            if (header.PrgRomSize == 0)
            {
                AddError(result, "standalone system image must have a main ROM");
            }
            if (header.ChrRomSize != 0)
            {
                AddError(result, "standalone system images must have chr_rom_size 0");
            }
            if (header.PrgRamSizes != 0 || header.ChrRamSizes != 0)
            {
                AddError(result, "standalone system images must have cartridge RAM size bytes 0");
            }
            if (!NshFormat.IsSystemConsoleType(header.ConsoleType))
            {
                AddError(result, string.Format(
                    CultureInfo.InvariantCulture,
                    "console_type {0} is not defined for version 2 standalone system images",
                    header.ConsoleType));
            }
            if (header.ConsoleFlags != 0)
            {
                AddError(result, "console_flags must be zero for standalone systems");
            }
            if (header.ExpansionDevice != 0)
            {
                AddError(result, "expansion_device must be zero for standalone systems");
            }
            if ((header.SystemFlags & 0xFC) != 0)
            {
                AddError(result, "reserved system_flags bits are set");
            }
            if (header.RomMedia < 0 || header.RomMedia > 5)
            {
                AddError(result, "rom_media must be 0-5");
            }
            if (header.BootRomRole < 0 || header.BootRomRole > 1)
            {
                AddError(result, "boot_rom_role must be 0-1");
            }
            if (header.AuxRomRole < 0 || header.AuxRomRole > 3)
            {
                AddError(result, "aux_rom_role must be 0-3");
            }

            bool hasBootFlag = (header.SystemFlags & 0x01) != 0;
            bool hasBootSize = header.BootRomSize > 0;
            if (hasBootFlag != hasBootSize)
            {
                AddError(result, "system_flags boot-ROM bit must match boot_rom_size");
            }
            if (hasBootSize)
            {
                if (header.BootRomRole != 1)
                {
                    AddError(result, "a boot ROM payload requires boot_rom_role soc_internal");
                }
            }
            else if (header.BootRomRole != 0)
            {
                AddError(result, "boot_rom_role must be none when boot_rom_size is zero");
            }

            bool hasAuxFlag = (header.SystemFlags & 0x02) != 0;
            bool hasAuxSize = header.AuxRomSize > 0;
            if (hasAuxFlag != hasAuxSize)
            {
                AddError(result, "system_flags auxiliary-ROM bit must match aux_rom_size");
            }
            if (hasAuxSize)
            {
                if (header.AuxRomRole == 0)
                {
                    AddError(result, "an auxiliary ROM payload requires a nonzero aux_rom_role");
                }
            }
            else if (header.AuxRomRole != 0)
            {
                AddError(result, "aux_rom_role must be none when aux_rom_size is zero");
            }

            if (header.RawHeader.Length >= 48)
            {
                for (int index = 44; index < 48; index++)
                {
                    if (header.RawHeader[index] != 0)
                    {
                        AddError(result, "reserved system header bytes are set");
                        break;
                    }
                }
            }
        }

        private static bool IsValidVsPpu(int ppu)
        {
            for (int index = 0; index < ValidVsPpuTypes.Length; index++)
            {
                if (ValidVsPpuTypes[index] == ppu)
                {
                    return true;
                }
            }
            return false;
        }

        private static void SplitPayload(NshValidationResult result)
        {
            NshHeader header = result.Header;
            if (header == null)
            {
                return;
            }
            long length = result.FileLength;
            if (header.Version == NshFormat.Version1 && header.HeaderSize == NshFormat.HeaderSizeV1)
            {
                long position = header.HeaderSize;
                if (header.HasTrainer)
                {
                    if (position + NshFormat.TrainerSize > length)
                    {
                        AddError(result, "declared 512-byte trainer is truncated");
                        return;
                    }
                    result.TrainerOffset = position;
                    position += NshFormat.TrainerSize;
                }
                result.PrgOffset = position;
                long prgEnd = position + header.PrgRomSize;
                if (prgEnd > length)
                {
                    AddError(result, string.Format(
                        CultureInfo.InvariantCulture,
                        "PRG ROM is truncated: header declares {0} bytes, {1} present",
                        header.PrgRomSize,
                        Math.Max(0L, length - position)));
                    return;
                }
                result.ChrOffset = prgEnd;
                long chrEnd = prgEnd + header.ChrRomSize;
                if (chrEnd > length)
                {
                    AddError(result, string.Format(
                        CultureInfo.InvariantCulture,
                        "CHR ROM is truncated: header declares {0} bytes, {1} present",
                        header.ChrRomSize,
                        Math.Max(0L, length - prgEnd)));
                    return;
                }
                result.MiscOffset = chrEnd;
                result.MiscSize = length - chrEnd;
                result.LayoutValid = true;
                if (header.MiscRoms == 0 && result.MiscSize != 0)
                {
                    AddError(result, string.Format(
                        CultureInfo.InvariantCulture,
                        "{0} undeclared trailing bytes after CHR ROM",
                        result.MiscSize));
                }
                else if (header.MiscRoms > 0 && result.MiscSize == 0)
                {
                    AddError(result, "misc_roms is nonzero but the miscellaneous tail is empty");
                }
                return;
            }

            if (header.Version == NshFormat.Version2 && header.HeaderSize == NshFormat.HeaderSizeV2)
            {
                long position = header.HeaderSize;
                result.PrgOffset = position;
                long mainEnd = position + header.PrgRomSize;
                if (mainEnd > length)
                {
                    AddError(result, string.Format(
                        CultureInfo.InvariantCulture,
                        "system ROM is truncated: header declares {0} bytes, {1} present",
                        header.PrgRomSize,
                        Math.Max(0L, length - position)));
                    return;
                }
                position = mainEnd;
                if (header.BootRomSize > 0)
                {
                    result.BootOffset = position;
                }
                long bootEnd = position + header.BootRomSize;
                if (bootEnd > length)
                {
                    AddError(result, string.Format(
                        CultureInfo.InvariantCulture,
                        "SoC boot ROM is truncated: header declares {0} bytes, {1} present",
                        header.BootRomSize,
                        Math.Max(0L, length - position)));
                    return;
                }
                position = bootEnd;
                if (header.AuxRomSize > 0)
                {
                    result.AuxOffset = position;
                }
                long auxEnd = position + header.AuxRomSize;
                if (auxEnd > length)
                {
                    AddError(result, string.Format(
                        CultureInfo.InvariantCulture,
                        "auxiliary ROM is truncated: header declares {0} bytes, {1} present",
                        header.AuxRomSize,
                        Math.Max(0L, length - position)));
                    return;
                }
                position = auxEnd;
                result.LayoutValid = true;
                if (length != position)
                {
                    AddError(result, string.Format(
                        CultureInfo.InvariantCulture,
                        "{0} undeclared trailing bytes after system payload",
                        length - position));
                }
            }
        }

        private static void ValidateRegistry(NshValidationResult result)
        {
            NshHeader header = result.Header;
            if (header == null)
            {
                return;
            }
            if (header.Version == NshFormat.Version1)
            {
                if (header.Status >= 0 && header.Status <= 6)
                {
                    NshRegistryEntry entry = NshRegistry.FindEntry(
                        header.Status,
                        header.MapperId,
                        header.Variant);
                    result.Entry = entry;
                    if (entry == null)
                    {
                        AddError(result, "NSH header uses a canonical key with no registry entry: " +
                            NshFormat.FormatKey(header.Status, header.MapperId, header.Variant));
                        return;
                    }
                    if (entry.IsProvisional)
                    {
                        AddWarning(result, "provisional registry entry: " + entry.Name);
                    }
                    ValidateMiscRom(result, entry);
                }
                return;
            }

            if (header.Version == NshFormat.Version2)
            {
                NshRegistryEntry entry = NshRegistry.FindEntry(
                    header.Status,
                    header.MapperId,
                    header.Variant);
                result.Entry = entry;
                if (entry == null)
                {
                    AddError(result, "system image key " +
                        NshFormat.FormatKey(header.Status, header.MapperId, header.Variant) +
                        " has no registry entry");
                    return;
                }
                if (!entry.DirectDispatch)
                {
                    AddError(result, "system image key is not marked direct_dispatch");
                }
                if (entry.IsProvisional)
                {
                    AddWarning(result, "provisional registry entry: " + entry.Name);
                }
                NshSystemProfile profile = NshRegistry.FindSystemProfile(
                    header.Status,
                    header.MapperId,
                    header.Variant);
                result.SystemProfile = profile;
                if (profile == null)
                {
                    AddError(result, "board '" + entry.Name + "' has no standalone system profile");
                    return;
                }
                if (!entry.AllowsConsole(header.ConsoleType))
                {
                    AddError(result, "board '" + entry.Name + "' does not accept console_type " +
                        header.ConsoleType.ToString(CultureInfo.InvariantCulture));
                }
                string mediaName = NshFormat.RomMediaName(header.RomMedia);
                if (!NshRegistry.RuleAllowsValue(profile.RomMedia, mediaName))
                {
                    AddError(result, "board '" + entry.Name + "' does not accept rom_media " + mediaName);
                }
                string bootRoleName = NshFormat.BootRoleName(header.BootRomRole);
                if (!NshRegistry.RuleAllowsValue(profile.BootRomRoles, bootRoleName))
                {
                    AddError(result, "board '" + entry.Name + "' does not accept boot_rom_role " + bootRoleName);
                }
                if (!NshRegistry.RuleAllowsLong(profile.BootRomSizes, header.BootRomSize))
                {
                    AddError(result, "board '" + entry.Name + "' does not accept boot_rom_size " +
                        header.BootRomSize.ToString(CultureInfo.InvariantCulture));
                }
                string auxRoleName = NshFormat.AuxRoleName(header.AuxRomRole);
                if (!NshRegistry.RuleAllowsValue(profile.AuxRomRoles, auxRoleName))
                {
                    AddError(result, "board '" + entry.Name + "' does not accept aux_rom_role " + auxRoleName);
                }
                if (!NshRegistry.RuleAllowsLong(profile.AuxRomSizes, header.AuxRomSize))
                {
                    AddError(result, "board '" + entry.Name + "' does not accept aux_rom_size " +
                        header.AuxRomSize.ToString(CultureInfo.InvariantCulture));
                }
            }
        }

        private static void ValidateMiscRom(NshValidationResult result, NshRegistryEntry entry)
        {
            NshHeader header = result.Header;
            long expected = entry.MiscRomSize;
            if (expected == 0)
            {
                if (header.MiscRoms != 0)
                {
                    AddError(result, "board '" + entry.Name + "' expects no miscellaneous ROM (header declares " +
                        header.MiscRoms.ToString(CultureInfo.InvariantCulture) + ")");
                }
                else if (result.LayoutValid && result.MiscSize != 0)
                {
                    AddError(result, "board '" + entry.Name + "' expects no miscellaneous ROM (payload has " +
                        result.MiscSize.ToString(CultureInfo.InvariantCulture) + " trailing bytes)");
                }
                return;
            }
            if (header.MiscRoms != 1)
            {
                AddError(result, "board '" + entry.Name + "' requires exactly one " +
                    expected.ToString(CultureInfo.InvariantCulture) +
                    "-byte miscellaneous ROM (header declares " +
                    header.MiscRoms.ToString(CultureInfo.InvariantCulture) + ")");
            }
            else if (result.LayoutValid && result.MiscSize != expected)
            {
                AddError(result, "board '" + entry.Name + "' requires a " +
                    expected.ToString(CultureInfo.InvariantCulture) +
                    "-byte miscellaneous ROM (payload has " +
                    result.MiscSize.ToString(CultureInfo.InvariantCulture) + " bytes)");
            }
        }

        public static string BuildSummary(NshValidationResult result)
        {
            StringBuilder text = new StringBuilder();
            if (result == null)
            {
                return "No NSH data.";
            }
            if (!result.IsNsh)
            {
                return "Not an NSH file (bad magic).";
            }
            NshHeader header = result.Header;
            if (header == null)
            {
                text.AppendLine("NSH (header unreadable)");
                AppendMessages(text, result);
                return text.ToString();
            }

            string kind = header.Version == NshFormat.Version2 ? "standalone system" : "cartridge";
            string statusText = result.Errors.Count == 0 ? "VALID" : "INVALID";
            if (result.Warnings.Count > 0 && result.Errors.Count == 0)
            {
                statusText = "VALID (warnings)";
            }
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "NSH v{0} {1} | {2}",
                header.Version,
                kind,
                statusText));
            text.AppendLine("Lane: " + header.Status.ToString(CultureInfo.InvariantCulture) +
                " - " + NshFormat.StatusName(header.Status));
            if (result.Entry != null)
            {
                text.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "Board: {0} [{1}] | {2} | {3}",
                    result.Entry.Name,
                    NshFormat.FormatKey(result.Entry.Status, result.Entry.MapperId, result.Entry.Variant),
                    result.Entry.Family,
                    result.Entry.ImageRole));
                text.AppendLine("Maker: " + result.Entry.Manufacturer +
                    " | regions: " + result.Entry.Regions +
                    " | " + result.Entry.Confidence);
                text.AppendLine("Handler: " + result.Entry.Handler +
                    " | hardwired mirroring: " + result.Entry.HardwiredMirroring);
            }
            else if (header.Version == NshFormat.Version1 && header.Status == 7)
            {
                text.AppendLine("Board: legacy escape (no canonical registry entry)");
            }
            else if (header.Version == NshFormat.Version1)
            {
                text.AppendLine("Board: unknown registry key");
            }

            if (header.Version == NshFormat.Version1)
            {
                AppendCartridgeSummary(text, result, header);
            }
            else
            {
                AppendSystemSummary(text, result, header);
            }
            AppendMessages(text, result);
            return text.ToString();
        }

        private static void AppendCartridgeSummary(
            StringBuilder text,
            NshValidationResult result,
            NshHeader header)
        {
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "Header: {0} bytes | PRG {1} | CHR {2}",
                header.HeaderSize,
                NshFormat.FormatBytes(header.PrgRomSize),
                NshFormat.FormatBytes(header.ChrRomSize)));
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "Payload: {0} bytes | trainer {1} | misc count {2}, tail {3}",
                result.FileLength,
                header.HasTrainer ? "yes (512 bytes)" : "no",
                header.MiscRoms,
                result.MiscSize >= 0 ? NshFormat.FormatBytes(result.MiscSize) : "unknown"));
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "RAM: PRG {0} + NVRAM {1}; CHR {2} + NVRAM {3}",
                NshFormat.FormatBytes(NshFormat.DecodeRamSize(header.PrgRamSizes & 0x0F)),
                NshFormat.FormatBytes(NshFormat.DecodeRamSize((header.PrgRamSizes >> 4) & 0x0F)),
                NshFormat.FormatBytes(NshFormat.DecodeRamSize(header.ChrRamSizes & 0x0F)),
                NshFormat.FormatBytes(NshFormat.DecodeRamSize((header.ChrRamSizes >> 4) & 0x0F))));
            text.AppendLine("Flags: " + BuildMirroringText(header) +
                " | battery " + (header.HasBattery ? "yes" : "no") +
                " | four-screen " + (header.HasFourScreen ? "yes" : "no") +
                " | hardwired " + (header.HasHardwiredMirroring ? "yes" : "no"));
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "Timing: {0} - {1} | Console: {2} - {3}",
                header.Timing,
                NshFormat.TimingName(header.Timing),
                header.ConsoleType,
                NshFormat.ConsoleName(header.ConsoleType)));
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "Console flags: 0x{0:X2} | expansion device: 0x{1:X2}",
                header.ConsoleFlags,
                header.ExpansionDevice));
            if (header.OldFormat == 0)
            {
                text.AppendLine("Legacy alias: none");
            }
            else
            {
                text.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "Legacy alias: {0} mapper {1}.{2}",
                    NshFormat.OldFormatName(header.OldFormat),
                    header.OldMapper,
                    header.OldSubmapper));
            }
        }

        private static void AppendSystemSummary(
            StringBuilder text,
            NshValidationResult result,
            NshHeader header)
        {
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "Header: {0} bytes | main ROM {1} | media {2} ({3})",
                header.HeaderSize,
                NshFormat.FormatBytes(header.PrgRomSize),
                header.RomMedia,
                NshFormat.RomMediaName(header.RomMedia)));
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "Boot ROM: {0} ({1}) | Aux ROM: {2} ({3})",
                header.BootRomRole >= 0 && header.BootRomRole < NshFormat.BootRoleNames.Length
                    ? NshFormat.BootRoleNames[header.BootRomRole] : "invalid",
                NshFormat.FormatBytes(header.BootRomSize),
                header.AuxRomRole >= 0 && header.AuxRomRole < NshFormat.AuxRoleNames.Length
                    ? NshFormat.AuxRoleNames[header.AuxRomRole] : "invalid",
                NshFormat.FormatBytes(header.AuxRomSize)));
            text.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "Timing: {0} - {1} | Console: {2} - {3}",
                header.Timing,
                NshFormat.TimingName(header.Timing),
                header.ConsoleType,
                NshFormat.ConsoleName(header.ConsoleType)));
            if (result.SystemProfile != null)
            {
                NshSystemProfile profile = result.SystemProfile;
                text.AppendLine("Profile: " + profile.MameConfig +
                    " | banking: " + profile.Banking +
                    " | protection: " + profile.Protection);
            }
        }

        private static void AppendMessages(StringBuilder text, NshValidationResult result)
        {
            for (int index = 0; index < result.Warnings.Count; index++)
            {
                text.AppendLine("WARN: " + result.Warnings[index]);
            }
            for (int index = 0; index < result.Errors.Count; index++)
            {
                text.AppendLine("ERROR: " + result.Errors[index]);
            }
        }

        public static string BuildMirroringText(NshHeader header)
        {
            string mirroring;
            if ((header.CartFlags & NshFormat.CartMirroring) == 0)
            {
                mirroring = "vertical arrangement (mirrored horizontally) or mapper-controlled";
            }
            else
            {
                mirroring = "horizontal arrangement (mirrored vertically)";
            }
            if (header.HasHardwiredMirroring)
            {
                mirroring += ", hardwired";
            }
            return mirroring;
        }

        public static string BuildVsPpuText(int consoleType, int consoleFlags)
        {
            if (consoleType != 1)
            {
                return "Not Defined";
            }
            int ppu = consoleFlags & 0x0F;
            switch (ppu)
            {
                case 0: return "RP2C03B - bog standard RGB palette";
                case 2: return "RP2C04-0001 - scrambled palette + new colors";
                case 3: return "RP2C04-0002 - scrambled palette + new colors";
                case 4: return "RP2C04-0003 - scrambled palette + new colors";
                case 5: return "RP2C04-0004 - scrambled palette + new colors";
                case 8: return "RC2C05-01 - normal palette, ID bits 1B";
                case 9: return "RC2C05-02 - normal palette, ID bits 3D";
                case 10: return "RC2C05-03 - normal palette, ID bits 1C";
                case 11: return "RC2C05-04 - normal palette, ID bits 1B";
                default: return "Not Defined";
            }
        }

        public static string BuildVsModeText(int consoleType, int consoleFlags)
        {
            if (consoleType != 1)
            {
                return "Not Defined";
            }
            int hardware = (consoleFlags >> 4) & 0x0F;
            switch (hardware)
            {
                case 0: return "Normal - no special mode(s)";
                case 1: return "RBI Baseball - protection hardware at 5E0xh";
                case 2: return "TKO Boxing - protection hardware at 5E0xh";
                case 3: return "Super Xevious - protection hardware at 5xxxh";
                default: return "Not Defined";
            }
        }

        private static void AddError(NshValidationResult result, string message)
        {
            result.Errors.Add(message);
        }

        private static void AddWarning(NshValidationResult result, string message)
        {
            result.Warnings.Add(message);
        }

        private static int ReadUInt16(byte[] data, int offset)
        {
            return (int)data[offset] | ((int)data[offset + 1] << 8);
        }

        private static long ReadUInt32(byte[] data, int offset)
        {
            return (long)data[offset] |
                ((long)data[offset + 1] << 8) |
                ((long)data[offset + 2] << 16) |
                ((long)data[offset + 3] << 24);
        }

        private static byte[] CopyBytes(byte[] data, int offset, int count)
        {
            byte[] copy = new byte[count];
            if (count > 0)
            {
                Array.Copy(data, offset, copy, 0, count);
            }
            return copy;
        }
    }

    /// <summary>
    /// File helpers used by the NSH preparation/splitting path.
    /// </summary>
    public static class NshFileTools
    {
        private const int BufferSize = 81920;

        public static void StripHeader(string sourcePath, string outputPath, int headerSize)
        {
            long length;
            using (FileStream input = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                length = input.Length;
            }
            if (headerSize < 0 || headerSize > length)
            {
                throw new InvalidDataException("Header size is outside the source file.");
            }
            CopyRange(sourcePath, headerSize, length - headerSize, outputPath);
        }

        public static void CopyRange(string sourcePath, long offset, long length, string outputPath)
        {
            if (offset < 0 || length < 0)
            {
                throw new InvalidDataException("Negative offset or length.");
            }
            using (FileStream input = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (offset > input.Length || length > input.Length - offset)
                {
                    throw new InvalidDataException(string.Format(
                        CultureInfo.InvariantCulture,
                        "Requested range {0}+{1} is outside the {2}-byte source file.",
                        offset,
                        length,
                        input.Length));
                }
                using (FileStream output = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    input.Seek(offset, SeekOrigin.Begin);
                    byte[] buffer = new byte[BufferSize];
                    long remaining = length;
                    while (remaining > 0)
                    {
                        int wanted = remaining > buffer.Length ? buffer.Length : (int)remaining;
                        int read = input.Read(buffer, 0, wanted);
                        if (read <= 0)
                        {
                            throw new EndOfStreamException("Source file ended before the requested range was copied.");
                        }
                        output.Write(buffer, 0, read);
                        remaining -= read;
                    }
                }
            }
        }

        public static void CopyRangeToTwoFiles(
            string sourcePath,
            long offset,
            long length,
            string outputPath1,
            string outputPath2)
        {
            if (offset < 0 || length < 0)
            {
                throw new InvalidDataException("Negative offset or length.");
            }
            using (FileStream input = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (offset > input.Length || length > input.Length - offset)
                {
                    throw new InvalidDataException("Requested range is outside the source file.");
                }
                using (FileStream output1 = new FileStream(outputPath1, FileMode.Create, FileAccess.Write, FileShare.None))
                using (FileStream output2 = new FileStream(outputPath2, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    input.Seek(offset, SeekOrigin.Begin);
                    byte[] buffer = new byte[BufferSize];
                    long remaining = length;
                    while (remaining > 0)
                    {
                        int wanted = remaining > buffer.Length ? buffer.Length : (int)remaining;
                        int read = input.Read(buffer, 0, wanted);
                        if (read <= 0)
                        {
                            throw new EndOfStreamException("Source file ended before the requested range was copied.");
                        }
                        output1.Write(buffer, 0, read);
                        output2.Write(buffer, 0, read);
                        remaining -= read;
                    }
                }
            }
        }
    }
}
