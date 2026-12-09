using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// Graphics options: resolution, full screen, low resolution textures, the
	/// interface scale, the colour mode, then Apply and Done.
	///
	/// Apply always exists, and the game keeps it disabled until a setting
	/// differs from what is in force; it is declared only while the game has it
	/// enabled. Pressing it opens the game's confirm dialog, which puts the old
	/// settings back by itself after fifteen seconds.
	/// </summary>
	public sealed class GraphicsOptionsReader: GameScreen<GraphicsOptionsScreen> {
		public GraphicsOptionsReader(GraphicsOptionsScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.title);

		protected override void Build(GraphBuilder b, GraphicsOptionsScreen view) {
			b.BeginStop("options");
			b.Dropdown(view.resolutionDropdown, () => STRINGS.UI.FRONTEND.GRAPHICS_OPTIONS_SCREEN.RESOLUTION);
			// The game reads both toggles as state 1 on, state 0 off, and writes
			// their names itself.
			b.Toggle(view.fullscreenToggle, () => view.fullscreenToggle.CurrentState == 1,
				() => STRINGS.UI.FRONTEND.GRAPHICS_OPTIONS_SCREEN.FULLSCREEN);
			b.Toggle(view.lowResToggle, () => view.lowResToggle.CurrentState == 1,
				() => STRINGS.UI.FRONTEND.GRAPHICS_OPTIONS_SCREEN.LOWRES);
			// The scale is a whole percent, shown beside the slider, and is applied
			// when the handle is let go.
			b.WholeSlider(view.uiScaleSlider, () => STRINGS.UI.FRONTEND.GRAPHICS_OPTIONS_SCREEN.UI_SCALE,
				() => Spoken.Text(view.sliderLabel), appliesOnRelease: true);
			b.Dropdown(view.colorModeDropdown, () => STRINGS.UI.FRONTEND.GRAPHICS_OPTIONS_SCREEN.COLORMODE);
			if (view.applyButton.isInteractable) b.Button(view.applyButton);
			b.Button(view.doneButton);
		}
	}
}
