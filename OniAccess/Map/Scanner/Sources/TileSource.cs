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
		private readonly Dictionary<GameObject, string> _prefabOf = new Dictionary<GameObject, string>();
		private readonly Dictionary<string, int> _prefabKeys = new Dictionary<string, int>();
		private readonly List<string> _prefabs = new List<string>();

		public override string Name => "tiles";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Solids;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			if (!request.Wants(ScannerTaxonomy.Categories.Solids, ScannerTaxonomy.Subcategories.Tiles)) return;
			int worldId = TileScan.WorldId;
			_keys.Clear();
			_objects.Clear();
			_prefabOf.Clear();
			_prefabKeys.Clear();
			_prefabs.Clear();
			foreach (int layer in Layers) {
				foreach (var pair in TileScan.Objects(layer, worldId)) {
					int cell = pair.Key;
					if (_keys.ContainsKey(cell)) continue;
					string prefab = PlainTile(pair.Value);
					if (prefab == null) continue;
					if (!_prefabKeys.TryGetValue(prefab, out int key)) {
						_prefabs.Add(prefab);
						key = _prefabs.Count;
						_prefabKeys[prefab] = key;
					}
					_keys[cell] = key;
					_objects[cell] = pair.Value;
				}
			}
			ScanProbe.Mark("tiles.collect");
			_flood.Run(request, _keys, (run, cells) => {
				string name = _objects[run.Start].GetComponent<KSelectable>().GetName();
				var entry = RunEntry(run, ScannerTaxonomy.Categories.Solids, ScannerTaxonomy.Subcategories.Tiles,
					name, new ScanKey("tile", run.Start, 0, _prefabs[run.Key - 1]));
				into.Add(entry);
			});
		}

		// The prefab of a plain tile, or null for anything else on the layer.
		private string PlainTile(GameObject go) {
			if (_prefabOf.TryGetValue(go, out string prefab)) return prefab;
			var building = go.GetComponent<global::Building>();
			prefab = building != null && building.Def.isKAnimTile && !building.Def.isUtility ? building.Def.PrefabID : null;
			_prefabOf[go] = prefab;
			return prefab;
		}

		public override bool Covers(ScanEntry entry, ScanPos position) => _flood.ClusterAt(TileScan.Cell(position)) == entry.Tag;
	}
}
