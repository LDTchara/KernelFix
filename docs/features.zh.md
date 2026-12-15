# KernelFix 功能列表

[返回 README](../README.md)

## ✨ 功能简介

#### 💾 高帧率 (int) 截断修复
- 修复 ForkBomb / DLCTraceSlower / Sequencer / Shell / Notes 在高刷新率屏幕（144Hz+）下 RAM 占用停止增加的问题。
- 根因：原版使用 `int num = (int)(t * RAM_CHANGE_PS)`，高帧率下 `t` 变小导致乘积被 `int` 截断为 0。
- 修复：按实例累积小数部分，积满 1 后按原版方向（升/降）补偿 `ramCost`。
- **不改变原版账本**：补偿前用「`totalRam` − 当前所有程序的 `ramCost`」**现算**真实余量；
  余量不够一步就不涨（与原版 `if (os.ramAvaliable >= num)` 等价）；不写 `os.ramAvaliable`；
  正在退场的程序（`isExiting`）一概不碰，退场动画仍由原版 `ExeModule.Update` 负责。
  这样即使多个程序同时爬升 / 中途关闭窗口，也不会把「已用内存」顶过总内存。
- 总开关：`EnableRamTruncationFix`（默认开）。

#### 🖥️ 高 DPI 修复
- 在游戏窗口创建前调用 `SetProcessDPIAware()`。
- 避免 Windows 的 DPI 虚拟化，使游戏分辨率列表与实际屏幕一致。
- 消除全屏/窗口模式下的模糊和错误缩放。
- 可通过 `EnableDPIFix` 开关关闭。

#### 🕒 IRC 负延迟时间戳修复
- 修复 `SAAddIRCMessage` 的 `Delay` 为负数时时间戳变为未来的 bug。
- 根因：原版 `d -= TimeSpan.FromSeconds(Delay)` 中负 Delay 变成加未来时间。
- 修复：Prefix 拦截后使用 `d += TimeSpan.FromSeconds(Delay)` 正确回填过去时间戳。
- 可通过 `EnableIRCDelayFix` 开关关闭，关闭后恢复原版未来消息行为。

#### 🔊 OpenAL 枚举兼容（Linux / macOS）
- 在非 Windows 平台上跳过 OpenAL 音频设备枚举，防止启动崩溃。
- 根因：FNA 的 `alcGetString` 在某些容器/无音频环境下挂起或崩溃。
- 无功能性损失（HN 没有音频设备切换功能）。

#### 🌐 退出扩展恢复语言
- 原版进入扩展时会切换到扩展的语言，但退出后不会恢复主游戏语言。
- 修复：进入扩展时记住主语言，在返回扩展列表 / 返回主菜单 / 游戏内退出三条路径上自动恢复。
- 可通过 `EnableLocaleRestoreFix` 开关关闭。

#### 🗂️ DHS 任务卡住与崩溃修复
- 修复在 Pathfinder 下完成 Labyrinths DHS 合约后任务残留卡住、以及再次点击完成触发 `NullReferenceException` 的问题。
- 根因：Pathfinder 的 `AutoClearMissionsOnSingleComplete` 补丁在 `autoClearMissionsOnPlayerComplete="false"` 的节点上，完成任务后会把完整任务列表（含刚完成的任务）恢复进 `ActiveMissions`，而 `os.currentMission` 已被置空 —— 残留任务无法消失，对其他任务点"完成"即红错。
- 修复：完成成功后自动移除已完成任务并重新序列化剩余任务；`os.currentMission` 为空时自动补上被点击的任务，杜绝空引用崩溃。
- 可通过 `EnableDHSMissionFix` 开关关闭。

#### 🧹 扩展验证测试残留清理
- 修复在扩展编辑器点击 **Run Verification Tests** 后，主菜单输入框无法输入的问题。
- 根因：原版测试流程只 `RemoveScreen(测试OS)`，不做 `OS.quitGame` 式收尾 —— 残留实例仍被 `OS.currentInstance` 引用且 `HasExitedAndEnded` 仍为 `false`（“假装还活着”），任何按该状态判断的插件都会误判（如 IME 插件以为终端活跃而吞掉主菜单输入）。
- 修复：测试结束后，对已从屏幕列表移除的残留实例按 `quitGame` 语义收尾（标记 `HasExitedAndEnded = true` 并保留引用，不置 null）。
- 可通过 `EnableExtensionTestCleanupFix` 开关关闭。

#### 🌐 Pathfinder 内容路径本地化修复
- 修复 Pathfinder 下 Labyrinths DLC 部分剧情显示英文（Steam 原版正常显示中文）的问题。
- 根因：Pathfinder 用 `ContentFilePath()` 替换了原版带本地化的路径解析（如 `RunnableConditionalActions.LoadIntoOS`），而 `ContentFilePath()` 只拼接路径前缀、从不查找本地化副本 —— 于是 ActionScript、任务 goals、自定义主题等即使存在中文版也会读取英文原文件。
- 修复：为 `ContentFilePath()` 补上原版语义的本地化查询（无本地化副本时原样返回，扩展模式不受影响）。
- 可通过 `EnableContentFilePathLocaleFix` 开关关闭。

#### ⌨️ 文本框光标闪烁修复
- 修复文本框光标在非 60FPS 下快速闪烁（或变慢）的问题。
- 根因：Hacknet 每帧给 `FramesSelected` 加 1，再用 `FramesSelected % 60 < 40` 判断光标颜色；帧率越高，闪烁越快。
- 修复：按 `DateTime.Now.Millisecond > 666` 强制 `FramesSelected` 为 0/50，使光标白/灰切换与帧率解耦。
- 可通过 `EnableTextboxCursorBlinkFix` 开关关闭。

