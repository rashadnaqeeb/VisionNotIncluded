using OniAccess.UI.Controls;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The game's interface sounds the mod's menus play. A seam: the game's
	/// sound lookup calls into Unity's native code, which the offline tests
	/// cannot reach.
	/// </summary>
	internal static class MenuSound {
		internal static System.Action<string> Play = Press.Sound;
	}
}
