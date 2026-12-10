namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The Hijacked Headquarters printerceptor screen and its side screen.
	/// Called from <see cref="SpaceCosmeticsRegistration"/>, with the same six entry points.
	/// </summary>
	internal static class PrinterceptorArea {
		public static void RegisterInput() => PrinterceptorChoiceScreen.RegisterInput();

		public static void RegisterSettings() { }

		public static void RegisterScreens() {
			ScreenManager.RegisterGame<PrinterceptorScreen>(view => new PrinterceptorChoiceScreen(view));
		}

		public static void Start() { }

		public static void Tick() => PrinterceptorReturn.Tick();

		public static void Dispose() => PrinterceptorReturn.Reset();
	}
}
