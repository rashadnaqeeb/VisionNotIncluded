using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Common {
	/// <summary>
	/// The game's "colony lost" screen: what it says, then its buttons (dismiss,
	/// and back to the main menu).
	/// </summary>
	public sealed class GameOverReader: GameScreen<GameOverScreen> {
		public GameOverReader(GameOverScreen view) : base(view) { }

		public override string ScreenName => global::STRINGS.UI.COLONYLOSTSCREEN.COLONYLOST;

		protected override void Build(GraphBuilder b, GameOverScreen view) {
			b.BeginStop("dialog");
			EndOfColony.Texts(b, view, ScreenName);
			b.Button(view.DismissButton);
			b.Button(view.QuitButton);
		}
	}

	/// <summary>
	/// The game's "imperative achieved" screen: the achievements it lists, then
	/// its dismiss button.
	/// </summary>
	public sealed class VictoryReader: GameScreen<VictoryScreen> {
		public VictoryReader(VictoryScreen view) : base(view) { }

		public override string ScreenName => global::STRINGS.UI.VICTORYSCREEN.HEADER;

		protected override void Build(GraphBuilder b, VictoryScreen view) {
			b.BeginStop("dialog");
			EndOfColony.Texts(b, view, ScreenName);
			b.Button(view.DismissButton);
		}
	}

	internal static class EndOfColony {
		/// <summary>
		/// The texts of a screen whose class names none of them but its buttons:
		/// every text the screen shows outside a button, in the game's order,
		/// one line each. The title is the screen's name and is not read twice.
		/// </summary>
		public static void Texts(GraphBuilder b, Component screen, string title) {
			foreach (var text in screen.GetComponentsInChildren<LocText>(includeInactive: false)) {
				if (text.GetComponentInParent<KButton>() != null) continue;
				if (Spoken.Text(text) == title) continue;
				b.Line(text);
			}
		}
	}
}
