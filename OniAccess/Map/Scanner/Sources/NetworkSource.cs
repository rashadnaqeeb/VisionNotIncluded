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

		/// <summary>A line piece: where it is, the building it is, and the id of the network it is on.</summary>
		public struct Piece {
			public int Cell;
			public global::Building Building;
			public int NetworkId;
		}

		/// <summary>
		/// Every seen line piece of a network on the active world, from the game's
		/// map of the line layer, with the id of the network it is on. Only
		/// utility buildings count: the game also registers buildings at their
		/// power ports on the wire layer.
		/// </summary>
		public static void Pieces(UtilityType type, int worldId, List<Piece> into) {
			var manager = type.Manager;
			foreach (var pair in Grid.ObjectLayers[(int)type.LineLayer]) {
				int cell = pair.Key;
				if (pair.Value == null || !TileScan.Seen(cell, worldId)) continue;
				var building = pair.Value.GetComponent<global::Building>();
				if (building == null || !building.Def.isUtility) continue;
				var network = manager.GetNetworkForCell(cell);
				if (network == null) continue;
				into.Add(new Piece { Cell = cell, Building = building, NetworkId = network.id });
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
		// The pieces of one kind on one network. Kept and used again by the next scan.
		private sealed class Run {
			public int Id;
			public int Count;
			public NearestCells Nearest;
			public global::Building First;
			public BuildingDef Def;
			public int RowIndex;
			public int NetworkId;
			public int Lowest;
			/// <summary>The next kind of piece on the same network.</summary>
			public Run NextKind;
		}

		// The runs of this scan in the order they were found, and the first run
		// of each network by its row and id.
		private readonly List<Run> _runs = new List<Run>();
		private int _runsUsed, _runsWritten;
		private readonly Dictionary<long, Run> _byNetwork = new Dictionary<long, Run>();
		private readonly List<ScannerNetworks.Piece> _pieces = new List<ScannerNetworks.Piece>();

		public override string Name => "networks";

		public override bool Produces(string category) =>
			category == ScannerTaxonomy.Categories.Networks || category == ScannerTaxonomy.Categories.Automation;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			int worldId = TileScan.WorldId;
			_runsUsed = 0;
			_byNetwork.Clear();
			for (int r = 0; r < ScannerNetworks.Rows.Length; r++) {
				var row = ScannerNetworks.Rows[r];
				if (!request.Wants(row.Category, row.Subcategory)) continue;
				_pieces.Clear();
				ScannerNetworks.Pieces(row.Type, worldId, _pieces);
				for (int i = 0; i < _pieces.Count; i++) {
					var piece = _pieces[i];
					var run = RunOf(r, piece.NetworkId, piece.Building, request);
					run.Count++;
					run.Nearest.Offer(piece.Cell);
					if (piece.Cell < run.Lowest) run.Lowest = piece.Cell;
				}
			}
			_pieces.Clear();
			ScanProbe.Mark("networks.pieces");
			for (int i = 0; i < _runsUsed; i++) {
				var run = _runs[i];
				var row = ScannerNetworks.Rows[run.RowIndex];
				var entry = Entry(row.Category, row.Subcategory, run.First.GetComponent<KSelectable>().GetName(),
					new ScanKey("net", run.RowIndex, run.Lowest, run.Def.PrefabID));
				entry.Count = run.Count;
				entry.Tag = run.Id;
				entry.Data = run;
				run.Nearest.Apply(entry);
				into.Add(entry);
			}
			// The runs this scan did not use let go of the buildings a larger scan before gave them.
			for (int i = _runsUsed; i < _runsWritten; i++) {
				_runs[i].First = null;
				_runs[i].Def = null;
				_runs[i].NextKind = null;
			}
			_runsWritten = _runsUsed;
		}

		// The run a piece belongs to: by its network, then by its kind (a prefab
		// has one definition, so the definition tells the kinds apart).
		private Run RunOf(int rowIndex, int networkId, global::Building building, ScanRequest request) {
			long key = ((long)rowIndex << 32) | (uint)networkId;
			_byNetwork.TryGetValue(key, out var first);
			var def = building.Def;
			for (var known = first; known != null; known = known.NextKind)
				if (ReferenceEquals(known.Def, def)) return known;
			if (_runsUsed == _runs.Count) _runs.Add(new Run());
			var run = _runs[_runsUsed++];
			if (_runsUsed > _runsWritten) _runsWritten = _runsUsed;
			run.Id = _runsUsed;
			run.Count = 0;
			run.Nearest = new NearestCells(request);
			run.First = building;
			run.Def = def;
			run.RowIndex = rowIndex;
			run.NetworkId = networkId;
			run.Lowest = int.MaxValue;
			run.NextKind = null;
			if (first == null) {
				_byNetwork[key] = run;
			} else {
				while (first.NextKind != null) first = first.NextKind;
				first.NextKind = run;
			}
			return run;
		}

		// Whether the place holds a piece of the run: asked of the game as it is
		// now, which is as the scan of this key found it.
		public override bool Covers(ScanEntry entry, ScanPos position) {
			var run = (Run)entry.Data;
			var type = ScannerNetworks.Rows[run.RowIndex].Type;
			int cell = TileScan.Cell(position);
			if (!TileScan.Seen(cell, TileScan.WorldId)) return false;
			var go = Grid.Objects[cell, (int)type.LineLayer];
			if (go == null) return false;
			var building = go.GetComponent<global::Building>();
			if (building == null || !ReferenceEquals(building.Def, run.Def) || !building.Def.isUtility) return false;
			var network = type.Manager.GetNetworkForCell(cell);
			return network != null && network.id == run.NetworkId;
		}
	}
}
