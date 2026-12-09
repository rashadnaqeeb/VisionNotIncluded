using UnityEngine;

namespace OniAccess.Screens.Details {
	internal sealed class BlueprintTab: SideTab {
		protected override DetailsScreen.SidescreenTabTypes Type => DetailsScreen.SidescreenTabTypes.Blueprints;

		public override string Name => global::STRINGS.UI.DETAILTABS.COSMETICS.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) { }
	}
}
