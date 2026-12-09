using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The main menu: the game's own buttons, in the game's order. The Resume
	/// button stands apart from the others in the game's layout and exists only
	/// while there is a save to resume.
	/// </summary>
	public sealed class MainMenuScreen: GameScreen<MainMenu> {
		public MainMenuScreen(MainMenu view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.MAIN_MENU;

		protected override void Build(GraphBuilder b, MainMenu view) {
			b.BeginStop("buttons");
			if (Press.Shown(view.Button_ResumeGame))
				b.AddItem(ControlNodes.Id(view.Button_ResumeGame), ControlNodes.Button(view.Button_ResumeGame));
			var parent = view.buttonParent.transform;
			for (int i = 0; i < parent.childCount; i++) {
				var button = parent.GetChild(i).GetComponent<KButton>();
				if (button == null || !Press.Shown(button)) continue;
				b.AddItem(ControlNodes.Id(button), ControlNodes.Button(button));
			}
		}
	}
}
