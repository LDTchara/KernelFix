using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Hacknet;
using Hacknet.Gui;

namespace KernelFix;

internal static class TextboxCursorBlinkFix
{
    private static FieldInfo _framesSelected;

    // ===================================================================
    //  Prefix
    // ===================================================================

    public static void Prefix()
    {
        if (KernelFix.IsFeatureSuppressed(FeatureId.TextboxCursorBlinkFix))
            return;

        _framesSelected.SetValue(null, DateTime.Now.Millisecond > 666 ? 50 : 0);
    }

    // ===================================================================
    //  Registration / 注册入口
    // ===================================================================

    public static void Apply()
    {
        _framesSelected = AccessTools.Field(typeof(TextBox), "FramesSelected");
        if (_framesSelected == null)
        {
            KernelFix.Instance.Log.LogWarning($"[KF] TextBox: cannot find TextBox.FramesSelected. Skipping TextBox cursor blink patch.");
            return;
        }

        var harmony = KernelFix.Instance.HarmonyInstance;

        var prefixMi = typeof(TextboxCursorBlinkFix).GetMethod(
            nameof(Prefix),
            BindingFlags.Static | BindingFlags.Public);

        harmony.Patch(AccessTools.Method(typeof(TextBox), "doTerminalTextField"),
            prefix: new HarmonyMethod(prefixMi));
        harmony.Patch(AccessTools.Method(typeof(TextBox), "doTextBox"),
            prefix: new HarmonyMethod(prefixMi));
    }
}
