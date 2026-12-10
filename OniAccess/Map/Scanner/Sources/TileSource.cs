using System.Collections.Generic;
using OniAccess.Map.Scanner.Core;
using UnityEngine;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>
	/// Solids > Tiles: contiguous built tiles of one kind, named by the tile's
	/// own name. Read from the game's map of the FoundationTile and LadderTile
	/// layers. Only plain tiles (<c>isKAnimTile</c>, not a utility) are here:
	/// doors, farm tiles, ladders and the other functional tiles share the layer
	/// and are listed as buildings.
	/// </summary>
	internal sealed class TileSource: SourceBase {
		private static readonly int[] Layers = { (int)ObjectLayer.FoundationTile, (int)ObjectLayer.LadderTile };

		private readonly CellSetFlood _flood = new CellSetFlood();
		private readonly Dictionary<int, int> _keys = new Dictionary<int, int>();
		private readonly Dictionary<int, GameObject> _objects = new Dictionary<int, GameObject>();
		// The kinds of tile met on this scan; a cell's key is its kind's place here, from 1.
		private readonly List<BuildingDef> _kinds = new List<BuildingDef>();
		private readonly System.Action<FloodCluster, List<int>> _onRun;
		private List<ScanEntry> _into;

		public TileSource() {
			_onRun = OnRun;
		}

		public override string Name => "tiles";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Solids;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			if (!request.Wants(ScannerTaxonomy.Categories.Solids, ScannerTaxonomy.Subcategories.Tiles)) return;
			int worldId = TileScan.WorldId;
			_keys.Clear();
			_objects.Clear();
			_kinds.Clear();
			BuildingDef lastKind = null;
			int lastKey = 0;
			foreach (int layer in Layers) {
				foreach (var pair in TileScan.Objects(layer, worldId)) {
					int cell = pair.Key;
					if (_keys.ContainsKey(cell)) continue;
					// A plain tile, and nothing else on the layer.
					var building = pair.Value.GetComponent<global::Building>();
					if (building == null) continue;
					var def = building.Def;
					if (!def.isKAnimTile || def.isUtility) continue;
					if (!ReferenceEquals(def, lastKind)) {
						lastKind = def;
						lastKey = _kinds.IndexOf(def) + 1;
						if (lastKey == 0) {
							_kinds.Add(def);
							lastKey = _kinds.Count;
						}
					}
					_keys[cell] = lastKey;
					_objects[cell] = pair.Value;
				}
			}
			ScanProbe.Mark("tiles.collect");
			_into = into;
			_flood.Run(request, _keys, _onRun);
			_into = null;
			// The game's objects were needed for the scan only.
			_objects.Clear();
			_kinds.Clear();
		}

		private void OnRun(FloodCluster run, List<int> cells) {
			string name = _objects[run.Start].GetComponent<KSelectable>().GetName();
			_into.Add(RunEntry(run, ScannerTaxonomy.Categories.Solids, ScannerTaxonomy.Subcategories.Tiles,
				name, new ScanKey("tile", run.Start, 0, _kinds[run.Key - 1].PrefabID)));
		}

		public override bool Covers(ScanEntry entry, ScanPos position) => _flood.ClusterAt(TileScan.Cell(position)) == entry.Tag;
	}
}
