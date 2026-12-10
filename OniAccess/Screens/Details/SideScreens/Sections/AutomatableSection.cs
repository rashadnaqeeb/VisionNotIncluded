using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>AutomatableSideScreen</c> (Conveyor Loader, Conveyor Receptacle): the
	/// Allow Manual Use check box and the description under it.
	/// </summary>
	internal sealed class AutomatableSection: SideScreenSection<AutomatableSideScreen> {
		protected override void Build(GraphBuilder b, AutomatableSideScreen screen, GameObject target) {
			// The game shows the state with a check mark; the truth is the target's.
			// The tooltip sits on the toggle's parent.
			b.Toggle(screen.allowManualToggle, () => !screen.targetAutomatable.GetAutomationOnly());
			b.Line(screen.DescriptionText);
		}
	}
}
