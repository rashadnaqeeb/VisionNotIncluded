using UnityEngine;

namespace OniAccess.Screens.Details {
	internal sealed class StatusTab: MainTab {
		protected override string GameId => "SIMPLEINFO";

		public override string Name => global::STRINGS.UI.DETAILTABS.SIMPLEINFO.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) { }
	}
}
