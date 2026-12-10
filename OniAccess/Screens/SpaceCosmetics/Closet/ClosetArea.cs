namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The supply closet: its hub, the inventory and barter, the wardrobe, the outfit designer, the duplicant browser, the overjoyed response designer, item drops.
	/// Called from <see cref="SpaceCosmeticsRegistration"/>, with the same six entry points.
	/// Its patches (the item drop reveal, the barter result) are declared with
	/// attributes and applied and removed by the module.
	/// </summary>
	internal static class ClosetArea {
		public static void RegisterInput() { }

		public static void RegisterSettings() { }

		public static void RegisterScreens() {
			ScreenManager.RegisterGame<LockerMenuScreen>(view => new ClosetHubScreen(view));
			ScreenManager.RegisterGame<LockerNavigator>(view => new ClosetPagesScreen(view));
			ScreenManager.RegisterGame<KleiInventoryScreen>(view => new InventoryUnderPagesScreen(view));
			ScreenManager.RegisterGame<BarterConfirmationScreen>(view => new BarterScreen(view));
			ScreenManager.RegisterGame<KleiItemDropScreen>(view => new ItemDropScreen(view));
		}

		public static void Start() { }

		public static void Tick() {
			ClosetSpeech.Tick();
			ClosetPagesScreen.Tick();
		}

		public static void Dispose() {
			ClosetSpeech.Clear();
			ItemDropReveal.Reset();
		}
	}
}
