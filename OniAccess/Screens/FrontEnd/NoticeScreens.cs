using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The game's dialog with a title, a message, a list of rows (a picture and
	/// a text each) and its buttons: the warnings shown when an old save is
	/// upgraded, one dialog per change, stacked (<c>SaveUpgradeWarning</c>).
	/// Each open dialog is its own screen. Escape is the game's: it closes the
	/// dialog.
	/// </summary>
	public sealed class SpriteListDialogReader: GameScreen<SpriteListDialogScreen> {
		public SpriteListDialogReader(SpriteListDialogScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.titleText);

		protected override void Build(GraphBuilder b, SpriteListDialogScreen view) {
			b.BeginStop("dialog");
			b.Line(view.popupMessage);
			// The rows the game made from its prefab, which stays hidden among them.
			var list = view.listPanel.transform;
			for (int i = 0; i < list.childCount; i++) {
				var row = list.GetChild(i);
				if (row.gameObject == view.listPrefab || !row.gameObject.activeSelf) continue;
				b.Line(row);
			}
			var buttons = view.buttonPanel.transform;
			for (int i = 0; i < buttons.childCount; i++) {
				var button = buttons.GetChild(i);
				if (button.gameObject == view.buttonPrefab) continue;
				b.Button(button.GetComponent<KButton>());
			}
		}
	}

	/// <summary>
	/// The notice the game shows at the main menu when it runs from Steam's
	/// previous-update branch: its text, then its buttons (go on, the forum
	/// page about the branch, quit).
	/// </summary>
	public sealed class OldVersionMessageReader: GameScreen<OldVersionMessageScreen> {
		public OldVersionMessageReader(OldVersionMessageScreen view) : base(view) { }

		protected override void Build(GraphBuilder b, OldVersionMessageScreen view) {
			b.BeginStop("notice");
			b.Line(view.bodyText);
			b.Button(view.confirmButton);
			b.Button(view.forumButton);
			b.Button(view.quitButton);
		}
	}

	/// <summary>
	/// The game's loading overlay, a modal screen with nothing to read, shown
	/// for the frame or two before a save loads. Covered by a screen that says
	/// and shows nothing, so the screen manager does not report it as a modal
	/// screen the mod cannot read.
	/// </summary>
	public sealed class LoadingOverlayScreen: GameScreen<LoadingOverlay> {
		public LoadingOverlayScreen(LoadingOverlay view) : base(view) { }

		protected override void Build(GraphBuilder b, LoadingOverlay view) { }
	}
}
