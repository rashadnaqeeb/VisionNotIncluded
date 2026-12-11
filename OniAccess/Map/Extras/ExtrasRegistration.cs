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
	/// </summary>
	internal sealed class ExtrasRegistration: Area {
		public override string Name => "map extras";

		/// <summary>The area's keys, each once, in the map's input context.</summary>
		public override void RegisterInput() {
			EntityPicker.RegisterInput();
			Tracking.RegisterInput();
			NumberedBookmarks.RegisterInput();
			Ruler.RegisterInput();
			FastTravelScreen.RegisterInput();
			ColonyStatus.RegisterInput();
			GameStateMonitor.RegisterInput();
			DisinfectPanel.RegisterInput();
		}

		public override void RegisterSettings() => Sweepers.RegisterSettings();

		public override void RegisterScreens() {
			ScreenManager.Register(new EntityPicker());
			ScreenManager.Register(new FastTravelScreen());
			ScreenManager.Register(new DisinfectPanel());
			Sweepers.RegisterScreens();
		}

		public override void Start() {
			AreaScanners.Register();
			Ruler.Start();
			Sweepers.Start();
		}

		public override void Tick() {
			if (!TileCursor.GameReady) return;
			Following.Tick();
			GameStateMonitor.Tick();
		}

		public override void Dispose() {
			Sweepers.Dispose();
			Following.Reset();
			Tracking.Reset();
			TrackedLines.Reset();
			Ruler.Reset();
			GameStateMonitor.Reset();
			FastTravelStorage.Reset();
		}
	}
}
