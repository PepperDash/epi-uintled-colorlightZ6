using PepperDash.Essentials.Core;

namespace PepperDash.Essentials.Plugins
{
    public class ColorlightZ6BridgeJoinMap : JoinMapBaseAdvanced
	{
        #region Digital Joins

        // PowerOff sets brightness to 0 (blackout is the video mute)
        [JoinName("PowerOff")]
        public JoinDataComplete PowerOff =
            new JoinDataComplete(
            new JoinData
            {
                JoinNumber = 1,
                JoinSpan = 1
            },
            new JoinMetadata
            {
                Description = "Power Off (brightness 0) / Power Is Off (brightness 0)",
                JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
                JoinType = eJoinType.Digital
            });

        // PowerOn sets brightness to powerOnBrightnessPercent (blackout is the video mute)
        [JoinName("PowerOn")]
        public JoinDataComplete PowerOn =
            new JoinDataComplete(
            new JoinData
            {
                JoinNumber = 2,
                JoinSpan = 1
            },
            new JoinMetadata
            {
                Description = "Power On (powerOnBrightnessPercent) / Power Is On (brightness above 0)",
                JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
                JoinType = eJoinType.Digital
            });

        [JoinName("InputSelectOffset")]
        public JoinDataComplete InputSelectOffset = new JoinDataComplete(
            new JoinData
            {
                JoinNumber = 11,
                JoinSpan = 7
            },
            new JoinMetadata
            {
                Description = "Input Select",
                JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
                JoinType = eJoinType.Digital
            });    

		[JoinName("VideoMuteToggle")]
		public JoinDataComplete VideoMuteToggle = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 30,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Video Mute Toggle (Blackout)",
				JoinCapabilities = eJoinCapabilities.FromSIMPL,
				JoinType = eJoinType.Digital
			});

		[JoinName("VideoMuteOn")]
		public JoinDataComplete VideoMuteOn = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 31,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Video Mute On / Is On (Blackout enabled)",
				JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
				JoinType = eJoinType.Digital
			});

		[JoinName("VideoMuteOff")]
		public JoinDataComplete VideoMuteOff = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 32,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Video Mute Off / Is Off (Blackout disabled)",
				JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
				JoinType = eJoinType.Digital
			});

		[JoinName("BrightnessHigh")]
		public JoinDataComplete BrightnessHigh = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 33,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Set brightness to the high level (brightness.high, default 75%)",
				JoinCapabilities = eJoinCapabilities.FromSIMPL,
				JoinType = eJoinType.Digital
			});

		[JoinName("BrightnessMedium")]
		public JoinDataComplete BrightnessMedium = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 34,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Set brightness to the medium level (brightness.medium, default 50%)",
				JoinCapabilities = eJoinCapabilities.FromSIMPL,
				JoinType = eJoinType.Digital
			});

		[JoinName("BrightnessLow")]
		public JoinDataComplete BrightnessLow = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 35,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Set brightness to the low level (brightness.low, default 20%)",
				JoinCapabilities = eJoinCapabilities.FromSIMPL,
				JoinType = eJoinType.Digital
			});

		[JoinName("IsOnline")]
		public JoinDataComplete IsOnline = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 50,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Is Online",
				JoinCapabilities = eJoinCapabilities.ToSIMPL,
				JoinType = eJoinType.Digital
			});

        //[JoinName("IsTwoWayDisplay")] - This device is NOT a two-way display, so do not uncomment these lines
        //public JoinDataComplete IsTwoWayDisplay = new JoinDataComplete(
        //    new JoinData
        //    {
        //        JoinNumber = 3,
        //        JoinSpan = 1
        //    },
        //    new JoinMetadata
        //    {
        //        Description = "Is Two Way Display",
        //        JoinCapabilities = eJoinCapabilities.ToSIMPL,
        //        JoinType = eJoinType.Digital
        //    });

        // [JoinName("InputSelectOffset")]
        // public JoinDataComplete InputSelectOffset = new JoinDataComplete(
        //     new JoinData
        //     {
        //         JoinNumber = 11,
        //         JoinSpan = 10
        //     },
        //     new JoinMetadata
        //     {
        //         Description = "Input Select",
        //         JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
        //         JoinType = eJoinType.Digital
        //     });

        //[JoinName("ButtonVisibilityOffset")]
        //public JoinDataComplete ButtonVisibilityOffset = new JoinDataComplete(
        //    new JoinData
        //    {
        //        JoinNumber = 41,
        //        JoinSpan = 10
        //    },
        //    new JoinMetadata
        //    {
        //        Description = "Button Visibility Offset",
        //        JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
        //        JoinType = eJoinType.DigitalSerial
        //    });		
		
		#endregion


		#region Analog Joins

        [JoinName("InputSelect")] 
        public JoinDataComplete InputSelect =
            new JoinDataComplete(
                new JoinData
                {
                    JoinNumber = 11,
                    JoinSpan = 1
                },
                new JoinMetadata
                {
                    Description = "Input Select (command and feedback)",
                    JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
                    JoinType = eJoinType.Analog
                });

		[JoinName("Brightness")] 
		public JoinDataComplete Brightness =
            new JoinDataComplete(
				new JoinData
				{
					JoinNumber = 33, 
					JoinSpan = 1
				},
                new JoinMetadata
                {
                    Description = "Brightness level (command and feedback), 0-65535",
                    JoinCapabilities = eJoinCapabilities.ToFromSIMPL,
                    JoinType = eJoinType.Analog
                });

        [JoinName("Preset")] 
        public JoinDataComplete Preset =
            new JoinDataComplete(
				new JoinData
				{
					JoinNumber = 21, 
					JoinSpan = 1
				},
                new JoinMetadata
                {
                    Description = "Preset Recall",
                    JoinCapabilities = eJoinCapabilities.FromSIMPL,
                    JoinType = eJoinType.Analog
                });

		#endregion


		#region Serial joins

		[JoinName("Name")]
		public JoinDataComplete DeviceName = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 1,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Device Name",
				JoinCapabilities = eJoinCapabilities.ToSIMPL,
				JoinType = eJoinType.Serial
			});

		[JoinName("Model")]
		public JoinDataComplete Model = new JoinDataComplete(
			new JoinData
			{
				JoinNumber = 2,
				JoinSpan = 1
			},
			new JoinMetadata
			{
				Description = "Sender model reported by the status poll (e.g. Z6, S6F)",
				JoinCapabilities = eJoinCapabilities.ToSIMPL,
				JoinType = eJoinType.Serial
			});

        [JoinName("InputNamesOffset")]
        public JoinDataComplete InputNamesOffset = new JoinDataComplete(
            new JoinData
            {
                JoinNumber = 11,
                JoinSpan = 10
            },
            new JoinMetadata
            {
                Description = "Input Names Offset",
                JoinCapabilities = eJoinCapabilities.ToSIMPL,
                JoinType = eJoinType.Serial
            });		

		#endregion

		public ColorlightZ6BridgeJoinMap(uint joinStart) 
			: base(joinStart, typeof (ColorlightZ6BridgeJoinMap))
        {
        }

    }
}