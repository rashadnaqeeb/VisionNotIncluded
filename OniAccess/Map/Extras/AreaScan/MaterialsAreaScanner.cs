using System.Collections.Generic;
using System.Linq;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Area scan for the Materials (TileMode) overlay.
	/// Full element breakdown by percentage, descending.
	/// </summary>
	internal static class MaterialsAreaScanner {
		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			var cells = area.Cells;
			if (cells.Count == 0) return string.Join(", ", tokens);

			var counts = new Dictionary<string, int>();
			for (int i = 0; i < cells.Count; i++) {
				string name = Grid.Element[cells[i]].name;
				if (!counts.ContainsKey(name))
					counts[name] = 0;
				counts[name]++;
			}

			foreach (var kv in counts.OrderByDescending(kv => kv.Value)) {
				tokens.Add(string.Format(
					STRINGS.ONIACCESS.BIG_CURSOR.ELEMENT_PCT,
					kv.Key, AreaScanUtil.Percent(kv.Value, area.TotalCells)));
			}

			return string.Join(", ", tokens);
		}
	}
}
