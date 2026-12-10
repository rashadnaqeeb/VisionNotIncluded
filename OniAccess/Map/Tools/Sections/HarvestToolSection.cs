using System.Collections.Generic;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>A plant's harvest setting, in the words of the harvest tool's
	/// own modes: "when ready" or "do not harvest".</summary>
	public sealed class HarvestToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Building];
			if (go == null) return;
			var harvestable = go.GetComponent<HarvestDesignatable>();
			if (harvestable == null) return;
			into.Add(harvestable.MarkedForHarvest
				? (string)STRINGS.UI.TOOLS.FILTERLAYERS.HARVEST_WHEN_READY.NAME
				: (string)STRINGS.UI.TOOLS.FILTERLAYERS.DO_NOT_HARVEST.NAME);
		}
	}
}
