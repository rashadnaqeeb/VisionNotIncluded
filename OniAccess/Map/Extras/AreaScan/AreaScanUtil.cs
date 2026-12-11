using System;
using System.Collections.Generic;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Shared helpers for area scanner implementations.
	/// </summary>
	internal static class AreaScanUtil {
		/// <summary>One more of a name.</summary>
		internal static void Count(Dictionary<string, int> counts, string name) {
			counts.TryGetValue(name, out int count);
			counts[name] = count + 1;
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
	}
}
