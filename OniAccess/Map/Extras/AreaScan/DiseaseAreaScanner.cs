using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Area scan for the Disease overlay: for each germ type, the average germ
	/// count over the cells that carry it. A cell's germs are those of every
	/// source <see cref="GermSources"/> knows: the surface, buildings and their
	/// storage, items lying there, pipe contents and the item on the rail.
	/// </summary>
	internal static class DiseaseAreaScanner {
		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			var cells = area.Cells;
			if (cells.Count == 0) return string.Join(", ", tokens);

			// Total germs and the number of cells carrying them, per germ type,
			// in the order the types were first met.
			var germTotals = new Dictionary<byte, long>();
			var germCellCounts = new Dictionary<byte, int>();
			var tally = new GermTally();

			for (int i = 0; i < cells.Count; i++) {
				tally.Clear();
				GermSources.Collect(cells[i], tally);
				for (int t = 0; t < tally.TypeCount; t++) {
					byte type = tally.TypeAt(t);
					if (germTotals.ContainsKey(type)) {
						germTotals[type] += tally.CountAt(t);
						germCellCounts[type]++;
					} else {
						germTotals[type] = tally.CountAt(t);
						germCellCounts[type] = 1;
					}
				}
			}

			if (germTotals.Count == 0) {
				tokens.Add(STRINGS.ONIACCESS.BIG_CURSOR.DISEASE_CLEAR);
			} else {
				foreach (var pair in germTotals) {
					string name = Db.Get().Diseases[pair.Key].Name;
					int avg = (int)(pair.Value / germCellCounts[pair.Key]);
					tokens.Add(string.Format(
						STRINGS.ONIACCESS.BIG_CURSOR.AVG_DISEASE,
						name,
						GameUtil.GetFormattedDiseaseAmount(avg)));
				}
			}

			return string.Join(", ", tokens);
		}
	}
}
