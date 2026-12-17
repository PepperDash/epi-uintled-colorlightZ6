# Handoff: epi-uintled-colorlightZ6 (`feature/v3-migration`)

First written 2026-12-16 against `feature/s6f-support`. Refreshed 2026-12-17 after PRs #6 and #10 to #15 were merged into `feature/v3-migration`, which is now the only branch to work on. Everything below is from reading source, the Colorlight Class A document and the build. **Nothing has been run against a real sender, a processor or a live Mobile Control.**

## 1. Goal

Use this plugin to drive an LED wall processor (a SiliconCore SCT-SBS6F, believed to be a Colorlight S6F-class sender) from a boardroom room plugin on Essentials 3.x:

- **Recall wall layouts by preset** (Dual, Single, PIP, and a blank layout for "Mute Displays"). The room plugin finds the processor by device key and calls `RecallPreset(int)` by name, with no reference to the plugin. It does the same for the NovaStar VX1000 plugin.
- **Control the wall from a Mobile Control panel** (power, brightness, video mute, input) through the core display messengers.
- Run on Essentials v3 (`net8`) on a 4-Series processor, pinned as a prerelease build.

## 2. Current state (merged)

| Area | State | PRs |
|---|---|---|
| S6/S6F support, status polling, protocol fixes | Done | #6 |
| `RecallPreset(int)` so a room plugin finds it by name | Done. No `ushort` overload, on purpose (a lookup by name alone would be ambiguous) | #10 |
| S6/S6F preset recall | Send the frame and log a Warning. `properties.allowPresets`: `true` silences, `false` blocks. See concern 1 | #11, #14 |
| Display interfaces for Mobile Control | `TwoWayDisplayBase` (power with feedback, `IWarmingCooling`, routing sink), `IHasInputs<string>` (`hdmi`, `dvi`, `dvi-2`..`dvi-4`, `sdi`, `sdi-2`; `activeInputs` names and order, unlisted inputs omitted), one routing input port per visible input, public `SelectInput`. v3 has no `IInputHdmi1`... interfaces | #13 |
| Messenger | `ColorlightMessenger` at `/device/{key}`: `/fullStatus`, `/setBrightness` (percent, or `high`, `medium`, `low`), status `brightness`, `brightnessRaw`, `brightnessLevels`, `model`. Power, inputs and video mute come from the core messengers | #12, #13, #15 |
| **Power is brightness, blackout is the video mute** | PowerOff = brightness 0; PowerOn = `powerOnBrightnessPercent` (default 100, scaled to 0-65535; old name `powerOnBrightness` still read). Power feedback = brightness above 0. `IBasicVideoMuteWithFeedback` on blackout (`0x11`), independent of power. New `brightness: { high, medium, low }` (default 75/50/20). Bridge joins 30 to 32 (video mute), 33 to 35 (levels) | #15 |

Issues: #7 and #9 are closed. **#8 is open** for the S6F hardware test.

## 3. Remaining

1. **Field test on a real S6F** (settles #8). Recall a preset over the transport the sender actually uses, and record the model code (the `Model` join or the log), the transport and whether the wall changes. If it works: change the README `?` to a check, and decide the default. If not: set the README to a cross, make blocking the default, and tell the consumer layouts cannot be presets on that wall.
2. **Check input select on an S6F.** The plugin sends the Z6 codes by default. Other models use different codes (see the Class A document, "Setting Input Video Source"). Set `activeInputs[].inputCode` and record what works.
3. **Check Mobile Control** against a live panel and the React app: the core power, inputs and video mute messengers, the routing sink (`ExecuteSwitch`), and `/setBrightness`. All were only built, not run.
4. **Release a prerelease** from `feature/v3-migration` and repin the consumer. Merging does not publish. Branches follow `feat/<name>`; **do not edit `.releaserc.json` to get a branch to build.**
5. **Consumer side (separate repo):** make its layout lookup accept any single integer-typed `RecallPreset` and convert. It also looks for `ApplyLayout(uint, uint)`, which this plugin does not have.
6. **CrowdStrike docs** (`crwd-sln200-zoom-rooms/docs/crwd004-sunnyvale-boardroom.md`): decision 40 and the LED wall section still describe the old behavior (Power On clears blackout and sets 100%; the plugin "is an `EssentialsBridgeableDevice`"). Update them to the merged design.

## 4. Concerns

1. **The Class A document disagrees with itself on presets.** Its detailed table for loading presets marks S6/S6F, S10 and S7 as not supported; its quick-start page shows no restriction. **Presets must be tested with S6/S6F to validate the API documentation is correct**: the document may be outdated. The same table marks saving presets and the layer position/size commands unsupported on S6/S6F, so layouts may not be possible on this wall at all.
2. **Breaking change in #15.** PowerOn/PowerOff no longer touch blackout, and PowerOn now always sets brightness (default 100%). A wall left in blackout stays black after PowerOn. The commit was `feat!`, so the CI produces a major-version prerelease.
3. **Video mute (blackout) is not supported on the S10 family** per the document.
4. **Freeze is not exposed.** The document has a separate freeze command that pauses the image; it could be added if wanted, and was deliberately not mapped to "video mute".
5. **Transport mismatch.** The README says the S6/S6F is **UDP 9099 only**, while the consuming config was written with TCP 9999. It decides which code path is live (the 1 s heartbeat is TCP only).
6. **No automated tests.** The repo has no test project. The `typeof(int)` reflection lookup (#7) was checked by source and build only. The Python emulator (`tools/emulator`) is the bench tool; `--reject-presets` emulates a sender without presets.
7. **Messenger overlap.** The plugin's messenger shares `/device/{key}` with the core messengers and deliberately publishes only brightness and model, so actions are not registered twice.
8. **Package pin.** The csproj pins `PepperDashEssentials 3.0.0-rc.19`. Other projects here use rc.25 or 3.3.0; check the target processor.
9. **Repo name.** `epi-uintled-colorlightZ6` misspells "Unit LED". It is kept because assembly and package names derive from it.
10. **The lab crash loop was not this plugin.** It came from a native Zoom SDK library in a different plugin; the Colorlight devices built without error.
11. **Tooling.** Set `GH_HOST=github.com` when using `gh` against `PepperDash/*`. The Class A PDF lives in `docs-ignored/` (git-ignored, not committed); ask the owner for a copy.

## 5. Files involved

| File | Why it matters |
|---|---|
| `src/ColorlightZ6Device.cs` | Display overrides, power as brightness, video mute, brightness levels, `RecallPreset(int)` and the `allowPresets` check, public `SelectInput`, `SetupInputs`, `CreateMobileControlMessengers` |
| `src/ColorlightInputs.cs` | `ColorlightInputs` and `ColorlightInput` for `IHasInputs<string>` |
| `src/ColorlightMessenger.cs` | Messenger for brightness and model |
| `src/ColorlightModels.cs` | Model names and the `NoPresets` list (unconfirmed, see concern 1) |
| `src/ColorlightZ6PropertiesConfig.cs` | `control`, `id`, `powerOnBrightnessPercent`, `brightness` (`BrightnessConfigObject`), `allowPresets`, `activeInputs[]` |
| `src/ColorlightZ6BridgeJoinMap.cs` | Bridge joins, including 30 to 35 |
| `src/ColorlightStatusMonitor.cs`, `ColorlightFrameBuffer.cs` | The status poll that reports model, blackout, brightness and input |
| `README.md` | Model table (`?` cells), power/brightness/video mute, Mobile Control, join map |
| `tools/emulator/` | Sender emulator (Z6 TCP, S6/S6F UDP) |
