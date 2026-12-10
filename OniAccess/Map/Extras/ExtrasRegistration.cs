using OniAccess.Map.Cursor;
using OniAccess.Map.Extras.AreaScan;
using OniAccess.Map.Extras.Sweeper;
using OniAccess.Screens;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// The map's extras: duplicant and bot tracking and following, the
	/// numbered bookmarks and home, the ruler, fast travel, the entity picker,
	/// the big cursor's area scans, the colony status keys and the game state
	/// events, the Auto-Sweeper's activity, the germ overlay's disinfect panel.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class ExtrasRegistration {
		/// <summary>The area's keys, each once, in the map's input context.</summary>
		public static void RegisterInput() {
			EntityPicker.RegisterInput();
			Tracking.RegisterInput();
			NumberedBookmarks.RegisterInput();
			Ruler.RegisterInput();
			FastTravelScreen.RegisterInput();
			ColonyStatus.RegisterInput();
			GameStateMonitor.RegisterInput();
			DisinfectPanel.RegisterInput();
		}

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() {
			ExtrasEvents.Register();
			Sweepers.RegisterSettings();
		}

		/// <summary>The area's screens.</summary>
		public static void RegisterScreens() {
			ScreenManager.Register(new EntityPicker());
			ScreenManager.Register(new FastTravelScreen());
			ScreenManager.Register(new DisinfectPanel());
			Sweepers.RegisterScreens();
		}

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() {
			AreaScanners.Register();
			Ruler.Start();
			Sweepers.Start();
		}

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() {
			if (!TileCursor.GameReady) return;
			Following.Tick();
			GameStateMonitor.Tick();
		}

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
			Sweepers.Dispose();
			Following.Reset();
			Tracking.Reset();
			TrackedLines.Reset();
			Ruler.Reset();
			GameStateMonitor.Reset();
			FastTravelStorage.Reset();
			ExtrasEvents.Reset();
		}
	}
}
