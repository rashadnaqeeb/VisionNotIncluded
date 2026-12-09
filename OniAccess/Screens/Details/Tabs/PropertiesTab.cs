using UnityEngine;

namespace OniAccess.Screens.Details {
	internal sealed class PropertiesTab: MainTab {
		protected override string GameId => "DETAILS";

		public override string Name => global::STRINGS.UI.DETAILTABS.DETAILS.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) { }
	}
}
