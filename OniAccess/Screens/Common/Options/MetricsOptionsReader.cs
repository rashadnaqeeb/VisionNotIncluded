using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// The data communication options: the game's explanation, which is itself
	/// a button that opens the privacy policy in the browser, the check box, the
	/// link to the Klei account, and Done.
	///
	/// The check box only takes effect with a restart. While it differs from
	/// the saved setting the game shows a warning, turns Done into "Restart
	/// Game", and refuses Escape; unchecking it again brings Done back.
	/// </summary>
	public sealed class MetricsOptionsReader: GameScreen<MetricsOptionsScreen> {
		public MetricsOptionsReader(MetricsOptionsScreen view) : base(view) { }

		public override string ScreenName => Spoken.Text(View.title);

		protected override void Build(GraphBuilder b, MetricsOptionsScreen view) {
			b.BeginStop("options");
			b.Button(view.descriptionButton, () => STRINGS.UI.FRONTEND.METRICS_OPTIONS_SCREEN.DESCRIPTION);

			var parts = view.enableButton.GetComponent<HierarchyReferences>();
			var button = parts.GetReference("Button").GetComponent<KButton>();
			var name = parts.GetReference<LocText>("Text");
			// What the game shows as checked is the button's first child
			// (MetricsOptionsScreen.Refresh): shown while data is sent.
			b.Toggle(button, () => button.transform.GetChild(0).gameObject.activeSelf, () => Spoken.Text(name));

			b.Line(view.restartWarningText);
			b.Button(view.openKleiAccountButton);
			b.Button(view.dismissButton);
		}
	}
}
