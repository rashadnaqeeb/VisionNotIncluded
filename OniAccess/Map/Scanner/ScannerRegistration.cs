using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Map.Scanner.Custom;
using OniAccess.Screens;
using UnityEngine;

namespace OniAccess.Map.Scanner {
	/// <summary>
	/// The scanner: sources, taxonomy, custom categories, search.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class ScannerRegistration {
		/// <summary>The scanner's keys, in the map's input context. None of the Page
		/// keys, Home or End is bound by the game. Home moves the cursor to the
		/// entry and End says how far it is, as ATS's scanner has them.</summary>
		public static void RegisterInput() {
			MapInput.Category.Register("map.scanner_category_next", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_CATEGORY, () => TileScanner.CycleCategory(1))
				.AddBinding(KeyCode.PageDown, ctrl: true);
			MapInput.Category.Register("map.scanner_category_previous", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_CATEGORY, () => TileScanner.CycleCategory(-1))
				.AddBinding(KeyCode.PageUp, ctrl: true);
			MapInput.Category.Register("map.scanner_subcategory_next", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_SUBCATEGORY, () => TileScanner.CycleSubcategory(1))
				.AddBinding(KeyCode.PageDown, shift: true);
			MapInput.Category.Register("map.scanner_subcategory_previous", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_SUBCATEGORY, () => TileScanner.CycleSubcategory(-1))
				.AddBinding(KeyCode.PageUp, shift: true);
			MapInput.Category.Register("map.scanner_item_next", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_ITEM, () => TileScanner.CycleItem(1))
				.AddBinding(KeyCode.PageDown);
			MapInput.Category.Register("map.scanner_item_previous", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_ITEM, () => TileScanner.CycleItem(-1))
				.AddBinding(KeyCode.PageUp);
			MapInput.Category.Register("map.scanner_instance_next", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_INSTANCE, () => TileScanner.CycleInstance(1))
				.AddBinding(KeyCode.PageDown, alt: true);
			MapInput.Category.Register("map.scanner_instance_previous", () => STRINGS.ONIACCESS.SCANNER.HELP.CYCLE_INSTANCE, () => TileScanner.CycleInstance(-1))
				.AddBinding(KeyCode.PageUp, alt: true);
			MapInput.Category.Register("map.scanner_teleport", () => STRINGS.ONIACCESS.SCANNER.HELP.TELEPORT, TileScanner.Teleport)
				.AddBinding(KeyCode.Home);
			MapInput.Category.Register("map.scanner_orient", () => STRINGS.ONIACCESS.SCANNER.HELP.ORIENT_ITEM, TileScanner.Orient)
				.AddBinding(KeyCode.End);
			MapInput.Category.Register("map.scanner_auto_move", () => STRINGS.ONIACCESS.SCANNER.HELP.TOGGLE_AUTO_MOVE, TileScanner.ToggleAutoMove)
				.AddBinding(KeyCode.End, shift: true);
			// Ctrl+F (Command+F on a Mac): takes the game's Find, which opens its
			// search of the map's things; the scanner's search does that job.
			MapInput.Category.Register("map.scanner_search", () => STRINGS.ONIACCESS.SCANNER.HELP.SEARCH, TileScanner.OpenSearch)
				.AddBinding(KeyCode.F, ctrl: true).StandsFor(Action.Find);
		}

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() => ScannerSettings.Register();

		/// <summary>The area's screens.</summary>
		public static void RegisterScreens() => ScreenManager.Register(new CustomCategoryManagerScreen());

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() {
			Util.LoadGate.BeforeSceneLoad += TileScanner.ColonyGone;
			Util.LoadGate.BeforeSceneLoad += Screens.SpaceCosmetics.ClusterScanner.Reset;
		}

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() { }

		/// <summary>
		/// Open the manager of the player's own scanner categories. The settings
		/// menu's "Custom scanner categories" row calls this.
		/// </summary>
		public static void OpenCustomCategories() => CustomCategoryManagerScreen.Open();

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
			Util.LoadGate.BeforeSceneLoad -= TileScanner.ColonyGone;
			Util.LoadGate.BeforeSceneLoad -= Screens.SpaceCosmetics.ClusterScanner.Reset;
			TileScanner.Reset();
			ScannerSources.Reset();
			CustomCategoryManagerScreen.Reset();
			ScannerSettings.Reset();
		}
	}
}
