namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The Spaced Out cluster map: its hex cursor, readouts, selection, destination mode, pathfinder and scanner.
	/// Called from <see cref="SpaceCosmeticsRegistration"/>, with the same six entry points.
	/// </summary>
	internal static class ClusterMapArea {
		public static void RegisterInput() => ClusterMapView.RegisterInput();

		public static void RegisterSettings() { }

		public static void RegisterScreens() =>
			ScreenManager.RegisterGame<ClusterMapScreen>(view => new ClusterMapView(view));

		public static void Start() { }

		public static void Tick() => ClusterMapView.Tick();

		public static void Dispose() => ClusterMapView.Reset();
	}
}
