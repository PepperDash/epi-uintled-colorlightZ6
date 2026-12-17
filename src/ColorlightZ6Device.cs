using Crestron.SimplSharp;
using Crestron.SimplSharpPro.DeviceSupport;
using PepperDash.Core;
using PepperDash.Core.Logging;
using PepperDash.Essentials.Core;
using PepperDash.Essentials.AppServer.Messengers;
using PepperDash.Essentials.Core.Bridges;
using PepperDash.Essentials.Core.DeviceTypeInterfaces;
using System;
using System.Linq;
using System.Collections.Generic;

namespace PepperDash.Essentials.Plugins
{
	public class ColorlightZ6Device : EssentialsBridgeableDevice, ICommunicationMonitor, IDisposable
	{
		private CTimer _heartbeatTimer;
		// per manufacturer documentation, heartbeat must be sent every 1-second
		private const long HeartbeatTime = 1000;
		private static readonly byte[] HeartbeatFrame = { 0x99, 0x99, 0x04, 0x00 };
		// matches the Essentials default AutoReconnectIntervalMs
		private const int ReconnectThrottleMs = 5000;
		private DateTime _lastConnectAttempt = DateTime.MinValue;
		// Default input codes for inputs 1-7 (HDMI, DVI, DVI-2, DVI-3, DVI-4, SDI, SDI-2), per the Z6.
		// Override per input with friendlyNames[].inputCode for other models.
		private static readonly byte[] DefaultInputCodes = { 0x10, 0x50, 0x02, 0x03, 0x04, 0x20, 0x21 };
		private const long DefaultPollTimeMs = 30000;
		private const long DefaultWarningTimeMs = 120000;
		private const long DefaultErrorTimeMs = 300000;
		private readonly ColorlightFrameBuffer _frameBuffer = new ColorlightFrameBuffer();
		private readonly ColorlightStatusMonitor _statusMonitor;
		private readonly ushort _id;
		public IntFeedback InputNumberFeedback;
		public IntFeedback BrightnessFeedback;
		public StringFeedback ModelFeedback;
		/// <summary>True while blackout is off (Show On). Public so other code does not need the bridge.</summary>
		public BoolFeedback PowerIsOnFeedback;
		/// <summary>True while blackout is on (Show Off).</summary>
		public BoolFeedback PowerIsOffFeedback;
		private static readonly string[] DefaultInputNames = { "HDMI", "DVI", "DVI-2", "DVI-3", "DVI-4", "SDI", "SDI-2" };
		private ushort _brightness;
		private string _model = string.Empty;
		private byte? _modelCode;
		private readonly ushort? _powerOnBrightness;
		private int _inputNumber;
		private bool _powerIsOn;
		private bool _powerIsOff;
		private BasicTriList _trilist;
		private ColorlightZ6BridgeJoinMap _joinMap;
        private readonly object _inputFeedbackLock = new object();
		private readonly ColorlightZ6PropertiesConfig _config;

		public IBasicCommunication Communications { get; private set; }
		public StatusMonitorBase CommunicationMonitor { get; private set; }


		public ColorlightZ6Device(string key, string name, IBasicCommunication comm, ColorlightZ6PropertiesConfig config)
			: base(key, name)
		{
			_config = config;

			Communications = comm;

			var socket = Communications as ISocketStatus;
			if (socket != null)
			{
				socket.ConnectionChange += SocketOnConnectionChange;
			}

			Communications.BytesReceived += CommunicationsOnBytesReceived;

			_id = config.Id;

			// Online status comes from replies to a status poll; timing can be overridden in config
			var monitorConfig = config.CommunicationMonitorProperties;
			var pollTime = monitorConfig != null && monitorConfig.PollInterval > 0 ? monitorConfig.PollInterval : DefaultPollTimeMs;
			var warningTime = monitorConfig != null && monitorConfig.TimeToWarning > 0 ? monitorConfig.TimeToWarning : DefaultWarningTimeMs;
			var errorTime = monitorConfig != null && monitorConfig.TimeToError > 0 ? monitorConfig.TimeToError : DefaultErrorTimeMs;

			// The monitor throws on these, which would stop the device loading; use the defaults instead
			if (pollTime >= warningTime || warningTime > errorTime || warningTime < 5000 || errorTime < 5000)
			{
				this.LogWarning("communicationMonitorProperties invalid ({Poll}/{Warning}/{Error} ms), using defaults {DefaultPoll}/{DefaultWarning}/{DefaultError}",
					pollTime, warningTime, errorTime, DefaultPollTimeMs, DefaultWarningTimeMs, DefaultErrorTimeMs);
				pollTime = DefaultPollTimeMs;
				warningTime = DefaultWarningTimeMs;
				errorTime = DefaultErrorTimeMs;
			}

			_statusMonitor = new ColorlightStatusMonitor(this, pollTime, warningTime, errorTime, StatusSenderId, PollStatus);
			CommunicationMonitor = _statusMonitor;
			CommunicationMonitor.StatusChange += CommunicationMonitor_StatusChage;

			InputNumberFeedback = new IntFeedback(Key + "-InputNumberFeedback", () => InputNumber);
			BrightnessFeedback = new IntFeedback(Key + "-BrightnessFeedback", () => _brightness);
			ModelFeedback = new StringFeedback(Key + "-ModelFeedback", () => _model);
			PowerIsOnFeedback = new BoolFeedback(Key + "-PowerIsOnFeedback", () => _powerIsOn);
			PowerIsOffFeedback = new BoolFeedback(Key + "-PowerIsOffFeedback", () => _powerIsOff);

			this.LogInformation("Creating Colorlight Z6 controller with id: {Id}", _id);

			if (config.PowerOnBrightness.HasValue)
			{
				var percent = Math.Clamp(config.PowerOnBrightness.Value, 0d, 100d);
				if (percent != config.PowerOnBrightness.Value)
					this.LogWarning("powerOnBrightness {Value} is out of range (0-100), clamped to {Clamped}", config.PowerOnBrightness.Value, percent);

				_powerOnBrightness = (ushort)Math.Round(percent / 100d * 65535);
			}
		}

		protected override void Initialize()
		{
			this.LogInformation("Initialize: Colorlight Z6 with id: {Id}", _id);

			// Count this attempt toward the reconnect throttle so early sends don't connect again while it's pending
			_lastConnectAttempt = DateTime.UtcNow;
			Communications.Connect();
			CommunicationMonitor.Start();

			// Per the protocol, the 1 s heartbeat is only needed (and only supported) over TCP
			if (_config.Control != null && _config.Control.Method == eControlMethod.Tcpip)
			{
				StartHeartbeatTimer();
			}

			base.Initialize();
		}	

		/// <summary>
		/// Starts the 1-second heartbeat timer if it is not already running.
		/// Used for all communication types, not just socket-based transports.
		/// </summary>
		private void StartHeartbeatTimer()
		{
			if (_heartbeatTimer != null)
				return;

			_heartbeatTimer = new CTimer(o => SendHeartbeat(), null, 0, HeartbeatTime);
		}

		/// <summary>
		/// Safely stops and disposes the heartbeat timer if it is running.
		/// </summary>
		private void StopHeartbeatTimer()
		{
			if (_heartbeatTimer == null)
				return;

			_heartbeatTimer.Stop();
			_heartbeatTimer.Dispose();
			_heartbeatTimer = null;
		}

		private void CommunicationsOnBytesReceived(object sender, GenericCommMethodReceiveBytesArgs genericCommMethodReceiveBytesArgs)
		{
			var bytes = genericCommMethodReceiveBytesArgs.Bytes;

			if (!IsHeartbeat(bytes))
			{
				this.LogVerbose("CommunicationsOnBytesReceived: {Bytes}", BitConverter.ToString(bytes));
			}

			foreach (var frame in _frameBuffer.Append(bytes))
			{
				if (frame.Type == ColorlightFrameType.StatusReply)
				{
					_statusMonitor.StatusReplyReceived();
					ApplyStatusReply(frame.Bytes);
				}
				else
				{
					_statusMonitor.DataReceived();
				}
			}
		}

		/// <summary>
		/// Updates feedback from a Response Frame for Detecting Sender Parameters (0xF1 ... 0x16 0x01).
		/// Offsets per the Class A protocol: 12 model, 15 flags DWORD 0 (bit0 = 1 when blackout is off),
		/// 23 brightness as a little-endian float 0-1.0, 192 input code of layer 0.
		/// </summary>
		private void ApplyStatusReply(byte[] frame)
		{
			if (frame.Length < 27)
				return;

			_modelCode = frame[12];

			var model = ColorlightModels.GetName(frame[12]);
			if (model != _model)
			{
				_model = model;
				ModelFeedback.FireUpdate();
			}

			var blackoutOff = (frame[15] & 0x01) == 0x01;
			if (_powerIsOn != blackoutOff || _powerIsOff == blackoutOff)
			{
				_powerIsOn = blackoutOff;
				_powerIsOff = !blackoutOff;
				UpdatePowerFeedback();
			}

			var level = BitConverter.ToSingle(frame, 23);
			if (!float.IsNaN(level))
			{
				var brightness = (ushort)Math.Round(Math.Clamp(level, 0f, 1f) * 65535);
				if (brightness != _brightness)
				{
					_brightness = brightness;
					BrightnessFeedback.FireUpdate();
				}
			}

			if (frame.Length > 192)
			{
				InputNumber = GetInputNumber(frame[192]);
			}
		}

		/// <summary>
		/// Sender the status poll is addressed to. A broadcast (65535) query would get colliding
		/// replies from every sender, so broadcast configs poll the first sender.
		/// </summary>
		private ushort StatusSenderId
		{
			get { return _id == 0xFFFF ? (ushort)0 : _id; }
		}

		/// <summary>
		/// Detecting Sender Parameters (0x01 ... 0x16); the reply drives online status.
		/// </summary>
		private void PollStatus()
		{
			var frame = BuildFrameFor(StatusSenderId, 0x01, 0x16);
			frame[14] = 0x01;
			SendBytes(frame);
		}

		private static bool IsHeartbeat(byte[] bytes)
		{
			return bytes != null && bytes.SequenceEqual(HeartbeatFrame);
		}

		private void SocketOnConnectionChange(object sender, GenericSocketStatusChageEventArgs genericSocketStatusChageEventArgs)
		{
			if (genericSocketStatusChageEventArgs.Client.IsConnected)
			{
				// Polls sent before the socket connected were lost; refresh feedback now rather
				// than waiting a full poll interval
				PollStatus();
				return;
			}

			// On socket disconnect, drop any partial frame and clear feedback. Heartbeat now runs
			// continuously and is only stopped during device disposal.
			_frameBuffer.Clear();
			ResetFakeFeedback();
		}

		private void CommunicationMonitor_StatusChage(object sender, MonitorStatusChangeEventArgs args)
		{
			// Keep the existing online feedback behavior.
			CommunicationMonitor.IsOnlineFeedback.FireUpdate();
		}

		public int InputNumber
        {
            get { return _inputNumber; }
            private set
            {
                if (_inputNumber == value) return;

                _inputNumber = value;
                InputNumberFeedback.FireUpdate();
				UpdateBooleanFeedback(value);
            }
        }

		private ColorlightInputFriendlyName GetFriendlyConfigForButton(int inputNumber)
		{
			if (_config == null || _config.FriendlyNames == null)
				return null;

			return _config.FriendlyNames.FirstOrDefault(f => f.InputNumber == inputNumber);
		}

		/// <summary>
		/// The seven selectable inputs with their friendlyNames name and hideInput flag applied.
		/// A hidden input keeps its default name here; the flag says not to show it.
		/// </summary>
		public IEnumerable<ColorlightInputInfo> GetInputs()
		{
			for (var i = 0; i < DefaultInputNames.Length; i++)
			{
				var number = i + 1;
				var friendly = GetFriendlyConfigForButton(number);
				var name = friendly != null && !string.IsNullOrEmpty(friendly.Name) ? friendly.Name : DefaultInputNames[i];
				yield return new ColorlightInputInfo { Number = number, Name = name, Hidden = IsInputHidden(number) };
			}
		}

		/// <summary>Brightness as 0-100 percent.</summary>
		public double BrightnessPercent
		{
			get { return Math.Round(_brightness / 65535d * 100d, 1); }
		}

		public bool PowerIsOn { get { return _powerIsOn; } }

		public string Model { get { return _model; } }

		protected override void CreateMobileControlMessengers()
		{
			var mobileControl = DeviceManager.AllDevices.OfType<IMobileControl>().FirstOrDefault();

			if (mobileControl == null)
			{
				this.LogInformation("Mobile Control not found; skipping messenger registration");
				return;
			}

			mobileControl.AddDeviceMessenger(new ColorlightMessenger(Key + "-colorlight", "/device/" + Key, this));

			base.CreateMobileControlMessengers();
		}

		private bool IsInputHidden(int inputNumber)
		{
			var friendly = GetFriendlyConfigForButton(inputNumber);
			return friendly != null && friendly.HideInput;
		}

		private string GetInputFriendlyName(int inputNumber, string defaultName)
		{
			var friendly = GetFriendlyConfigForButton(inputNumber);
			if (friendly == null || string.IsNullOrEmpty(friendly.Name) || friendly.HideInput)
				return friendly != null && friendly.HideInput ? string.Empty : defaultName;

			return friendly.Name;
		}

		private void ExecuteButtonAction(ushort buttonIndex)
		{
			// buttonIndex is 1-7 corresponding to joins 11-17
			var friendly = GetFriendlyConfigForButton(buttonIndex);
			var anyAction = false;

			// If we have a config entry, evaluate optional actions
			if (friendly != null)
			{
				// Optional input selection override
				if (friendly.InputSelect.HasValue)
				{
					var routeInput = friendly.InputSelect.Value;
					if (routeInput >= 1 && routeInput <= 7)
					{
						SelectInput((ushort)routeInput);
						anyAction = true;
					}
					else
					{
						this.LogWarning("ExecuteButtonAction: inputSelect {RouteInput} out of range (1-7) for button {ButtonIndex}", routeInput, buttonIndex);
					}
				}

				// Optional brightness
				if (friendly.Brightness.HasValue)
				{
					SetBrightness(friendly.Brightness.Value);
					anyAction = true;
				}

				// Optional preset recall
				if (friendly.Preset.HasValue)
				{
					if (friendly.Preset.Value > 0)
					{
						RecallPreset(friendly.Preset.Value);
						anyAction = true;
					}
					else
					{
						this.LogWarning("ExecuteButtonAction: preset value {Preset} is out of range (>0) for button {ButtonIndex}", friendly.Preset.Value, buttonIndex);
					}
				}
			}

			// Backward-compatible default: if no config or no explicit actions, treat as input select for this index
			if (!anyAction)
			{
				SelectInput(buttonIndex);
			}
		}

				/// <summary>
			/// Updates digital input-select feedback for SIMPL bridge.
			/// Ensures only the currently selected visible input join is high.
			/// Hidden inputs never drive feedback high.
			/// </summary>
			/// <param name="data">Currently routed source (1-7), or 0 for none.</param>
			private void UpdateBooleanFeedback(int data)
			{
				if (_trilist == null || _joinMap == null)
				{
					return;
				}

				lock (_inputFeedbackLock)
				{
					// We support up to 7 inputs on digital joins 11-17
					const int maxInputs = 7;

					for (var i = 0; i < maxInputs; i++)
					{
						var inputNumber = i + 1;
						var isVisible = !IsInputHidden(inputNumber);
						var isActive = isVisible && (data - 1) == i && data >= 1 && data <= maxInputs;

						var join = (uint)(_joinMap.InputSelectOffset.JoinNumber + i);
						_trilist.BooleanInput[join].BoolValue = isActive;
					}
				}
			}
		
		public override void LinkToApi(BasicTriList trilist, uint joinStart, string joinMapKey, EiscApiAdvanced bridge)
		{
			var joinMap = new ColorlightZ6BridgeJoinMap(joinStart);
			_trilist = trilist;
			_joinMap = joinMap;

			if (bridge != null)
			{
				bridge.AddJoinMap(Key, joinMap);
			}

			var customJoins = JoinMapHelper.TryGetJoinMapAdvancedForDevice(joinMapKey);

			if (customJoins != null)
			{
				joinMap.SetCustomJoinData(customJoins);
			}

			this.LogInformation("Linking to bridge {TrilistId:X} at joinStart {JoinStart}", trilist.ID, joinStart);

			trilist.SetString(joinMap.DeviceName.JoinNumber, Name);

			if (CommunicationMonitor != null)
			{
				CommunicationMonitor.IsOnlineFeedback.LinkInputSig(trilist.BooleanInput[joinMap.IsOnline.JoinNumber]);
			}

			trilist.SetSigTrueAction(joinMap.PowerOn.JoinNumber, PowerOn);
			trilist.SetSigTrueAction(joinMap.PowerOff.JoinNumber, PowerOff);
			trilist.SetUShortSigAction(joinMap.Preset.JoinNumber, preset => RecallPreset(preset));
			trilist.SetUShortSigAction(joinMap.Brightness.JoinNumber, SetBrightness);
			BrightnessFeedback.LinkInputSig(trilist.UShortInput[joinMap.Brightness.JoinNumber]);
			ModelFeedback.LinkInputSig(trilist.StringInput[joinMap.Model.JoinNumber]);

			// digital input-select buttons (11-17) mapped to logical buttons 1-7,
			// honoring any hideInput settings and executing configured actions
			const int maxInputs = 7;
			for (var i = 0; i < maxInputs; i++)
			{
				var buttonIndex = (ushort)(i + 1);
				var joinNumber = (uint)(joinMap.InputSelectOffset.JoinNumber + i);

				if (IsInputHidden(buttonIndex))
					continue;

				var localButtonIndex = buttonIndex; // avoid modified-closure issue
				trilist.SetSigTrueAction(joinNumber, () => ExecuteButtonAction(localButtonIndex));
			}

			// populate input names on InputNamesOffset serial joins,
			// applying friendlyNames and hideInput configuration
			var defaultInputNames = DefaultInputNames;
			for (var i = 0; i < defaultInputNames.Length; i++)
			{
				var inputNumber = i + 1;
				var defaultName = defaultInputNames[i];
				var friendlyName = GetInputFriendlyName(inputNumber, defaultName);

				trilist.SetString((uint)(_joinMap.InputNamesOffset.JoinNumber + i), friendlyName);
			}

			// input (analog select)
			trilist.SetUShortSigAction(joinMap.InputSelect.JoinNumber, SelectInput);

			// input (analog feedback)
			if (InputNumberFeedback != null)
				InputNumberFeedback.LinkInputSig(trilist.UShortInput[joinMap.InputSelect.JoinNumber]);

			trilist.OnlineStatusChange += (o, a) =>
			{
				if (!a.DeviceOnLine) return;

				trilist.SetString(joinMap.DeviceName.JoinNumber, Name);

                if (InputNumberFeedback != null)
                    InputNumberFeedback.FireUpdate();

				BrightnessFeedback.FireUpdate();
				ModelFeedback.FireUpdate();

				UpdateBooleanFeedback(InputNumber);

				UpdatePowerFeedback();

			};
		}

		private void UpdatePowerFeedback()
		{
			PowerIsOnFeedback.FireUpdate();
			PowerIsOffFeedback.FireUpdate();

			if (_trilist == null || _joinMap == null) return;

			// Enforce invariant via the shared command/feedback joins:
			//  - PowerOn/PowerIsOn mapped to join 2
			//  - PowerOff/PowerIsOff mapped to join 1
			_trilist.BooleanInput[_joinMap.PowerOn.JoinNumber].BoolValue = _powerIsOn;
			_trilist.BooleanInput[_joinMap.PowerOff.JoinNumber].BoolValue = _powerIsOff;
		}

		private void ResetFakeFeedback()
		{
			// When device goes offline, clear fake power and input state
			_powerIsOn = false;
			_powerIsOff = false;
			InputNumber = 0;
			UpdateBooleanFeedback(0);
			UpdatePowerFeedback();
		}

		/// <summary>
		/// Selects input 1-7 (anything else clears the feedback to 0). Public so a Mobile Control messenger
		/// or a room plugin can call it. See the README for what each model supports.
		/// </summary>
		public void SelectInput(ushort input)
		{
			// Map Crestron analog (1-7) to the sender's input code (see GetInputCode)
			if (input < 1 || input > 7)
			{
				InputNumber = 0;
				return;
			}

			InputNumber = input;

			var inputCode = GetInputCode(input);

			// Setting Input Video Source (0x33): layer 0 (main), then the input code.
			// The switch only takes effect after a Batch Operation (0x6f) frame.
			SendBytes(BuildFrame(0x33, 0x00, inputCode));
			SendBytes(BuildFrame(0x6F));
		}

		/// <summary>
		/// Protocol input code for input 1-7: friendlyNames[].inputCode if set, otherwise the Z6 default.
		/// </summary>
		private byte GetInputCode(int input)
		{
			var friendly = GetFriendlyConfigForButton(input);
			if (friendly != null && friendly.InputCode.HasValue)
				return friendly.InputCode.Value;

			return DefaultInputCodes[input - 1];
		}

		/// <summary>
		/// Input number 1-7 whose code matches, or 0 if none does.
		/// </summary>
		private int GetInputNumber(byte inputCode)
		{
			for (var input = 1; input <= DefaultInputCodes.Length; input++)
			{
				if (GetInputCode(input) == inputCode)
					return input;
			}

			return 0;
		}

		/// <summary>
		/// Builds a Class A protocol frame: command byte, total frame length (little-endian),
		/// sender id (little-endian), 0xFF, zero padding to 16 bytes, then the payload.
		/// </summary>
		private byte[] BuildFrame(byte command, params byte[] payload)
		{
			return BuildFrameFor(_id, command, payload);
		}

		private static byte[] BuildFrameFor(ushort senderId, byte command, params byte[] payload)
		{
			var length = 16 + payload.Length;
			var frame = new byte[length];

			frame[0] = command;
			frame[2] = (byte)(length & 0xFF);
			frame[3] = (byte)(length >> 8);
			frame[6] = (byte)(senderId & 0xFF);
			frame[7] = (byte)(senderId >> 8);
			frame[8] = 0xFF;
			Array.Copy(payload, 0, frame, 16, payload.Length);

			return frame;
		}

		public void SendBytes(byte[] command)
		{
			if (command == null)
			{
				this.LogVerbose("SendBytes: command bytes are null");
				return;
			}

			if (!Communications.IsConnected)
			{
				TryReconnect();
			}

			if (!IsHeartbeat(command))
			{
				this.LogVerbose("SendBytes: {Command}", BitConverter.ToString(command));
			}

			Communications.SendBytes(command);
		}

		/// <summary>
		/// Attempts a reconnect at most once per ReconnectThrottleMs, and only when the
		/// client is not already reconnecting on its own (autoReconnect in config).
		/// </summary>
		private void TryReconnect()
		{
			var autoReconnect = Communications as IAutoReconnect;
			if (autoReconnect != null && autoReconnect.AutoReconnect)
				return;

			if ((DateTime.UtcNow - _lastConnectAttempt).TotalMilliseconds < ReconnectThrottleMs)
				return;

			_lastConnectAttempt = DateTime.UtcNow;
			this.LogVerbose("SendBytes: communications not connected, attempting connection...");
			Communications.Connect();
		}

		private void SendHeartbeat()
		{
			SendBytes(HeartbeatFrame);
		}

		public void SetBrightness(ushort brightness)
		{
			// The protocol takes any float from 0 to 1.0, so send the full SIMPL resolution
			var brightnessPercent = brightness / 65535.0f;

			_brightness = brightness;
			BrightnessFeedback.FireUpdate();

			this.LogVerbose("SetBrightness: Level {Level} Percent {Percent}", brightness, brightnessPercent * 100);

			var brightnessBytes = BitConverter.GetBytes(brightnessPercent);

			SendBytes(BuildFrame(0x21, brightnessBytes));
		}

		/// <summary>
		/// Recalls preset 1-16. Takes an int (like the other processor plugins) so a room plugin can find it
		/// with <c>GetMethod("RecallPreset", new[] { typeof(int) })</c>. 0 is ignored silently.
		/// </summary>
		public void RecallPreset(int preset)
		{
			// 0 means "no preset" (SIMPL analogs start at and are often cleared to 0); ignore it silently
			if (preset == 0)
				return;

			// The protocol supports presets 1-16
			if (preset < 0 || preset > 16)
			{
				this.LogWarning("RecallPreset: preset {Preset} is out of range (1-16), ignored", preset);
				return;
			}

			// Model is unknown until the first status reply; send anyway rather than block presets.
			// For models the protocol table lists without presets the support is unconfirmed (the API document's
			// section 2.1.2 shows no restriction), so send unless properties.allowPresets is false.
			if (_modelCode.HasValue && !ColorlightModels.SupportsPresets(_modelCode.Value))
			{
				if (_config != null && _config.AllowPresets == false)
				{
					this.LogWarning("RecallPreset: {Model} is listed without presets and allowPresets is false, ignored", _model);
					return;
				}

				if (_config == null || !_config.AllowPresets.HasValue)
					this.LogWarning("RecallPreset: {Model} is listed without presets in the protocol table, sending anyway (unconfirmed). Set allowPresets true to silence or false to block", _model);
			}

			// per manufacturer documentation, preset value is 0-based, but SIMPL uses 1-based
			SendBytes(BuildFrame(0x74, (byte)(preset - 1)));
		}

		/// <summary>
		/// PowerOn command triggers `Show On` within manufacturers API
		/// </summary>
		public void PowerOn()
		{
			_powerIsOn = true;
			_powerIsOff = false;
			UpdatePowerFeedback();

			// Blackout (0x11): 0x01 disables blackout (show on)
			SendBytes(BuildFrame(0x11, 0x01));

			if (_powerOnBrightness.HasValue)
				SetBrightness(_powerOnBrightness.Value);
		}

		/// <summary>
		/// PowerOff command triggers `Show Off` within manufacturers API
		/// </summary>
		public void PowerOff()
		{
			_powerIsOn = false;
			_powerIsOff = true;
			UpdatePowerFeedback();

			// Blackout (0x11): 0x00 enables blackout (show off)
			SendBytes(BuildFrame(0x11, 0x00));
		}

		/// <summary>
		/// Ensures heartbeat timer is stopped and disposed when the device
		/// itself is disposed (if the host calls this method).
		/// Once started, the heartbeat runs continuously for the lifetime
		/// of the device.
		/// </summary>
		public void Dispose()
		{
			StopHeartbeatTimer();
			_statusMonitor.Stop();
		}
	}
}

