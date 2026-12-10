using OniAccess.Map.Building.Readout;
using OniAccess.Map.Cursor;
using OniAccess.Map.Cursor.Readout;
using OniAccess.Screens;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The build menu, material and facade pickers, placement, utility routing.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class BuildingRegistration {
		/// <summary>The area's keys: Tab on the map, and the placement keys.</summary>
		public static void RegisterInput() => PlacementScreen.RegisterInput();

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() { }

		/// <summary>The action menu and the placement mode.</summary>
		public static void RegisterScreens() {
			ScreenManager.Register(new ActionMenuScreen());
			PlacementScreen.RegisterScreens();
			// The details screen's Properties tab lists what a support building
			// reaches through SupportBuildingRangeSection.Declare. The details
			// thread's registration point for Properties sections does not exist
			// yet; this is the one call to make when it does:
			// TODO(K2): register SupportBuildingRangeSection.Declare with the Properties tab.
		}

		/// <summary>The readout while a building tool is active, and what follows the cursor.</summary>
		public static void Start() {
			var utilityLines = new UtilityLayerSection();
			var priority = new BuildPrioritySection();
			var extent = new ExtentSection();
			var buildings = new ToolProfile(ToolProfileMode.Replace, new ICellSection[] {
				utilityLines, Sections.Building, priority, Sections.Element, Sections.Order, new SupportBuildingSection(), extent,
			});
			var rectangles = new ToolProfile(ToolProfileMode.Replace, new ICellSection[] {
				new RectangleSelectedSection(), utilityLines, Sections.Building, priority, Sections.Element, extent,
			});
			var lines = new ToolProfile(ToolProfileMode.Replace, new ICellSection[] {
				utilityLines, Sections.Building, priority, Sections.Element, new LineStatusSection(),
			});
			ToolProfiles.Register<BuildTool>(_ => Placement.RectangleMode ? rectangles : buildings);
			ToolProfiles.Register<BaseUtilityBuildTool>(lines);
			PendingRectangle.Register(Placement.PendingCorner);
			TileCursor.Moved += Placement.CursorMoved;
		}

		/// <summary>Follow the game's building tools.</summary>
		public static void Tick() => Placement.Tick();

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself; the readout profiles and
		/// the cursor's event are emptied by the map core.</summary>
		public static void Dispose() {
			TileCursor.Moved -= Placement.CursorMoved;
			ActionMenu.Reset();
			Placement.Reset();
			PlacementResults.Reset();
			PlacementScreen.Reset();
		}
	}
}
