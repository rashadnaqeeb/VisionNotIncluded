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

		public override string ScreenName => Spoken.Text(View.titleText);

		protected override void Build(GraphBuilder b, ConfirmDialogScreen view) {
			b.BeginStop("dialog");
			b.Line(view.popupMessage);
			Button(b, view.confirmButton);
			Button(b, view.cancelButton);
			Button(b, view.configurableButton);
		}

		// The dialog keeps each button as its object; the game shows only the ones its caller asked for.
		private static void Button(GraphBuilder b, GameObject holder) {
			if (holder != null) b.Button(holder.GetComponent<KButton>());
		}
	}

	/// <summary>
	/// The game's dialog with a list of its own buttons (the mods screen's
	/// warnings, the feedback prompts): its message, then each button the
	/// caller added, in the game's order.
	/// </summary>
	public sealed class CustomizableDialogReader: GameScreen<CustomizableDialogScreen> {
		public CustomizableDialogReader(CustomizableDialogScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.titleText);

		protected override void Build(GraphBuilder b, CustomizableDialogScreen view) {
			b.BeginStop("dialog");
			b.Line(view.popupMessage);
			foreach (var button in view.buttons)
				b.Button(button.gameObject.GetComponent<KButton>());
		}
	}

	/// <summary>
	/// The game's information dialog (<c>InfoDialogScreen</c>): a header, then
	/// whatever its caller put in it, in order (sub headers, paragraphs, lines
	/// with a tooltip, and now and then a piece of interface of the caller's
	/// own), then its buttons, left ones first. Whether Escape closes it is the
	/// dialog's own decision.
	/// </summary>
	public sealed class InfoDialogReader: GameScreen<InfoDialogScreen> {
		public InfoDialogReader(InfoDialogScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.header);

		protected override void Build(GraphBuilder b, InfoDialogScreen view) {
			b.BeginStop("dialog");
			var content = view.contentContainer.transform;
			for (int i = 0; i < content.childCount; i++) {
				var child = content.GetChild(i);
				if (!child.gameObject.activeInHierarchy) continue;
				var plain = child.GetComponent<InfoScreenPlainText>();
				var item = child.GetComponent<InfoScreenLineItem>();
				if (plain != null) b.Line(plain.locText);
				else if (item != null) b.Line(item.locText).WithTooltip(() => Spoken.Tooltip(item.toolTip));
				else Custom(b, child);
			}
			Buttons(b, view.leftButtonPanel.transform);
			Buttons(b, view.rightButtonPanel.transform);
		}

		// Interface a caller added with AddUI: the dialog knows nothing of its
		// type. Its fields and buttons are declared as controls, and whatever
		// else it shows as one line of text.
		private static void Custom(GraphBuilder b, Transform root) {
			var fields = root.GetComponentsInChildren<KInputTextField>(includeInactive: false);
			var buttons = root.GetComponentsInChildren<KButton>(includeInactive: false);
			if (fields.Length == 0 && buttons.Length == 0) {
				b.Line(root);
				return;
			}
			foreach (var text in root.GetComponentsInChildren<LocText>(includeInactive: false))
				if (text.GetComponentInParent<KButton>() == null && text.GetComponentInParent<KInputTextField>() == null) b.Line(text);
			foreach (var field in fields) b.TextField(field);
			foreach (var button in buttons) b.Button(button);
		}

		private static void Buttons(GraphBuilder b, Transform panel) {
			for (int i = 0; i < panel.childCount; i++)
				b.Button(panel.GetChild(i).GetComponent<KButton>());
		}
	}
}
