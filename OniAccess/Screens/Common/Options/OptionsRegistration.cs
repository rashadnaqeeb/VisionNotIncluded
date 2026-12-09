namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// The game's options menu and the six screens it opens, one typed screen
	/// each. The key bindings screen and the confirm dialogs these screens open
	/// are registered by their own readers.
	/// </summary>
	internal static class OptionsRegistration {
		public static void RegisterScreens() {
			ScreenManager.RegisterGame<OptionsMenuScreen>(view => new OptionsMenuReader(view));
			ScreenManager.RegisterGame<AudioOptionsScreen>(view => new AudioOptionsReader(view));
			ScreenManager.RegisterGame<GraphicsOptionsScreen>(view => new GraphicsOptionsReader(view));
			ScreenManager.RegisterGame<GameOptionsScreen>(view => new GameOptionsReader(view));
			ScreenManager.RegisterGame<MetricsOptionsScreen>(view => new MetricsOptionsReader(view));
			ScreenManager.RegisterGame<FeedbackScreen>(view => new FeedbackReader(view));
			ScreenManager.RegisterGame<CreditsScreen>(view => new CreditsReader(view));
		}
	}
}
