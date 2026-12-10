using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using IMPACTOR = STRINGS.UI.UISIDESCREENS.MISSILESELECTIONSIDESCREEN.VANILLALARGEIMPACTOR;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>BaseGameImpactorImperativeSideScreen</c> (the Meteor Blaster during
	/// the Demolior event, base game): Demolior's health and the time until it
	/// hits, each under the game's label for its bar.
	///
	/// The game shows the values only in the bars' tooltips, which it writes
	/// when the screen is given its target and not again, so they are written
	/// here from the impactor with the same strings and formats.
	/// </summary>
	internal sealed class BaseGameImpactorImperativeSection: SideScreenSection<BaseGameImpactorImperativeSideScreen> {
		// The prefab's title key has no string, and the game has no title for this screen.
		protected override string Title(BaseGameImpactorImperativeSideScreen screen) => null;

		protected override void Build(GraphBuilder b, BaseGameImpactorImperativeSideScreen screen, GameObject target) {
			// The game shows the screen only while the impactor exists, and keeps it in this property.
			var impactor = screen.StatusMonitor;
			Bar(b, screen.healthBarLabel, () => GameUtil.SafeStringFormat(IMPACTOR.HEALTH_BAR_TOOLTIP,
				impactor.Health, impactor.def.MAX_HEALTH));
			Bar(b, screen.timeBarLabel, () => GameUtil.SafeStringFormat(IMPACTOR.TIME_UNTIL_COLLISION_TOOLTIP,
				GameUtil.GetFormattedCycles(impactor.TimeRemainingBeforeCollision).Split(' ')[0]));
		}

		private static void Bar(GraphBuilder b, LocText label, System.Func<string> value) {
			var node = GraphNodes.Text(() => Spoken.Text(label)).WithValue(value);
			node.Target = label;
			b.AddItem(ControlNodes.Id(label), node);
		}
	}
}
