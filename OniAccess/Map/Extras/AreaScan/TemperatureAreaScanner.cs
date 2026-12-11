using System.Collections.Generic;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Area scan for the Temperature overlay: the mean temperature of the
	/// revealed cells. Vacuum cells are averaged in at whatever temperature
	/// the grid holds for them.
	/// </summary>
	internal static class TemperatureAreaScanner {
		internal static void Scan(CursorArea area, List<string> tokens) {
			var cells = area.Cells;
			if (cells.Count == 0) return;

			float sum = 0f;
			for (int i = 0; i < cells.Count; i++)
				sum += Grid.Temperature[cells[i]];
			float avg = sum / cells.Count;

			tokens.Add(string.Format(
				STRINGS.ONIACCESS.BIG_CURSOR.AVG_TEMPERATURE,
				GameUtil.GetFormattedTemperature(avg)));
		}
	}
}
