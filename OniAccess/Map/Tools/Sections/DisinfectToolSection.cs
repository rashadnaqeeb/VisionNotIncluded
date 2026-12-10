using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;
using UnityEngine;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>The building, the tile and each item on the cell that can be
	/// disinfected: "marked for disinfect", or "name, germ, count" when it
	/// carries germs.</summary>
	public sealed class DisinfectToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var building = Grid.Objects[cell, (int)ObjectLayer.Building];
			var tile = Grid.Objects[cell, (int)ObjectLayer.FoundationTile];
			if (building != null && ReadDisinfectable(building, into)) ctx.Claim(building);
			if (tile != null && tile != building && ReadDisinfectable(tile, into)) ctx.Claim(tile);
			var items = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			var pickupable = items == null ? null : items.GetComponent<Pickupable>();
			if (pickupable == null) return;
			for (var item = pickupable.objectLayerListItem; item != null; item = item.nextItem)
				if (ReadDisinfectable(item.gameObject, into)) ctx.Claim(item.gameObject);
		}

		private static bool ReadDisinfectable(GameObject go, List<string> into) {
			var disinfectable = go.GetComponent<Disinfectable>();
			if (disinfectable == null) return false;
			var sel = go.GetComponent<KSelectable>();
			if (Orders.IsMarkedForDisinfect(go)) {
				into.Add(STRINGS.ONIACCESS.TOOLS.MARKED_DISINFECT);
				return true;
			}
			var pe = go.GetComponent<PrimaryElement>();
			if (pe == null || pe.DiseaseCount <= 0 || sel == null) return false;
			into.Add(string.Format(STRINGS.ONIACCESS.TOOLS.DISINFECT_OBJECT,
				sel.GetName(), GameUtil.GetFormattedDiseaseName(pe.DiseaseIdx), GameUtil.GetFormattedDiseaseAmount(pe.DiseaseCount)));
			return true;
		}
	}
}
