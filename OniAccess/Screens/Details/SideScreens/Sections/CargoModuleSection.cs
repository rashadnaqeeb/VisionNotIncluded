using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using CARGO = STRINGS.UI.UISIDESCREENS.CARGOMODULESIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>CargoModuleSideScreen</c> (a rocket with a Research Module, Artifact
	/// Transport Module or Critter Cargo Bay, Spaced Out): per module its name,
	/// whether it is gathering, and how full it is, in the game's words.
	///
	/// The game writes the two bars only while the cluster map's selection is
	/// this rocket, so the texts are read from the module.
	/// </summary>
	internal sealed class CargoModuleSection: SideScreenSection<CargoModuleSideScreen> {
		// The prefab's title key has no string; the game's title for the screen.
		protected override string Title(CargoModuleSideScreen screen) => STRINGS.UI.UISIDESCREENS.CARGOMODULESIDESCREEN.TITLE;

		protected override void Build(GraphBuilder b, CargoModuleSideScreen screen, GameObject target) {
			foreach (var kv in screen.modulePanels) {
				var collector = kv.Key;
				var panel = kv.Value;
				if (!panel.activeInHierarchy) continue;
				var refs = panel.GetComponent<HierarchyReferences>();
				// A module taken off while its line has focus reads as gone until the
				// next render drops the line.
				bool Gone() => (collector as UnityEngine.Object) == null;
				var name = GraphNodes.Text(() => Gone() ? null : collector.GetProperName());
				name.Target = refs.GetReference<LocText>("label");
				b.AddItem(ControlId.Referenced(panel, (collector, "name")), name);
				var gathering = GraphNodes.Text(() => Gone() ? null : GatheringState(collector.CheckIsCollecting(), collector.GetCapacity() - collector.GetMassStored()));
				gathering.Target = refs.GetReference<GenericUIProgressBar>("gatheringProgressBar");
				b.AddItem(ControlId.Referenced(panel, (collector, "gathering")), gathering);
				var capacity = GraphNodes.Text(() => Gone() ? null : collector.GetCapacityBarText());
				capacity.Target = refs.GetReference<GenericUIProgressBar>("capacityProgressBar");
				b.AddItem(ControlId.Referenced(panel, (collector, "capacity")), capacity);
			}
		}

		/// <summary>
		/// The game's word for a collector's state, as
		/// <c>CargoModuleSideScreen.RefreshProgressBars</c> chooses it from whether
		/// it is collecting and the room it has left. The game leaves the bar as
		/// it was for a full module still collecting; that is said as full.
		/// </summary>
		internal static string GatheringState(bool collecting, float roomLeft) {
			if (roomLeft <= 0f) return (string)CARGO.GATHERING_FULL;
			return collecting ? (string)CARGO.GATHERING_IN_PROGRESS : (string)CARGO.GATHERING_STOPPED;
		}
	}
}
