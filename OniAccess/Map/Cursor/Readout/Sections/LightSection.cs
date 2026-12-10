using System.Collections.Generic;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The light on a cell, in the game's own lux format. Always speaks:
	/// no light is worth knowing.
	/// </summary>
	public sealed class LightSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			into.Add(GameUtil.GetFormattedLux(Grid.LightIntensity[cell]));
		}
	}
}
