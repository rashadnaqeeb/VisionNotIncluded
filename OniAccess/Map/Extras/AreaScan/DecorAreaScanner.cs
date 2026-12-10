using System;
using System.Collections.Generic;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>Area scan for the Decor overlay: the mean decor, each cell capped at the game's maximum.</summary>
	internal static class DecorAreaScanner {
		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			var cells = area.Cells;
			if (cells.Count == 0) return string.Join(", ", tokens);

			float sum = 0f;
			for (int i = 0; i < cells.Count; i++) {
				float decor = GameUtil.GetDecorAtCell(cells[i]);
				sum += Math.Min(decor, DecorMonitor.MAXIMUM_DECOR_VALUE);
			}
			int avg = (int)(sum / cells.Count);
			string sign = avg > 0 ? "+" : "";

			tokens.Add(string.Format(
				STRINGS.ONIACCESS.BIG_CURSOR.AVG_DECOR,
				sign + avg));
			return string.Join(", ", tokens);
		}
	}
}
