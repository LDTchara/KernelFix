#if KF_EXTENSION
using System;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Hacknet;

namespace KernelFix;

/// <summary>
/// Queries the globally installed KernelFix plugin without a compile-time
/// reference to its assembly. Global and extension builds each contain their
/// own copy of the shared enums, so the global enum is converted through its
/// string name.
/// </summary>
internal sealed class FeatureStateClient
{
    private const string GlobalGuid = "com.LDTchara.KernelFix";

    private readonly object _globalInstance;
    private readonly MethodInfo _getState;
    private readonly MethodInfo _trySuppress;
    private readonly MethodInfo _release;
    private readonly MethodInfo _releaseAll;

    public FeatureStateClient()
    {
        if (HacknetChainloader.Instance?.Plugins == null)
            return;

        if (!HacknetChainloader.Instance.Plugins.TryGetValue(GlobalGuid, out var info))
            return;

        _globalInstance = info.Instance;
        if (_globalInstance == null)
            return;

        Type type = _globalInstance.GetType();
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
        _getState = type.GetMethod("GetFeatureState", flags);
        _trySuppress = type.GetMethod("TrySuppressFeature", flags);
        _release = type.GetMethod("ReleaseFeature", flags);
        _releaseAll = type.GetMethod("ReleaseAllFeatureSuppressions", flags);
    }

    public FeatureState GetState(FeatureId id)
    {
        if (_globalInstance == null)
            return FeatureState.Absent;
        if (_getState == null)
            return FeatureState.Unknown;

        try
        {
            object target = _getState.IsStatic ? null : _globalInstance;
            object result = _getState.Invoke(target, new object[] { id.ToString() });
            if (result == null)
                return FeatureState.Unknown;

            return Enum.TryParse(result.ToString(), true, out FeatureState state)
                ? state
                : FeatureState.Unknown;
        }
        catch
        {
            return FeatureState.Unknown;
        }
    }

    public bool TrySuppress(FeatureId id, string extensionPath)
    {
        if (_globalInstance == null || _trySuppress == null)
            return false;

        try
        {
            object target = _trySuppress.IsStatic ? null : _globalInstance;
            object result = _trySuppress.Invoke(target, new object[] { id.ToString(), extensionPath });
            return result is bool suppressed && suppressed;
        }
        catch
        {
            return false;
        }
    }

    public void Release(FeatureId id, string extensionPath)
    {
        if (_globalInstance == null || _release == null)
            return;

        try
        {
            object target = _release.IsStatic ? null : _globalInstance;
            _release.Invoke(target, new object[] { id.ToString(), extensionPath });
        }
        catch
        {
        }
    }

    public void ReleaseAll(string extensionPath)
    {
        if (_globalInstance == null || _releaseAll == null)
            return;

        try
        {
            object target = _releaseAll.IsStatic ? null : _globalInstance;
            _releaseAll.Invoke(target, new object[] { extensionPath });
        }
        catch
        {
        }
    }
}
#endif
