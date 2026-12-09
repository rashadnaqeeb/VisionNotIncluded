using UnityEngine;

namespace OniAccess.Screens.Details {
	internal sealed class ChoresTab: MainTab {
		protected override string GameId => "BUILDINGCHORES";

		public override string Name => global::STRINGS.UI.DETAILTABS.BUILDING_CHORES.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) { }
	}
}
