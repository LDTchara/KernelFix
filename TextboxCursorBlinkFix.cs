using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Hacknet;
using Hacknet.Gui;

namespace KernelFix;

internal static class TextboxCursorBlinkFix
{
    // ===================================================================
    //  Prefix
    // ===================================================================

    public static void Prefix(object __instance)
    {
        var fi = AccessTools.Field(typeof(TextBox), "FramesSelected");
        if (fi == null) return;

        if (DateTime.Now.Millisecond > 666) {
            fi.SetValue(__instance, 50);
        } else {
            fi.SetValue(__instance, 0);
        }
    }

    // ===================================================================
    //  Registration / 注册入口
    // ===================================================================

    public static void Apply()
    {
        var harmony = KernelFix.Instance.HarmonyInstance;

        var prefixMi = typeof(TextboxCursorBlinkFix).GetMethod(
            nameof(Prefix),
            BindingFlags.Static | BindingFlags.Public);

        harmony.Patch(AccessTools.Method(typeof(TextBox), "doTerminalTextField"),
            prefix: new HarmonyMethod(prefixMi));
    }
}
