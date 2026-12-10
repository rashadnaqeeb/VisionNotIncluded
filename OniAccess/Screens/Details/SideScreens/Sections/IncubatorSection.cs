using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>IncubatorSideScreen</c>: the receptacle's lines, with Continuous after
	/// the request button. The continuous toggle's picture is inverted (state 0
	/// is on), so its state is read from the incubator.
	/// </summary>
	internal sealed class IncubatorSection: SideScreenSection<IncubatorSideScreen> {
		protected override void Build(GraphBuilder b, IncubatorSideScreen screen, GameObject target) {
			var incubator = target.GetComponent<EggIncubator>();
			ReceptacleLines.Subtitle(b, screen);
			ReceptacleLines.Categories(b, screen);
			ReceptacleLines.RequestButton(b, screen);
			b.Toggle(screen.continuousToggle, () => incubator.autoReplaceEntity, () => STRINGS.UI.CRAFT_CONTINUOUS);
			ReceptacleLines.Description(b, screen,
				screen.RequirementsDescriptorPanel, screen.HarvestDescriptorPanel, screen.EffectsDescriptorPanel);
		}
	}
}
