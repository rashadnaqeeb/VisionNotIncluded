using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Area scan for the Oxygen overlay: the share of the area holding oxygen
	/// and polluted oxygen, each with its median mass.
	/// </summary>
	internal static class OxygenAreaScanner {
		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			var cells = area.Cells;
			if (cells.Count == 0) return string.Join(", ", tokens);

			var o2Masses = new List<float>();
			var po2Masses = new List<float>();

			for (int i = 0; i < cells.Count; i++) {
				int cell = cells[i];
				var element = Grid.Element[cell];
				if (element.id == SimHashes.Oxygen)
					o2Masses.Add(Grid.Mass[cell]);
				else if (element.id == SimHashes.ContaminatedOxygen)
					po2Masses.Add(Grid.Mass[cell]);
			}

			AddGas(tokens, SimHashes.Oxygen, o2Masses, area.TotalCells);
			AddGas(tokens, SimHashes.ContaminatedOxygen, po2Masses, area.TotalCells);

			if (o2Masses.Count == 0 && po2Masses.Count == 0) {
				string name = ElementLoader.FindElementByHash(SimHashes.Oxygen).name;
				tokens.Add(string.Format(
					STRINGS.ONIACCESS.BIG_CURSOR.ELEMENT_MASS_PCT,
					name, 0, ElementFormat.FormatGlanceMass(0f)));
			}

			return string.Join(", ", tokens);
		}

		private static void AddGas(List<string> tokens, SimHashes id, List<float> masses, int totalCells) {
			if (masses.Count == 0) return;
			string name = ElementLoader.FindElementByHash(id).name;
			tokens.Add(string.Format(
				STRINGS.ONIACCESS.BIG_CURSOR.ELEMENT_MASS_PCT,
				name, AreaScanUtil.Percent(masses.Count, totalCells),
				ElementFormat.FormatGlanceMass(AreaScanUtil.Median(masses))));
		}
	}
}
