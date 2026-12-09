using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Common {
	/// <summary>
	/// The game's confirm dialog: its message, then the buttons it shows (confirm,
	/// cancel, and a third the caller may add). One of these exists per open
	/// dialog, so two stacked dialogs are read separately. Escape is the game's
	/// own: the dialog cancels itself on it.
	/// </summary>
	public sealed class ConfirmDialogReader: GameScreen<ConfirmDialogScreen> {
		public ConfirmDialogReader(ConfirmDialogScreen view) : base(view) { }

		public override string ScreenName => ControlNodes.Read(View.titleText);

		protected override void Build(GraphBuilder b, ConfirmDialogScreen view) {
			b.BeginStop("dialog");
			b.AddItem(ControlNodes.Id(view.popupMessage), GraphNodes.Text(() => ControlNodes.Read(view.popupMessage)));
			Button(b, view.confirmButton);
			Button(b, view.cancelButton);
			Button(b, view.configurableButton);
		}

		private static void Button(GraphBuilder b, GameObject holder) {
			if (holder == null || !holder.activeInHierarchy) return;
			var button = holder.GetComponent<KButton>();
			b.AddItem(ControlNodes.Id(button), ControlNodes.Button(button));
		}
	}
}
