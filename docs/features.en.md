# KernelFix Features

[Back to README](../README.md)

## ✨ Features

#### 💾 High-FPS (int) Truncation Fix
- Fixes ForkBomb / DLCTraceSlower / Sequencer / Shell / Notes RAM stalling on high-refresh-rate monitors (144Hz+).
- Root cause: `int num = (int)(t * RAM_CHANGE_PS)` truncates to 0 when `t` becomes small at high frame rates.
- Fix: accumulates the fractional remainder per instance and applies the original step in the same direction.
- **Leaves vanilla bookkeeping untouched**: before compensating it recomputes the true free memory as
  `totalRam` − the sum of every current program's `ramCost`; when that is below one step it does nothing
  (equivalent to vanilla's `if (os.ramAvaliable >= num)` guard); it never writes `os.ramAvaliable`, and it
  never touches an exe that is exiting (the vanilla `ExeModule.Update` fade owns that). So even with several
  programs ramping at once — or a window being closed mid-ramp — "used RAM" cannot be pushed past the total.
- Toggle the whole fix via `EnableRamTruncationFix` (default on).

#### 🖥️ High‑DPI Fix
- Calls `SetProcessDPIAware()` before the game window is created.
- Prevents Windows DPI virtualization, matching the in‑game resolution list to the actual display.
- Eliminates blurry text and improper scaling in both fullscreen and windowed modes.
- Toggle via `EnableDPIFix`.

#### 🕒 IRC Negative Delay Fix
- Fixes `SAAddIRCMessage` timestamps becoming future times when `Delay` is negative.
- Root cause: `d -= TimeSpan.FromSeconds(Delay)` with a negative value adds time instead of subtracting.
- Fix: Prefix intercepts and uses `d += TimeSpan.FromSeconds(Delay)` to correctly backdate the timestamp.
- Toggle via `EnableIRCDelayFix` — disable to restore vanilla future-message behavior.

#### 🔊 OpenAL Enumeration Fix (Linux / macOS)
- Skips OpenAL audio device enumeration on non-Windows platforms to prevent startup crashes.
- Root cause: FNA's `alcGetString` hangs or crashes in containerized or audio-less environments.
- No functional loss (Hacknet does not have an audio device switching feature).
- Always active, no toggle needed.

#### 🌐 Locale Restore on Extension Exit
- Vanilla switches to the extension's language on entry but never restores the main-game locale on exit.
- Fix: remembers the pre-extension locale and restores it on all three exit paths (back to extension list, back to main menu, quit in-extension game).
- Toggle via `EnableLocaleRestoreFix`.

#### 🗂️ DHS Stuck-Mission & Crash Fix
- Fixes stuck missions in the Labyrinths DHS contract hub after completing a contract under Pathfinder, and the `NullReferenceException` when clicking Complete again.
- Root cause: Pathfinder's `AutoClearMissionsOnSingleComplete` patch — on nodes with `autoClearMissionsOnPlayerComplete="false"` — restores the full mission list (including the just-completed mission) into `ActiveMissions` after completion, while `os.currentMission` has already been nulled. The completed mission can never disappear, and clicking Complete on another mission crashes.
- Fix: after a successful completion, removes completed missions and re-serializes the survivors; when `os.currentMission` is null it is filled with the clicked mission, eliminating the null-deref crash.
- Toggle via `EnableDHSMissionFix`.

#### 🧹 Extension Verification-Test Leftover Cleanup
- Fixes the main-menu textboxes accepting no input after clicking **Run Verification Tests** in the extension editor.
- Root cause: the vanilla test flow only calls `RemoveScreen(testOS)` and never performs `OS.quitGame`'s teardown — the leftover stays referenced by `OS.currentInstance` with `HasExitedAndEnded` still `false` ("pretending to be alive"), so any plugin judging by that state is misled (IME plugins, for example, think the terminal is active and swallow every main-menu keystroke).
- Fix: after the tests, finalize any leftover already dropped from the screen list with `quitGame` semantics (set `HasExitedAndEnded = true` and keep the reference — never null it).
- Toggle via `EnableExtensionTestCleanupFix`.

#### 🌐 Pathfinder Content-Path Localization Fix
- Fixes parts of the Labyrinths DLC story showing English under Pathfinder (Steam vanilla shows Chinese correctly).
- Root cause: Pathfinder replaced vanilla's localized path resolution with `ContentFilePath()` (e.g. in `RunnableConditionalActions.LoadIntoOS`), and `ContentFilePath()` only concatenates a prefix — it never looks for a localized copy. ActionScripts, mission goal files and custom themes therefore read the English original even when a localized file exists.
- Fix: append vanilla's localized lookup to `ContentFilePath()` (returns the input unchanged when no localized copy exists; extension mode is unaffected).
- Toggle via `EnableContentFilePathLocaleFix`.

#### TextBox Cursor Blink Fix
- Fixes the cursor in textboxes blinking rapidly (or slowly) at framerates other than 60FPS.
- Root cause: Hacknet adds 1 to `FramesSelected` every frame, and checks `FramesSelected % 60 < 40` for the cursor blinking animation.
- Fix: Force `FramesSelected` to result in the cursor being white/gray based on `DateTime.Now.Millisecond > 666` instead of a frame counter.
- Toggle via `EnableTextboxCursorBlinkFix`.

## 🧪 Experimental Features (**TEST ONLY**, off by default)

> ⚠️ These two are **not regular fixes**. They exist to probe and compare frame-rate-dependent behaviour, and **both default to off**. They change the game's frame rate and timing, so enable them only while testing and restore the defaults afterwards. Both live in the `[Experimental]` section of the config file.

#### 🖥️ Disable VSync (`DisableVSync`, default off)
- Vanilla never sets VSync and therefore always inherits FNA's default: `SynchronizeWithVerticalRetrace = true` with `PresentationInterval.Default`, which on Windows requests **adaptive VSync** (`swapInterval = -1`, the `Using EXT_swap_control_tear VSync!` startup log line). The game itself exposes no switch for it.
- When enabled: every graphics device change (startup, resolution change, fullscreen toggle) forces `swapInterval = 0`, removing the frame-rate ceiling.
- **Side effects**: screen tearing, and — with no frame-rate bound — **every frame-based timer in the game runs faster** (RAM consumption is the typical example; `EnableRamTruncationFix` compensates for the other side of the same effect), which can skew extension story/timer behaviour.
- Best paired with the limiter below. A driver-side override (e.g. the NVIDIA control panel) may still take precedence over the plugin's request.

#### ⏱️ Frame Rate Limit (`EnableFpsLimit`, default off / `FpsLimit`, default 60)
- Vanilla runs with `IsFixedTimeStep = false`, so FNA never limits the frame rate — the effective rate is whatever the display's VSync allows.
- When enabled: the main loop (`Game.Tick`) waits for the target period at the end of each frame, capping the rate at `FpsLimit`, which is useful when checking frame-rate-dependent behaviour.
- `FpsLimit <= 0` disables the limiter; without disabling VSync the effective rate stays display-bound.
