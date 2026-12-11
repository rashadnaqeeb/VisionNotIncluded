namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// Four parts, each in its own folder: the Spaced Out cluster map, the base
	/// game starmap, the supply closet and the Hijacked Headquarters'
	/// printerceptor.
	/// </summary>
	internal static class SpaceCosmeticsRegistration {
		public static void RegisterInput() {
			ClusterMapView.RegisterInput();
			BaseStarmapScreen.RegisterInput();
			PrinterceptorChoiceScreen.RegisterInput();
		}

		public static void RegisterSettings() { }

		public static void RegisterScreens() {
			ScreenManager.RegisterGame<ClusterMapScreen>(view => new ClusterMapView(view));
			ScreenManager.RegisterGame<StarmapScreen>(view => new BaseStarmapScreen(view));
			ScreenManager.RegisterGame<LockerMenuScreen>(view => new ClosetHubScreen(view));
			ScreenManager.RegisterGame<LockerNavigator>(view => new ClosetPagesScreen(view));
			ScreenManager.RegisterGame<KleiInventoryScreen>(view => new InventoryUnderPagesScreen(view));
			ScreenManager.RegisterGame<BarterConfirmationScreen>(view => new BarterScreen(view));
			ScreenManager.RegisterGame<KleiItemDropScreen>(view => new ItemDropScreen(view));
			ScreenManager.RegisterGame<PrinterceptorScreen>(view => new PrinterceptorChoiceScreen(view));
		}

		public static void Start() { }

		public static void Tick() {
			ClusterMapView.Tick();
			LaunchWatch.Tick();
			ClosetSpeech.Tick();
			ClosetPagesScreen.Tick();
		}

		public static void Dispose() { }
	}
}
