using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NshReader;

internal static class Program
{
    private static int failures;
    private static int checks;

    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition)
        {
            failures++;
            Console.WriteLine("FAIL: " + message);
        }
    }

    private static void CheckContains(string text, string expected, string message)
    {
        Check(text != null && text.Contains(expected), message + " (missing '" + expected + "')");
    }

    private static void WriteUInt16(byte[] data, int offset, int value)
    {
        data[offset] = (byte)(value & 0xFF);
        data[offset + 1] = (byte)((value >> 8) & 0xFF);
    }

    private static void WriteUInt32(byte[] data, int offset, long value)
    {
        data[offset] = (byte)(value & 0xFF);
        data[offset + 1] = (byte)((value >> 8) & 0xFF);
        data[offset + 2] = (byte)((value >> 16) & 0xFF);
        data[offset + 3] = (byte)((value >> 24) & 0xFF);
    }

    private sealed class CartSpec
    {
        public int Status = 0;
        public int MapperId = 0;
        public int Variant = 0;
        public long PrgSize = 16384;
        public long ChrSize = 8192;
        public int PrgRamSizes = 0;
        public int ChrRamSizes = 0;
        public int CartFlags = 1;
        public int Timing = 0;
        public int ConsoleType = 0;
        public int ConsoleFlags = 0;
        public int ExpansionDevice = 0;
        public int MiscRoms = 0;
        public int OldMapper = 0xFFFF;
        public int OldSubmapper = 0xFF;
        public int OldFormat = 0;
        public byte[] Tail = new byte[0];

        public byte[] Build()
        {
            byte[] header = new byte[32];
            header[0] = 0x4E; header[1] = 0x53; header[2] = 0x48; header[3] = 0x1A;
            header[4] = 1;
            header[5] = 32;
            header[6] = (byte)Status;
            header[7] = 0;
            WriteUInt16(header, 8, MapperId);
            header[10] = (byte)Variant;
            header[11] = 0;
            WriteUInt32(header, 12, PrgSize);
            WriteUInt32(header, 16, ChrSize);
            header[20] = (byte)PrgRamSizes;
            header[21] = (byte)ChrRamSizes;
            header[22] = (byte)CartFlags;
            header[23] = (byte)Timing;
            header[24] = (byte)ConsoleType;
            header[25] = (byte)ConsoleFlags;
            header[26] = (byte)ExpansionDevice;
            header[27] = (byte)MiscRoms;
            WriteUInt16(header, 28, OldMapper);
            header[30] = (byte)OldSubmapper;
            header[31] = (byte)OldFormat;

            long trainer = (CartFlags & 0x04) != 0 ? 512 : 0;
            byte[] payload = new byte[header.Length + trainer + PrgSize + ChrSize + Tail.Length];
            Array.Copy(header, 0, payload, 0, header.Length);
            for (int index = (int)(header.Length + trainer); index < payload.Length - Tail.Length; index++)
            {
                payload[index] = (byte)((index * 17 + 5) & 0xFF);
            }
            Array.Copy(Tail, 0, payload, payload.Length - Tail.Length, Tail.Length);
            return payload;
        }
    }

    private static byte[] BuildSystem(
        int mapperId,
        int variant,
        int consoleType,
        int romMedia,
        int bootRole,
        long bootSize,
        byte[] main,
        byte[] boot,
        int reservedByteIndex = -1)
    {
        byte[] header = new byte[48];
        header[0] = 0x4E; header[1] = 0x53; header[2] = 0x48; header[3] = 0x1A;
        header[4] = 2;
        header[5] = 48;
        header[6] = 5;
        header[7] = 1;
        WriteUInt16(header, 8, mapperId);
        header[10] = (byte)variant;
        header[11] = 0;
        WriteUInt32(header, 12, main.LongLength);
        WriteUInt32(header, 16, 0);
        header[20] = 0;
        header[21] = 0;
        header[22] = 0;
        header[23] = 0;
        header[24] = (byte)consoleType;
        header[25] = 0;
        header[26] = 0;
        header[27] = 0;
        WriteUInt16(header, 28, 0xFFFF);
        header[30] = 0xFF;
        header[31] = 0;
        header[32] = (byte)((bootSize > 0 ? 0x01 : 0x00));
        header[33] = (byte)romMedia;
        header[34] = (byte)bootRole;
        header[35] = 0;
        WriteUInt32(header, 36, bootSize);
        WriteUInt32(header, 40, 0);
        if (reservedByteIndex >= 0)
        {
            header[reservedByteIndex] = 1;
        }
        byte[] result = new byte[header.Length + main.Length + boot.Length];
        Array.Copy(header, 0, result, 0, header.Length);
        Array.Copy(main, 0, result, header.Length, main.Length);
        Array.Copy(boot, 0, result, header.Length + main.Length, boot.Length);
        return result;
    }

    public static int Main()
    {
        TestValidCartridge();
        TestLegacyEscape();
        TestMiscBoard();
        TestErrors();
        TestSystemImages();
        TestFileTools();
        TestLibraryScanner();
        Console.WriteLine(checks + " checks, " + failures + " failure(s)");
        return failures == 0 ? 0 : 1;
    }

    private static void TestValidCartridge()
    {
        byte[] data = new CartSpec().Build();
        NshValidationResult result = NshFormatValidator.Analyze(data);
        Check(result.IsValid, "valid NROM cartridge should validate");
        Check(result.Entry != null && result.Entry.Name == "NROM", "NROM registry lookup");
        Check(result.PrgOffset == 32, "PRG starts after 32-byte NSH header");
        Check(result.ChrOffset == 32 + 16384, "CHR starts after PRG");
        Check(result.MiscSize == 0, "no miscellaneous tail");
        Check(result.CanPrepCartridge, "valid NSH v1 can be prepared");
        string summary = NshFormatValidator.BuildSummary(result);
        CheckContains(summary, "VALID", "summary status");
        CheckContains(summary, "NROM", "summary board");
        CheckContains(summary, "Official Nintendo", "summary lane");
    }

    private static void TestLegacyEscape()
    {
        CartSpec spec = new CartSpec
        {
            Status = 7,
            MapperId = 0x123,
            Variant = 2,
            OldMapper = 0x123,
            OldSubmapper = 2,
            OldFormat = 2,
            ChrSize = 0
        };
        NshValidationResult result = NshFormatValidator.Analyze(spec.Build());
        Check(result.IsValid, "valid lane-7 legacy escape should validate");
        Check(result.Entry == null, "lane 7 has no canonical registry entry");
        CheckContains(NshFormatValidator.BuildSummary(result), "legacy escape", "legacy summary");
    }

    private static void TestMiscBoard()
    {
        CartSpec spec = new CartSpec
        {
            Status = 4,
            MapperId = 0x0054,
            Variant = 0,
            ChrSize = 0,
            MiscRoms = 1,
            Tail = new byte[1024]
        };
        NshValidationResult good = NshFormatValidator.Analyze(spec.Build());
        Check(good.IsValid, "3D-BLOCK board with 1024-byte misc tail should validate");
        Check(good.MiscSize == 1024, "misc tail size parsed");

        spec.Tail = new byte[512];
        NshValidationResult bad = NshFormatValidator.Analyze(spec.Build());
        Check(!bad.IsValid, "wrong misc tail size should fail");
        CheckContains(string.Join(" | ", bad.Errors), "1024-byte miscellaneous ROM", "misc size error message");
    }

    private static void TestErrors()
    {
        CartSpec unknown = new CartSpec { MapperId = 0xFFFE, Variant = 255 };
        NshValidationResult unknownResult = NshFormatValidator.Analyze(unknown.Build());
        Check(!unknownResult.IsValid, "unknown canonical key should fail");
        CheckContains(string.Join(" | ", unknownResult.Errors), "no registry entry", "unknown key error");

        CartSpec reserved = new CartSpec { CartFlags = 0x20 };
        Check(!NshFormatValidator.Analyze(reserved.Build()).IsValid, "reserved cart_flags bit should fail");

        CartSpec badLegacy = new CartSpec
        {
            Status = 7,
            MapperId = 5,
            Variant = 0,
            OldMapper = 6,
            OldSubmapper = 0,
            OldFormat = 2,
            ChrSize = 0
        };
        Check(!NshFormatValidator.Analyze(badLegacy.Build()).IsValid, "legacy alias mismatch should fail");

        byte[] truncated = new CartSpec().Build();
        Array.Resize(ref truncated, truncated.Length - 1);
        NshValidationResult truncatedResult = NshFormatValidator.Analyze(truncated);
        Check(!truncatedResult.IsValid, "truncated PRG/CHR should fail");
        CheckContains(string.Join(" | ", truncatedResult.Errors), "truncated", "truncation error");

        byte[] trailing = new CartSpec().Build();
        Array.Resize(ref trailing, trailing.Length + 3);
        Check(!NshFormatValidator.Analyze(trailing).IsValid, "undeclared tail should fail");

        CartSpec provisional = new CartSpec
        {
            Status = 0,
            MapperId = 0x0004,
            Variant = 6,
            OldMapper = 0xFFFF,
            OldSubmapper = 0xFF,
            OldFormat = 0
        };
        NshValidationResult provisionalResult = NshFormatValidator.Analyze(provisional.Build());
        Check(provisionalResult.IsValid, "provisional entry should remain valid in normal mode");
        Check(provisionalResult.Warnings.Count > 0, "provisional entry should warn");
        CheckContains(NshFormatValidator.BuildSummary(provisionalResult), "VALID (warnings)", "provisional summary");

        byte[] badMagic = new CartSpec().Build();
        badMagic[0] = 0x4E; badMagic[1] = 0x45; badMagic[2] = 0x53; badMagic[3] = 0x1A;
        NshValidationResult badMagicResult = NshFormatValidator.Analyze(badMagic);
        Check(!badMagicResult.IsValid, "bad magic should fail");
        Check(!badMagicResult.IsNsh, "bad magic is not NSH");

        byte[] shortFile = new byte[] { 0x4E, 0x53, 0x48, 0x1A };
        Check(!NshFormatValidator.Analyze(shortFile).IsValid, "short NSH file should fail");

        CartSpec badVs = new CartSpec { ConsoleType = 1, ConsoleFlags = 0x16 };
        Check(!NshFormatValidator.Analyze(badVs.Build()).IsValid, "invalid Vs. PPU should fail");

        CartSpec trainer = new CartSpec { CartFlags = 0x05, PrgSize = 16384, ChrSize = 8192 };
        NshValidationResult trainerResult = NshFormatValidator.Analyze(trainer.Build());
        Check(trainerResult.IsValid, "valid NSH cartridge with trainer should validate");
        Check(trainerResult.TrainerOffset == 32 && trainerResult.PrgOffset == 544, "trainer/PRG offsets");
        Check(trainerResult.ChrOffset == 544 + 16384, "CHR offset after trained PRG");
    }

    private static void TestSystemImages()
    {
        byte[] main = new byte[1024 * 1024];
        byte[] boot = new byte[4096];
        for (int index = 0; index < main.Length; index++) main[index] = (byte)index;
        for (int index = 0; index < boot.Length; index++) boot[index] = (byte)(index * 3);
        byte[] valid = BuildSystem(0x004F, 0, 10, 2, 1, 4096, main, boot);
        NshValidationResult result = NshFormatValidator.Analyze(valid);
        Check(result.IsValid, "valid vt36x_1mb system image should validate");
        Check(result.SystemProfile != null && result.SystemProfile.MameConfig == "vt36x_1mb", "system profile lookup");
        Check(result.PrgOffset == 48, "system main ROM offset");
        Check(result.BootOffset == 48 + main.Length, "system boot ROM offset");
        Check(result.AuxOffset == -1, "no aux ROM offset");
        string summary = NshFormatValidator.BuildSummary(result);
        CheckContains(summary, "standalone system", "system summary kind");
        CheckContains(summary, "vt36x_1mb", "system summary profile");

        byte[] badConsole = BuildSystem(0x004F, 0, 6, 2, 1, 4096, main, boot);
        NshValidationResult badConsoleResult = NshFormatValidator.Analyze(badConsole);
        Check(!badConsoleResult.IsValid, "wrong system console type should fail registry check");
        CheckContains(string.Join(" | ", badConsoleResult.Errors), "does not accept console_type", "console rule error");

        byte[] clone = BuildSystem(0x0071, 0, NshFormat.SystemConsoleNesClone, 0, 0, 0, main, new byte[0]);
        NshValidationResult cloneResult = NshFormatValidator.Analyze(clone);
        Check(cloneResult.IsValid, "NES-clone console type 16 system image should validate");
        Check(cloneResult.SystemProfile != null && cloneResult.SystemProfile.MameConfig == "nes_clone_afbm7800", "NES-clone profile lookup");
        CheckContains(NshFormatValidator.BuildSummary(cloneResult), "NES-clone console", "NES-clone console name");

        byte[] missingBoot = BuildSystem(0x004F, 0, 10, 2, 0, 0, main, new byte[0]);
        NshValidationResult missingBootResult = NshFormatValidator.Analyze(missingBoot);
        Check(!missingBootResult.IsValid, "missing required boot ROM should fail registry check");
        CheckContains(string.Join(" | ", missingBootResult.Errors), "boot_rom", "boot rule error");

        byte[] trailing = new byte[valid.Length + 1];
        Array.Copy(valid, trailing, valid.Length);
        Check(!NshFormatValidator.Analyze(trailing).IsValid, "system trailing bytes should fail");

        byte[] reserved = BuildSystem(0x004F, 0, 10, 2, 1, 4096, main, boot, 44);
        Check(!NshFormatValidator.Analyze(reserved).IsValid, "reserved system header bytes should fail");

        byte[] badBootFlag = BuildSystem(0x004F, 0, 10, 2, 1, 4096, main, boot);
        badBootFlag[32] = 0;
        Check(!NshFormatValidator.Analyze(badBootFlag).IsValid, "boot flag/size mismatch should fail");

        byte[] truncatedSystem = new byte[valid.Length - 1];
        Array.Copy(valid, truncatedSystem, truncatedSystem.Length);
        NshValidationResult truncatedResult = NshFormatValidator.Analyze(truncatedSystem);
        Check(!truncatedResult.IsValid, "truncated system payload should fail");
    }

    private static byte[] BuildInes(byte[] header, int prgSize, int chrSize, int trailingBytes)
    {
        byte[] data = new byte[header.Length + prgSize + chrSize + trailingBytes];
        Array.Copy(header, 0, data, 0, header.Length);
        for (int index = header.Length; index < data.Length; index++) data[index] = (byte)(index & 0xFF);
        return data;
    }

    private static void TestLibraryScanner()
    {
        string folder = Path.Combine(Path.GetTempPath(), "nsh-library-tests-" + Guid.NewGuid().ToString("N"));
        string sub = Path.Combine(folder, "sub");
        Directory.CreateDirectory(sub);
        try
        {
            File.WriteAllBytes(Path.Combine(folder, "good.nsh"), new CartSpec().Build());

            byte[] inesHeader = new byte[16];
            inesHeader[0] = 0x4E; inesHeader[1] = 0x45; inesHeader[2] = 0x53; inesHeader[3] = 0x1A;
            inesHeader[4] = 1; inesHeader[5] = 1; inesHeader[6] = 0x01; inesHeader[7] = 0x00;
            File.WriteAllBytes(Path.Combine(folder, "game.nes"), BuildInes(inesHeader, 16384, 8192, 0));
            File.WriteAllBytes(Path.Combine(folder, "trailing.nes"), BuildInes(inesHeader, 16384, 8192, 3));

            byte[] nes20Header = new byte[16];
            nes20Header[0] = 0x4E; nes20Header[1] = 0x45; nes20Header[2] = 0x53; nes20Header[3] = 0x1A;
            nes20Header[4] = 1; nes20Header[5] = 1; nes20Header[6] = 0x40; nes20Header[7] = 0x08;
            nes20Header[8] = 0x50; nes20Header[9] = 0;
            File.WriteAllBytes(Path.Combine(folder, "nes20.nes"), BuildInes(nes20Header, 16384, 8192, 0));

            File.WriteAllBytes(Path.Combine(folder, "bad.nes"), BuildInes(inesHeader, 1000, 0, 0));
            File.WriteAllBytes(Path.Combine(folder, "weird.nsh"), new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
            File.WriteAllBytes(Path.Combine(sub, "nested.nsh"), new CartSpec().Build());

            LibraryScanResult recursive = RomLibraryScanner.Scan(folder, true);
            Check(recursive.Entries.Count == 7, "library recursive scan finds seven ROM files");
            Check(recursive.ValidCount == 4, "library counts valid NSH, iNES and NES 2.0 files");
            Check(recursive.WarningCount == 1, "library counts trailing-byte iNES as warning");
            Check(recursive.InvalidCount == 2, "library counts truncated and bad-magic files as invalid");

            LibraryRomEntry good = FindLibraryEntry(recursive, "good.nsh");
            Check(good != null && good.Format == "NSH v1" && good.Status == LibraryStatusLevel.Valid, "library classifies valid NSH v1");
            Check(good != null && good.PrgSizeText == "16 KiB" && good.ChrSizeText == "8 KiB", "library formats NSH sizes compactly");
            Check(good != null && good.MapperBoard.Contains("NROM"), "library shows NSH board name");

            LibraryRomEntry game = FindLibraryEntry(recursive, "game.nes");
            Check(game != null && game.Format == "iNES 1.0" && game.Status == LibraryStatusLevel.Valid, "library classifies iNES 1.0");
            Check(game != null && game.MapperBoard == "Mapper 0.0", "library shows iNES mapper");

            LibraryRomEntry nes20 = FindLibraryEntry(recursive, "nes20.nes");
            Check(nes20 != null && nes20.Format == "NES 2.0" && nes20.Status == LibraryStatusLevel.Valid, "library classifies NES 2.0");
            Check(nes20 != null && nes20.MapperBoard == "Mapper 4.5", "library shows NES 2.0 mapper and submapper");

            LibraryRomEntry trailing = FindLibraryEntry(recursive, "trailing.nes");
            Check(trailing != null && trailing.Status == LibraryStatusLevel.Warning, "library marks trailing iNES bytes as warning");

            LibraryRomEntry bad = FindLibraryEntry(recursive, "bad.nes");
            Check(bad != null && bad.Status == LibraryStatusLevel.Invalid && bad.StatusDetail.Contains("truncated"), "library marks truncated ROM invalid");

            LibraryRomEntry weird = FindLibraryEntry(recursive, "weird.nsh");
            Check(weird != null && weird.Status == LibraryStatusLevel.Invalid && weird.StatusDetail.Contains("Unrecognized"), "library marks bad magic invalid");

            LibraryScanResult topOnly = RomLibraryScanner.Scan(folder, false);
            Check(topOnly.Entries.Count == 6 && FindLibraryEntry(topOnly, "nested.nsh") == null, "library non-recursive scan skips subfolders");
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch { }
        }
    }

    private static LibraryRomEntry FindLibraryEntry(LibraryScanResult result, string relativePath)
    {
        foreach (LibraryRomEntry entry in result.Entries)
        {
            if (string.Equals(entry.RelativePath.Replace('\\', '/'), relativePath, StringComparison.OrdinalIgnoreCase))
            {
                return entry;
            }
        }
        return null;
    }

    private static void TestFileTools()
    {
        string folder = Path.Combine(Path.GetTempPath(), "nsh-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            byte[] source = new byte[256];
            for (int index = 0; index < source.Length; index++) source[index] = (byte)index;
            string sourcePath = Path.Combine(folder, "sample.bin");
            File.WriteAllBytes(sourcePath, source);

            string strippedPath = Path.Combine(folder, "stripped.bin");
            NshFileTools.StripHeader(sourcePath, strippedPath, 32);
            byte[] stripped = File.ReadAllBytes(strippedPath);
            Check(stripped.Length == source.Length - 32 && stripped[0] == 32 && stripped[stripped.Length - 1] == 255,
                "StripHeader copies payload from offset 32");

            string rangePath = Path.Combine(folder, "range.bin");
            NshFileTools.CopyRange(sourcePath, 40, 16, rangePath);
            byte[] range = File.ReadAllBytes(rangePath);
            Check(range.Length == 16 && range[0] == 40 && range[15] == 55, "CopyRange copies exact bytes");

            string one = Path.Combine(folder, "one.bin");
            string two = Path.Combine(folder, "two.bin");
            try
            {
                NshFileTools.CopyRangeToTwoFiles(sourcePath, 64, 8192, one, two);
                Check(false, "CopyRangeToTwoFiles should reject a range past EOF");
            }
            catch (InvalidDataException)
            {
                Check(!File.Exists(one) && !File.Exists(two), "failed range does not create outputs");
            }

            NshFileTools.CopyRangeToTwoFiles(sourcePath, 64, 32, one, two);
            byte[] oneBytes = File.ReadAllBytes(one);
            byte[] twoBytes = File.ReadAllBytes(two);
            Check(oneBytes.Length == 32 && twoBytes.Length == 32 && oneBytes[0] == 64 && twoBytes[31] == 95,
                "CopyRangeToTwoFiles duplicates exact range");

            byte[] nshBytes = new CartSpec().Build();
            string nshPath = Path.Combine(folder, "sample.nsh");
            File.WriteAllBytes(nshPath, nshBytes);
            NshValidationResult fileResult = NshFormatValidator.AnalyzeFile(nshPath);
            Check(fileResult.IsNsh && fileResult.IsValid && fileResult.LayoutValid,
                "AnalyzeFile reads and validates an NSH file from disk");
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch { }
        }
    }
}
