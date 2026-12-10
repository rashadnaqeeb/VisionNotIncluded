using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Scanner.Core;
using UnityEngine;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>
	/// The scanner's place for each utility network of the one table
	/// (<see cref="UtilityNetworks"/>), and the walk over a network's line pieces.
	/// </summary>
	internal static class ScannerNetworks {
		public readonly struct Row {
			public readonly UtilityType Type;
			public readonly string Category;
			public readonly string Subcategory;

			public Row(UtilityType type, string category, string subcategory) {
				Type = type;
				Category = category;
				Subcategory = subcategory;
			}
		}

		public static readonly Row[] Rows = {
			new Row(UtilityNetworks.Power, ScannerTaxonomy.Categories.Networks, ScannerTaxonomy.Subcategories.Power),
			new Row(UtilityNetworks.Liquid, ScannerTaxonomy.Categories.Networks, ScannerTaxonomy.Subcategories.Liquid),
			new Row(UtilityNetworks.Gas, ScannerTaxonomy.Categories.Networks, ScannerTaxonomy.Subcategories.Gas),
			new Row(UtilityNetworks.Conveyor, ScannerTaxonomy.Categories.Networks, ScannerTaxonomy.Subcategories.Conveyor),
			new Row(UtilityNetworks.TravelTube, ScannerTaxonomy.Categories.Networks, ScannerTaxonomy.Subcategories.Transport),
			new Row(UtilityNetworks.Automation, ScannerTaxonomy.Categories.Automation, ScannerTaxonomy.Subcategories.Wires),
		};

		/// <summary>
		/// Every seen line piece of a network on the active world, from the game's
		/// map of the line layer, with the id of the network it is on. Only
		/// utility buildings count: the game also registers buildings at their
		/// power ports on the wire layer.
		/// </summary>
		public static void Pieces(UtilityType type, int worldId, System.Action<int, GameObject, int> each) {
			var manager = type.Manager;
			foreach (var pair in TileScan.Objects((int)type.LineLayer, worldId)) {
				int cell = pair.Key;
				var building = pair.Value.GetComponent<global::Building>();
				if (building == null || !building.Def.isUtility) continue;
				var network = manager.GetNetworkForCell(cell);
				if (network == null) continue;
				each(cell, pair.Value, network.id);
			}
		}
	}

	/// <summary>
	/// Networks > Power, Liquid, Gas, Conveyor and Transport, and Automation >
	/// Wires: the runs of line pieces. All the pieces of one kind on one network
	/// are one instance (plain wire and insulated wire on one circuit are two),
	/// so a run joined by a bridge is one. Bridges and the other buildings of a
	/// network are buildings, each its own entry.
	///
	/// A run is known again by its row, its kind of piece and its lowest cell,
	/// not by the network's id: the game numbers its networks afresh whenever
	/// any line of that type changes.
	/// </summary>
	internal sealed class NetworkSource: SourceBase {
		private sealed class Run {
			public int Id;
			public int Count;
			public NearestCells Nearest;
			public GameObject First;
			public string Prefab;
			public int RowIndex;
			public int Lowest = int.MaxValue;
		}

		private readonly Dictionary<(int, int, string), Run> _runs = new Dictionary<(int, int, string), Run>();
		// A cell can hold a piece of each row (a wire crossing a pipe): by row and cell.
		private readonly Dictionary<(int, int), int> _runOfCell = new Dictionary<(int, int), int>();

		public override string Name => "networks";

		public override bool Produces(string category) =>
			category == ScannerTaxonomy.Categories.Networks || category == ScannerTaxonomy.Categories.Automation;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			int worldId = TileScan.WorldId;
			_runs.Clear();
			_runOfCell.Clear();
			for (int r = 0; r < ScannerNetworks.Rows.Length; r++) {
				var row = ScannerNetworks.Rows[r];
				if (!request.Wants(row.Category, row.Subcategory)) continue;
				int rowIndex = r;
				ScannerNetworks.Pieces(row.Type, worldId, (cell, go, networkId) => {
					string prefab = go.GetComponent<global::Building>().Def.PrefabID;
					var key = (rowIndex, networkId, prefab);
					if (!_runs.TryGetValue(key, out var run)) {
						run = new Run { Id = _runs.Count + 1, Nearest = new NearestCells(request), First = go, Prefab = prefab, RowIndex = rowIndex };
						_runs[key] = run;
					}
					run.Count++;
					run.Nearest.Offer(cell);
					if (cell < run.Lowest) run.Lowest = cell;
					_runOfCell[(rowIndex, cell)] = run.Id;
				});
			}
			ScanProbe.Mark("networks.pieces");
			foreach (var run in _runs.Values) {
				var row = ScannerNetworks.Rows[run.RowIndex];
				var entry = Entry(row.Category, row.Subcategory, run.First.GetComponent<KSelectable>().GetName(),
					new ScanKey("net", run.RowIndex, run.Lowest, run.Prefab));
				entry.Count = run.Count;
				entry.Tag = run.Id;
				entry.Data = run;
				run.Nearest.Apply(entry);
				into.Add(entry);
			}
		}

		public override bool Covers(ScanEntry entry, ScanPos position) =>
			_runOfCell.TryGetValue((((Run)entry.Data).RowIndex, TileScan.Cell(position)), out int id) && id == entry.Tag;
	}
}
