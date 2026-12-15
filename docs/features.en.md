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

