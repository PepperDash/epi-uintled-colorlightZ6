using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PepperDash.Essentials.AppServer.Messengers;
using System.Collections.Generic;
using System.Linq;

namespace PepperDash.Essentials.Plugins
{
    /// <summary>
    /// Mobile Control messenger for a <see cref="ColorlightZ6Device"/>, at /device/{key}.
    /// Actions: /fullStatus, /powerOn, /powerOff, /setBrightness (percent 0-100), /selectInput (1-7).
    /// Status: power, brightness (percent and raw), inputs (number, name, hidden), current input, model.
    /// Pushes a status on any change.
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
            AddAction("/powerOn", (id, content) => _colorlight.PowerOn());
            AddAction("/powerOff", (id, content) => _colorlight.PowerOff());

            AddAction("/setBrightness", (id, content) =>
            {
                var percent = content.Type == JTokenType.Integer || content.Type == JTokenType.Float ? content.Value<double>() : double.NaN;
                if (double.IsNaN(percent))
                    return;

                var clamped = System.Math.Max(0d, System.Math.Min(100d, percent));
                _colorlight.SetBrightness((ushort)System.Math.Round(clamped / 100d * 65535d));
            });

            AddAction("/selectInput", (id, content) =>
            {
                if (content.Type != JTokenType.Integer)
                    return;

                var input = content.Value<int>();
                if (input >= 1 && input <= 7)
                    _colorlight.SelectInput((ushort)input);
            });

            _colorlight.PowerIsOnFeedback.OutputChange += (s, a) => SendStatus();
            _colorlight.PowerIsOffFeedback.OutputChange += (s, a) => SendStatus();
            _colorlight.BrightnessFeedback.OutputChange += (s, a) => SendStatus();
            _colorlight.InputNumberFeedback.OutputChange += (s, a) => SendStatus();
            _colorlight.ModelFeedback.OutputChange += (s, a) => SendStatus();

            base.RegisterActions();
        }

        private void SendStatus(string id = null)
        {
            PostStatusMessage(new ColorlightStateMessage
            {
                PowerIsOn = _colorlight.PowerIsOn,
                Brightness = _colorlight.BrightnessPercent,
                BrightnessRaw = _colorlight.BrightnessFeedback.IntValue,
                CurrentInput = _colorlight.InputNumber,
                Inputs = _colorlight.GetInputs().ToList(),
                Model = _colorlight.Model
            }, id);
        }
    }

    public class ColorlightInputInfo
    {
        [JsonProperty("number")]
        public int Number { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("hidden")]
        public bool Hidden { get; set; }
    }

    public class ColorlightStateMessage : DeviceStateMessageBase
    {
        [JsonProperty("powerIsOn")]
        public bool PowerIsOn { get; set; }

        /// <summary>0-100 percent.</summary>
        [JsonProperty("brightness")]
        public double Brightness { get; set; }

        /// <summary>0-65535, as on the SIMPL join.</summary>
        [JsonProperty("brightnessRaw")]
        public int BrightnessRaw { get; set; }

        /// <summary>1-7, or 0 when unknown.</summary>
        [JsonProperty("currentInput")]
        public int CurrentInput { get; set; }

        [JsonProperty("inputs")]
        public List<ColorlightInputInfo> Inputs { get; set; }

        [JsonProperty("model")]
        public string Model { get; set; }
    }
}
