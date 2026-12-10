using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Common {
	/// <summary>
	/// The game's dialog that asks for a save's name: the name field, then OK
	/// and Cancel. The game puts the field into edit mode as the dialog opens;
	/// the field is put down again, so the player hears the dialog first and
	/// starts typing with Enter on the field, as on every other field. Escape is
	/// the game's own and closes the dialog.
	/// </summary>
	public sealed class FileNameDialogReader: GameScreen<FileNameDialog> {
		public FileNameDialogReader(FileNameDialog view) : base(view) { }

		public override string ScreenName => global::STRINGS.UI.FRONTEND.SAVESCREEN.SAVENAMETITLE;

		public override void OnPush() {
			base.OnPush();
			View.inputField.DeactivateInputField();
			// The game also selected it: left so, a real Enter on OK would reach the field too and open it again.
			Press.Unselect(View.inputField);
		}

		protected override void Build(GraphBuilder b, FileNameDialog view) {
			b.BeginStop("dialog");
			// What the field is for, then its text, as 1.8.2.
			b.TextField(view.inputField, () => global::STRINGS.UI.FRONTEND.SAVESCREEN.SAVENAMETITLE);
			b.Button(view.confirmButton);
			b.Button(view.cancelButton);
		}
	}
}
