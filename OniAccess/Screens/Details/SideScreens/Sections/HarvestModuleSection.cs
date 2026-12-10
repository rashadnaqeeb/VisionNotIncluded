using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using HARVEST = STRINGS.UI.UISIDESCREENS.HARVESTMODULESIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>HarvestModuleSideScreen</c> (a rocket with a Drillcone, Spaced Out):
	/// the module's name, whether it is drilling, and the diamond it holds, read
	/// from the module and written as the game writes its two bars.
	/// </summary>
	internal sealed class HarvestModuleSection: SideScreenSection<HarvestModuleSideScreen> {
		// The screen's title key has no string; the game has one for the screen
		// that it never sets as its key.
		protected override string Title(HarvestModuleSideScreen screen) => STRINGS.UI.UISIDESCREENS.HARVESTMODULESIDESCREEN.TITLE;

		protected override void Build(GraphBuilder b, HarvestModuleSideScreen screen, GameObject target) {
			// The game shows the screen only for a rocket with a Drillcone.
			var module = screen.GetResourceHarvestModule(screen.targetCraft);
			var refs = screen.GetComponent<HierarchyReferences>();
			b.Line(refs.GetReference<LocText>("label"));
			var drilling = refs.GetReference<GenericUIProgressBar>("progressBar");
			b.AddItem(ControlNodes.Id(drilling), GraphNodes.Text(() => module.sm.canHarvest.Get(module)
				? (string)HARVEST.MINING_IN_PROGRESS : (string)HARVEST.MINING_STOPPED));
			var diamond = refs.GetReference<GenericUIProgressBar>("diamondProgressBar");
			var storage = module.GetComponent<Storage>();
			b.AddItem(ControlNodes.Id(diamond), GraphNodes.Text(() =>
				string.Format(STRINGS.ONIACCESS.SIDESCREENS.HARVEST_STORED, ElementLoader.GetElement(SimHashes.Diamond.CreateTag()).name, GameUtil.GetFormattedMass(storage.MassStored()))));
		}
	}
}
