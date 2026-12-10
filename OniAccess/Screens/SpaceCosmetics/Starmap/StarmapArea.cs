namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The base game starmap: rockets, destinations, analysis and launch.
	/// Called from <see cref="SpaceCosmeticsRegistration"/>, with the same six entry points.
	/// </summary>
	internal static class StarmapArea {
		public static void RegisterInput() {
			BaseStarmapScreen.RegisterInput();
		}

		public static void RegisterSettings() { }

		public static void RegisterScreens() {
			ScreenManager.RegisterGame<StarmapScreen>(view => new BaseStarmapScreen(view));
		}

		public static void Start() { }

		public static void Tick() {
			LaunchWatch.Tick();
		}

		public static void Dispose() {
			LaunchWatch.Reset();
		}
	}
}
