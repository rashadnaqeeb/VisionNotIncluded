using System.Collections.Generic;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>Area scan for the Light overlay: the integer mean lux.</summary>
	internal static class LightAreaScanner {
		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			var cells = area.Cells;
			if (cells.Count == 0) return string.Join(", ", tokens);

			long sum = 0;
			for (int i = 0; i < cells.Count; i++)
				sum += Grid.LightIntensity[cells[i]];
			int avg = (int)(sum / cells.Count);

			tokens.Add(string.Format(
				STRINGS.ONIACCESS.BIG_CURSOR.AVG_LUX,
				GameUtil.GetFormattedLux(avg)));
			return string.Join(", ", tokens);
		}
	}
}
