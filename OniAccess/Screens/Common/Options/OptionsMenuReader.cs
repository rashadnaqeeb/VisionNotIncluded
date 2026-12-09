using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// The options menu: one button per options screen, from the game's own
	/// button data (the game rebuilds the button objects whenever it refreshes
	/// the list, so a line's identity is the data entry, and its text should the
	/// game make the entries anew), then Back. While one
	/// of its screens is open the game keeps this menu active under it, shrunk
	/// to nothing; the screen on top covers it.
	/// </summary>
	public sealed class OptionsMenuReader: GameScreen<OptionsMenuScreen> {
		public OptionsMenuReader(OptionsMenuScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.title);

		protected override void Build(GraphBuilder b, OptionsMenuScreen view) {
			b.BeginStop("buttons");
			foreach (var info in view.buttons) {
				var entry = info;
				if (entry.uibutton == null) continue; // the game has not made this button yet
				b.AddItem(ControlId.Referenced(entry, "option:" + entry.text), ControlNodes.Button(entry.uibutton, () => entry.text));
			}
			b.Button(view.backButton);
		}
	}
}
