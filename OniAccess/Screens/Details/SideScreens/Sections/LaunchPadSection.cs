using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using PAD = STRINGS.UI.UISIDESCREENS.LAUNCHPADSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>LaunchPadSideScreen</c> (the Rocket Platform): the description, New
	/// Rocket (opens the module picker), the debug auto-rocket button in instant
	/// build mode, then one line per rocket waiting to land, "name, Land Here" or
	/// "name, Cancel", whose Enter presses that rocket's button; or the game's
	/// line saying no rocket is waiting.
	///
	/// The game destroys and rebuilds the rows on every press and on the pad's
	/// event, and a row shows only the rocket's name. Each line is tied to its
	/// rocket by that name among the rockets the game lists, in the game's order,
	/// so focus stays on the rocket across a rebuild. The button's word is read
	/// from the rocket, as the game decides it, because the row it was written on
	/// may already be gone.
	/// </summary>
	internal sealed class LaunchPadSection: SideScreenSection<LaunchPadSideScreen> {
		protected override void Build(GraphBuilder b, LaunchPadSideScreen screen, GameObject target) {
			b.Line(screen.DescriptionText);
			b.Button(screen.startNewRocketbutton);
			b.Button(screen.devAutoRocketButton);

			var pad = screen.selectedPad;
			var rows = screen.waitingToLandRows;
			var crafts = WaitingToLand(pad);
			var rowNames = new string[rows.Count];
			for (int i = 0; i < rows.Count; i++) rowNames[i] = rows[i].GetComponentInChildren<LocText>().text;
			var craftNames = new string[crafts.Count];
			for (int i = 0; i < crafts.Count; i++) craftNames[i] = crafts[i].Name;
			var match = RocketSections.MatchByName(rowNames, craftNames);
			for (int i = 0; i < rows.Count; i++) {
				var row = rows[i];
				if (!Press.Shown(row.transform)) continue;
				var button = row.GetComponentInChildren<KButton>();
				if (match[i] < 0) {
					// A rocket that has left the game's list since the rows were made.
					string shown = Spoken.Texts(row.transform);
					b.AddItem(ControlId.ForObject(row), Landing(button, () => shown, null));
					continue;
				}
				var craft = crafts[match[i]];
				b.AddItem(ControlId.Referenced(craft, ("launch pad landing", craft)), Landing(button, () => craft.Name,
					() => craft.ModuleInterface.GetClusterDestinationSelector().GetDestinationPad() == pad
						? PAD.CANCEL_LAND_BUTTON : PAD.LAND_BUTTON));
			}
			b.Line(screen.nothingWaitingRow.transform);
		}

		// The rockets the game makes a row for, in its order (RefreshWaitingToLandList).
		private static List<Clustercraft> WaitingToLand(LaunchPad pad) {
			var crafts = new List<Clustercraft>();
			AxialI here = pad.GetMyWorldLocation();
			foreach (var entity in ClusterGrid.Instance.GetEntitiesInRange(here)) {
				var craft = entity as Clustercraft;
				if (craft == null || craft.Status != Clustercraft.CraftStatus.InFlight
					|| (craft.IsFlightInProgress() && craft.Destination != here)) continue;
				crafts.Add(craft);
			}
			return crafts;
		}

		// The game destroys a row's button when a press rebuilds the list, and this
		// line holds it until the next render, so a gone button is an expected state.
		private static NodeVtable Landing(KButton button, System.Func<string> name, System.Func<string> word) {
			var node = GraphNodes.Button(name, () => Press.Click(button), () => button != null && Press.Enabled(button));
			node.Target = button;
			if (word != null) node = node.WithValue(word);
			return node.WithTooltip(() => button == null ? null : Spoken.Tooltip(button));
		}
	}
}
