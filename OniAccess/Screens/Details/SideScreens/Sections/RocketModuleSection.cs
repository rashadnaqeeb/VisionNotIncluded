using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using MODULE = STRINGS.UI.UISIDESCREENS.ROCKETMODULESIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>RocketModuleSideScreen</c> (every rocket module): the module's name
	/// and description, Add module and Change module (both open the module
	/// picker), Deconstruct or Cancel Deconstruct, Move up, Move down. A button
	/// the module refuses says why in its tooltip.
	///
	/// The name and description are read from the building: the screen's own
	/// labels are hidden, and read back blank or as the prefab's placeholder.
	/// </summary>
	internal sealed class RocketModuleSection: SideScreenSection<RocketModuleSideScreen> {
		protected override void Build(GraphBuilder b, RocketModuleSideScreen screen, GameObject target) {
			// Declared whether or not the game shows the labels: the prefab keeps them hidden.
			b.AddItem(ControlNodes.Id(screen.moduleNameLabel), Text(screen.moduleNameLabel, () => screen.reorderable.GetProperName()));
			b.AddItem(ControlNodes.Id(screen.moduleDescriptionLabel), Text(screen.moduleDescriptionLabel, () => screen.reorderable.GetComponent<Building>().Desc));
			b.Button(screen.addNewModuleButton, () => ControlNodes.NameOf(screen.addNewModuleButton, () => MODULE.ADDMODULE.LABEL));
			b.Button(screen.changeModuleButton, () => ControlNodes.NameOf(screen.changeModuleButton, () => MODULE.BUTTONCHANGEMODULE.LABEL));
			b.Button(screen.removeModuleButton, () => Spoken.Text(screen.removeButtonLabel)).LiveLabel();
			// Both are pictures; their tooltips say what they do, or why they cannot.
			b.Button(screen.moveModuleUpButton, () => STRINGS.ONIACCESS.BUTTONS.MOVE_UP);
			b.Button(screen.moveModuleDownButton, () => STRINGS.ONIACCESS.BUTTONS.MOVE_DOWN);
		}

		private static NodeVtable Text(LocText place, System.Func<string> text) {
			var node = GraphNodes.Text(text);
			node.Target = place;
			return node;
		}
	}
}
