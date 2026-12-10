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
			SideScreens.Pending<ActiveRangeSideScreen>("S1");
			SideScreens.Pending<AlarmSideScreen>("S1");
			SideScreens.Pending<AutomatableSideScreen>("S1");
			SideScreens.Pending<CapacityControlSideScreen>("S1");
			SideScreens.Pending<CheckboxListGroupSideScreen>("S1");
			SideScreens.Pending<CometDetectorSideScreen>("S1");
			SideScreens.Pending<ConfigureConsumerSideScreen>("S1");
			SideScreens.Pending<CounterSideScreen>("S1");
			SideScreens.Pending<CritterSensorSideScreen>("S1");
			SideScreens.Pending<DoorToggleSideScreen>("S1");
			SideScreens.Pending<DualSliderSideScreen>("S1");
			SideScreens.Pending<FewOptionSideScreen>("S1");
			SideScreens.Pending<HighEnergyParticleDirectionSideScreen>("S1");
			SideScreens.Pending<IntSliderSideScreen>("S1");
			SideScreens.Pending<LimitValveSideScreen>("S1");
			SideScreens.Pending<LogicBitSelectorSideScreen>("S1");
			SideScreens.Pending<LogicBroadcastChannelSideScreen>("S1");
			SideScreens.Pending<MultiSliderSideScreen>("S1");
			SideScreens.Pending<NToggleSideScreen>("S1");
			SideScreens.Pending<PlayerControlledToggleSideScreen>("S1");
			SideScreens.Pending<SingleSliderSideScreen>("S1");
			SideScreens.Pending<TemperatureSwitchSideScreen>("S1");
			SideScreens.Pending<ThresholdSwitchSideScreen>("S1");
			SideScreens.Pending<TimeRangeSideScreen>("S1");
			SideScreens.Pending<TimerSideScreen>("S1");
			SideScreens.Pending<TurboModeSideScreen>("S1");
			SideScreens.Pending<ValveSideScreen>("S1");
		}
	}
}
