using System;

namespace KernelFix;

public enum FeatureId
{
    RamTruncationFix,
    IRCDelayFix,
    TextboxCursorBlinkFix,
    DHSMissionFix,
}

public static class FeatureIds
{
    public static readonly FeatureId[] All = (FeatureId[])Enum.GetValues(typeof(FeatureId));

    public static string ToggleName(FeatureId id) => "Enable" + id;

    /// <summary>
    /// Accepts either the feature ID (e.g. RamTruncationFix) or the original
    /// configuration toggle name (e.g. EnableRamTruncationFix), case-insensitive.
    /// </summary>
    public static bool TryParse(string raw, out FeatureId id)
    {
        id = default;
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        string name = raw.Trim();
        if (name.StartsWith("Enable", StringComparison.OrdinalIgnoreCase))
            name = name.Substring("Enable".Length);

        foreach (FeatureId candidate in All)
        {
            if (string.Equals(candidate.ToString(), name, StringComparison.OrdinalIgnoreCase))
            {
                id = candidate;
                return true;
            }
        }

        return false;
    }
}
