using System.Collections.Generic;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Building.Readout {
	/// <summary>
	/// "extends 1 left, 1 right, 1 up" for a building of more than one cell.
	/// It only changes on rotation, but it is said last on every cell so an
	/// experienced player can cut it off.
	/// </summary>
	public sealed class ExtentSection: ICellSection {
		public SectionVisibility Visibility => SectionVisibility.Always;

		public void Read(int cell, CellContext ctx, List<string> into) {
			if (!Placement.Active) return;
			string extent = Footprint.ExtentText(Placement.Def, Placement.CurrentOrientation());
			if (extent != null) into.Add(extent);
		}
	}

	/// <summary>"selected" first on a cell a rectangle of the building covers.
	/// The player's own state, so it speaks in the fog too.</summary>
	public sealed class RectangleSelectedSection: ICellSection {
		public SectionVisibility Visibility => SectionVisibility.Always;

		public void Read(int cell, CellContext ctx, List<string> into) {
			if (Placement.Active && Placement.RectangleMode && Placement.Rectangles.IsSelected(cell))
				into.Add(STRINGS.ONIACCESS.STATES.SELECTED);
		}
	}
}
