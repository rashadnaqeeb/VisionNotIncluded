using System;
using System.Collections.Generic;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Shared helpers for area scanner implementations.
	/// </summary>
	internal static class AreaScanUtil {
		/// <summary>
		/// Prepends an "X% unexplored" token if any cells are unexplored.
		/// </summary>
		internal static void AddUnexploredToken(List<string> tokens, CursorArea area) {
			if (area.UnexploredCount <= 0) return;
			tokens.Add(string.Format(
				STRINGS.ONIACCESS.BIG_CURSOR.UNEXPLORED_PCT,
				Percent(area.UnexploredCount, area.TotalCells)));
		}

		/// <summary>
		/// A count of cells as a share of the whole area, unrevealed cells
		/// included: rounded, and at least 1% for a count above zero.
		/// </summary>
		internal static int Percent(int count, int totalCells) {
			int pct = (int)Math.Round(100.0 * count / totalCells);
			return pct == 0 && count > 0 ? 1 : pct;
		}

		internal static float Median(List<float> values) {
			values.Sort();
			int n = values.Count;
			if (n % 2 == 1)
				return values[n / 2];
			return (values[n / 2 - 1] + values[n / 2]) / 2f;
		}

		internal static string FormatMass(float kg) {
			if (kg < 1f)
				return $"{kg * 1000f:0}{STRINGS.UI.UNITSUFFIXES.MASS.GRAM}";
			if (kg < 1000f)
				return $"{kg:0}{STRINGS.UI.UNITSUFFIXES.MASS.KILOGRAM}";
			return $"{kg / 1000f:0.#}{STRINGS.UI.UNITSUFFIXES.MASS.TONNE}";
		}
	}
}
