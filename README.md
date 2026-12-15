# KernelFix

> **快速导航**： [中文版本](#中文版本) | [English Version](#english-version)

> [!WARNING]
> 本项目部分文档与代码由 AI 辅助生成，可能存在不准确或不完整之处，请在使用前自行评估；若发现问题，欢迎通过 Issue 或 PR 指出，我们会及时修正。
> This project uses AI-assisted generation for parts of its documentation and code, which may be inaccurate or incomplete. Please evaluate before use, and feel free to report any issues via Issue or PR — we will fix them promptly.

## 中文版本

KernelFix 是一款 **Hacknet** 的 **Pathfinder / BepInEx 全局插件**，修复原版 Hacknet 中遗留的一部分问题。

### ✨ 功能简介

功能列表与实验性功能说明见 [docs/features.zh.md](docs/features.zh.md)。

### 📦 安装方法
1. 确保已安装 **Pathfinder** 框架（它自带了 BepInEx）。
2. 下载 `KernelFix.dll`。
3. 将文件放入游戏目录下的 `BepInEx/plugins/` 文件夹内。
4. 启动游戏，插件即自动生效。

> **无需额外安装 BepInEx** – Pathfinder 已包含所需运行环境。

### 🧩 全局版与扩展版

KernelFix 现在有两个构建产物：

- **全局版** `KernelFix.dll`：放在 `BepInEx/plugins/`，启动即加载，提供全部功能。
- **扩展版** `KernelFix.Extension.dll`：放在扩展的 `Plugins/`，只在该扩展会话内加载，只包含：
  - `RamTruncationFix`（含 ForkBomb）
  - `IRCFix`
  - `TextboxCursorBlinkFix`
  - `DHSMissionFix`

扩展版不包含 DPI、OpenAL、显示调整、编辑器测试清理、语言恢复、内容路径本地化；这些仍需全局版。

扩展版配置位于 `<扩展>/Plugins/Configs/com.LDTchara.KernelFix.Extension.cfg`：

```ini
[Requirements]
RequireFeatures = EnableRamTruncationFix, EnableDHSMissionFix
ForbidFeatures = EnableIRCDelayFix
```

`RequireFeatures` / `ForbidFeatures` 接受原功能开关名（如 `EnableRamTruncationFix`）或内部完整功能名（如 `RamTruncationFix`），大小写不敏感。同一功能同时出现时 `Forbid` 优先。未列出的功能按 `[General]` 中 `EnableXxx` 的普通语义处理。

- `Require`：全局版 `Active` 时由全局提供；全局未提供时扩展自己应用。
- `Forbid`：全局版 `Active` 时按当前扩展路径会话级压制全局补丁；扩展版不支持的全局独有功能名会被警告并忽略，不能假装能压制。
- 扩展版不再提供 `EnableGlobalFeatures` 总开关。

### ⚠️ 兼容性说明
- 需要 **Pathfinder** 框架，否则插件不会加载。
- 支持 **Steam** 及 **非 Steam** 版本的 Hacknet + Labyrinths。
- **中文输入法功能已迁移至 [HacknetIME](https://github.com/LDTchara/HacknetIME)**。KernelFix 不再包含 IME 输入法支持，如有需要请安装 HacknetIME。

### 🛠️ 自行编译
1. 克隆仓库：
   ```bash
   git clone https://github.com/LDTchara/KernelFix.git
   ```
2. 使用 Visual Studio 打开 `KernelFix.slnx`（或通过 `dotnet` 命令行构建）：
   ```bash
   dotnet build KernelFix.slnx -c Release
   # 扩展版单独构建
   dotnet build src/KernelFix.Extension.csproj -c Release
   ```
3. 项目引用（Harmony、BepInEx、FNA 等）指向游戏安装目录下的 `libs` 文件夹，可按需调整。

---

## English Version

KernelFix is a **Pathfinder / BepInEx global plugin** for **Hacknet** that fixes several long-standing bugs in the base game. 

### ✨ Features

Feature list and experimental features notes: [docs/features.en.md](docs/features.en.md).

### 📦 Installation
1. Make sure **Pathfinder** is installed (it bundles BepInEx).
2. Download `KernelFix.dll`.
3. Place it into `BepInEx/plugins/` inside your Hacknet directory.
4. Launch the game – the plugin loads automatically.

> **No separate BepInEx installation is required** – Pathfinder already provides it.

### 🧩 Global Build and Extension Build

KernelFix now ships two artifacts:

- **Global build** `KernelFix.dll`: placed in `BepInEx/plugins/`, loaded at startup, provides every fix.
- **Extension build** `KernelFix.Extension.dll`: placed in the extension's `Plugins/`, loaded only for that extension session, and contains only:
  - `RamTruncationFix` (including ForkBomb)
  - `IRCFix`
  - `TextboxCursorBlinkFix`
  - `DHSMissionFix`

The extension build does not include DPI, OpenAL, display tweaks, editor-test cleanup, locale restore, or content-path localization; those still require the global build.

Extension configuration lives at `<extension>/Plugins/Configs/com.LDTchara.KernelFix.Extension.cfg`:

```ini
[Requirements]
RequireFeatures = EnableRamTruncationFix, EnableDHSMissionFix
ForbidFeatures = EnableIRCDelayFix
```

`RequireFeatures` / `ForbidFeatures` accept the original toggle names (e.g. `EnableRamTruncationFix`) or internal feature names (e.g. `RamTruncationFix`), case-insensitive. If a feature appears in both lists, `Forbid` wins. Unlisted features keep the normal `EnableXxx` behavior from `[General]`.

- `Require`: provided by the global build when it is `Active`; otherwise the extension applies it itself.
- `Forbid`: when the global build is `Active`, the global patch is suppressed for the current extension path; unsupported global-only feature names are warned and ignored, not falsely treated as suppressible.
- The extension build no longer exposes the `EnableGlobalFeatures` master switch.

### ⚠️ Compatibility
- Requires **Pathfinder**; the plugin will not load without it.
- Works with both **Steam** and **non‑Steam** versions of Hacknet + Labyrinths.
- **IME support has been moved to [HacknetIME](https://github.com/LDTchara/HacknetIME).** KernelFix no longer includes IME functionality — install HacknetIME if you need it.

### 🛠️ Building from Source
1. Clone the repository:
   ```bash
   git clone https://github.com/LDTchara/KernelFix.git
   ```
2. Open `KernelFix.slnx` in Visual Studio (or build with `dotnet`):
   ```bash
   dotnet build KernelFix.slnx -c Release
   # extension build only
   dotnet build src/KernelFix.Extension.csproj -c Release
   ```
3. The project references (Harmony, BepInEx, FNA, etc.) point to the `libs` folder inside your Hacknet installation; adjust them if necessary.

#### 🧾 RAM 修复诊断日志（`EnableRamTruncationTrace`，默认关）
- 仅用于排查：记录 RAM 截断修复每次修改 `ramCost` 的细节（类型名、旧值→新值、目标值、当时余量）。
- 平时保持关闭；需要分析「RAM 一直涨」类问题时再打开，然后重启游戏。

#### 🧾 RAM Fix Diagnostics (`EnableRamTruncationTrace`, default off)
- Diagnostic only: logs every `ramCost` change made by the RAM truncation fix (type name, old → new value, target, free RAM it saw).
- Keep it off in normal use; turn it on and restart the game when investigating "RAM keeps growing" reports.

### 📄 License

**MIT-0 (MIT No Attribution)** — see [LICENSE](LICENSE).

You may use, copy, modify, merge, publish, distribute, sublicense and/or sell copies of
this software **without keeping any attribution notice** and without any conditions.
The software is provided "as is", without warranty of any kind.

**MIT-0（MIT 无署名）**——详见 [LICENSE](LICENSE)。

你可以自由使用、复制、修改、合并、发布、分发、再许可和/或销售本软件，
**不需要保留任何署名声明**，也没有任何附加条件。本软件按「原样」提供，不附带任何担保。
