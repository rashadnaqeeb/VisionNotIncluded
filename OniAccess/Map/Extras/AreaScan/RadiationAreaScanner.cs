using System.Collections.Generic;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>Area scan for the Radiation overlay: the mean radiation.</summary>
	internal static class RadiationAreaScanner {
		internal static void Scan(CursorArea area, List<string> tokens) {
			var cells = area.Cells;
			if (cells.Count == 0) return;

			float sum = 0f;
			for (int i = 0; i < cells.Count; i++)
				sum += Grid.Radiation[cells[i]];
			float avg = sum / cells.Count;

			tokens.Add(string.Format(
				STRINGS.ONIACCESS.BIG_CURSOR.AVG_RADS,
				GameUtil.GetFormattedRads(avg)));
		}
	}
}
