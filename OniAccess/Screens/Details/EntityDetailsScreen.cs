using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The details screen: the panel the game shows for whatever is selected.
	/// The game has one instance, shown and hidden, which turns to a new subject
	/// when another thing is selected; the screen then starts afresh in place.
	///
	/// This is the foundation's proof: the screen's name and its tab buttons as
	/// live controls. The details thread builds the tabs' contents and the typed
	/// section for each side screen class on top.
	/// </summary>
	public sealed class EntityDetailsScreen: GameScreen<DetailsScreen> {
		public EntityDetailsScreen(DetailsScreen view) : base(view) { }

		public override string ScreenName => View.target.GetProperName();

		// The game shows the panel only while something is selected.
		protected override bool Shown(DetailsScreen view) => view.target != null;

		protected override object Subject(DetailsScreen view) => view.target;

		protected override void Build(GraphBuilder b, DetailsScreen view) {
			var header = view.tabHeader;
			b.BeginStop("tabs");
			foreach (var pair in header.tabs) {
				string id = pair.Key;
				var toggle = pair.Value;
				if (!Press.Shown(toggle)) continue;
				b.AddItem(ControlId.Referenced(toggle.gameObject, "tab:" + id),
					ControlNodes.Tab(toggle, () => header.selectedTabID == id));
			}
			b.BeginStop("close");
			if (Press.Shown(view.CloseButton))
				b.AddItem(ControlNodes.Id(view.CloseButton), ControlNodes.Button(view.CloseButton,
					() => global::STRINGS.UI.TOOLTIPS.CLOSETOOLTIP));
		}
	}
}
