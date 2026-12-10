using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Area scan for the Disease overlay: for each germ type, the average germ
	/// count over the germ sources that carry it, as 1.8.2 said it. Every
	/// source counts once: the cell's surface, the Building and FoundationTile
	/// objects, each item they store, each item lying there, the liquid and
	/// gas pipe contents and the item on the rail. These are the sources
	/// <see cref="GermSources"/> sums for a cell; it gives no count of them, so
	/// they are walked here one by one.
	/// </summary>
	internal static class DiseaseAreaScanner {
		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			var cells = area.Cells;
			if (cells.Count == 0) return string.Join(", ", tokens);

			var totals = new GermAverage();
			for (int i = 0; i < cells.Count; i++) {
				int cell = cells[i];
				totals.Add(Grid.DiseaseIdx[cell], Grid.DiseaseCount[cell]);
				var building = Grid.Objects[cell, (int)ObjectLayer.Building];
				var foundation = Grid.Objects[cell, (int)ObjectLayer.FoundationTile];
				AddObject(building, totals);
				AddObject(foundation, totals);
				AddStored(building, totals);
				AddStored(foundation, totals);
				var head = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
				if (head != null)
					for (var item = head.GetComponent<Pickupable>().objectLayerListItem; item != null; item = item.nextItem)
						totals.Add(item.pickupable.PrimaryElement);
				AddPipe(UtilityNetworks.Liquid, cell, totals);
				AddPipe(UtilityNetworks.Gas, cell, totals);
				var rail = UtilityNetworks.Conveyor.SolidFlow;
				var riding = rail.GetPickupable(rail.GetContents(cell).pickupableHandle);
				if (riding != null) totals.Add(riding.PrimaryElement);
			}

			if (totals.Types.Count == 0) {
				tokens.Add(STRINGS.ONIACCESS.BIG_CURSOR.DISEASE_CLEAR);
			} else {
				for (int t = 0; t < totals.Types.Count; t++)
					tokens.Add(string.Format(
						STRINGS.ONIACCESS.BIG_CURSOR.AVG_DISEASE,
						Db.Get().Diseases[totals.Types[t]].Name,
						GameUtil.GetFormattedDiseaseAmount(totals.Average(t))));
			}
			return string.Join(", ", tokens);
		}

		// Not everything on the two layers has a primary element of its own.
		private static void AddObject(UnityEngine.GameObject go, GermAverage totals) {
			if (go == null) return;
			var element = go.GetComponent<PrimaryElement>();
			if (element != null) totals.Add(element);
		}

		private static void AddStored(UnityEngine.GameObject go, GermAverage totals) {
			if (go == null) return;
			var storage = go.GetComponent<Storage>();
			if (storage == null) return;
			foreach (var item in storage.items)
				// The game's own storage code skips null entries in this list.
				if (item != null) totals.Add(item.GetComponent<PrimaryElement>());
		}

		// A cell with no pipe has empty contents, which carry no germs.
		private static void AddPipe(UtilityType network, int cell, GermAverage totals) {
			var contents = network.FluidFlow.GetContents(cell);
			totals.Add(contents.diseaseIdx, contents.diseaseCount);
		}
	}

	/// <summary>Germs per type over the sources that carry them, in the order
	/// the types were first met.</summary>
	internal sealed class GermAverage {
		public readonly List<byte> Types = new List<byte>();
		private readonly List<long> _totals = new List<long>();
		private readonly List<int> _sources = new List<int>();

		public void Add(PrimaryElement element) {
			if (element != null) Add(element.DiseaseIdx, element.DiseaseCount);
		}

		// The game marks "no germs" with the index 255.
		public void Add(byte type, int count) {
			if (type == byte.MaxValue || count <= 0) return;
			int at = Types.IndexOf(type);
			if (at < 0) {
				Types.Add(type);
				_totals.Add(count);
				_sources.Add(1);
			} else {
				_totals[at] += count;
				_sources[at]++;
			}
		}

		public int Average(int at) => (int)(_totals[at] / _sources[at]);
	}
}
