using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Hacknet;
#if KF_EXTENSION
using Hacknet.Extensions;
#endif

namespace KernelFix
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    // Soft dependency: lets BepInEx load PathfinderAPI first so ContentFilePathLocaleFix
    // can resolve Pathfinder.Util.StringExtensions during Load(). Missing Pathfinder is fine.
    // 软依赖：让 BepInEx 先加载 PathfinderAPI，使 ContentFilePathLocaleFix 在 Load() 期间
    // 能解析到 Pathfinder.Util.StringExtensions。未安装 Pathfinder 也不影响加载。
    [BepInDependency("com.Pathfinder.API", BepInDependency.DependencyFlags.SoftDependency)]
    public class KernelFix : HacknetPlugin
    {
#if KF_EXTENSION
        public const string PluginGuid = "com.LDTchara.KernelFix.Extension";
        public const string PluginName = "KernelFix.Extension";
#else
        public const string PluginGuid = "com.LDTchara.KernelFix";
        public const string PluginName = "KernelFix";
#endif
        public const string PluginVersion = "1.3.0";

        public static ConfigEntry<bool> EnableRamTruncationFix;
        public static ConfigEntry<bool> EnableRamTruncationTrace;
        public static ConfigEntry<bool> EnableIRCDelayFix;
        public static ConfigEntry<bool> EnableDHSMissionFix;
        public static ConfigEntry<bool> EnableTextboxCursorBlinkFix;

#if !KF_EXTENSION
        public static ConfigEntry<bool> EnableDPIFix;
        public static ConfigEntry<bool> EnableLocaleRestoreFix;
        public static ConfigEntry<bool> EnableExtensionTestCleanupFix;
        public static ConfigEntry<bool> EnableContentFilePathLocaleFix;

        // [EN] EXPERIMENTAL, TEST-ONLY display tweaks. Both default to off and neither
        //      is part of KernelFix's regular fix list - see DisplayTweaks.cs.
        // [CN] 实验性显示调整，仅供测试。默认均为关，且不属于 KernelFix 的常规修复
        //      清单 —— 详见 DisplayTweaks.cs。
        public static ConfigEntry<bool> DisableVSync;
        public static ConfigEntry<bool> EnableFpsLimit;
        public static ConfigEntry<int> FpsLimit;
#endif

#if KF_EXTENSION
        public static ConfigEntry<string> RequireFeatures;
        public static ConfigEntry<string> ForbidFeatures;

        private static FeatureStateClient _stateClient;
        private static readonly List<FeatureId> _suppressedFeatures = new();
        private static string _extensionPath = "";
#endif

        public static KernelFix Instance { get; private set; }

#if !KF_EXTENSION
        private static void ApplyFeature(FeatureId id, bool enabled, Action apply)
        {
            if (!enabled)
            {
                FeatureRegistry.Set(id, FeatureState.Disabled);
                Instance.Log.LogDebug($"[KF] {id} disabled by config.");
                return;
            }

            try
            {
                apply();
                FeatureRegistry.Set(id, FeatureState.Active);
            }
            catch (Exception ex)
            {
                FeatureRegistry.Set(id, FeatureState.Failed);
                Instance.Log.LogError($"[KF] {id} failed to apply: {ex}");
            }
        }

        public static FeatureState GetFeatureState(string featureId)
        {
            return FeatureIds.TryParse(featureId, out FeatureId id)
                ? FeatureRegistry.Get(id)
                : FeatureState.Unknown;
        }

        public static bool TrySuppressFeature(string featureId, string extensionPath)
        {
            return FeatureIds.TryParse(featureId, out FeatureId id)
                && FeatureGate.TrySuppress(id, extensionPath);
        }

        public static void ReleaseFeature(string featureId, string extensionPath)
        {
            if (FeatureIds.TryParse(featureId, out FeatureId id))
                FeatureGate.Release(id, extensionPath);
        }

        public static void ReleaseAllFeatureSuppressions(string extensionPath)
        {
            FeatureGate.ReleaseAll(extensionPath);
        }
#endif

        public static bool IsFeatureSuppressed(FeatureId featureId)
        {
#if KF_EXTENSION
            return false;
#else
            return FeatureGate.IsSuppressed(featureId);
#endif
        }

#if KF_EXTENSION
        private static void RunExtensionFeatures()
        {
            _stateClient = new FeatureStateClient();
            _extensionPath = ExtensionLoader.ActiveExtensionInfo?.GetFullFolderPath() ?? "";
            _stateClient.ReleaseAll(_extensionPath);

            ExtensionRequirements requirements = ExtensionRequirements.Parse(
                RequireFeatures?.Value ?? "",
                ForbidFeatures?.Value ?? "",
                Instance.Log);

            foreach (FeatureId id in FeatureIds.All)
            {
                FeaturePolicy policy = requirements.GetPolicy(id);
                FeatureState globalState = _stateClient.GetState(id);
                bool baseEnabled = BaseEnabled(id);

                Instance.Log.LogInfo(
                    $"[KF] {id}: policy={policy}, global={globalState}, base={baseEnabled}");

                if (policy == FeaturePolicy.Forbid)
                {
                    if (globalState == FeatureState.Active || globalState == FeatureState.Unknown)
                    {
                        if (_stateClient.TrySuppress(id, _extensionPath))
                        {
                            _suppressedFeatures.Add(id);
                            Instance.Log.LogInfo(
                                $"[KF] {id}: suppressed the global feature for this extension session.");
                        }
                        else
                        {
                            Instance.Log.LogError(
                                $"[KF] {id}: global feature is active but this global KernelFix does not support session suppression; the extension cannot force vanilla behavior.");
                        }
                    }

                    continue;
                }

                if (policy == FeaturePolicy.Require)
                {
                    if (globalState == FeatureState.Active)
                    {
                        Instance.Log.LogInfo($"[KF] {id}: required feature is provided by global KernelFix.");
                        continue;
                    }

                    ApplyExtensionFeature(id);
                    Instance.Log.LogInfo($"[KF] {id}: required feature applied by extension.");
                    continue;
                }

                if (globalState == FeatureState.Active)
                {
                    Instance.Log.LogInfo($"[KF] {id}: global KernelFix provides this feature; extension skips.");
                    continue;
                }

                if (baseEnabled)
                {
                    ApplyExtensionFeature(id);
                    Instance.Log.LogInfo($"[KF] {id}: normal feature applied by extension.");
                }
                else
                {
                    Instance.Log.LogInfo($"[KF] {id}: normal feature disabled in extension config.");
                }
            }
        }

        private static bool BaseEnabled(FeatureId id)
        {
            switch (id)
            {
                case FeatureId.RamTruncationFix:
                    return EnableRamTruncationFix?.Value == true;
                case FeatureId.IRCDelayFix:
                    return EnableIRCDelayFix?.Value == true;
                case FeatureId.TextboxCursorBlinkFix:
                    return EnableTextboxCursorBlinkFix?.Value == true;
                case FeatureId.DHSMissionFix:
                    return EnableDHSMissionFix?.Value == true;
                default:
                    return false;
            }
        }

        private static void ApplyExtensionFeature(FeatureId id)
        {
            switch (id)
            {
                case FeatureId.RamTruncationFix:
                    RamTruncationFix.Trace = EnableRamTruncationTrace?.Value == true;
                    RamTruncationFix.Apply();
                    break;
                case FeatureId.IRCDelayFix:
                    IRCFix.Apply();
                    break;
                case FeatureId.TextboxCursorBlinkFix:
                    TextboxCursorBlinkFix.Apply();
                    break;
                case FeatureId.DHSMissionFix:
                    DHSMissionFix.Apply();
                    break;
            }
        }
#endif

        public override bool Load()
        {
            Instance = this;

            EnableRamTruncationFix = Config.Bind("General", "EnableRamTruncationFix", true,
                "Fix (int) truncation at high fps for ForkBomb, Sequencer, Shell, etc. / 修复高帧率下 ForkBomb 等的 (int) 截断。");
            EnableIRCDelayFix = Config.Bind("General", "EnableIRCDelayFix", true,
                "Fix SAAddIRCMessage negative-delay timestamps. Disable to restore vanilla future-message behavior. / 修复 IRC 负延迟时间戳。关闭以恢复原版的未来消息行为。");
            EnableDHSMissionFix = Config.Bind("General", "EnableDHSMissionFix", true,
                "Fix DHS (Labyrinths contract hub) stuck missions and NullReference crash after completing a contract under Pathfinder. / 修复 Pathfinder 下 DHS 合约完成后任务卡住与 NullReference 崩溃。");
            EnableTextboxCursorBlinkFix = Config.Bind("General", "EnableTextboxCursorBlinkFix", true,
                "Do not rely on deltaTime for the blinking of the text cursor, fixes rapid blinking. / 不再依赖 deltaTime 控制文本光标闪烁，修复高刷新率下的快速闪烁。");
            EnableRamTruncationTrace = Config.Bind("Experimental", "EnableRamTruncationTrace", false,
                "TEST ONLY (diagnostic). Log every ramCost change made by the RAM truncation fix, together with its target and the free RAM it saw. Useful when investigating \"RAM keeps growing past the cap\" reports. Off by default. / 仅供测试（诊断）。记录 RAM 截断修复每次改 ramCost 的细节（目标值与当时余量），用于排查「RAM 一直涨、无视上限」的报告。默认关闭。");

#if KF_EXTENSION
            RequireFeatures = Config.Bind("Requirements", "RequireFeatures", "",
                "Comma-separated feature names that must be active. Accepts original Enable* toggle names or feature IDs, case-insensitive. / 逗号分隔：必须处于开启状态的功能，可填原 Enable* 开关名或内部功能名，大小写不敏感。");
            ForbidFeatures = Config.Bind("Requirements", "ForbidFeatures", "",
                "Comma-separated feature names that must be inactive. Accepts original Enable* toggle names or feature IDs, case-insensitive. / 逗号分隔：必须保持关闭的功能，可填原 Enable* 开关名或内部功能名，大小写不敏感。");
#else
            EnableDPIFix = Config.Bind("General", "EnableDPIFix", true,
                "Enable high-DPI fix. Disable if fullscreen appears too small. / 启用高 DPI 修复。全屏时画面过小可关闭。");
            EnableLocaleRestoreFix = Config.Bind("General", "EnableLocaleRestoreFix", true,
                "Restore the main-game language after leaving an extension. / 退出扩展后恢复主游戏语言。");
            EnableExtensionTestCleanupFix = Config.Bind("General", "EnableExtensionTestCleanupFix", true,
                "Clear the stale OS.currentInstance left behind by the editor's extension verification tests (which breaks main-menu text input in IME plugins). / 清理编辑器扩展验证测试残留的 OS.currentInstance（该残留会让 IME 插件在主菜单吞掉输入）。");
            EnableContentFilePathLocaleFix = Config.Bind("General", "EnableContentFilePathLocaleFix", true,
                "Restore localization for content paths built by Pathfinder's ContentFilePath (ActionScripts, mission goals, themes), which otherwise read the English original even when a localized file exists. / 恢复 Pathfinder 的 ContentFilePath 所构造内容路径的本地化（ActionScript、任务 goals、主题），否则即使存在本地化文件也会读取英文原文件。");

            // [EN] Experimental (test-only) display tweaks. The switches are off by
            //      default, and nothing is patched unless one of them is enabled.
            // [CN] 实验性（仅供测试）显示调整。开关默认关闭，未开启时不会添加任何补丁。
            DisableVSync = Config.Bind("Experimental", "DisableVSync", false,
                "TEST ONLY. Disable vertical sync by forcing swapInterval = 0 after every graphics device change. The game then renders as fast as it can: this removes the frame-rate ceiling (frame-based timers run faster too) and causes screen tearing. Combine with EnableFpsLimit to cap the frame rate. Off by default. / 仅供测试。取消垂直同步：每次图形设备变更后强制 swapInterval = 0，游戏将以最大速度渲染 —— 帧率不再有上限（按帧推进的计时也会变快），并出现画面撕裂。建议配合 EnableFpsLimit 限制帧率。默认关闭。");
            EnableFpsLimit = Config.Bind("Experimental", "EnableFpsLimit", false,
                "TEST ONLY. Cap the main loop at FpsLimit frames per second. Without disabling VSync the effective frame rate is still bounded by the display. Off by default. / 仅供测试。把主循环限制在 FpsLimit 帧/秒。未取消垂直同步时，实际帧率仍受显示器约束。默认关闭。");
            FpsLimit = Config.Bind("Experimental", "FpsLimit", 60,
                "TEST ONLY. Frame-rate cap in frames per second for EnableFpsLimit. Values <= 0 disable the limiter. / 仅供测试。EnableFpsLimit 的帧率上限（帧/秒）。<= 0 表示不限帧。");
#endif

#if !KF_EXTENSION
            if (DisableVSync.Value || EnableFpsLimit.Value) DisplayTweaks.Apply();
            else Log.LogDebug("Experimental display tweaks disabled by config (default).");

            if (EnableDPIFix.Value) DpiFix.Apply();
            else Log.LogDebug("DPI fix disabled by config.");
            if (EnableLocaleRestoreFix.Value) LocaleRestoreFix.Apply();
            else Log.LogDebug("Locale restore fix disabled by config.");
            if (EnableExtensionTestCleanupFix.Value) ExtensionTestCleanupFix.Apply();
            else Log.LogDebug("Extension test cleanup fix disabled by config.");
            if (EnableContentFilePathLocaleFix.Value) ContentFilePathLocaleFix.ApplyWithRetry();
            else Log.LogDebug("Content path locale fix disabled by config.");

            ApplyFeature(FeatureId.RamTruncationFix, EnableRamTruncationFix.Value, () =>
            {
                RamTruncationFix.Trace = EnableRamTruncationTrace.Value;
                RamTruncationFix.Apply();
            });
            ApplyFeature(FeatureId.IRCDelayFix, EnableIRCDelayFix.Value, IRCFix.Apply);
            ApplyFeature(FeatureId.DHSMissionFix, EnableDHSMissionFix.Value, DHSMissionFix.Apply);
            ApplyFeature(FeatureId.TextboxCursorBlinkFix, EnableTextboxCursorBlinkFix.Value,
                TextboxCursorBlinkFix.Apply);
            OpenALFix.Apply();
#else
            RunExtensionFeatures();
#endif

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("[KernelFix] Loaded successfully.");
            Console.ResetColor();
            return true;
        }

        public override bool Unload()
        {
#if KF_EXTENSION
            if (_stateClient != null && !string.IsNullOrEmpty(_extensionPath))
            {
                foreach (FeatureId id in _suppressedFeatures)
                    _stateClient.Release(id, _extensionPath);
                _suppressedFeatures.Clear();
            }
#endif
            HarmonyInstance.UnpatchSelf();
            Log.LogDebug("Unloaded.");
            return true;
        }
    }
}
