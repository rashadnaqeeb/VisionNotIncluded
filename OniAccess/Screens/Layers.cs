namespace OniAccess.Screens {
	/// <summary>
	/// Where a screen sits in the stack: higher is on top, and the highest active
	/// screen has the focus. Screens over one of the game's own screens are
	/// ordered as the game orders them (see <see cref="ScreenManager"/>); these
	/// are for everything else.
	/// </summary>
	public static class Layers {
		/// <summary>The scene itself: the map.</summary>
		public const int Base = 0;
		/// <summary>The game's screens, in the game's own order. A game screen's
		/// layer is this plus its sort key (0 to 100: plain, full screen, the pause
		/// menu, editing, modal).</summary>
		public const int Game = 100;
		/// <summary>The mod's own menus: settings, help, the key list.</summary>
		public const int Mod = 300;
		/// <summary>What the game shows over everything: the error dialog.</summary>
		public const int Overlay = 400;
	}
}
