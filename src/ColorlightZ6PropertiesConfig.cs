using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PepperDash.Core;
using PepperDash.Essentials.Core;
using System.Collections.Generic;

namespace PepperDash.Essentials.Plugins
{
    public class ColorlightZ6PropertiesConfig
    {
        [JsonProperty("control")]
        public ControlPropertiesConfig Control { get; set; }

        [JsonProperty("id")]
        public ushort Id { get; set; }

        /// <summary>
        /// Optional override of the status poll timing: pollInterval, timeToWarning and timeToError in ms.
        /// Defaults are 30 s, 2 min and 5 min. IsOnline goes low at timeToWarning.
        /// </summary>
        [JsonProperty("communicationMonitorProperties")]
        public CommunicationMonitorConfig CommunicationMonitorProperties { get; set; }

        /// <summary>
        /// Power is brightness: PowerOff sets brightness to 0 and PowerOn sets it to this percent (0-100, decimals
        /// allowed, scaled to the sender's 0-65535 range). Defaults to 100 when not set. Values outside 0-100 are
        /// clamped, with a Warning at startup. Blackout is not touched: it is the video mute.
        /// </summary>
        [JsonProperty("powerOnBrightnessPercent")]
        public double? PowerOnBrightnessPercent { get; set; }

        /// <summary>
        /// The old name of <see cref="PowerOnBrightnessPercent"/>, read so existing configs keep working.
        /// The new name wins when both are present.
        /// </summary>
        [JsonProperty("powerOnBrightness")]
        private double? LegacyPowerOnBrightness
        {
            set
            {
                if (!PowerOnBrightnessPercent.HasValue)
                    PowerOnBrightnessPercent = value;
            }
        }

        /// <summary>
        /// Optional high, medium and low brightness levels in percent (0-100), recalled from the bridge joins
        /// and the Mobile Control messenger. Missing values default to 75, 50 and 20.
        /// </summary>
        [JsonProperty("brightness")]
        public BrightnessConfigObject Brightness { get; set; }

        /// <summary>
        /// Preset recall on models the Class A protocol table lists without Preset Selection (S6, S6F, S10, S7).
        /// null (default): send the frame anyway and log a Warning, because the API document's section 2.1.2 shows no
        /// per-model restriction. true: send without the Warning. false: block the recall and log a Warning.
        /// Has no effect on other models, which always send.
        /// </summary>
        [JsonProperty("allowPresets")]
        public bool? AllowPresets { get; set; }

        /// <summary>
        /// The inputs to offer, the same configuration object as the Samsung MDC display plugin: a list of
        /// <c>{ "key", "name" }</c> entries, shown in this order with this name. Keys: hdmi, dvi, dvi-2, dvi-3, dvi-4,
        /// sdi, sdi-2. An input not listed is hidden (Mobile Control and the SIMPL bridge). If not set or empty, all
        /// seven inputs are offered with their default names. An entry may also carry an <c>inputCode</c>.
        /// </summary>
        [JsonProperty("activeInputs")]
        public List<ActiveInputs> ActiveInputs { get; set; }

        /// <summary>
        /// True when the config still has the old friendlyNames, which activeInputs replaced. It is ignored.
        /// </summary>
        [JsonProperty("friendlyNames")]
        private JToken LegacyFriendlyNames
        {
            set { HasLegacyFriendlyNames = value != null && value.Type != JTokenType.Null && value.HasValues; }
        }

        [JsonIgnore]
        public bool HasLegacyFriendlyNames { get; private set; }

        public ColorlightZ6PropertiesConfig()
        {
            ActiveInputs = new List<ActiveInputs>();
        }
    }

    /// <summary>
    /// One offered input: <c>key</c> picks it from the sender's inputs (hdmi, dvi, dvi-2, dvi-3, dvi-4, sdi, sdi-2) and
    /// <c>name</c> is what the panel shows. Same shape as Samsung MDC's activeInputs.
    /// </summary>
    public class ActiveInputs : IKeyName
    {
        [JsonProperty("key")]
        public string Key { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        /// <summary>
        /// Optional protocol input code (decimal, 0-255) the sender uses for this input. Overrides the built-in
        /// default, which follows the Z6 (16 = 0x10 HDMI, 80 = 0x50 DVI, 32 = 0x20 SDI). Other models differ.
        /// </summary>
        [JsonProperty("inputCode")]
        public byte? InputCode { get; set; }

        public ActiveInputs()
        {
            Key = string.Empty;
            Name = string.Empty;
        }
    }

    /// <summary>
    /// The high, medium and low brightness levels, in percent (0-100).
    /// </summary>
    public class BrightnessConfigObject
    {
        [JsonProperty("high")]
        public ushort? High { get; set; }

        [JsonProperty("medium")]
        public ushort? Medium { get; set; }

        [JsonProperty("low")]
        public ushort? Low { get; set; }
    }
}
