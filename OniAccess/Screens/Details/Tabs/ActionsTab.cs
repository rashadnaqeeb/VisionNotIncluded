using UnityEngine;

namespace OniAccess.Screens.Details {
	internal sealed class ActionsTab: DetailsTab {
		public override string Key => "actions";
		public override TabGroup Group => TabGroup.Actions;
		public override string Name => STRINGS.ONIACCESS.DETAILS.ACTIONS_TAB;
		public override string EmptyText => STRINGS.ONIACCESS.DETAILS.NO_ACTIONS;

		public override bool Available(DetailsScreen view) => true;
		public override bool Showing(DetailsScreen view) => true;
		public override bool Select(DetailsScreen view) => true;

		public override void Build(TabWriter w, DetailsScreen view, GameObject target) { }

		internal static KButton CopySettingsButton(DetailsScreen view) => null;
	}
}
