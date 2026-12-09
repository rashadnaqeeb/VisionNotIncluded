using UnityEngine;

namespace OniAccess.Screens.Details {
	internal sealed class PersonalityTab: MainTab {
		protected override string GameId => "PERSONALITY";

		public override string Name => global::STRINGS.UI.DETAILTABS.PERSONALITY.NAME;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) { }
	}
}
