namespace OniAccess.Screens.Details {
	/// <summary>
	/// Thread S1's side screens: plain sliders, checkboxes, thresholds and logic settings.
	/// A class still listed as pending has no section yet. Its owner replaces the
	/// line with <c>SideScreens.Register(new ...Section())</c> (or, for a secondary
	/// screen, <c>SecondaryScreens.Register</c>) as each one is written, until
	/// no pending line is left.
	/// </summary>
	internal static class SideScreensOne {
		public static void Register() {
			SideScreens.Register(new ActiveRangeSection());
			SideScreens.Register(new AlarmSection());
			SideScreens.Register(new AutomatableSection());
			SideScreens.Register(new CapacityControlSection());
			SideScreens.Register(new CheckboxListGroupSection());
			SideScreens.Register(new CometDetectorSection());
			SideScreens.Register(new ConfigureConsumerSection());
			SideScreens.Register(new CounterSection());
			SideScreens.Register(new CritterSensorSection());
			SideScreens.Register(new DoorToggleSection());
			SideScreens.Register(new DualSliderSection());
			SideScreens.Register(new FewOptionSection());
			SideScreens.Register(new HighEnergyParticleDirectionSection());
			SideScreens.Register(new IntSliderSection());
			SideScreens.Register(new LimitValveSection());
			SideScreens.Register(new LogicBitSelectorSection());
			SideScreens.Register(new LogicBroadcastChannelSection());
			SideScreens.Register(new MultiSliderSection());
			SideScreens.Register(new NToggleSection());
			SideScreens.Register(new PlayerControlledToggleSection());
			SideScreens.Register(new SingleSliderSection());
			SideScreens.Register(new TemperatureSwitchSection());
			SideScreens.Register(new ThresholdSwitchSection());
			SideScreens.Register(new TimeRangeSection());
			SideScreens.Register(new TimerSection());
			SideScreens.Register(new TurboModeSection());
			SideScreens.Register(new ValveSection());
		}
	}
}
