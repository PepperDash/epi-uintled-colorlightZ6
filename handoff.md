# Handoff: epi-uintled-colorlightZ6 (`feature/s6f-support`)

Written 2026-12-16. Everything below was checked against `origin/feature/s6f-support` unless it says otherwise. Nothing here has been run against a real sender.

## 1. Goal

Use this plugin to drive an LED wall processor (a SiliconCore SCT-SBS6F, believed to be a Colorlight S6F-class sender) from a boardroom room plugin on Essentials 3.x:

- **Recall wall layouts by preset** (Dual, Single, PIP, and a blank layout for "Mute Displays"). The room plugin finds the processor by device key and calls `RecallPreset` by name, with no reference to the plugin. It does the same for the NovaStar VX1000 plugin.
- Run on Essentials v3 (`net8`), pinned as a prerelease build `2.0.0-feature-s6f-support.2`, and load on a 4-Series processor.

## 2. Current state

- **Branches.** `feature/s6f-support` is 10 commits ahead of `feature/v3-migration` and 0 behind, so it contains the v3 work. **It is the branch to use. No merge is needed.** `main` is the old 3-Series build; do not use it.
- **It loads.** On a lab RMC4 (Essentials 3.3.1, `net8`) the plugin loaded at the pinned version and built two `colorlightz6` devices ("Creating Colorlight Z6 controller with id: 0"). Config shape used: `type: "colorlightz6"` (also `colorlightsender`), `control` as TCP, `id: 0`.
- **No hardware has been tested.** The lab had no sender. The plugin's own README says the S6F (UDP) path is new and not hardware-tested; only the Z6 over TCP is tested.
- **Two open issues, both about preset recall:**
  - [#7](https://github.com/PepperDash/epi-uintled-colorlightZ6/issues/7): `RecallPreset(ushort)` should be `RecallPreset(int)`.
  - [#8](https://github.com/PepperDash/epi-uintled-colorlightZ6/issues/8): preset recall is blocked for S6/S6F, but the API document lists Preset Switching over TCP/UDP/serial.
- **Net effect today:** a caller that looks up `RecallPreset(int)` finds nothing (#7). If it did find it, a real S6F would still be blocked after its first status reply (#8). So layout recall on the wall is **unverified and probably broken** end to end.

## 3. Files involved

All paths are in this repo, on `feature/s6f-support`. Line numbers are from that branch on 2026-12-16 and will move.

| File | Why it matters |
|---|---|
| `src/ColorlightZ6Device.cs` | `public void RecallPreset(ushort preset)` at about line 615. Ignores 0 silently, warns and ignores above 16, then blocks when the model has no presets (about 629 to 632: `"{Model} does not support presets, ignored"`), then sends `BuildFrame(0x74, (byte)(preset - 1))`. Call sites: the friendly-name path (about 331, `RecallPreset(friendly.Preset.Value)`) and the bridge (about 407, `trilist.SetUShortSigAction(joinMap.Preset.JoinNumber, RecallPreset)`). |
| `src/ColorlightModels.cs` | `NoPresets = { 0x15, 0x16, 0x2D, 0x3D }` (about line 48) and `SupportsPresets(byte code)`. `0x15` is the S6F. The comment reads "Models the protocol lists without Preset Selection (0x74)". |
| `src/ColorlightZ6BridgeJoinMap.cs` | The Preset join the bridge registers. |
| `src/ColorlightZ6DeviceFactory.cs` | Type names `colorlightz6` and `colorlightsender`. |
| `src/ColorlightZ6PropertiesConfig.cs` | Config: `control` (TCP 9999, UDP 9099, or serial), `id` (0 for one sender, 65535 for all), `powerOnBrightness`, `friendlyNames[]` with `preset` and `inputCode`. A property for #8's override would go here. |
| `src/ColorlightStatusMonitor.cs`, `ColorlightFrameBuffer.cs` | The UDP/S6F status poll that reports the model code. The preset block depends on this reply. |
| `README.md` | "Model support (Class A protocol)" table, about lines 17 to 34. The S6/S6F row shows UDP 9099, brightness, Show On/Off, and an **empty** Preset recall column. |
| `tools/emulator/colorlight_emulator.py` and `README.md` | A Python sender emulator (Z6 over TCP, S6/S6F over UDP) for bench testing. Check how its S6F mode treats frame `0x74`. |
| `src/epi-uintled-colorlightZ6.4Series.csproj` | `net8`, `PepperDashEssentials 3.0.0-rc.19`. |

**Outside this repo, for context:**

- The NovaStar plugin (`epi-novastar-vx1000`, `src/NovastarVx1000Controller.cs` line 849) has `public void RecallPreset(int presetNumber)`.
- The consuming room plugin has a `WindowProcessorInvoker` that does `type.GetMethod("RecallPreset", new[] { typeof(int) })` and, separately, `GetMethod("ApplyLayout", new[] { typeof(uint), typeof(uint) })`. This plugin has no `ApplyLayout`.

## 4. What changed

**Nothing in this repo.** No commits, no branches, no edits. What was done:

- Verified the branch relationship, the signatures and the model table by reading source.
- Filed issues #7 and #8 on this repo.
- Read the relevant history: `d46a0b0 feat: skip preset recall on models without presets` (2026-10-28) added the `NoPresets` block. Its message says S6, S6F, S10 and S7 "have no Preset Selection in the Class A protocol", and that presets are still sent before the model is known. So the block follows a specific document, the Class A protocol.

## 5. What failed and why; dead ends ruled out

**What failed (found by reading source; not yet seen on hardware):**

1. **Layout recall from a room plugin silently does nothing.** `GetMethod("RecallPreset", new[] { typeof(int) })` needs an exact parameter-type match. This plugin takes `ushort`, so the lookup returns null and the caller skips the recall. *Why:* the signature was written for the SIMPL analog join (`ushort`), while the other processor plugins use `int`. Filed as #7.
2. **A real S6F would be blocked even if the lookup worked.** Once the first status reply reports model code `0x15`, `RecallPreset` logs "does not support presets, ignored" and returns. *Why:* `NoPresets` was built from the Class A protocol document's per-model table. An API document in hand now shows section **2.1.2 Preset Switching**, "Via TCP/UDP or RS232/TTL", with the frame `74 00 11 00 00 00 ff ff ff 00 00 00 00 00 00 00 01`, where `ff ff` selects all senders and the last byte is the preset (`00` to `0f` is presets 1 to 16). That page shows no per-model restriction. The two documents disagree, or the table is out of date. **Which is right is not known.** Filed as #8.

**Ruled out:**

- **No merge of the two branches is needed.** `feature/s6f-support` already contains `feature/v3-migration` (10 ahead, 0 behind). An earlier note said otherwise; it was wrong.
- **Not an Essentials-version problem.** Both branches are `net8` on Essentials 3.x, and the plugin loaded on 3.3.1.
- **Not the cause of the lab crash loop.** The program crashed after load because of a native Zoom SDK library in a different plugin. The Colorlight devices built without error.
- **The 0-based wire value is correct.** The document's `01` means preset 2, and the plugin sends `preset - 1`. The frame layout matches the document.
- **No `ApplyLayout` alternative.** This plugin has no `ApplyLayout(uint, uint)`, so a caller cannot fall back to it.

**Not ruled out (needs a field test):**

- That the S6F accepts `0x74` and the plugin's table is stale. The plugin only blocks once the model is known, so before the first status reply the command is sent.
- Which transport a SiliconCore SCT-SBS6F actually uses. The plugin's README says S6/S6F is **UDP 9099 only** and TCP 9999 is the Z6; the consuming config was written with TCP 9999. That is a config question for the consumer, but it decides whether the S6F code path is the one in use.

## 6. Next steps

1. **#7: change `RecallPreset` to `int`.** Keep the behavior (0 ignored, above 16 warned and ignored, `preset - 1` on the wire). Fix the two call sites: wrap the bridge registration for `SetUShortSigAction`, and convert `friendly.Preset.Value`. Optionally keep a `ushort` overload; with both, a lookup by `typeof(int)` finds the `int` one. Add a test that `GetMethod("RecallPreset", new[] { typeof(int) })` is not null.
2. **#8: settle the S6F.**
   - Ask Colorlight, or check the newest protocol document, whether S6/S6F accepts `0x74`, and which model codes.
   - Add an override so field testing does not wait on the answer, for example `properties.allowPresets` (default false for the codes in `NoPresets`, true to send anyway), with a warning in the log.
   - Make the README table, `NoPresets` and the emulator agree.
3. **Field test on a real S6F** (this is the part nothing else can replace). Over the transport the sender actually uses, recall a preset and see whether the wall changes. Record the sender's model code from the status reply, the transport, and the result in #8. If the frame is rejected, document it and tell the consumer that layouts cannot be presets on that wall.
4. **Release a prerelease from a `feat/<name>` branch**, and tell the consumer to repin. Branches are named `feat/<name>` here (the pattern the CI builds and versions); **do not edit `.releaserc.json` to get a branch to build.**
5. **Consumer side (separate repo, independent of this one):** make its layout lookup accept any single integer-typed `RecallPreset` and convert, so it does not depend on this plugin's exact signature. Done on either side, the recall works; done on both, it is robust.
6. **When using `gh` against `PepperDash/*` repos, set `GH_HOST=github.com`.** Without it `gh` can resolve to the enterprise host and report the repo as not found.
