using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Scanner.Core;
using UnityEngine;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>
	/// Zones > Orders: what the player has ordered and the duplicants have not
	/// done yet. How each order is recognised is <see cref="Orders"/>'s; this
	/// source finds the candidates in the game's own lists and layer maps and
	/// groups them.
	///
	/// - Dig, mop, sweep and disinfect: contiguous cells of one kind, each kind on
	///   its own, so a cell with dig and mop is in both. Dig and mop name what they
	///   take ("dig Sandstone"), or "mixed".
	/// - Build, replace, deconstruct, harvest and uproot: contiguous cells of one
	///   kind of building or plant. A cell counts for the first of these it has,
	///   in that order, and a building over several cells counts once.
	/// - Attack, capture and empty pipe: one entry each, where the thing is now.
	/// </summary>
	internal sealed class OrderSource: SourceBase {
		private const int Constructable = 1, Deconstruct = 2, Disinfect = 4;

		private static readonly OrderType[] BoxTypes = { Orders.Dig, Orders.Mop, Orders.Sweep, Orders.Disinfect };
		private static readonly OrderType[] SameTypes = { Orders.Build, Orders.Replace, Orders.Deconstruct, Orders.Harvest, Orders.Uproot };

		private sealed class Order {
			public OrderType Type;
			public string Target;
		}

		private readonly CellSetFlood[] _boxFloods = { new CellSetFlood(), new CellSetFlood(), new CellSetFlood(), new CellSetFlood() };
		private readonly Dictionary<int, int>[] _boxCells = {
			new Dictionary<int, int>(), new Dictionary<int, int>(), new Dictionary<int, int>(), new Dictionary<int, int>(),
		};
		private readonly CellSetFlood _sameFlood = new CellSetFlood();
		private readonly Dictionary<int, int> _sameCells = new Dictionary<int, int>();
		private readonly Dictionary<int, GameObject> _sameObjects = new Dictionary<int, GameObject>();
		private readonly Dictionary<(int, string), int> _sameKeys = new Dictionary<(int, string), int>();
		private readonly List<(int Type, string Prefab)> _sameKinds = new List<(int, string)>();
		private readonly Dictionary<GameObject, int> _flags = new Dictionary<GameObject, int>();
		private readonly HashSet<GameObject> _complete = new HashSet<GameObject>();
		private readonly List<BuildingComplete> _buildings = new List<BuildingComplete>();
		private readonly HashSet<GameObject> _distinct = new HashSet<GameObject>();
		private readonly Dictionary<(OrderType, string), string> _names = new Dictionary<(OrderType, string), string>();
		private readonly List<Pickupable> _pickupables = new List<Pickupable>();

		public override string Name => "orders";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Zones;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			if (!request.Wants(ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Orders)) return;
			int worldId = TileScan.WorldId;
			_flags.Clear();
			_names.Clear();
			_complete.Clear();
			_buildings.Clear();
			Components.BuildingCompletes.GetWorldItems(_buildings, worldId);
			foreach (var building in _buildings) _complete.Add(building.gameObject);
			_pickupables.Clear();
			Components.Pickupables.GetWorldItems(_pickupables, worldId);
			ScanProbe.Mark("orders.lists");
			ScanBoxOrders(request, worldId, into);
			ScanProbe.Mark("orders.box.flood");
			ScanSameTypeOrders(request, worldId, into);
			ScanProbe.Mark("orders.same.flood");
			ScanSingleOrders(worldId, into);
			ScanProbe.Mark("orders.single");
		}

		// ---- dig, mop, sweep, disinfect ----

		private void ScanBoxOrders(ScanRequest request, int worldId, List<ScanEntry> into) {
			foreach (var cells in _boxCells) cells.Clear();
			foreach (var diggable in Components.Diggables.Items) {
				int cell = TileScan.CellOf(diggable.gameObject);
				if (TileScan.Seen(cell, worldId)) _boxCells[0][cell] = 1;
			}
			foreach (var pair in TileScan.Objects((int)ObjectLayer.MopPlacer, worldId)) {
				if (pair.Value.GetComponent<Moppable>() != null)
					_boxCells[1][pair.Key] = 1;
			}
			foreach (var pickupable in _pickupables) {
				var go = pickupable.gameObject;
				bool sweep = Orders.IsMarkedForSweep(go);
				bool disinfect = Orders.IsMarkedForDisinfect(go);
				if (!sweep && !disinfect) continue;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				if (sweep) _boxCells[2][cell] = 1;
				if (disinfect) _boxCells[3][cell] = 1;
			}
			foreach (int layer in new[] { (int)ObjectLayer.Building, (int)ObjectLayer.FoundationTile }) {
				foreach (var pair in TileScan.Objects(layer, worldId)) {
					if (FlagsOf(pair.Value, Disinfect) != 0)
						_boxCells[3][pair.Key] = 1;
				}
			}
			ScanProbe.Mark("orders.box.collect");
			for (int i = 0; i < BoxTypes.Length; i++) {
				var type = BoxTypes[i];
				_boxFloods[i].Run(request, _boxCells[i], (run, cells) => {
					string target = BoxTarget(type, cells);
					var order = new Order { Type = type, Target = target };
					var entry = RunEntry(run, ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Orders,
						Grouped(type, target), new ScanKey("order", (int)type.Kind, run.Start));
					entry.Data = order;
					into.Add(entry);
				});
			}
		}

		// What a dig or mop run takes, or "mixed"; null for sweep and disinfect.
		private static string BoxTarget(OrderType type, List<int> cells) {
			if (type != Orders.Dig && type != Orders.Mop) return null;
			string first = null;
			foreach (int cell in cells) {
				string name = type == Orders.Dig ? Orders.DigTargetName(cell) : Grid.Element[cell].name;
				if (first == null) first = name;
				else if (first != name) return STRINGS.ONIACCESS.SCANNER.MIXED;
			}
			return first;
		}

		// ---- build, replace, deconstruct, harvest, uproot ----

		private void ScanSameTypeOrders(ScanRequest request, int worldId, List<ScanEntry> into) {
			_sameCells.Clear();
			_sameObjects.Clear();
			_sameKeys.Clear();
			_sameKinds.Clear();
			foreach (int layer in Orders.BuildingLayers)
				foreach (var pair in TileScan.Objects(layer, worldId))
					if (Open(pair.Key) && FlagsOf(pair.Value, Constructable) != 0) Claim(0, pair.Key, pair.Value, worldId);
			foreach (int layer in Orders.ReplacementLayers)
				foreach (var pair in TileScan.Objects(layer, worldId))
					if (Open(pair.Key) && pair.Value.GetComponent<global::Constructable>() != null) Claim(1, pair.Key, pair.Value, worldId);
			foreach (int layer in Orders.BuildingLayers)
				foreach (var pair in TileScan.Objects(layer, worldId))
					if (Open(pair.Key) && FlagsOf(pair.Value, Deconstruct) != 0) Claim(2, pair.Key, pair.Value, worldId);
			foreach (var harvest in Components.HarvestDesignatables.Items)
				if (harvest.MarkedForHarvest) Claim(3, TileScan.CellOf(harvest.gameObject), harvest.gameObject, worldId);
			foreach (var uproot in Components.Uprootables.Items)
				if (uproot.IsMarkedForUproot) Claim(4, TileScan.CellOf(uproot.gameObject), uproot.gameObject, worldId);

			ScanProbe.Mark("orders.same.collect");
			_sameFlood.Run(request, _sameCells, (run, cells) => {
				var kind = _sameKinds[run.Key - 1];
				var type = SameTypes[kind.Type];
				_distinct.Clear();
				foreach (int cell in cells) _distinct.Add(_sameObjects[cell]);
				string target = _sameObjects[run.Start].GetComponent<KSelectable>().GetName();
				var entry = RunEntry(run, ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Orders,
					Grouped(type, target), new ScanKey("order", (int)type.Kind, run.Start, kind.Prefab));
				entry.Count = _distinct.Count;
				entry.Data = new Order { Type = type, Target = target };
				into.Add(entry);
			});
		}

		// A cell no order of these kinds has taken yet.
		private bool Open(int cell) => !_sameCells.ContainsKey(cell);

		private void Claim(int typeIndex, int cell, GameObject go, int worldId) {
			if (_sameCells.ContainsKey(cell) || !TileScan.Seen(cell, worldId)) return;
			string prefab = Orders.SameTypeKey(new OrderHit(SameTypes[typeIndex], go));
			if (!_sameKeys.TryGetValue((typeIndex, prefab), out int key)) {
				_sameKinds.Add((typeIndex, prefab));
				key = _sameKinds.Count;
				_sameKeys[(typeIndex, prefab)] = key;
			}
			_sameCells[cell] = key;
			_sameObjects[cell] = go;
		}

		// What an object on a building layer carries, each read at most once per
		// object per scan, and only when asked: the walk over the building layers
		// meets every piece of every building, most of them complete and unmarked.
		// A complete building is never a construction site, and only a complete
		// one can be marked for deconstruction.
		private int FlagsOf(GameObject go, int flag) {
			_flags.TryGetValue(go, out int packed);
			int known = packed >> 8, flags = packed & 0xff;
			if ((known & flag) == 0) {
				known |= flag;
				bool complete = _complete.Contains(go);
				bool on;
				switch (flag) {
					case Constructable:
						on = !complete && go.GetComponent<global::Constructable>() != null;
						break;
					case Deconstruct: {
						var deconstructable = complete ? go.GetComponent<Deconstructable>() : null;
						on = deconstructable != null && deconstructable.IsMarkedForDeconstruction();
						break;
					}
					default:
						on = Orders.IsMarkedForDisinfect(go);
						break;
				}
				if (on) flags |= flag;
				_flags[go] = (known << 8) | flags;
			}
			return flags & flag;
		}

		// ---- attack, capture, empty pipe ----

		private void ScanSingleOrders(int worldId, List<ScanEntry> into) {
			foreach (var faction in Components.PlayerTargeted.Items) {
				if (faction == null || !faction.IsPlayerTargeted()) continue;
				AddSingle(Orders.Attack, faction.gameObject, TileScan.CellOf(faction.gameObject), worldId, into);
			}
			foreach (var capturable in Components.Capturables.Items) {
				if (!capturable.IsMarkedForCapture) continue;
				AddSingle(Orders.Capture, capturable.gameObject, TileScan.CellOf(capturable.gameObject), worldId, into);
			}
			foreach (var network in UtilityNetworks.Conduits) {
				foreach (var pair in TileScan.Objects((int)network.LineLayer, worldId))
					if (Orders.IsMarkedForEmptying(pair.Value)) AddSingle(Orders.EmptyPipe, pair.Value, pair.Key, worldId, into);
			}
		}

		private void AddSingle(OrderType type, GameObject go, int cell, int worldId, List<ScanEntry> into) {
			if (!TileScan.Seen(cell, worldId)) return;
			string target = go.GetComponent<KSelectable>().GetName();
			var entry = Entry(ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Orders,
				Grouped(type, target), new ScanKey("order", (int)type.Kind, go.GetInstanceID())).At(TileScan.Pos(cell));
			entry.Data = new Order { Type = type, Target = target };
			into.Add(entry);
		}

		// ---- names ----

		// What orders are grouped by, made once per scan for each order and target:
		// most runs share them.
		private string Grouped(OrderType type, string target) {
			var key = (type, target);
			if (!_names.TryGetValue(key, out string name)) {
				name = ItemName(type, target);
				_names[key] = name;
			}
			return name;
		}

		// What orders are grouped by: "dig Sandstone", "sweep".
		private static string ItemName(OrderType type, string target) =>
			string.IsNullOrEmpty(target) ? type.Label : string.Format((string)STRINGS.ONIACCESS.SCANNER.ORDER_LABEL, type.Label, target);

		public override string FormatName(ScanEntry entry) {
			var order = (Order)entry.Data;
			if (entry.Count <= 1) return ItemName(order.Type, order.Target);
			return string.IsNullOrEmpty(order.Target)
				? string.Format((string)STRINGS.ONIACCESS.SCANNER.ORDER_CLUSTER_COUNT, entry.Count, order.Type.Label)
				: string.Format((string)STRINGS.ONIACCESS.SCANNER.ORDER_CLUSTER_LABEL, entry.Count, order.Type.Label, order.Target);
		}

		public override bool Covers(ScanEntry entry, ScanPos position) {
			var order = (Order)entry.Data;
			int cell = TileScan.Cell(position);
			for (int i = 0; i < BoxTypes.Length; i++)
				if (BoxTypes[i] == order.Type) return _boxFloods[i].ClusterAt(cell) == entry.Tag;
			for (int i = 0; i < SameTypes.Length; i++)
				if (SameTypes[i] == order.Type) return _sameFlood.ClusterAt(cell) == entry.Tag;
			return false;
		}
	}
}
