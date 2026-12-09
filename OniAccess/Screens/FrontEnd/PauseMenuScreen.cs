using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The pause menu. The game keeps its buttons as data (<c>buttons</c>, each
	/// with its text, its tooltip and the live button made from it) and rebuilds
	/// the button objects whenever the list changes, so a line's identity is the
	/// data entry, not the button object. The world seed is a line of its own.
	/// </summary>
	public sealed class PauseMenuScreen: GameScreen<PauseScreen> {
		public PauseMenuScreen(PauseScreen view) : base(view) { }

		public override string ScreenName => ControlNodes.Read(View.title);

		// The game hides the menu while its own save confirmation is up, and
		// shows it again after: that is not the player closing it.
		public override bool KeepStateOnPop => true;

		protected override void Build(GraphBuilder b, PauseScreen view) {
			b.BeginStop("buttons");
			foreach (var info in view.buttons) {
				var entry = info;
				if (entry.uibutton == null) continue; // the game has not made this button yet
				b.AddItem(ControlId.ForObject(entry),
					ControlNodes.Button(entry.uibutton, () => entry.text).WithTooltip(() => entry.toolTip));
			}
			if (Press.Shown(view.worldSeed))
				b.AddItem(ControlNodes.Id(view.worldSeed), GraphNodes.Text(() => ControlNodes.Read(view.worldSeed)));
		}
	}
}
