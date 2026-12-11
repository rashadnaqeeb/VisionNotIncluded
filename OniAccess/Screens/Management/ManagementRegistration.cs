namespace OniAccess.Screens.Management {
	/// <summary>
	/// Management screens: priorities, consumables, vitals, the daily report, the
	/// colony summary, diagnostics, the resource browser, schedules.
	/// </summary>
	internal static class ManagementRegistration {
		public static void RegisterInput() {
			DupeTables.RegisterInput();
			PrioritiesScreen.RegisterInput();
			DailyReportScreen.RegisterInput();
			DiagnosticsScreen.RegisterInput();
			ResourcesScreen.RegisterInput();
			ColonyMapKeys.RegisterInput();
			SchedulesScreen.RegisterInput();
		}

		public static void RegisterSettings() { }

		public static void RegisterScreens() {
			ScreenManager.RegisterGame<JobsTableScreen>(view => new PrioritiesScreen(view));
			ScreenManager.RegisterGame<VitalsTableScreen>(view => new VitalsScreen(view));
			ScreenManager.RegisterGame<ConsumablesTableScreen>(view => new ConsumablesScreen(view));
			ScreenManager.RegisterGame<global::ReportScreen>(view => new DailyReportScreen(view));
			ScreenManager.RegisterGame<RetiredColonyInfoScreen>(view => new ColonySummaryScreen(view));
			ScreenManager.RegisterGame<AllDiagnosticsScreen>(view => new DiagnosticsScreen(view));
			ScreenManager.RegisterGame<AllResourcesScreen>(view => new ResourcesScreen(view));
			ScreenManager.RegisterGame<ScheduleScreen>(view => new SchedulesScreen(view));
		}

		public static void Start() { }

		public static void Tick() {
			AchievementsEarned.Tick();
		}

		public static void Dispose() { }
	}
}
