using System;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The first screen of a new game: Survival or No Sweat. Each is one of the
	/// game's <c>MultiToggle</c>s; pressing one sets the mode and moves the game
	/// on to the next screen. The description the game shows only while the
	/// mouse is over a button is spoken with it.
	///
	/// The game's Escape closes the new game flow.
	/// </summary>
	public sealed class GameModeScreen: GameScreen<ModeSelectScreen> {
		public GameModeScreen(ModeSelectScreen view) : base(view) { }

		public override string ScreenName => STRINGS.UI.FRONTEND.MODESELECTSCREEN.HEADER;

		protected override void Build(GraphBuilder b, ModeSelectScreen view) {
			b.BeginStop("modes");
			b.Button(view.survivalButton, label: () => STRINGS.UI.FRONTEND.MODESELECTSCREEN.SURVIVAL_TITLE)
				.WithTooltip(() => STRINGS.UI.FRONTEND.MODESELECTSCREEN.SURVIVAL_DESC);
			b.Button(view.nosweatButton, label: () => STRINGS.UI.FRONTEND.MODESELECTSCREEN.NOSWEAT_TITLE)
				.WithTooltip(() => STRINGS.UI.FRONTEND.MODESELECTSCREEN.NOSWEAT_DESC);
		}
	}

	/// <summary>
	/// The second screen of a new game: the asteroid style (Standard, or Classic,
	/// Spaced Out and The Lab with Spaced Out). The game shows only the styles
	/// that apply, and pressing one moves on to the destination screen.
	///
	/// The titles are the game's strings: the button's own label holds the
	/// prefab's placeholder ("_event") until it is laid out. The description is
	/// the one the game shows while the mouse is over the button.
	///
	/// The game's Escape closes the new game flow.
	/// </summary>
	public sealed class ClusterCategoryScreen: GameScreen<ClusterCategorySelectionScreen> {
		public ClusterCategoryScreen(ClusterCategorySelectionScreen view) : base(view) { }

		public override string ScreenName => STRINGS.UI.FRONTEND.CLUSTERCATEGORYSELECTSCREEN.HEADER;

		protected override void Build(GraphBuilder b, ClusterCategorySelectionScreen view) {
			b.BeginStop("styles");
			Style(b, view.vanillaStyle, () => STRINGS.UI.FRONTEND.CLUSTERCATEGORYSELECTSCREEN.VANILLA_TITLE);
			Style(b, view.classicStyle, () => STRINGS.UI.FRONTEND.CLUSTERCATEGORYSELECTSCREEN.CLASSIC_TITLE);
			Style(b, view.spacedOutStyle, () => STRINGS.UI.FRONTEND.CLUSTERCATEGORYSELECTSCREEN.SPACEDOUT_TITLE);
			Style(b, view.eventStyle, () => STRINGS.UI.FRONTEND.CLUSTERCATEGORYSELECTSCREEN.EVENT_TITLE);
		}

		private static void Style(GraphBuilder b, ClusterCategorySelectionScreen.ButtonConfig style, Func<string> title) {
			b.Button(style.button, label: title).WithTooltip(() => style.hoverDescriptionText);
		}
	}
}
