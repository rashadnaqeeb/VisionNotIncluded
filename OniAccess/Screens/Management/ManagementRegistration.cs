namespace OniAccess.Screens.Management {
	/// <summary>
	/// Management screens: priorities, consumables, vitals, reports, colony summary, diagnostics, the resource browser, schedules.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class ManagementRegistration {
		/// <summary>The area's keys: <c>InputManager.Register(...)</c>, and its own input categories.</summary>
		public static void RegisterInput() {
			DupeTables.RegisterInput();
			PrioritiesScreen.RegisterInput();
			DailyReportScreen.RegisterInput();
			DiagnosticsScreen.RegisterInput();
			ResourcesScreen.RegisterInput();
			ColonyMapKeys.RegisterInput();
			SchedulesScreen.RegisterInput();
		}

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() { }

		/// <summary>The area's screens: <c>ScreenManager.RegisterGame</c> and <c>ScreenManager.Register</c>.</summary>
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

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() { }

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() {
			AchievementsEarned.Tick();
		}

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
			AchievementsEarned.Reset();
		}
	}
}
