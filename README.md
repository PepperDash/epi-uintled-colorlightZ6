![PepperDash Essentials Pluign Logo](/images/essentials-plugin-blue.png)
# Colorlight Sender (Z6) (c) 2026

## About the manufacturer and supported models

**Colorlight** is the manufacturer of the device this plugin controls: an LED *sender* (also called a sending card or video processor) that drives the receiving cards inside an LED wall. The **Z6** is one of many Colorlight senders that share the same control protocol, *Colorlight Device Control Protocol – Class A*.

**Unit LED** is an LED panel maker whose displays can be driven by Colorlight senders. The repository name `epi-uintled-colorlightZ6` contains a misspelling of "Unit LED" and is kept as-is because the plugin's assembly and package names are derived from it.

### Device types

| Type | Use for |
|------|---------|
| `colorlightz6` | Colorlight Z6. Kept for existing configurations. |
| `colorlightsender` | Any Colorlight Class A sender. Currently identical to `colorlightz6`. |

### Model support (Class A protocol)

The table below shows what the **Class A protocol** supports on each model, according to Colorlight's protocol document. It is not a list of models this plugin has been tested with. So far the plugin has only been implemented and tested against the **Z6 over TCP**. Other models may need changes to the plugin's behavior before they work fully: for example, the S6/S6F is controlled over UDP, has unconfirmed preset recall (see below), and numbers its inputs differently from the Z6.

| Model | TCP 9999 | UDP 9099 | Serial | Brightness | Show On/Off (blackout) | Preset recall |
|-------|:--------:|:--------:|:------:|:----------:|:----------------------:|:-------------:|
| Z6, X8/X8C, X16/X16B/X16C/X16D | ✓ | | RS-232 (PCB V5.1 only) | ✓ | ✓ | ✓ |
| Z4/S4R, Z4F | ✓ | | | ✓ | ✓ | ✓ |
| CM8 | ✓ | | | ✓ | ✓ | ✓ |
| Z6 PRO/Z6 PRO G2 | ✓ | | RS-232 | ✓ | ✓ | ✓ |
| X20(LAN), X16E/X8E | ✓ | | RS-232 | ✓ | ✓ | ✓ |
| S6/S6F | | ✓ | | ✓ | ✓ | ? |
| X20, X5/X6/X7, X12, S20/S20F, S5 PRO | | | RS-232 | ✓ | ✓ | ✓ |
| X1/X3, X2s/X4s | | | TTL | ✓ | ✓ | ✓ |
| S10 | | | RS-232 | ✓ | | ? |
| S10 PRO, S10 PRO-U | | | RS-232 | ✓ | | ✓ |
| S7 | | | RS-232 | ✓ | ✓ | ? |

- **Preset recall `?`**: the Class A document (V4.0, 2023-11-06) marks S6/S6F, S10 and S7 as **not supporting** Loading Preset Parameters (0x74) in its detailed table (section 5.2.3.16), while the Preset Switching quick-start page (section 2.1.2, "via TCP/UDP or RS232/TTL") shows no per-model restriction. **Presets must be tested with S6/S6F to validate the API documentation is correct.** The document may be outdated and the S6/S6F may support presets; testing will settle it either way. Until then the plugin sends the frame anyway and logs a Warning. Set `properties.allowPresets` to `true` to silence the Warning once a sender is confirmed to accept it, or to `false` to block the recall on these models. Models not marked `?` always send.
- Serial runs at 115200 baud, 8N1. TTL-level ports need a level converter to connect to a Crestron RS-232 port.
- The **X2/X4** and **X4e** have no network control or serial port (USB only), so this plugin cannot control them.
- **Input select** uses the Z6's input codes. Other models number their inputs differently, so input select is only expected to work on the Z6.
- Colorlight senders that are not in the Class A document (for example X100 Pro, Z8t, VX10) are not supported.

## Requirements

- PepperDash Essentials **3.0.0** or later, on a Crestron **4-Series** processor. 3-Series is no longer supported.
- The plugin DLL is now `PepperDash.Essentials.Plugins.Uintled.ColorlightZ6.dll`. When upgrading, delete older builds of this plugin from the processor's `plugins` folder (`PepperDash.Essentials.Plugin.Colorlight.Z6.dll` or `epi-colorlight-z6.4Series.dll`) so the device types are not registered twice.
- **Check `properties.id` when upgrading.** The sender id is now sent in the byte order the protocol requires. Use **`0` for a single sender** or **`65535` for all senders** (for example, several cascaded senders that form one display); neither value is affected by this change. Any other value now addresses a different sender than before. See [Device ID](#device-id-propertiesid).

## Testing without hardware

[tools/emulator](tools/emulator/README.md) has a small Python sender emulator (Z6 over TCP, S6/S6F over UDP) for bench-testing the plugin.

## License

Provided under MIT license

## Configuration

### Communication options

The plugin can use any of the following via the standard Essentials `properties.control` configuration block. Which ones a given sender supports is listed in [Model support](#model-support-class-a-protocol); the Z6 supports TCP, and RS-232 on PCB V5.1 units.

- **TCP/IP** – connect to the device IP on **port 9999**.
- **UDP** – send/receive datagrams to the device IP on **port 9099** (S6/S6F only).
- **Serial** – connect at **115200 baud, 8 data bits, 1 stop bit, no parity**.

Use the appropriate Essentials transport type (tcpIp, udp, com) in the `control` section of the device configuration to match how the sender is wired in your system.

### Device ID (`properties.id`)

The plugin uses an `id` value in the Essentials configuration to select which sender each command is for. In the Class A protocol this is the sender's **index**: `0` is the first sender, `1` the second, and so on when senders are cascaded. `65535` (0xFFFF) broadcasts to all senders.

**Use `0` for a single sender, or `65535` for all senders.** A command sent to `0` reaches only the first sender, so when several cascaded senders drive one display, use `65535` so they all change together.

- Config path: `properties.id`
- Type: unsigned 16-bit integer (0–65535), specified as a **decimal** value in JSON.
- Wire format: little-endian, as the protocol requires (low byte first, then high byte).

Common cases:

- `id = 0`
	- Wire bytes: `0x00 0x00`
	- The first (or only) sender. Use this for a single sender.

- `id = 1`
	- Wire bytes: `0x01 0x00`
	- The second sender in a cascade.

- `id = 65535`
	- Wire bytes: `0xFF 0xFF`
	- Broadcast to all senders.

> Note: JSON does **not** support hex literals like `0xFFFF`; always enter the decimal
> equivalent (`65535`) in the Essentials configuration.

### Online status

The plugin polls the sender for its status (Class A "Detecting Sender Parameters") and reports the device online only while valid replies come back. The poll goes to `properties.id`, or to sender `0` when `id` is `65535` (a broadcast query would get replies from every sender at once).

| Situation | Status | IsOnline (join 50) | Logged once when it starts |
|---|---|---|---|
| Valid status replies | OK | High | — |
| Data arriving (e.g. TCP heartbeats) but no status reply | Warning | Low | "Connected but no status reply from sender {id}. Check properties.id." |
| Nothing received | Warning, then Error | Low | "No reply from sender {id}. Check network/IP and properties.id." |
| Replies resume | OK | High | "Sender {id} responding again." |

Default timing is a poll every 30 s, Warning after 2 minutes without a reply, and Error after 5 minutes. As in other Essentials plugins, IsOnline goes low at Warning; Error only changes the status. To change it, add the standard Essentials block to `properties` (values in ms):

```jsonc
"communicationMonitorProperties": {
	"pollInterval": 30000,
	"timeToWarning": 120000,
	"timeToError": 300000
}
```

A key left out of the block uses the Essentials default (30000, 120000 or 300000), not a value derived from the others. `pollInterval` must be less than `timeToWarning`, which must not be more than `timeToError`; both times must be at least 5000. If they aren't, the plugin logs a Warning at startup and uses the defaults for all three.

Over TCP the plugin also sends the protocol's 1-second heartbeat to keep the connection open. It is not sent over UDP or serial, where the protocol doesn't use it.

### Power, brightness and video mute

**Power is brightness, and blackout is the video mute.** The two are independent.

| Control | What it sends |
|---|---|
| PowerOff | Brightness 0 |
| PowerOn | Brightness `powerOnBrightnessPercent` (default 100%) |
| Video Mute On / Off / Toggle | Blackout (`0x11`): on = blackout enabled |

Feedback follows the sender's status poll: power is **on while brightness is above 0**, and video mute is on while blackout is enabled. Power On does not clear a video mute, and Power Off does not set one, so a muted wall that is powered on is still black.

`powerOnBrightnessPercent` is a percent (0-100, decimals allowed), scaled to the sender's 0-65535 range. When it isn't set, PowerOn goes to 100%. Values outside 0-100 are clamped with a Warning at startup, and 0 logs a Warning because PowerOn would leave the wall off.

```jsonc
"powerOnBrightnessPercent": 75
```

The old name `powerOnBrightness` is still read, so existing configs keep working. Note the behavior change: it used to apply only if set and PowerOn also cleared blackout; now PowerOn always sets brightness (default 100%) and leaves blackout alone.

`brightness` defines three recall levels in percent (0-100), used by the bridge joins 33-35 and the Mobile Control `/setBrightness` action. Any level left out defaults to 75 (high), 50 (medium) and 20 (low); values above 100 are clamped with a Warning.

```jsonc
"brightness": { "high": 75, "medium": 50, "low": 20 }
```

### Active inputs (`properties.activeInputs`)

`activeInputs` is the same configuration object as the Samsung MDC display plugin: a list of `{ "key", "name" }` entries. The inputs are offered in this order, with this name, to Mobile Control and the SIMPL bridge (input names, buttons 11-17 and their feedback). An input not listed is hidden. If `activeInputs` is not set or empty, all seven inputs are offered with their default names.

| Key | Input | Bridge input number |
|---|---|---|
| `hdmi` | HDMI | 1 |
| `dvi` | DVI | 2 |
| `dvi-2` | DVI-2 | 3 |
| `dvi-3` | DVI-3 | 4 |
| `dvi-4` | DVI-4 | 5 |
| `sdi` | SDI | 6 |
| `sdi-2` | SDI-2 | 7 |

An entry may also carry an optional `inputCode` for senders that are not a Z6 (see [Input codes](#input-codes)). An unknown or duplicate key is logged as a Warning and ignored.

`friendlyNames` is gone: it was replaced by `activeInputs`. A config that still has it loads, the entries are ignored, and a Warning says so. Its per-button SIMPL actions (`inputSelect`, `brightness`, `preset`) were removed too: buttons 11-17 are plain input select, and brightness and presets have their own joins.

### Input codes

Each input number (buttons 11–17, analog 11) is sent to the sender as a protocol input code. The defaults follow the Z6:

| Input | Button | Default name | Default code |
|---|---|---|---|
| 1 | 11 | HDMI | 16 (0x10) |
| 2 | 12 | DVI | 80 (0x50) |
| 3 | 13 | DVI-2 | 2 (0x02) |
| 4 | 14 | DVI-3 | 3 (0x03) |
| 5 | 15 | DVI-4 | 4 (0x04) |
| 6 | 16 | SDI | 32 (0x20) |
| 7 | 17 | SDI-2 | 33 (0x21) |

For other models, set `inputCode` (decimal) on that input's `activeInputs` entry. Codes from the Class A protocol for models other than the Z6:

| Inputs | Codes |
|---|---|
| HDMI1–HDMI7 | 16–23 (0x10–0x17) |
| DP1–DP7 | 48–55 (0x30–0x37) |
| DVI1–DVI12 | 1–12 (0x01–0x0C) |
| DVI13–DVI16 | 144–147 (0x90–0x93) |
| SDI1–SDI16 | 32–47 (0x20–0x2F) |
| VGA, AV1, AV2 | 64, 65, 66 (0x40–0x42) |

```jsonc
"activeInputs": [
	{ "key": "dvi", "name": "DVI 1", "inputCode": 1 }   // DVI1 on a non-Z6 sender
]
```

Input feedback comes from the sender's current input in the status poll, matched back to an input number through these codes. A code that matches no input number reports 0.

### Example Essentials configuration snippet

```jsonc
{
	"devices": [
		{
			"key": "colorlight-z6-1",
			"name": "ColorLight Z6",
			"type": "colorlightz6",
			"group": "displays",
			"properties": {
				"control": {
					// standard Essentials TCP/UDP control config here
				},
				"id": 0,       // first (or only) sender; sends 0x00 0x00 as the ID bytes
				"powerOnBrightnessPercent": 75,   // optional: percent PowerOn sets (default 100)
				"brightness": { "high": 75, "medium": 50, "low": 20 },   // optional recall levels (percent)
				"allowPresets": true,       // optional: S6/S6F/S10/S7 only; see Model support
				"activeInputs": [           // optional: the inputs to offer, in this order (omit for all seven)
					{ "key": "hdmi", "name": "HDMI Processor" },
					{ "key": "dvi", "name": "DVI", "inputCode": 1 },   // optional inputCode for non-Z6 senders
					{ "key": "sdi", "name": "SDI" }
				]
			}
		},
		{
			"key": "colorlight-z6-broadcast",
			"name": "ColorLight Z6 (Broadcast)",
			"type": "colorlightz6",
			"group": "displays",
			"properties": {
				"control": {
					"method": "com",
					"controlPortDevKey": "processor",
					"controlPortNumber": 1,
					"comParams": {
						"hardwareHandshake": "None",
						"parity": "None",
						"protocol": "RS232",
						"baudRate": 115200,
						"dataBits": 8,
						"softwareHandshake": "None",
						"stopBits": 1
					}
				},	
				"id": 65535   // sends 0xFF 0xFF as the ID bytes
			}
		}
	]
}
```

## Mobile Control

The device is an Essentials v3 display (`TwoWayDisplayBase`, the same base as the other display plugins) with `IHasInputs<string>`, so Mobile Control picks it up through the core display messengers at `/device/{deviceKey}` with nothing to configure:

| Interface | What the panel gets |
|---|---|
| `IHasPowerControlWithFeedback` | `PowerOn()` (brightness to `powerOnBrightnessPercent`, default 100%), `PowerOff()` (brightness 0), `PowerToggle()`, `PowerIsOnFeedback` (on while brightness is above 0) |
| `IBasicVideoMuteWithFeedback` | `VideoMuteOn()`, `VideoMuteOff()`, `VideoMuteToggle()` and `VideoMuteIsOn`, all on blackout (`0x11`) |
| `IHasInputs<string>` | `Inputs`: the selectable inputs, keyed `hdmi`, `dvi`, `dvi-2`, `dvi-3`, `dvi-4`, `sdi`, `sdi-2`, named and ordered by `activeInputs` (all seven when it is not set), with inputs it does not list left out. Selecting one calls `SelectInput`; the current input follows the status poll |
| `IWarmingCooling` | Always false: a sender has no warm-up or cool-down |
| routing sink | One input port per visible input (HDMI, DVI, SDI), so a room can route a source to the wall |
| `ICommunicationMonitor` | Online status, from the status poll |

The plugin adds one messenger of its own for what the core messengers do not cover, at the same path: `/fullStatus`, `/setBrightness` (a percent 0-100, or the string `high`, `medium` or `low` for the configured levels), and a status with `brightness` (percent), `brightnessRaw` (0-65535), `brightnessLevels` (`high`, `medium`, `low` percents) and `model`, pushed on change.

The Essentials v3 core no longer has the `IInputHdmi1`, `IInputHdmi2` ... interfaces that v2 display plugins implemented. Inputs are exposed as `Inputs` and as routing ports instead.

**Input select by model:** the code sent is the Z6's (see [Input codes](#input-codes)). It is only expected to work on the Z6 over TCP. The S6/S6F over UDP numbers its inputs differently, and select has not been checked on one; set `activeInputs[].inputCode` to the sender's own code and verify on hardware. Input *feedback* is read from the status poll on every model, and shows 0 when the code matches no input number.

## SIMPL Bridge Join Map

The SIMPL bridge mapping is defined by the `ColorlightZ6BridgeJoinMap` class. The tables below show the join numbers, directions, types, and descriptions.

### Digital joins

| Join # | Name              | Direction   | Type     | Description                                                                                                                                     |
|--------|-------------------|------------|----------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| 1      | PowerOff          | ToFromSIMPL| Digital  | Command: brightness 0. Feedback: high while brightness is 0 (from the status poll; set immediately when pressed). Clears when the connection drops. |
| 2      | PowerOn           | ToFromSIMPL| Digital  | Command: brightness to `powerOnBrightnessPercent` (default 100%). Feedback: high while brightness is above 0. Clears when the connection drops. |
| 30     | VideoMuteToggle   | FromSIMPL  | Digital  | Command: toggle blackout. |
| 31     | VideoMuteOn       | ToFromSIMPL| Digital  | Command: blackout on (video mute on). Feedback: high while blackout is enabled. |
| 32     | VideoMuteOff      | ToFromSIMPL| Digital  | Command: blackout off. Feedback: high while blackout is disabled. |
| 33     | BrightnessHigh    | FromSIMPL  | Digital  | Command: brightness to `brightness.high` (default 75%). |
| 34     | BrightnessMedium  | FromSIMPL  | Digital  | Command: brightness to `brightness.medium` (default 50%). |
| 35     | BrightnessLow     | FromSIMPL  | Digital  | Command: brightness to `brightness.low` (default 20%). |
| 11–17  | InputSelectOffset | ToFromSIMPL| Digital  | One-hot input select and feedback array. 11–17 map to inputs 1–7 (see [Input codes](#input-codes)). Feedback follows the sender's actual input from the status poll. Honors `activeInputs` (unlisted inputs are hidden). |
| 50     | IsOnline          | ToSIMPL    | Digital  | High when the device is considered online by the communication monitor.                                                                         |

### Analog joins

| Join # | Name        | Direction   | Type    | Description                                                                                                                                  |
|--------|-------------|------------|---------|----------------------------------------------------------------------------------------------------------------------------------------------|
| 33     | Brightness  | ToFromSIMPL| Analog  | Brightness level, 0–65535, sent at full resolution as a float 0–1.0. Feedback: the sender's actual brightness from the status poll. |
| 21     | Preset      | FromSIMPL  | Analog  | Preset recall. SIMPL uses 1-based indexing; the EPI subtracts 1 and sends a 0-based preset index.                                            |
| 11     | InputSelect | ToFromSIMPL| Analog  | Input select command and feedback, 1–7 (see [Input codes](#input-codes)). Feedback follows the sender's actual input from the status poll; 0 when the input matches no input number or the connection drops. |

### Calling from another plugin

A room plugin can recall a preset without a reference to this plugin: `public void RecallPreset(int preset)` is the same signature the other processor plugins use, so `type.GetMethod("RecallPreset", new[] { typeof(int) })` finds it. `0` is ignored silently, values above 16 (or negative) are logged and ignored, and `preset - 1` is sent on the wire. There is deliberately no `ushort` overload, because a lookup by name alone would then be ambiguous.

### Serial joins

| Join # | Name             | Direction | Description                                                                                   |
|--------|------------------|-----------|-----------------------------------------------------------------------------------------------|
| 1      | DeviceName       | ToSimpl   | Device name, taken from the Essentials device config (`name`) and pushed to SIMPL by the EPI. |
| 2      | Model            | ToSimpl   | Sender model from the status poll (e.g. Z6, S6F). Blank until the first status reply. |
| 11     | InputNamesOffset | ToSimpl   | Input names (HDMI, DVI, DVI-2, DVI-3, DVI-4, SDI, SDI-2, ...), starting at this offset.       |


<!-- START Minimum Essentials Framework Versions -->
### Minimum Essentials Framework Versions

- 3.0.0
<!-- END Minimum Essentials Framework Versions -->
<!-- START Config Example -->
### Config Example

```json
{
    "key": "GeneratedKey",
    "uid": 1,
    "name": "GeneratedName",
    "type": "ColorlightZ6Properties",
    "group": "Group",
    "properties": {
        "control": "SampleValue",
        "id": "SampleValue",
        "communicationMonitorProperties": "SampleValue",
        "powerOnBrightnessPercent": 0,
        "powerOnBrightness": 0,
        "brightness": {
            "high": "SampleValue",
            "medium": "SampleValue",
            "low": "SampleValue"
        },
        "allowPresets": true,
        "activeInputs": [
            {
                "key": "SampleString",
                "name": "SampleString",
                "inputCode": "SampleValue"
            }
        ],
        "friendlyNames": "SampleValue",
        "HasLegacyFriendlyNames": true
    }
}
```
<!-- END Config Example -->
<!-- START Supported Types -->

<!-- END Supported Types -->
<!-- START Join Maps -->
### Join Maps

#### Digitals

| Join | Type (RW) | Description |
| --- | --- | --- |
| 1 | R | Power Off (brightness 0) / Power Is Off (brightness 0) |
| 2 | R | Power On (powerOnBrightnessPercent) / Power Is On (brightness above 0) |
| 11 | R | Input Select |
| 30 | R | Video Mute Toggle (Blackout) |
| 31 | R | Video Mute On / Is On (Blackout enabled) |
| 32 | R | Video Mute Off / Is Off (Blackout disabled) |
| 33 | R | Set brightness to the high level (brightness.high, default 75%) |
| 34 | R | Set brightness to the medium level (brightness.medium, default 50%) |
| 35 | R | Set brightness to the low level (brightness.low, default 20%) |
| 50 | R | Is Online |

#### Analogs

| Join | Type (RW) | Description |
| --- | --- | --- |
| 11 | R | Input Select (command and feedback) |
| 33 | R | Brightness level (command and feedback), 0-65535 |
| 21 | R | Preset Recall |

#### Serials

| Join | Type (RW) | Description |
| --- | --- | --- |
| 1 | R | Device Name |
| 2 | R | Sender model reported by the status poll (e.g. Z6, S6F) |
| 11 | R | Input Names Offset |
<!-- END Join Maps -->
<!-- START Interfaces Implemented -->
### Interfaces Implemented

- ISelectableItems<string>
- ICommunicationMonitor
- IBridgeAdvanced
- IHasInputs<string>
- IBasicVideoMuteWithFeedback
- IDisposable
- IKeyName
<!-- END Interfaces Implemented -->
<!-- START Base Classes -->
### Base Classes

- MessengerBase
- TwoWayDisplayBase
- StatusMonitorBase
- JoinMapBaseAdvanced
<!-- END Base Classes -->
<!-- START Public Methods -->
### Public Methods

- public void Select()
- public void LinkToApi(BasicTriList trilist, uint joinStart, string joinMapKey, EiscApiAdvanced bridge)
- public void SelectInput(ushort input)
- public void SendBytes(byte[] command)
- public void SetBrightness(ushort brightness)
- public void RecallPreset(int preset)
- public void SetBrightnessPercent(double percent)
- public void VideoMuteOn()
- public void VideoMuteOff()
- public void VideoMuteToggle()
- public void Dispose()
- public void StatusReplyReceived()
- public void DataReceived()
- public void Clear()
<!-- END Public Methods -->
<!-- START Bool Feedbacks -->
### Bool Feedbacks

- PowerIsOffFeedback
- VideoMuteIsOn
<!-- END Bool Feedbacks -->
<!-- START Int Feedbacks -->
### Int Feedbacks

- InputNumberFeedback
- BrightnessFeedback
<!-- END Int Feedbacks -->
<!-- START String Feedbacks -->
### String Feedbacks

- ModelFeedback
<!-- END String Feedbacks -->
