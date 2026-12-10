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
	/// The game reuses its rows by position: the nothing row, then the world's
	/// docks in the game's own list order. A line takes its identity from the
	/// dock at the same place.
	/// </summary>
	internal sealed class RemoteWorkTerminalSection: SideScreenSection<RemoteWorkTerminalSidescreen> {
		protected override void Build(GraphBuilder b, RemoteWorkTerminalSidescreen screen, GameObject target) {
			var terminal = screen.targetTerminal;
			var rows = screen.rowContainer;
			var docks = Components.RemoteWorkerDocks.GetItems(terminal.GetMyWorldId());
			for (int i = 0; i <= docks.Count && i < rows.childCount; i++) {
				var row = rows.GetChild(i);
				var toggle = row.GetComponent<MultiToggle>();
				if (!Press.Shown(toggle)) continue;
				RemoteWorkerDock dock = i == 0 ? null : docks[i - 1];
				var label = row.GetComponent<HierarchyReferences>().GetReference<LocText>("label");
				var node = ControlNodes.Choice(toggle, () => terminal.FutureDock == dock, () => Spoken.Text(label));
				var id = dock != null ? ControlId.ForObject(dock) : ControlId.Structural("remote terminal nothing");
				b.AddItem(id, node);
			}
		}
	}
}
