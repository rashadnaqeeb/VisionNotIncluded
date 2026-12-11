using OniAccess.Map.Building.Readout;
using OniAccess.Map.Cursor;
using OniAccess.Map.Cursor.Readout;
using OniAccess.Screens;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The build menu, material and facade pickers, placement, utility routing.
	/// </summary>
	internal sealed class BuildingRegistration: Area {
		public override string Name => "building";

		/// <summary>The area's keys: Tab on the map, and the placement keys.</summary>
		public override void RegisterInput() => PlacementScreen.RegisterInput();

		/// <summary>The action menu and the placement mode.</summary>
		public override void RegisterScreens() {
			ScreenManager.Register(new ActionMenuScreen());
			PlacementScreen.RegisterScreens();
			// The details screen's Properties tab: what a support building reaches.
			Screens.Details.PropertiesSections.Register(SupportBuildingRangeSection.Declare);
		}

		/// <summary>The readout while a building tool is active, and what follows the cursor.</summary>
		public override void Start() {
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
		public override void Tick() => Placement.Tick();

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself; the readout profiles and
		/// the cursor's event are emptied by the map core.</summary>
		public override void Dispose() {
			TileCursor.Moved -= Placement.CursorMoved;
			ActionMenu.Reset();
			Placement.Reset();
			PlacementResults.End();
			PlacementScreen.Reset();
			SupportBuildingRange.Reset();
		}
	}
}
