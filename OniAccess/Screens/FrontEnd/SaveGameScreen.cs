using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The game's save screen, opened from the pause menu: New save, which opens
	/// the game's file name dialog, then each save of this colony as "title,
	/// date", whose press asks the game's question before writing over it, then
	/// Close. While a save is being written the game greys every button out.
	/// </summary>
	public sealed class SaveGameScreen: GameScreen<SaveScreen> {
		public SaveGameScreen(SaveScreen view) : base(view) { }

		public override string ScreenName => global::STRINGS.UI.FRONTEND.SAVESCREEN.TITLE;

		protected override void Build(GraphBuilder b, SaveScreen view) {
			b.BeginStop("saves");
			b.Button(view.newSaveButton);
			// The game makes one row per save under oldSavesRoot, beside the hidden
			// prefab. A row is tested with activeSelf: the rows are made active from
			// the start, while the list around them may not be yet.
			var root = view.oldSavesRoot;
			for (int i = 0; i < root.childCount; i++) {
				var child = root.GetChild(i);
				if (!child.gameObject.activeSelf) continue;
				var row = child.GetComponent<KButton>();
				if (row == null) continue;
				var refs = row.GetComponent<HierarchyReferences>();
				var title = refs.GetReference("Title").GetComponent<LocText>();
				var date = refs.GetReference("Date").GetComponent<LocText>();
				b.AddItem(ControlNodes.Id(row), ControlNodes.Button(row, () => Spoken.Text(title))
					.WithValue(() => SaveDates.Split(Spoken.Text(date)), live: false));
			}
			b.Button(view.closeButton);
		}
	}

	internal static class SaveDates {
		// The game writes a save's time and date with nothing between them
		// ("1:17:5810 / Dec / 2026": SaveScreen.AddExistingSaveFile formats
		// "{0:H:mm:ss}" straight before the date, where the load screen puts " - "),
		// which is heard as one number. The two are said as two parts.
		private static readonly System.Text.RegularExpressions.Regex TimeThenDate =
			new System.Text.RegularExpressions.Regex(@"^(\d{1,2}:\d{2}:\d{2})(\S)");

		public static string Split(string text) => text == null ? null : TimeThenDate.Replace(text, "$1, $2");
	}
}
