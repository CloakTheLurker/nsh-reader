using System;
using System.Globalization;

namespace nesmapperprogram
{
    /// <summary>
    /// A canonical NSH board entry from the NSH mapper registry.
    /// </summary>
    public sealed class NshRegistryEntry
    {
        public readonly int Status;
        public readonly int MapperId;
        public readonly int Variant;
        public readonly string Name;
        public readonly string Family;
        public readonly string Manufacturer;
        public readonly string Regions;
        public readonly string Confidence;
        public readonly string ImageRole;
        public readonly string Handler;
        public readonly string RequiredConsole;
        public readonly long MiscRomSize;
        public readonly string HardwiredMirroring;
        public readonly bool DirectDispatch;

        public NshRegistryEntry(
            int status,
            int mapperId,
            int variant,
            string name,
            string family,
            string manufacturer,
            string regions,
            string confidence,
            string imageRole,
            string handler,
            string requiredConsole,
            long miscRomSize,
            string hardwiredMirroring,
            bool directDispatch)
        {
            Status = status;
            MapperId = mapperId;
            Variant = variant;
            Name = name;
            Family = family;
            Manufacturer = manufacturer;
            Regions = regions;
            Confidence = confidence;
            ImageRole = imageRole;
            Handler = handler;
            RequiredConsole = requiredConsole;
            MiscRomSize = miscRomSize;
            HardwiredMirroring = hardwiredMirroring;
            DirectDispatch = directDispatch;
        }

        public bool IsFirmware
        {
            get { return ImageRole == "firmware"; }
        }

        public bool IsProvisional
        {
            get { return Confidence == "provisional"; }
        }

        public bool AllowsConsole(int consoleType)
        {
            return NshRegistry.RuleAllowsInt(RequiredConsole, consoleType);
        }
    }

    /// <summary>
    /// A lane-5 standalone plug-and-play system profile from registry/systems.tsv.
    /// </summary>
    public sealed class NshSystemProfile
    {
        public readonly int Status;
        public readonly int MapperId;
        public readonly int Variant;
        public readonly string RomMedia;
        public readonly string BootRomRoles;
        public readonly string BootRomSizes;
        public readonly string AuxRomRoles;
        public readonly string AuxRomSizes;
        public readonly string Banking;
        public readonly string Protection;
        public readonly string MameConfig;

        public NshSystemProfile(
            int status,
            int mapperId,
            int variant,
            string romMedia,
            string bootRomRoles,
            string bootRomSizes,
            string auxRomRoles,
            string auxRomSizes,
            string banking,
            string protection,
            string mameConfig)
        {
            Status = status;
            MapperId = mapperId;
            Variant = variant;
            RomMedia = romMedia;
            BootRomRoles = bootRomRoles;
            BootRomSizes = bootRomSizes;
            AuxRomRoles = auxRomRoles;
            AuxRomSizes = auxRomSizes;
            Banking = banking;
            Protection = protection;
            MameConfig = mameConfig;
        }
    }

    /// <summary>
    /// Reads the generated NSH registry tables. The tables are the same data
    /// used by the NSH loader and are checked against registry/*.tsv upstream.
    /// </summary>
    public static class NshRegistry
    {
        public static NshRegistryEntry FindEntry(int status, int mapperId, int variant)
        {
            NshRegistryEntry[] entries = NshRegistryData.MapperEntries;
            for (int index = 0; index < entries.Length; index++)
            {
                NshRegistryEntry entry = entries[index];
                if (entry.Status == status &&
                    entry.MapperId == mapperId &&
                    entry.Variant == variant)
                {
                    return entry;
                }
            }
            return null;
        }

        public static NshSystemProfile FindSystemProfile(int status, int mapperId, int variant)
        {
            NshSystemProfile[] profiles = NshRegistryData.SystemProfiles;
            for (int index = 0; index < profiles.Length; index++)
            {
                NshSystemProfile profile = profiles[index];
                if (profile.Status == status &&
                    profile.MapperId == mapperId &&
                    profile.Variant == variant)
                {
                    return profile;
                }
            }
            return null;
        }

        public static NshSystemProfile FindSystemProfileByMameConfig(string mameConfig)
        {
            if (string.IsNullOrEmpty(mameConfig))
            {
                return null;
            }
            NshSystemProfile[] profiles = NshRegistryData.SystemProfiles;
            for (int index = 0; index < profiles.Length; index++)
            {
                NshSystemProfile profile = profiles[index];
                if (string.Equals(profile.MameConfig, mameConfig, StringComparison.Ordinal))
                {
                    return profile;
                }
            }
            return null;
        }

        public static int GetMapperEntryCount()
        {
            return NshRegistryData.MapperEntries.Length;
        }

        public static int GetSystemProfileCount()
        {
            return NshRegistryData.SystemProfiles.Length;
        }

        internal static bool RuleAllowsValue(string rule, string value)
        {
            if (string.IsNullOrEmpty(rule))
            {
                return false;
            }
            if (rule == "any")
            {
                return true;
            }
            string[] parts = rule.Split(';');
            for (int index = 0; index < parts.Length; index++)
            {
                if (string.Equals(parts[index].Trim(), value, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool RuleAllowsInt(string rule, int value)
        {
            if (string.IsNullOrEmpty(rule))
            {
                return false;
            }
            if (rule == "any")
            {
                return true;
            }
            string[] parts = rule.Split(';');
            for (int index = 0; index < parts.Length; index++)
            {
                int parsed;
                if (TryParseRuleInt(parts[index].Trim(), out parsed) && parsed == value)
                {
                    return true;
                }
            }
            return false;
        }

        internal static bool RuleAllowsLong(string rule, long value)
        {
            if (string.IsNullOrEmpty(rule))
            {
                return false;
            }
            string[] parts = rule.Split(';');
            for (int index = 0; index < parts.Length; index++)
            {
                string part = parts[index].Trim();
                long parsed;
                if (part.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    if (!long.TryParse(
                        part.Substring(2),
                        NumberStyles.HexNumber,
                        CultureInfo.InvariantCulture,
                        out parsed))
                    {
                        continue;
                    }
                }
                else if (!long.TryParse(
                    part,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out parsed))
                {
                    continue;
                }
                if (parsed == value)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool TryParseRuleInt(string text, out int value)
        {
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                return int.TryParse(
                    text.Substring(2),
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out value);
            }
            return int.TryParse(
                text,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out value);
        }
    }
}
