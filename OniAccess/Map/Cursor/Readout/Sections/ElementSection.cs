using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The cell's element and its mass, an item buried in it, and the natural
	/// backwall behind it.
	///
	/// The element is left out where a building already says what stands there:
	/// - under a foundation tile, which is the solid element itself. A hollow
	///   tile (<see cref="Tiles.IsHollowTile"/>) is not read as a tile, so the
	///   element is what the cell holds;
	/// - a gas or vacuum behind a Building-layer object.
	/// It is always read in the Oxygen overlay; a liquid is always read
	/// (a submerged building matters); a solid on a building that is not a
	/// foundation tile is read (the building is entombed). A cell with only a
	/// Backwall-layer building (drywall, a tempshift plate) reads its element:
	/// sighted players see it through background buildings.
	///
	/// A natural backwall ("Granite Backwall") shows only behind a cell that is
	/// not solid, and is read there even when the element is left out.
	/// </summary>
	public sealed class ElementSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var element = Grid.Element[cell];
			if (!LeftOut(cell, element, ctx.Overlay)) {
				if (element.IsVacuum) {
					into.Add(element.name);
				} else {
					into.Add(string.Format(STRINGS.ONIACCESS.GLANCE.ELEMENT_MASS,
						element.name, ElementFormat.FormatGlanceMass(Grid.Mass[cell])));
					if (Game.Instance.GetComponent<EntombedItemVisualizer>().IsEntombedItem(cell))
						into.Add(STRINGS.MISC.STATUSITEMS.BURIEDITEM.NAME);
				}
			}
			if (!Grid.Solid[cell] && BackwallManager.HasBackwall(cell))
				into.Add(ElementFormat.FormatBackwallName(BackwallManager.At(cell).Element));
		}

		private static bool LeftOut(int cell, Element element, HashedString overlay) {
			if (overlay == OverlayModes.Oxygen.ID || element.IsLiquid) return false;
			var foundation = Grid.Objects[cell, (int)ObjectLayer.FoundationTile];
			if (foundation != null) return !Tiles.IsHollowTile(foundation, cell);
			return !element.IsSolid && Grid.Objects[cell, (int)ObjectLayer.Building] != null;
		}
	}
}
