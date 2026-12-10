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
		private const int DigCells = 0, MopCells = 1, SweepCells = 2, DisinfectCells = 3;

		private readonly CellSetFlood[] _boxFloods = { new CellSetFlood(), new CellSetFlood(), new CellSetFlood(), new CellSetFlood() };
		private readonly Dictionary<int, int>[] _boxCells = {
			new Dictionary<int, int>(), new Dictionary<int, int>(), new Dictionary<int, int>(), new Dictionary<int, int>(),
		};
		private readonly CellSetFlood _sameFlood = new CellSetFlood();
		private readonly Dictionary<int, int> _sameCells = new Dictionary<int, int>();
		private readonly Dictionary<int, GameObject> _sameObjects = new Dictionary<int, GameObject>();
		private readonly Dictionary<(int, string), int> _sameKeys = new Dictionary<(int, string), int>();
		private readonly List<(int Type, string Prefab)> _sameKinds = new List<(int, string)>();
		// By a game object's instance id: what it carries, and whether it is a finished building.
		private readonly Dictionary<int, int> _flags = new Dictionary<int, int>();
		private readonly HashSet<int> _complete = new HashSet<int>();
		private readonly List<KeyValuePair<int, GameObject>> _marked = new List<KeyValuePair<int, GameObject>>();
		private readonly HashSet<GameObject> _distinct = new HashSet<GameObject>();
		private readonly Dictionary<(OrderType, string), string> _names = new Dictionary<(OrderType, string), string>();
		// Whether things of a prefab can be disinfected, as asked on this scan: by
		// the low byte of the prefab tag's hash, the prefab last asked there and its answer.
		private readonly Tag[] _askedPrefab = new Tag[256];
		private readonly bool[] _disinfectable = new bool[256];
		private readonly DebrisRouter.Memo _kinds = new DebrisRouter.Memo();
		private readonly System.Action<FloodCluster, List<int>> _onBoxRun, _onSameRun;
		// What the flood callbacks are adding to, and for a box order, of which kind.
		private List<ScanEntry> _into;
		private OrderType _boxType;

		public OrderSource() {
			_onBoxRun = OnBoxRun;
			_onSameRun = OnSameRun;
		}

		public override string Name => "orders";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Zones;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			if (!request.Wants(ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Orders)) return;
			int worldId = TileScan.WorldId;
			_into = into;
			_flags.Clear();
			_names.Clear();
			_complete.Clear();
			// Every finished building of the game: only those met on this world's layers are asked about.
			foreach (var building in Components.BuildingCompletes.Items) _complete.Add(building.gameObject.GetInstanceID());
			ScanProbe.Mark("orders.lists");
			CollectBoxOrders(worldId);
			ScanProbe.Mark("orders.box.collect");
			CollectSameTypeOrders(worldId);
			ScanProbe.Mark("orders.same.collect");
			for (int i = 0; i < BoxTypes.Length; i++) {
				_boxType = BoxTypes[i];
				_boxFloods[i].Run(request, _boxCells[i], _onBoxRun);
			}
			ScanProbe.Mark("orders.box.flood");
			_sameFlood.Run(request, _sameCells, _onSameRun);
			ScanProbe.Mark("orders.same.flood");
			ScanSingleOrders(worldId, into);
			ScanProbe.Mark("orders.single");
			_into = null;
			// The game's objects were needed for the scan only.
			_sameObjects.Clear();
			_distinct.Clear();
		}

		// ---- dig, mop, sweep, disinfect ----

		// The cells of each kind, but for the disinfect orders on buildings, which
		// the walk over the building layers finds (CollectSameTypeOrders).
		private void CollectBoxOrders(int worldId) {
			foreach (var cells in _boxCells) cells.Clear();
			foreach (var diggable in Components.Diggables.Items) {
				// A dig order stays where it was placed: the cell it holds is the cell it is at.
				int cell = diggable.GetCell();
				if (TileScan.Seen(cell, worldId)) _boxCells[DigCells][cell] = 1;
			}
			foreach (var pair in TileScan.Objects((int)ObjectLayer.MopPlacer, worldId)) {
				if (pair.Value.GetComponent<Moppable>() != null)
					_boxCells[MopCells][pair.Key] = 1;
			}
			// Every pickupable of the game, which on a packed map is hundreds of
			// thousands, so each is first asked what costs next to nothing. A thing
			// marked for sweeping carries the Garbage tag, and every pickupable has
			// the clearable the mark is made on. Whether a thing can be
			// disinfected at all is asked of the first of each prefab on this scan,
			// and taken to hold for the others: the game gives that part to
			// buildings only, when it makes the prefab.
			System.Array.Clear(_askedPrefab, 0, _askedPrefab.Length);
			_kinds.Clear();
			var pickupables = Components.Pickupables.Items;
			for (int i = 0; i < pickupables.Count; i++) {
				var pickupable = pickupables[i];
				var prefab = pickupable.KPrefabID;
				bool sweep = (_kinds.Kinds(prefab) & DebrisRouter.Garbage) != 0 && pickupable.Clearable != null;
				int slot = prefab.PrefabTag.GetHash() & 255;
				if (_askedPrefab[slot] != prefab.PrefabTag) {
					_askedPrefab[slot] = prefab.PrefabTag;
					_disinfectable[slot] = pickupable.GetComponent<Disinfectable>() != null;
				}
				bool disinfectable = _disinfectable[slot];
				bool disinfect = disinfectable && Orders.IsMarkedForDisinfect(pickupable.gameObject);
				if (!sweep && !disinfect) continue;
				int cell = TileScan.CellOf(pickupable);
				if (!TileScan.Seen(cell, worldId)) continue;
				if (sweep) _boxCells[SweepCells][cell] = 1;
				if (disinfect) _boxCells[DisinfectCells][cell] = 1;
			}
		}

		private void OnBoxRun(FloodCluster run, List<int> cells) {
			var type = _boxType;
			string target = BoxTarget(type, cells);
			var entry = RunEntry(run, ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Orders,
				Grouped(type, target), new ScanKey(OrderKey, (int)type.Kind, run.Start));
			entry.Data = target;
			_into.Add(entry);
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

		// The building layers hold every piece of every building, so they are
		// walked once, and each thing on them is asked once for all it carries: a
		// construction site claims its cell at once, a building marked for
		// deconstruction is kept for its turn after the replacements, and one
		// marked for disinfection gives its cell to that box order.
		private void CollectSameTypeOrders(int worldId) {
			_sameCells.Clear();
			_sameObjects.Clear();
			_sameKeys.Clear();
			_sameKinds.Clear();
			_marked.Clear();
			foreach (int layer in Orders.BuildingLayers) {
				bool disinfects = layer == (int)ObjectLayer.Building || layer == (int)ObjectLayer.FoundationTile;
				int asked = disinfects ? Constructable | Deconstruct | Disinfect : Constructable | Deconstruct;
				foreach (var pair in TileScan.Objects(layer, worldId)) {
					int flags = FlagsOf(pair.Value, asked);
					if ((flags & Constructable) != 0 && Open(pair.Key)) Claim(0, pair.Key, pair.Value, worldId);
					if ((flags & Deconstruct) != 0) _marked.Add(pair);
					if ((flags & Disinfect) != 0) _boxCells[DisinfectCells][pair.Key] = 1;
				}
			}
			foreach (int layer in Orders.ReplacementLayers)
				foreach (var pair in TileScan.Objects(layer, worldId))
					if (Open(pair.Key) && pair.Value.GetComponent<global::Constructable>() != null) Claim(1, pair.Key, pair.Value, worldId);
			foreach (var pair in _marked)
				if (Open(pair.Key)) Claim(2, pair.Key, pair.Value, worldId);
			_marked.Clear();
			foreach (var harvest in Components.HarvestDesignatables.Items)
				if (harvest.MarkedForHarvest) Claim(3, TileScan.CellOf(harvest.gameObject), harvest.gameObject, worldId);
			foreach (var uproot in Components.Uprootables.Items)
				if (uproot.IsMarkedForUproot) Claim(4, TileScan.CellOf(uproot.gameObject), uproot.gameObject, worldId);
		}

		private void OnSameRun(FloodCluster run, List<int> cells) {
			var kind = _sameKinds[run.Key - 1];
			var type = SameTypes[kind.Type];
			_distinct.Clear();
			foreach (int cell in cells) _distinct.Add(_sameObjects[cell]);
			string target = _sameObjects[run.Start].GetComponent<KSelectable>().GetName();
			var entry = RunEntry(run, ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Orders,
				Grouped(type, target), new ScanKey(OrderKey, (int)type.Kind, run.Start, kind.Prefab));
			entry.Count = _distinct.Count;
			entry.Data = target;
			_into.Add(entry);
			_distinct.Clear();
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

		// Which of the things asked about an object on a building layer carries,
		// each read at most once per object per scan, and only when asked: the
		// walk over the building layers meets every piece of every building, most
		// of them complete and unmarked. A complete building is never a
		// construction site, and only a complete one can be marked for
		// deconstruction.
		private int FlagsOf(GameObject go, int asked) {
			int id = go.GetInstanceID();
			_flags.TryGetValue(id, out int packed);
			int known = packed >> 8, flags = packed & 0xff;
			int unknown = asked & ~known;
			if (unknown != 0) {
				bool complete = _complete.Contains(id);
				if ((unknown & Constructable) != 0 && !complete && go.GetComponent<global::Constructable>() != null)
					flags |= Constructable;
				if ((unknown & Deconstruct) != 0 && complete) {
					var deconstructable = go.GetComponent<Deconstructable>();
					if (deconstructable != null && deconstructable.IsMarkedForDeconstruction()) flags |= Deconstruct;
				}
				if ((unknown & Disinfect) != 0 && Orders.IsMarkedForDisinfect(go)) flags |= Disinfect;
				_flags[id] = ((known | unknown) << 8) | flags;
			}
			return flags & asked;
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
				Grouped(type, target), new ScanKey(OrderKey, (int)type.Kind, go.GetInstanceID())).At(TileScan.Pos(cell));
			entry.Data = target;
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

		// An order's entry holds its kind in its key and what it takes as its data.
		private const string OrderKey = "order";

		private static OrderType TypeOf(ScanEntry entry) => Orders.Of((OrderKind)entry.Key.A);

		public override string FormatName(ScanEntry entry) {
			var type = TypeOf(entry);
			string target = (string)entry.Data;
			if (entry.Count <= 1) return ItemName(type, target);
			return string.IsNullOrEmpty(target)
				? string.Format((string)STRINGS.ONIACCESS.SCANNER.ORDER_CLUSTER_COUNT, entry.Count, type.Label)
				: string.Format((string)STRINGS.ONIACCESS.SCANNER.ORDER_CLUSTER_LABEL, entry.Count, type.Label, target);
		}

		public override bool Covers(ScanEntry entry, ScanPos position) {
			var type = TypeOf(entry);
			int cell = TileScan.Cell(position);
			for (int i = 0; i < BoxTypes.Length; i++)
				if (BoxTypes[i] == type) return _boxFloods[i].ClusterAt(cell) == entry.Tag;
			for (int i = 0; i < SameTypes.Length; i++)
				if (SameTypes[i] == type) return _sameFlood.ClusterAt(cell) == entry.Tag;
			return false;
		}
	}
}
