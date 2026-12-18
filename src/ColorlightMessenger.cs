using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PepperDash.Essentials.AppServer.Messengers;
using System.Collections.Generic;
using System.Linq;

namespace PepperDash.Essentials.Plugins
{
    /// <summary>
    /// Mobile Control messenger for what the core display messengers do not cover on a
    /// <see cref="ColorlightZ6Device"/>, at /device/{key}: brightness and the sender model.
    /// Power (IHasPowerControlWithFeedback) and inputs (IHasInputs) are published by the core messengers,
    /// so they are not repeated here, which would double-register their actions.
    /// Actions: /fullStatus, /setBrightness (percent 0-100). Status is pushed on change.
    /// </summary>
    public class ColorlightMessenger : MessengerBase
    {
        private readonly ColorlightZ6Device _colorlight;

        public ColorlightMessenger(string key, string messagePath, ColorlightZ6Device device)
            : base(key, messagePath, device)
        {
            _colorlight = device;
        }

        protected override void RegisterActions()
        {
            AddAction("/fullStatus", (id, content) => SendStatus(id));

            AddAction("/setBrightness", (id, content) =>
            {
                double percent;
                if (content.Type == JTokenType.Integer || content.Type == JTokenType.Float)
                {
                    percent = content.Value<double>();
                }
                else if (content.Type == JTokenType.String)
                {
                    // "high", "medium" or "low": the levels from the brightness config
                    switch (content.Value<string>().ToLowerInvariant())
                    {
                        case "high": percent = _colorlight.BrightnessHigh; break;
                        case "medium": percent = _colorlight.BrightnessMedium; break;
                        case "low": percent = _colorlight.BrightnessLow; break;
                        default: return;
                    }
                }
                else
                {
                    return;
                }

                var clamped = System.Math.Max(0d, System.Math.Min(100d, percent));
                _colorlight.SetBrightness((ushort)System.Math.Round(clamped / 100d * 65535d));
            });


            _colorlight.BrightnessFeedback.OutputChange += (s, a) => SendStatus();
            _colorlight.ModelFeedback.OutputChange += (s, a) => SendStatus();

            base.RegisterActions();
        }

        private void SendStatus(string id = null)
        {
            PostStatusMessage(new ColorlightStateMessage
            {
                Brightness = _colorlight.BrightnessPercent,
                BrightnessRaw = _colorlight.BrightnessFeedback.IntValue,
                BrightnessLevels = new ColorlightBrightnessLevels
                {
                    High = _colorlight.BrightnessHigh,
                    Medium = _colorlight.BrightnessMedium,
                    Low = _colorlight.BrightnessLow
                },
                Model = _colorlight.Model
            }, id);
        }
    }

    public class ColorlightStateMessage : DeviceStateMessageBase
    {
        /// <summary>0-100 percent.</summary>
        [JsonProperty("brightness")]
        public double Brightness { get; set; }

        /// <summary>0-65535, as on the SIMPL join.</summary>
        [JsonProperty("brightnessRaw")]
        public int BrightnessRaw { get; set; }

        [JsonProperty("brightnessLevels")]
        public ColorlightBrightnessLevels BrightnessLevels { get; set; }

        [JsonProperty("model")]
        public string Model { get; set; }
    }

    /// <summary>The high, medium and low brightness levels in percent.</summary>
    public class ColorlightBrightnessLevels
    {
        [JsonProperty("high")]
        public int High { get; set; }

        [JsonProperty("medium")]
        public int Medium { get; set; }

        [JsonProperty("low")]
        public int Low { get; set; }
    }
}
