using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace NshReader
{
    public enum LibraryStatusLevel
    {
        Valid,
        Warning,
        Invalid
    }

    /// <summary>
    /// One ROM file discovered by the library scanner.
    /// </summary>
    public sealed class LibraryRomEntry
    {
        public string FilePath;
        public string RelativePath;
        public string Format;
        public string MapperBoard;
        public string PrgSizeText;
        public string ChrSizeText;
        public string HeaderSizeText;
        public string FileSizeText;
        public string StatusText;
        public string StatusDetail;
        public LibraryStatusLevel Status;
    }

    /// <summary>
    /// Result of scanning a folder for NES / NSH ROM files.
    /// </summary>
    public sealed class LibraryScanResult
    {
        public string Folder;
        public bool Recursive;
        public readonly List<LibraryRomEntry> Entries = new List<LibraryRomEntry>();
        public readonly List<string> SkippedDirectories = new List<string>();
        public int ValidCount;
        public int WarningCount;
        public int InvalidCount;
    }

    /// <summary>
    /// Scans a folder for .nes and .nsh files and summarizes their headers
    /// without changing any files.
    /// </summary>
    public static class RomLibraryScanner
    {
        public static LibraryScanResult Scan(string folder, bool recursive)
        {
            if (folder == null)
            {
                throw new ArgumentNullException("folder");
            }
            string fullFolder = Path.GetFullPath(folder);
            if (!Directory.Exists(fullFolder))
            {
                throw new DirectoryNotFoundException("Folder not found: " + fullFolder);
            }

            LibraryScanResult result = new LibraryScanResult();
            result.Folder = fullFolder;
            result.Recursive = recursive;

            Stack<string> pending = new Stack<string>();
            pending.Push(fullFolder);
            while (pending.Count > 0)
            {
                string current = pending.Pop();
                string[] files;
                try
                {
                    files = Directory.GetFiles(current);
                }
                catch (Exception ex)
                {
                    result.SkippedDirectories.Add(current + " (" + ex.Message + ")");
                    continue;
                }

                for (int index = 0; index < files.Length; index++)
                {
                    string extension = Path.GetExtension(files[index]);
                    if (!string.Equals(extension, ".nes", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(extension, ".nsh", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    string relative = files[index].Substring(fullFolder.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    LibraryRomEntry entry = InspectFile(files[index], relative);
                    result.Entries.Add(entry);
                }

                if (!recursive)
                {
                    continue;
                }
                string[] directories;
                try
                {
                    directories = Directory.GetDirectories(current);
                }
                catch (Exception ex)
                {
                    result.SkippedDirectories.Add(current + " (" + ex.Message + ")");
                    continue;
                }
                for (int index = 0; index < directories.Length; index++)
                {
                    try
                    {
                        FileAttributes attributes = File.GetAttributes(directories[index]);
                        if ((attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            continue;
                        }
                    }
                    catch
                    {
                        continue;
                    }
                    pending.Push(directories[index]);
                }
            }

            result.Entries.Sort(delegate(LibraryRomEntry first, LibraryRomEntry second)
            {
                return string.Compare(first.RelativePath, second.RelativePath, StringComparison.OrdinalIgnoreCase);
            });
            for (int index = 0; index < result.Entries.Count; index++)
            {
                LibraryStatusLevel status = result.Entries[index].Status;
                if (status == LibraryStatusLevel.Valid)
                {
                    result.ValidCount++;
                }
                else if (status == LibraryStatusLevel.Warning)
                {
                    result.WarningCount++;
                }
                else
                {
                    result.InvalidCount++;
                }
            }
            return result;
        }

        public static LibraryRomEntry InspectFile(string filePath, string relativePath)
        {
            LibraryRomEntry entry = new LibraryRomEntry();
            entry.FilePath = filePath;
            entry.RelativePath = relativePath ?? Path.GetFileName(filePath);
            entry.Format = "Unknown";
            entry.MapperBoard = "";
            entry.PrgSizeText = "";
            entry.ChrSizeText = "";
            entry.HeaderSizeText = "";
            entry.StatusText = "INVALID";
            entry.StatusDetail = "";

            long fileLength = 0;
            try
            {
                FileInfo info = new FileInfo(filePath);
                fileLength = info.Length;
                entry.FileSizeText = FormatSizeCompact(fileLength);
                byte[] prefix = new byte[48];
                int read = 0;
                using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    int wanted = (int)Math.Min(prefix.Length, fileLength);
                    while (read < wanted)
                    {
                        int chunk = stream.Read(prefix, read, wanted - read);
                        if (chunk <= 0)
                        {
                            break;
                        }
                        read += chunk;
                    }
                }

                if (read >= 4 &&
                    prefix[0] == 0x4E && prefix[1] == 0x53 && prefix[2] == 0x48 && prefix[3] == 0x1A)
                {
                    InspectNsh(filePath, entry);
                }
                else if (read >= 4 &&
                    prefix[0] == 0x4E && prefix[1] == 0x45 && prefix[2] == 0x53 && prefix[3] == 0x1A)
                {
                    InspectLegacy(filePath, fileLength, prefix, read, entry);
                }
                else
                {
                    entry.Format = "Unknown";
                    entry.Status = LibraryStatusLevel.Invalid;
                    entry.StatusText = "INVALID";
                    entry.StatusDetail = read < 4
                        ? "File is too short for a ROM header"
                        : "Unrecognized header magic (expected NES or NSH)";
                }
            }
            catch (Exception ex)
            {
                entry.Format = "Unknown";
                entry.Status = LibraryStatusLevel.Invalid;
                entry.StatusText = "INVALID";
                entry.StatusDetail = ex.Message;
                if (entry.FileSizeText.Length == 0)
                {
                    entry.FileSizeText = "";
                }
            }
            return entry;
        }

        private static void InspectNsh(string filePath, LibraryRomEntry entry)
        {
            NshValidationResult result = NshFormatValidator.AnalyzeFile(filePath);
            NshHeader header = result.Header;
            if (header == null)
            {
                entry.Format = "NSH";
                entry.Status = LibraryStatusLevel.Invalid;
                entry.StatusText = "INVALID";
                entry.StatusDetail = result.Errors.Count > 0 ? string.Join("; ", result.Errors.ToArray()) : "NSH header could not be parsed";
                return;
            }

            entry.Format = header.Version == NshFormat.Version2 ? "NSH v2" : "NSH v1";
            entry.HeaderSizeText = header.HeaderSize.ToString(CultureInfo.InvariantCulture) + " B";
            entry.PrgSizeText = FormatSizeCompact(header.PrgRomSize);
            entry.ChrSizeText = FormatSizeCompact(header.ChrRomSize);

            if (result.Entry != null)
            {
                entry.MapperBoard = string.Format(
                    CultureInfo.InvariantCulture,
                    "Lane {0} - {1} [{2}]",
                    header.Status,
                    result.Entry.Name,
                    NshFormat.FormatKey(header.Status, header.MapperId, header.Variant));
            }
            else if (header.Version == NshFormat.Version1 && header.Status == 7)
            {
                entry.MapperBoard = string.Format(
                    CultureInfo.InvariantCulture,
                    "Legacy escape - mapper {0}.{1}",
                    header.MapperId,
                    header.Variant);
            }
            else
            {
                entry.MapperBoard = string.Format(
                    CultureInfo.InvariantCulture,
                    "Lane {0} - key 0x{1:X4}.{2}",
                    header.Status,
                    header.MapperId,
                    header.Variant);
            }

            if (result.Errors.Count > 0)
            {
                entry.Status = LibraryStatusLevel.Invalid;
                entry.StatusText = "INVALID";
                entry.StatusDetail = string.Join("; ", result.Errors.ToArray());
            }
            else if (result.Warnings.Count > 0)
            {
                entry.Status = LibraryStatusLevel.Warning;
                entry.StatusText = "WARNING";
                entry.StatusDetail = string.Join("; ", result.Warnings.ToArray());
            }
            else
            {
                entry.Status = LibraryStatusLevel.Valid;
                entry.StatusText = "VALID";
                entry.StatusDetail = header.Version == NshFormat.Version2
                    ? "Standalone system image"
                    : "Cartridge image";
            }
        }

        private static void InspectLegacy(
            string filePath,
            long fileLength,
            byte[] header,
            int headerRead,
            LibraryRomEntry entry)
        {
            if (headerRead < 16 || fileLength < 16)
            {
                entry.Format = "iNES";
                entry.HeaderSizeText = "16 B";
                entry.Status = LibraryStatusLevel.Invalid;
                entry.StatusText = "INVALID";
                entry.StatusDetail = "File is shorter than the 16-byte iNES/NES 2.0 header";
                return;
            }

            bool nes20 = (header[7] & 0x0C) == 0x08;
            entry.Format = nes20 ? "NES 2.0" : "iNES 1.0";
            entry.HeaderSizeText = "16 B";

            List<string> errors = new List<string>();
            List<string> warnings = new List<string>();
            int cartFlags = header[6] & 0x0F;
            int mapper;
            int submapper;
            long prgSize;
            long chrSize;
            int miscRoms = 0;

            if (nes20)
            {
                if ((header[12] & 0xFC) != 0)
                {
                    errors.Add("Reserved NES 2.0 timing bits are set");
                }
                if ((header[14] & 0xFC) != 0)
                {
                    errors.Add("Reserved NES 2.0 miscellaneous-ROM bits are set");
                }
                if ((header[15] & 0x80) != 0 || header[15] > 0x50)
                {
                    errors.Add("Invalid NES 2.0 expansion device");
                }

                mapper = ((header[6] >> 4) & 0x0F) |
                    (header[7] & 0xF0) |
                    ((header[8] & 0x0F) << 8);
                submapper = (header[8] >> 4) & 0x0F;
                int prgValue = header[4] | ((header[9] & 0x0F) << 8);
                int chrValue = header[5] | (((header[9] >> 4) & 0x0F) << 8);
                prgSize = DecodeNes20Size(prgValue, 16 * 1024);
                chrSize = DecodeNes20Size(chrValue, 8 * 1024);
                if (prgSize > 0xFFFFFFFFL || chrSize > 0xFFFFFFFFL)
                {
                    errors.Add("NES 2.0 ROM size exceeds 32-bit range");
                }
                miscRoms = header[14] & 0x03;
                int baseConsole = header[7] & 0x03;
                if (baseConsole == 3)
                {
                    int extended = header[13] & 0x0F;
                    if (extended < 3 || extended > 12)
                    {
                        errors.Add("Unsupported NES 2.0 extended console type " +
                            extended.ToString(CultureInfo.InvariantCulture));
                    }
                }
                else if (baseConsole != 1 && header[13] != 0)
                {
                    errors.Add("NES 2.0 byte 13 must be zero for this console type");
                }
            }
            else
            {
                mapper = ((header[6] >> 4) & 0x0F) | (header[7] & 0xF0);
                submapper = 0;
                prgSize = (long)header[4] * 16L * 1024L;
                chrSize = (long)header[5] * 8L * 1024L;
                int baseConsole = header[7] & 0x03;
                if (baseConsole > 2)
                {
                    errors.Add("Invalid iNES 1.0 console bits");
                }
            }

            entry.MapperBoard = string.Format(
                CultureInfo.InvariantCulture,
                "Mapper {0}.{1}",
                mapper,
                submapper);
            entry.PrgSizeText = FormatSizeCompact(prgSize);
            entry.ChrSizeText = FormatSizeCompact(chrSize);

            long position = 16;
            bool layoutBroken = false;
            if ((cartFlags & 0x04) != 0)
            {
                if (position + NshFormat.TrainerSize > fileLength)
                {
                    errors.Add("Declared 512-byte trainer is truncated");
                    layoutBroken = true;
                }
                else
                {
                    position += NshFormat.TrainerSize;
                }
            }
            if (!layoutBroken)
            {
                long prgEnd = position + prgSize;
                if (prgEnd > fileLength)
                {
                    errors.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "PRG ROM is truncated: header declares {0} bytes, {1} present",
                        prgSize,
                        Math.Max(0L, fileLength - position)));
                    layoutBroken = true;
                }
                else
                {
                    position = prgEnd;
                }
            }
            if (!layoutBroken)
            {
                long chrEnd = position + chrSize;
                if (chrEnd > fileLength)
                {
                    errors.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "CHR ROM is truncated: header declares {0} bytes, {1} present",
                        chrSize,
                        Math.Max(0L, fileLength - position)));
                    layoutBroken = true;
                }
                else
                {
                    position = chrEnd;
                }
            }
            if (!layoutBroken)
            {
                long trailing = fileLength - position;
                if (nes20 && miscRoms > 0)
                {
                    if (trailing == 0)
                    {
                        errors.Add("Miscellaneous ROM count is nonzero but the tail is empty");
                    }
                }
                else if (trailing > 0)
                {
                    warnings.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "{0} trailing byte(s) after ROM payload",
                        trailing));
                }
            }

            if (errors.Count > 0)
            {
                entry.Status = LibraryStatusLevel.Invalid;
                entry.StatusText = "INVALID";
                entry.StatusDetail = string.Join("; ", errors.ToArray());
            }
            else if (warnings.Count > 0)
            {
                entry.Status = LibraryStatusLevel.Warning;
                entry.StatusText = "WARNING";
                entry.StatusDetail = string.Join("; ", warnings.ToArray());
            }
            else
            {
                entry.Status = LibraryStatusLevel.Valid;
                entry.StatusText = "VALID";
                entry.StatusDetail = "Header and payload layout OK";
            }
        }

        private static long DecodeNes20Size(int value12, int unit)
        {
            if ((value12 >> 8) == 0x0F)
            {
                int exponent = (value12 >> 2) & 0x3F;
                int multiplier = (value12 & 0x03) * 2 + 1;
                if (exponent > 34)
                {
                    return 0x1000000000L;
                }
                return (1L << exponent) * multiplier;
            }
            return (long)value12 * unit;
        }

        public static string FormatSizeCompact(long bytes)
        {
            if (bytes == 0)
            {
                return "0";
            }
            if (bytes % (1024L * 1024L) == 0)
            {
                return (bytes / (1024L * 1024L)).ToString(CultureInfo.InvariantCulture) + " MiB";
            }
            if (bytes % 1024L == 0)
            {
                return (bytes / 1024L).ToString(CultureInfo.InvariantCulture) + " KiB";
            }
            return bytes.ToString(CultureInfo.InvariantCulture) + " B";
        }
    }
}
