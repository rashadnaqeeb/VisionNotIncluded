using System.Collections.Generic;
using System.Linq;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>GeoTunerSideScreen</c> (the Geotuner): the game's "nothing" row, then
	/// one line per geyser the tuner can target, "name, selected" for the
	/// tuner's chosen geyser, then "N tuners" while other geotuners on the
	/// world target it too. Enter clicks the row. The row's tooltip carries the
	/// game's reason a geyser cannot be picked (not studied, five tuners
	/// already) and, for a studied one, what tuning it does.
	///
	/// The game reuses its rows by position and writes them only when it
	/// refreshes: the nothing row, the studied geysers, then the unstudied ones
	/// the player can see. A row shows only its geyser's name, so each row is
	/// matched to the geyser of its name, and a line takes its identity from it.
	/// </summary>
	internal sealed class GeoTunerSection: SideScreenSection<GeoTunerSideScreen> {
		protected override void Build(GraphBuilder b, GeoTunerSideScreen screen, GameObject target) {
			var tuner = screen.targetGeotuner;
			var rows = screen.rowContainer;
			var geysers = RowGeysers(tuner.GetMyWorldId());
			var rowNames = new List<string>();
			for (int i = 0; i < rows.childCount; i++)
				rowNames.Add(rows.GetChild(i).GetComponent<HierarchyReferences>().GetReference<LocText>("label").text);
			var match = RocketSections.MatchByName(rowNames, geysers.Select(RowName).ToList());
			for (int i = 0; i < rows.childCount; i++) {
				var row = rows.GetChild(i);
				var toggle = row.GetComponent<MultiToggle>();
				// A row whose geyser is gone keeps its name until the game refreshes it.
				if (!Press.Shown(toggle) || match[i] < 0) continue;
				var geyser = geysers[match[i]];
				var references = row.GetComponent<HierarchyReferences>();
				var label = references.GetReference<LocText>("label");
				// The row's own tooltip is its first; the nothing row's is switched off.
				var tooltip = row.GetComponentsInChildren<ToolTip>().First();
				var node = ControlNodes.Choice(toggle, () => tuner.GetFutureGeyser() == geyser, () => Spoken.Text(label))
					.WithValue(() => TunerCount(tuner, geyser))
					.WithTooltip(() => tooltip.enabled ? Spoken.Tooltip(tooltip) : null);
				// The game ignores a click on a geyser not yet analyzed, without a sound.
				System.Func<bool> studied = () => geyser == null || geyser.GetComponent<Studyable>().Studied;
				node.Announcements = new List<NodeAnnouncement>(node.Announcements) { GraphNodes.DisabledPart(studied) };
				node.StateText = () => !studied() ? GraphNodes.Unavailable()
					: tuner.GetFutureGeyser() == geyser ? (string)STRINGS.ONIACCESS.STATES.SELECTED : null;
				var id = geyser != null ? ControlId.ForObject(geyser) : ControlId.Structural("geotuner nothing");
				b.AddItem(id, node);
			}
		}

		// The geysers behind the game's rows, in the game's order (RefreshOptions):
		// null for the nothing row, the studied geysers, then the unstudied ones
		// that are visible and uncovered.
		private static List<Geyser> RowGeysers(int worldId) {
			var all = Components.Geysers.GetItems(worldId);
			var order = new List<Geyser> { null };
			order.AddRange(all.Where(g => g.GetComponent<Studyable>().Studied));
			order.AddRange(all.Where(g => !g.GetComponent<Studyable>().Studied
				&& Grid.Visible[Grid.PosToCell(g)] > 0 && g.GetComponent<Uncoverable>().IsUncovered));
			return order;
		}

		// The name the game writes on a geyser's row.
		private static string RowName(Geyser geyser) => geyser == null
			? (string)STRINGS.UI.UISIDESCREENS.GEOTUNERSIDESCREEN.NOTHING
			: STRINGS.UI.StripLinkFormatting(geyser.GetProperName());

		// "N tuners" where the game shows the count (a geyser some tuner on the
		// world has chosen), counted live: the game writes it only when this
		// tuner's rows refresh.
		private static string TunerCount(GeoTuner.Instance tuner, Geyser geyser) {
			if (geyser == null) return null;
			int count = Components.GeoTuners.GetItems(tuner.GetMyWorldId()).Count(t => t.GetFutureGeyser() == geyser);
			return count > 0 ? Counted.Of(count, STRINGS.ONIACCESS.GEOTUNER.TUNER_COUNT_ONE, STRINGS.ONIACCESS.GEOTUNER.TUNER_COUNT) : null;
		}
	}
}
