using UnityEngine;

namespace OniAccess.Screens.Details {
	internal sealed class ErrandsTab: SideTab {
		protected override DetailsScreen.SidescreenTabTypes Type => DetailsScreen.SidescreenTabTypes.Errands;

		public override string Name => global::STRINGS.UI.DETAILTABS.BUILDING_CHORES.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) { }
	}
}
