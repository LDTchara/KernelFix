#if KF_EXTENSION
using System;
using System.Collections.Generic;
using BepInEx.Logging;

namespace KernelFix;

internal enum FeaturePolicy
{
    Normal,
    Require,
    Forbid,
}

internal sealed class ExtensionRequirements
{
    public HashSet<FeatureId> Require { get; } = new();
    public HashSet<FeatureId> Forbid { get; } = new();

    public static ExtensionRequirements Parse(string requireRaw, string forbidRaw, ManualLogSource log)
    {
        var result = new ExtensionRequirements();
        ParseInto(requireRaw, result.Require, "RequireFeatures", log);
        ParseInto(forbidRaw, result.Forbid, "ForbidFeatures", log);

        foreach (FeatureId id in FeatureIds.All)
        {
            if (result.Require.Contains(id) && result.Forbid.Contains(id))
                log.LogError($"[KF] {id} appears in both RequireFeatures and ForbidFeatures; Forbid wins.");
        }

        return result;
    }

    public FeaturePolicy GetPolicy(FeatureId id)
    {
        if (Forbid.Contains(id))
            return FeaturePolicy.Forbid;
        if (Require.Contains(id))
            return FeaturePolicy.Require;
        return FeaturePolicy.Normal;
    }

    private static void ParseInto(string raw, HashSet<FeatureId> target, string listName,
        ManualLogSource log)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return;

        string[] tokens = raw.Split(
            new[] { ',', ';', ' ', '\t', '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries);

        foreach (string token in tokens)
        {
            string name = token.Trim();
            if (name.Length == 0)
                continue;

            if (!FeatureIds.TryParse(name, out FeatureId id))
            {
                log.LogWarning($"[KF] {listName}: unknown feature name '{name}' ignored.");
                continue;
            }

            if (!target.Add(id))
                log.LogDebug($"[KF] {listName}: duplicate feature '{id}' ignored.");
        }
    }
}
#endif
