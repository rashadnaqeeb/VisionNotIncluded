namespace OniAccess.Screens.Details {
	/// <summary>
	/// Thread S7's side screens: the side screens of the space and cosmetics thread.
	/// A class still listed as pending has no section yet. Its owner replaces the
	/// line with <c>SideScreens.Register(new ...Section())</c> (or, for a secondary
	/// screen, <c>SecondaryScreens.Register</c>) as each one is written, until
	/// no pending line is left.
	/// </summary>
	internal static class SideScreensSpace {
		public static void Register() {
			SideScreens.Register(new SpaceCosmetics.PrinterceptorSection());
		}
	}
}
