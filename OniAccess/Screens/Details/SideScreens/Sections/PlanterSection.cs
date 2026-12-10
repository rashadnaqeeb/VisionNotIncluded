using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using EXTENT = STRINGS.ONIACCESS.BUILD_MENU;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>PlanterSideScreen</c> (Planter Box, Farm Tile, Hydroponic Farm): the
	/// receptacle's lines, with the mutation options under the seeds and, before
	/// the request button, how far the chosen plant will grow and whether that
	/// room is clear.
	///
	/// The mutation options are made anew on every refresh, so each line's
	/// identity is its subspecies. The game shows an option's state in its
	/// picture; here the choice is read from the screen's own record for the
	/// plot, and whether it can be planted from the colony's seeds.
	/// </summary>
	internal sealed class PlanterSection: SideScreenSection<PlanterSideScreen> {
		protected override void Build(GraphBuilder b, PlanterSideScreen screen, GameObject target) {
			var plot = target.GetComponent<PlantablePlot>();
			ReceptacleLines.Subtitle(b, screen);
			ReceptacleLines.Categories(b, screen);
			Mutations(b, screen, plot);
			b.Line("planter extent", () => Extent(screen, plot));
			ReceptacleLines.RequestButton(b, screen);
			ReceptacleLines.Description(b, screen,
				screen.RequirementsDescriptorPanel, screen.HarvestDescriptorPanel, screen.EffectsDescriptorPanel);
		}

		private static void Mutations(GraphBuilder b, PlanterSideScreen screen, PlantablePlot plot) {
			foreach (var option in screen.subspeciesToggles) {
				var go = option.Key;
				var subspecies = option.Value;
				if (!go.activeInHierarchy) continue;
				var toggle = go.GetComponent<MultiToggle>();
				var label = go.GetComponentInChildren<LocText>();
				System.Func<bool> selected = () =>
					screen.entityPreviousSubSelectionMap.TryGetValue(plot, out var chosen) && chosen == subspecies;
				b.AddItem(ControlId.Referenced(go, ("mutation", subspecies)), new NodeVtable {
					ControlType = ControlTypes.RadioButton,
					Announcements = new List<NodeAnnouncement> {
						GraphNodes.LabelPart(() => Spoken.Text(label)),
						GraphNodes.SelectedPart(selected),
						GraphNodes.DisabledPart(() => Plantable(screen, plot, subspecies)),
						GraphNodes.TooltipPart(() => Spoken.Tooltip(toggle)),
					},
					SearchText = () => Spoken.Text(label),
					StateText = () => selected() ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null,
					OnActivate = () => Press.Click(toggle),
					Target = toggle,
				});
			}
		}

		// The game's test for an option it draws as available: the subspecies is
		// identified and the colony has seeds of it. On a plot that is planted or
		// has a seed ordered the game shows only the chosen option, as available.
		private static bool Plantable(PlanterSideScreen screen, PlantablePlot plot, Tag subspecies) {
			// Gone with the screen's receptacle: the line reads as gone until the next render.
			if (plot == null || screen.targetReceptacle == null) return true;
			if (screen.CheckReceptacleOccupied() || plot.GetActiveRequest != null) return true;
			if (!PlantSubSpeciesCatalog.Instance.IsSubSpeciesIdentified(subspecies)) return false;
			var world = plot.GetMyWorld();
			return world.worldInventory.GetCountWithAdditionalTag(screen.selectedDepositObjectTag, subspecies, world.IsModuleInterior) > 0;
		}

		// "extends 3 up, 1 right, clear": only while the plot is empty, nothing
		// is ordered and a seed is chosen. The room needed is the seed's preview,
		// which is what the game checks; blocked is the game's own test, read now.
		private static string Extent(PlanterSideScreen screen, PlantablePlot plot) {
			if (plot == null || plot.Occupant != null || plot.GetActiveRequest != null || !screen.selectedDepositObjectTag.IsValid) return null;
			var seed = Assets.GetPrefab(screen.selectedDepositObjectTag).GetComponent<PlantableSeed>();
			var preview = Assets.GetPrefab(seed.PreviewID);
			var area = preview.GetComponent<OccupyArea>();
			string words = ExtentWords(area.OccupiedCellsOffsets, plot.Direction == SingleEntityReceptacle.ReceptacleDirection.Bottom);
			if (words == null) return null;
			return string.Format(plot.ValidPlant ? STRINGS.ONIACCESS.RECEPTACLE.EXTENT_CLEAR : STRINGS.ONIACCESS.RECEPTACLE.EXTENT_BLOCKED, words);
		}

		/// <summary>
		/// How far a plant grows from its plot, from its preview's unrotated
		/// offsets: "3 up, 1 left, 1 right", or null for a plant of one cell. The
		/// preview stands one cell out from the plot, so the growth is one more
		/// than its highest offset. A ceiling plot turns it over: up becomes down
		/// and left and right swap. A plot on a wall is read as a floor plot.
		/// </summary>
		internal static string ExtentWords(IList<CellOffset> offsets, bool ceiling) {
			if (offsets == null || offsets.Count <= 1) return null;
			int up = 0, left = 0, right = 0;
			foreach (var o in offsets) {
				if (o.y > up) up = o.y;
				if (o.x > right) right = o.x;
				if (-o.x > left) left = -o.x;
			}
			int growth = up + 1;
			var parts = new List<string> {
				string.Format(ceiling ? EXTENT.EXTENT_DOWN : EXTENT.EXTENT_UP, growth),
			};
			int shownLeft = ceiling ? right : left;
			int shownRight = ceiling ? left : right;
			if (shownLeft > 0) parts.Add(string.Format(EXTENT.EXTENT_LEFT, shownLeft));
			if (shownRight > 0) parts.Add(string.Format(EXTENT.EXTENT_RIGHT, shownRight));
			return string.Join(", ", parts);
		}
	}
}
