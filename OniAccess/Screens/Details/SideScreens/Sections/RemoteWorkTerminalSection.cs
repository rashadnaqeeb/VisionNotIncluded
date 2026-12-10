using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>RemoteWorkTerminalSidescreen</c> (the Remote Controller): the game's
	/// "nothing selected" row, then one line per Remote Worker Dock on the
	/// terminal's world, "name, selected" for the dock the terminal is set to.
	/// Enter clicks the row.
	///
	/// The game reuses its rows by position and writes them only when it
	/// refreshes: the nothing row, then the world's docks. A row shows only its
	/// dock's name, so each row is matched to the dock of its name, and a line
	/// takes its identity from it.
	/// </summary>
	internal sealed class RemoteWorkTerminalSection: SideScreenSection<RemoteWorkTerminalSidescreen> {
		protected override void Build(GraphBuilder b, RemoteWorkTerminalSidescreen screen, GameObject target) {
			var terminal = screen.targetTerminal;
			var rows = screen.rowContainer;
			// The nothing row, then the world's docks, as the game lists them.
			var docks = new List<RemoteWorkerDock> { null };
			docks.AddRange(Components.RemoteWorkerDocks.GetItems(terminal.GetMyWorldId()));
			var rowNames = new List<string>();
			for (int i = 0; i < rows.childCount; i++)
				rowNames.Add(rows.GetChild(i).GetComponent<HierarchyReferences>().GetReference<LocText>("label").text);
			var match = RocketSections.MatchByName(rowNames, docks.ConvertAll(RowName));
			for (int i = 0; i < rows.childCount; i++) {
				var row = rows.GetChild(i);
				var toggle = row.GetComponent<MultiToggle>();
				// A row whose dock is gone keeps its name until the game refreshes it.
				if (!Press.Shown(toggle) || match[i] < 0) continue;
				var dock = docks[match[i]];
				var label = row.GetComponent<HierarchyReferences>().GetReference<LocText>("label");
				var node = ControlNodes.Choice(toggle, () => terminal.FutureDock == dock, () => Spoken.Text(label));
				var id = dock != null ? ControlId.ForObject(dock) : ControlId.Structural("remote terminal nothing");
				b.AddItem(id, node);
			}
		}

		// The name the game writes on a dock's row.
		private static string RowName(RemoteWorkerDock dock) => dock == null
			? (string)STRINGS.UI.UISIDESCREENS.REMOTE_WORK_TERMINAL_SIDE_SCREEN.NOTHING_SELECTED
			: STRINGS.UI.StripLinkFormatting(dock.GetProperName());
	}
}
