using System.Collections.Generic;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>"selected" for a cell in the tool's selection: every cell of a
	/// filled rectangle, the edges of a hollow one. The selection is the
	/// player's own, so it is said in the fog too.</summary>
	public sealed class SelectionSection: ICellSection {
		public SectionVisibility Visibility => SectionVisibility.Always;

		public void Read(int cell, CellContext ctx, List<string> into) {
			var mode = ToolModes.Current;
			if (mode != null && mode.IsCellSelected(cell)) into.Add(STRINGS.ONIACCESS.STATES.SELECTED);
		}
	}
}
