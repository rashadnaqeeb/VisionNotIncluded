using System.Collections.Generic;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The radiation on a cell, in the game's own rads format. Always speaks.
	/// </summary>
	public sealed class RadiationSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			into.Add(GameUtil.GetFormattedRads(Grid.Radiation[cell]));
		}
	}
}
