using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// The feedback screen: the game's invitation and explanation, then the
	/// buttons that open the forums and the log and save folders, then Done.
	/// The screen has no field for its two texts, so they are the game's own
	/// strings.
	/// </summary>
	public sealed class FeedbackReader: GameScreen<FeedbackScreen> {
		public FeedbackReader(FeedbackScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.title);

		protected override void Build(GraphBuilder b, FeedbackScreen view) {
			b.BeginStop("feedback");
			b.Line("header", () => STRINGS.UI.FRONTEND.FEEDBACK_SCREEN.HEADER);
			b.Line("description", () => STRINGS.UI.FRONTEND.FEEDBACK_SCREEN.DESCRIPTION);
			b.Button(view.bugForumsButton);
			b.Button(view.suggestionForumsButton);
			b.Button(view.logsDirectoryButton);
			b.Button(view.saveFilesDirectoryButton);
			b.Button(view.dismissButton);
		}
	}
}
