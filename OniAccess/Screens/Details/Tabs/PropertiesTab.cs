using System;
using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.Details {
	using Pathing = global::STRINGS.ONIACCESS.DETAILS.PATHING_DESC;

	/// <summary>
	/// The Properties tab: the eight panels of the game's
	/// <c>AdditionalDetailsPanel</c>, in the order the game stacks them, each a
	/// section of text rows; then the sections other areas register
	/// (<see cref="PropertiesSections"/>).
	///
	/// The details section also carries what the game shows only as a picture or
	/// not at all: how the thing moves, a duplicant's work reach, a critter's
	/// looks, the sky a telescope needs, and the rectangle a building covers.
	/// </summary>
	internal sealed class PropertiesTab: MainTab {
		protected override string GameId => "DETAILS";

		public override string Name => global::STRINGS.UI.DETAILTABS.DETAILS.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) {
			var panel = Panel<AdditionalDetailsPanel>(view);
			Details(w, panel.detailsPanel, target);
			PanelLines.Labels(w, panel.immuneSystemPanel);
			PanelLines.Labels(w, panel.diseaseSourcePanel);
			PanelLines.Labels(w, panel.currentGermsPanel);
			PanelLines.Labels(w, panel.overviewPanel);
			PanelLines.Labels(w, panel.generatorsPanel);
			PanelLines.Labels(w, panel.consumersPanel);
			PanelLines.Labels(w, panel.batteriesPanel);
			PropertiesSections.Build(w, target);
		}

		// ---- the details section ----

		// The mod's lines first (pathing, then reach or looks, then the sky), the
		// game's rows, and the range last. The section is there for the mod's
		// lines alone when the game shows no rows.
		private static void Details(TabWriter w, CollapsibleDetailContentPanel panel, GameObject target) {
			bool rows = PanelLines.Shown(panel) && HasElement(target);
			w.Section(DetailsIds.For(panel, "section"), () => PanelLines.Shown(panel)
				? PanelLines.Header(panel)
				: (string)global::STRINGS.UI.DETAILTABS.DETAILS.GROUPNAME_DETAILS);

			var navigator = target.GetComponent<Navigator>();
			if (navigator != null) w.Text(Id("pathing"), () => PathingLine(navigator));

			if (target.GetComponent<MinionIdentity>() != null)
				w.Text(Id("reach"), () => STRINGS.ONIACCESS.DETAILS.REACH);

			if (target.GetComponent<CreatureBrain>() != null && AppearanceDescriptions.ForCritter(target) != null)
				w.Text(Id("description"), () => string.Format(STRINGS.ONIACCESS.INFO.CRITTER_DESCRIPTION,
					AppearanceDescriptions.ForCritter(target)));

			if (SkyVisibility.TryGetSkyVisibilityInfo(target, out var sky))
				w.Text(Id("sky"), () => SkyVisibility.Describe(target, sky));

			if (rows) PanelLines.LabelRows(w, panel);

			var range = target.GetComponent<RangeVisualizer>();
			if (range != null) w.Text(Id("range"), () => RangeLine(range));
		}

		private static ControlId Id(string line) => ControlId.Structural("properties:" + line);

		// The game writes the details rows only for a thing with an element
		// (AdditionalDetailsPanel.RefreshDetailsPanel returns before its first
		// row otherwise) and then leaves the panel as it was: the rows on screen
		// are the last thing's, and are not read.
		private static bool HasElement(GameObject target) {
			if (target.GetComponent<PrimaryElement>() != null || target.GetComponent<CellSelectionObject>() != null)
				return true;
			var backwall = target.GetComponent<BackwallSelectionObject>();
			return backwall != null && backwall.element != null;
		}

		// ---- pathing ----

		// How each of the game's navigation grids moves, by the grid's name.
		private static readonly Dictionary<string, Func<string>> NavGrids = new Dictionary<string, Func<string>> {
			{ GameNavGrids.MINION, () => Pathing.DUPLICANT },
			{ GameNavGrids.WALKER_1X1, () => Pathing.WALKER_1X1 },
			{ GameNavGrids.WALKER_BABY, () => Pathing.WALKER_BABY },
			{ GameNavGrids.WALKER_NOJUMP_1X1, () => Pathing.WALKER_1X1_NOJUMP },
			{ GameNavGrids.WALKER_1X2, () => Pathing.WALKER_1X2 },
			{ GameNavGrids.WALKER_2X2, () => Pathing.WALKER_2X2 },
			{ GameNavGrids.DRECKO, () => Pathing.SURFACE_CLIMBER },
			{ GameNavGrids.DRECKO_BABY, () => Pathing.SURFACE_CLIMBER_BABY },
			{ GameNavGrids.SQUIRREL, () => Pathing.TREE_CLIMBER },
			{ GameNavGrids.SLICKSTER, () => Pathing.FLOATER },
			{ GameNavGrids.FLYER_1X1, () => Pathing.FLYER_1X1 },
			{ GameNavGrids.FLYER_1X2, () => Pathing.FLYER_1X2 },
			{ GameNavGrids.FLYER_2X2, () => Pathing.FLYER_2X2 },
			{ GameNavGrids.SWIMMER, () => Pathing.SWIMMER_1X1 },
			{ GameNavGrids.SWIMMER1X2, () => Pathing.SWIMMER_1X2 },
			{ GameNavGrids.SWIMMER2X2, () => Pathing.SWIMMER_2X2 },
			{ GameNavGrids.DIGGER, () => Pathing.DIGGER },
			{ GameNavGrids.ROBOT, () => Pathing.ROBOT },
			{ GameNavGrids.ROBOT_FLYER_1X1, () => Pathing.ROBOT_FLYER },
		};

		private static readonly HashSet<string> _unknownGrids = new HashSet<string>();

		private static string PathingLine(Navigator navigator) {
			string grid = navigator.NavGridName;
			if (!NavGrids.TryGetValue(grid, out var describe)) {
				// A grid from a Workshop mod or a newer game: its name is all there
				// is to say, and the player hears the internal name.
				if (_unknownGrids.Add(grid)) Log.Error("No pathing description for the navigation grid " + grid);
				return string.Format(STRINGS.ONIACCESS.DETAILS.PATHING,
					string.Format(STRINGS.ONIACCESS.DETAILS.PATHING_UNKNOWN, grid));
			}
			string text = describe();
			var resume = navigator.GetComponent<MinionResume>();
			if (resume != null && resume.HasPerk(Db.Get().SkillPerks.CanSwim))
				text += " " + (string)Pathing.DUPLICANT_SWIM;
			return string.Format(STRINGS.ONIACCESS.DETAILS.PATHING, text);
		}

		// ---- range ----

		// The rectangle the game draws for the building, turned with it as
		// RangeVisualizerEffect turns it: its bottom-left and top-right cells.
		private static string RangeLine(RangeVisualizer range) {
			Grid.PosToXY(range.transform.GetPosition(), out int x, out int y);
			var origin = range.OriginOffset;
			var min = range.RangeMin;
			var max = range.RangeMax;
			if (range.TryGetComponent<Rotatable>(out var rotatable)) {
				origin = rotatable.GetRotatedOffset(origin);
				var a = rotatable.GetRotatedOffset(min);
				var b = rotatable.GetRotatedOffset(max);
				min = new Vector2I(Math.Min(a.x, b.x), Math.Min(a.y, b.y));
				max = new Vector2I(Math.Max(a.x, b.x), Math.Max(a.y, b.y));
			}
			return string.Format(STRINGS.ONIACCESS.DETAILS.RANGE,
				GridCoordinates.Format(x + origin.x + min.x, y + origin.y + min.y),
				GridCoordinates.Format(x + origin.x + max.x, y + origin.y + max.y));
		}
	}
}
