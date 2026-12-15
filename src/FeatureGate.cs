#if !KF_EXTENSION
using System;
using System.Collections.Generic;
using System.IO;
using Hacknet.Extensions;

namespace KernelFix;

internal static class FeatureRegistry
{
    private static readonly Dictionary<FeatureId, FeatureState> States = new();

    public static void Set(FeatureId id, FeatureState state) => States[id] = state;

    public static FeatureState Get(FeatureId id)
    {
        return States.TryGetValue(id, out FeatureState state) ? state : FeatureState.Unknown;
    }
}

internal static class FeatureGate
{
    private static readonly Dictionary<FeatureId, string> Suppressed = new();

    public static bool IsSuppressed(FeatureId id)
    {
        if (!Suppressed.TryGetValue(id, out string registeredPath))
            return false;

        string current = ActiveExtensionPath();
        if (string.IsNullOrEmpty(current))
            return false;

        return string.Equals(Normalize(registeredPath), Normalize(current),
            StringComparison.OrdinalIgnoreCase);
    }

    public static bool TrySuppress(FeatureId id, string extensionPath)
    {
        if (!Enum.IsDefined(typeof(FeatureId), id))
            return false;
        if (string.IsNullOrWhiteSpace(extensionPath))
            return false;

        Suppressed[id] = extensionPath;
        return true;
    }

    public static void Release(FeatureId id, string extensionPath)
    {
        if (!Suppressed.TryGetValue(id, out string existingPath))
            return;

        if (string.Equals(Normalize(existingPath), Normalize(extensionPath),
                StringComparison.OrdinalIgnoreCase))
        {
            Suppressed.Remove(id);
        }
    }

    public static void ReleaseAll(string extensionPath)
    {
        if (string.IsNullOrWhiteSpace(extensionPath))
            return;

        var toRemove = new List<FeatureId>();
        foreach (KeyValuePair<FeatureId, string> pair in Suppressed)
        {
            if (string.Equals(Normalize(pair.Value), Normalize(extensionPath),
                    StringComparison.OrdinalIgnoreCase))
            {
                toRemove.Add(pair.Key);
            }
        }

        foreach (FeatureId id in toRemove)
            Suppressed.Remove(id);
    }

    public static void Clear() => Suppressed.Clear();

    private static string ActiveExtensionPath()
    {
        try
        {
            return ExtensionLoader.ActiveExtensionInfo?.GetFullFolderPath() ?? "";
        }
        catch
        {
            return "";
        }
    }

    private static string Normalize(string path)
    {
        try
        {
            return Path.GetFullPath(path)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch
        {
            return path ?? "";
        }
    }
}
#endif
