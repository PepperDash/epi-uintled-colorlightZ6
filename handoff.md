# Handoff: epi-uintled-colorlightZ6 (`feature/v3-migration`)

First written 2026-12-16 against `feature/s6f-support`. Updated 2026-12-17 after PRs #6, #10, #11 and #12 were merged into `feature/v3-migration`. Everything below is from reading source and the build; **nothing has been run against a real sender or a live Mobile Control.**

## 1. Goal

Use this plugin to drive an LED wall processor (a SiliconCore SCT-SBS6F, believed to be a Colorlight S6F-class sender) from a boardroom room plugin on Essentials 3.x:

- **Recall wall layouts by preset** (Dual, Single, PIP, and a blank layout for "Mute Displays"). The room plugin finds the processor by device key and calls `RecallPreset` by name, with no reference to the plugin. It does the same for the NovaStar VX1000 plugin.
- Run on Essentials v3 (`net8`) on a 4-Series processor, pinned as a prerelease build.
- Let a Mobile Control touch panel control the wall (power, brightness, input).

## 2. Completed

| Item | Where | What changed |
|---|---|---|
| S6/S6F support, status polling, protocol fixes | PR #6 (`feature/s6f-support`) | Merged. Contains the v3 work. |
| [#7](https://github.com/PepperDash/epi-uintled-colorlightZ6/issues/7) `RecallPreset` takes `int` | PR #10 | `public void RecallPreset(int preset)`, so `GetMethod("RecallPreset", new[] { typeof(int) })` finds it. 0 ignored, above 16 or negative warned and ignored, `preset - 1` on the wire. Bridge join uses a wrapper. **No `ushort` overload on purpose** (a lookup by name alone would be ambiguous). |
| [#8](https://github.com/PepperDash/epi-uintled-colorlightZ6/issues/8) preset recall blocked for S6/S6F | PR #11 | The `NoPresets` list (S6F 0x15, S6 0x16, S10 0x2D, S7 0x3D) is now treated as **unconfirmed**, not as proof. Default: send the frame and log a Warning. New `properties.allowPresets`: `true` sends silently, `false` blocks. The emulator's S6/S6F accepts presets (`--reject-presets` to refuse). README marks those models `?`. |
| [#9](https://github.com/PepperDash/epi-uintled-colorlightZ6/issues/9) Mobile Control messenger | PR #12 | `ColorlightMessenger` at `/device/{key}`: `/fullStatus`, `/powerOn`, `/powerOff`, `/setBrightness` (percent), `/selectInput` (1-7), status pushed on change. Public `PowerIsOnFeedback`, `PowerIsOffFeedback`, `SelectInput`, `GetInputs()`. README documents input select by model. |

## 3. Remaining

1. **Field test on a real S6F.** This is the only thing that settles #8. The Class A document's detailed table (5.2.3.16) says S6/S6F do **not** support preset loading (0x74), and also not saving presets (0x73) or the layer position/size commands (0x35 to 0x37, 0x68); only its quick-start page (2.1.2) shows no restriction. **Presets must be tested with S6/S6F to validate the API documentation is correct**: the document may be outdated. The plugin sends the frame and logs a Warning until then. Over the transport the sender actually uses, recall a preset and see whether the wall changes. Record the model code from the status reply (`Model` join or log), the transport, and the result in issue #8. Then:
   - accepted: change the README `?` to a check and set the model table accordingly (or remove the code from `NoPresets`), and drop the default Warning;
   - rejected: document it, set `allowPresets: false`, and tell the consumer layouts cannot be presets on that wall.
2. **Check input select on an S6F.** The plugin sends the Z6's input codes. The S6/S6F numbers inputs differently and select over UDP has not been checked. Use `friendlyNames[].inputCode` to override, and record the codes that work.
3. **Check the Mobile Control messenger** against a live Mobile Control and the React app (message shapes, `selectInput`, `setBrightness` percent). It was only built, not run.
4. **Release a prerelease** from `feature/v3-migration` or a `feat/<name>` branch (the pattern the CI builds and versions) and repin the consumer. **Do not edit `.releaserc.json` to get a branch to build.** Merging does not publish by itself.
5. **Consumer side (separate repo):** make its layout lookup accept any single integer-typed `RecallPreset` and convert, so it does not depend on this plugin's exact signature. Its `WindowProcessorInvoker` also looks for `ApplyLayout(uint, uint)`, which this plugin does not have.
6. **Close or update the issues.** #7, #8 and #9 were still open after the merges: "Closes" only auto-closes when a PR merges into the default branch, and these went into `feature/v3-migration`. Close #7 and #9; keep #8 open until item 1 is done.

## 4. Other concerns

- **Transport mismatch.** The README says the S6/S6F is **UDP 9099 only** and TCP 9999 is the Z6. The consuming config was written with TCP 9999. Confirm which the SCT-SBS6F really uses; it decides which code path is live (the 1 s heartbeat is TCP only, and the status poll differs).
- **The two protocol documents disagree.** The Class A table lists S6/S6F/S10/S7 without Preset Selection (0x74), while the API document's section 2.1.2 shows no per-model restriction. Ask Colorlight which is current.
- **Default behavior changed.** Before, a known S6/S6F silently dropped presets (with a Warning). Now the frame is sent and a Warning is logged. A sender that mishandles unknown commands would see it.
- **No automated tests.** The repo has no test project. The `typeof(int)` reflection lookup in #7 was checked by source and build only. The Python emulator is the bench tool.
- **Messenger path.** `/device/{key}` is also used by core messengers for the same device. The plugin does not implement the standard Essentials power/inputs interfaces, to avoid double registration. If the React core hooks should pick the device up on their own, that is a further change.
- **Package pin.** The csproj pins `PepperDashEssentials 3.0.0-rc.19`. Other projects here use rc.25; check the target processor's Essentials version.
- **Repo name.** `epi-uintled-colorlightZ6` misspells "Unit LED". It is kept because assembly and package names derive from it.
- **Cause of the lab crash loop was not this plugin.** The program crashed after load because of a native Zoom SDK library in a different plugin; the Colorlight devices built without error.
- **`gh` against `PepperDash/*`:** set `GH_HOST=github.com`, or it can resolve to the enterprise host and report the repo as not found.

## 5. Files involved

| File | Why it matters |
|---|---|
| `src/ColorlightZ6Device.cs` | `RecallPreset(int)`, the `allowPresets` check, `SelectInput` (public), power feedbacks, `GetInputs()`, `CreateMobileControlMessengers()` |
| `src/ColorlightMessenger.cs` | Mobile Control messenger and state message |
| `src/ColorlightModels.cs` | Model names and the `NoPresets` list (unconfirmed) |
| `src/ColorlightZ6PropertiesConfig.cs` | `control`, `id`, `powerOnBrightnessPercent`, `brightness`, `allowPresets`, `friendlyNames[]` |
| `src/ColorlightStatusMonitor.cs`, `ColorlightFrameBuffer.cs` | The status poll that reports the model code |
| `README.md` | Model support table (`?` cells), Mobile Control section, config reference |
| `tools/emulator/` | Python sender emulator (Z6 TCP, S6/S6F UDP); `--reject-presets` |
