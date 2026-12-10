using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>Area scan for the Crops overlay: plants by name, most first, with their average growth.</summary>
	internal static class CropsAreaScanner {
		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			// Group plants by name, tracking count and sum of growth %
			var plantCounts = new Dictionary<string, int>();
			var growthSums = new Dictionary<string, float>();

			var cells = area.Cells;
			for (int i = 0; i < cells.Count; i++) {
				var go = Grid.Objects[cells[i], (int)ObjectLayer.Building];
				if (go == null) continue;
				var growing = go.GetComponent<Growing>();
				if (growing == null) continue;

				string name = go.GetComponent<KSelectable>().GetName();
				float growth = growing.PercentGrown();

				if (plantCounts.ContainsKey(name)) {
					plantCounts[name]++;
					growthSums[name] += growth;
				} else {
					plantCounts[name] = 1;
					growthSums[name] = growth;
				}
			}

			if (plantCounts.Count == 0) {
				tokens.Add(STRINGS.ONIACCESS.BIG_CURSOR.NO_PLANTS);
			} else {
				foreach (var kv in plantCounts.OrderByDescending(kv => kv.Value)) {
					float avgGrowth = growthSums[kv.Key] / kv.Value;
					int growthPct = (int)Math.Round(avgGrowth * 100f);
					tokens.Add(string.Format(
						STRINGS.ONIACCESS.BIG_CURSOR.PLANT_ENTRY,
						kv.Value, kv.Key, growthPct));
				}
			}

			return string.Join(", ", tokens);
		}
	}
}
