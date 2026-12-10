using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using TEAR = STRINGS.UI.UISIDESCREENS.TEMPORALTEARSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>TemporalTearSideScreen</c> (a rocket at the Temporal Tear, Spaced
	/// Out): whether the rocket can enter the tear, then the button that sends
	/// it in.
	///
	/// The game writes the state and enables the button only when the rocket
	/// is selected, so the state is read from the tear and the rocket. The
	/// button keeps the game's own state, which is what a press meets.
	/// </summary>
	internal sealed class TemporalTearSection: SideScreenSection<TemporalTearSideScreen> {
		protected override void Build(GraphBuilder b, TemporalTearSideScreen screen, GameObject target) {
			var refs = screen.GetComponent<HierarchyReferences>();
			var label = refs.GetReference<LocText>("label");
			var button = refs.GetReference<KButton>("button");
			System.Func<string> state = () => State(
				ClusterManager.Instance.GetComponent<ClusterPOIManager>().GetTemporalTear().IsOpen(),
				TemporalTear.HasDuplicantOnBoard(screen.targetCraft));
			// Whether the state is the button's own text depends on the prefab.
			if (label.transform.IsChildOf(button.transform)) {
				b.Button(button, label: state);
				return;
			}
			if (Press.Shown(label)) b.AddItem(ControlNodes.Id(label), GraphNodes.Text(state));
			b.Button(button);
		}

		/// <summary>The game's state for the tear, chosen as
		/// <c>TemporalTearSideScreen.RefreshPanel</c> chooses it.</summary>
		internal static string State(bool tearOpen, bool duplicantAboard) {
			if (!tearOpen) return (string)TEAR.BUTTON_CLOSED;
			return duplicantAboard ? (string)TEAR.BUTTON_OPEN : (string)TEAR.BUTTON_NO_DUPLICANTS;
		}
	}
}
