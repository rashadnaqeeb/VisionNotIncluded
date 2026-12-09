using UnityEngine;

namespace OniAccess.Screens.Details {
	internal sealed class MaterialTab: SideTab {
		protected override DetailsScreen.SidescreenTabTypes Type => DetailsScreen.SidescreenTabTypes.Material;

		public override string Name => global::STRINGS.UI.DETAILTABS.MATERIAL.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) { }
	}
}
