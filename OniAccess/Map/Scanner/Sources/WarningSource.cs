using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.ConduitTracking;
using OniAccess.Map.Scanner.Core;
using UnityEngine;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>
	/// Warnings: problems a sighted player spots by their red icons. Most are the
	/// game's own status items on buildings, critters and plants. The rest are
	/// faults of a whole network the game shows no status for (Flow Conflict, an
	/// overloaded circuit, mixed wire ratings, a dead battery, a pipe network
	/// nothing drains).
	///
	/// A status on a wire, pipe or rail piece is grouped per network, so a long
	/// run reads as one entry; a network fault is one entry per network. Every
	/// warning is tested on each key, and its words are read when spoken: the
	/// game's own words for this instance, with its details filled in.
	///
	/// What a scan needs to work with (the warnings, the cells of each network,
	/// the tables) is kept and used again by the next scan, so a key makes no
	/// garbage. None of it is read before the scan has filled it anew.
	/// </summary>
	internal sealed class WarningSource: SourceBase {
		private enum What {
			/// <summary>A status on one thing.</summary>
			Status,
			/// <summary>A status on the line pieces of one network.</summary>
			LineStatus,
			DeadBattery,
			Overloaded,
			MixedWires,
			/// <summary>A fault of a pipe or rail network, under a name of its own.</summary>
			Line,
		}

		// What an entry needs to word itself when it is spoken.
		private sealed class Warning {
			public What What;
			public GameObject Thing;
			public StatusItem Status;
			public int Layer;
			public string Name;
			public List<int> Cells;
			public ScanEntry Entry;
		}

		// The seen cells of one network.
		private sealed class Net {
			public int Id;
			public readonly List<int> Cells = new List<int>();
		}

		private readonly List<Warning> _warnings = new List<Warning>();
		private int _warningsUsed, _warningsWritten;
		private readonly List<List<int>> _cellLists = new List<List<int>>();
		private int _cellListsUsed;
		private readonly List<Net> _netPool = new List<Net>();
		private int _netsUsed;
		// Per row of ScannerNetworks: its networks in the order their first piece was found.
		private readonly List<Net>[] _networks = new List<Net>[ScannerNetworks.Rows.Length];
		private readonly Dictionary<int, Net> _netById = new Dictionary<int, Net>();
		private readonly List<ScannerNetworks.Piece> _pieces = new List<ScannerNetworks.Piece>();
		private static readonly List<Net> NoNetworks = new List<Net>();

		private readonly List<StatusItem> _found = new List<StatusItem>();
		private readonly Dictionary<(StatusItem, int, int), Warning> _lineGroups = new Dictionary<(StatusItem, int, int), Warning>();
		private readonly List<Warning> _lineOrder = new List<Warning>();
		private readonly Dictionary<StatusItem, string> _plainNames = new Dictionary<StatusItem, string>();
		// The ratings met on a circuit, in rising order, and beside each its wire's name.
		private readonly List<Wire.WattageRating> _ratings = new List<Wire.WattageRating>();
		private readonly List<string> _wireTypes = new List<string>();

		// The tables of the game they were made from; made again for another game.
		private Db _tablesOf;
		private Dictionary<StatusItem, string> _buildingStatuses, _lifeStatuses;
		// One bit per kind of notification the statuses of a table have: a status
		// of another kind is in neither table, which settles most without a lookup.
		private int _buildingKinds, _lifeKinds;

		public WarningSource() {
			for (int r = 0; r < _networks.Length; r++) _networks[r] = new List<Net>();
		}

		public override string Name => "warnings";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Warnings;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			const string warnings = ScannerTaxonomy.Categories.Warnings;
			if (!request.Wants(warnings)) return;
			int worldId = TileScan.WorldId;
			_warningsUsed = 0;
			_cellListsUsed = 0;
			_plainNames.Clear();
			Tables();
			ScanProbe.Mark("warnings.tables");
			CollectNetworkCells(worldId);
			ScanProbe.Mark("warnings.netcells");
			ScanBuildingStatuses(request, worldId, into);
			ScanProbe.Mark("warnings.buildings");
			if (request.Wants(warnings, ScannerTaxonomy.Subcategories.Living))
				ScanLifeStatuses(worldId, into);
			ScanProbe.Mark("warnings.life");
			ScanCircuits(request, into);
			ScanProbe.Mark("warnings.circuits");
			if (request.Wants(warnings, ScannerTaxonomy.Subcategories.Power))
				ScanBatteries(worldId, into);
			ScanProbe.Mark("warnings.batteries");
			ScanFlowNetworks(request, into);
			ScanProbe.Mark("warnings.flow");
			// The warnings this scan did not use are made blank: what a larger scan
			// before wrote in them (a game object since destroyed) is not kept alive.
			for (int i = _warningsUsed; i < _warningsWritten; i++) Blank(_warnings[i]);
			_warningsWritten = _warningsUsed;
		}

		private Warning NewWarning(What what) {
			if (_warningsUsed == _warnings.Count) _warnings.Add(new Warning());
			var warning = _warnings[_warningsUsed++];
			if (_warningsUsed > _warningsWritten) _warningsWritten = _warningsUsed;
			Blank(warning);
			warning.What = what;
			return warning;
		}

		private static void Blank(Warning warning) {
			warning.Thing = null;
			warning.Status = null;
			warning.Layer = 0;
			warning.Name = null;
			warning.Cells = null;
			warning.Entry = null;
		}

		private List<int> NewCellList() {
			if (_cellListsUsed == _cellLists.Count) _cellLists.Add(new List<int>());
			var cells = _cellLists[_cellListsUsed++];
			cells.Clear();
			return cells;
		}

		// ---- status items ----

		// The tables hold the game's own status items, so they are made from the
		// game's database, and made again when that is another one (another game
		// loaded): a table kept from the game before would match nothing.
		private void Tables() {
			var db = Db.Get();
			if (ReferenceEquals(db, _tablesOf)) return;
			_tablesOf = db;
			_buildingStatuses = BuildingStatuses();
			_lifeStatuses = LifeStatuses();
			_buildingKinds = KindsOf(_buildingStatuses);
			_lifeKinds = KindsOf(_lifeStatuses);
		}

		private static int KindsOf(Dictionary<StatusItem, string> table) {
			int kinds = 0;
			foreach (var status in table.Keys) kinds |= 1 << (int)status.notificationType;
			return kinds;
		}

		private static Dictionary<StatusItem, string> BuildingStatuses() {
			var b = Db.Get().BuildingStatusItems;
			return new Dictionary<StatusItem, string> {
				{ b.Overheated, ScannerTaxonomy.Subcategories.Damage },
				{ b.Broken, ScannerTaxonomy.Subcategories.Damage },
				{ b.Entombed, ScannerTaxonomy.Subcategories.Damage },
				{ b.Flooded, ScannerTaxonomy.Subcategories.Damage },
				{ b.LiquidPipeFrozenDamaged, ScannerTaxonomy.Subcategories.Damage },
				{ b.LiquidPipeBoiledDamaged, ScannerTaxonomy.Subcategories.Damage },
				{ b.GasPipeCondensedDamaged, ScannerTaxonomy.Subcategories.Damage },
				{ b.PipeMayMelt, ScannerTaxonomy.Subcategories.Damage },
				{ b.LogicOverloaded, ScannerTaxonomy.Subcategories.Damage },
				{ b.NeedPower, ScannerTaxonomy.Subcategories.Power },
				{ b.NotEnoughPower, ScannerTaxonomy.Subcategories.Power },
				{ b.NoWireConnected, ScannerTaxonomy.Subcategories.Power },
				{ b.WireDisconnected, ScannerTaxonomy.Subcategories.Power },
				{ b.PowerLoopDetected, ScannerTaxonomy.Subcategories.Power },
				{ b.NeedLiquidOut, ScannerTaxonomy.Subcategories.Plumbing },
				{ b.NeedGasOut, ScannerTaxonomy.Subcategories.Plumbing },
				{ b.NeedSolidOut, ScannerTaxonomy.Subcategories.Plumbing },
				{ b.OutputPipeFull, ScannerTaxonomy.Subcategories.Plumbing },
				{ b.MissingFoundation, ScannerTaxonomy.Subcategories.Placement },
				{ b.MissingFoundationBackwall, ScannerTaxonomy.Subcategories.Placement },
				{ b.InvalidPortOverlap, ScannerTaxonomy.Subcategories.Placement },
				// Element filters and element sensors with no element chosen
				{ b.NoFilterElementSelected, ScannerTaxonomy.Subcategories.Unconfigured },
				{ b.NoStorageFilterSet, ScannerTaxonomy.Subcategories.Unconfigured },
				{ b.NoLureElementSelected, ScannerTaxonomy.Subcategories.Unconfigured },
				// Only ports that need a wire, such as a sensor's output
				{ b.NoLogicWireConnected, ScannerTaxonomy.Subcategories.Unconfigured },
				// A planter set to a seed the colony has none of
				{ b.NoAvailableSeed, ScannerTaxonomy.Subcategories.Unconfigured },
			};
		}

		private static Dictionary<StatusItem, string> LifeStatuses() {
			var c = Db.Get().CreatureStatusItems;
			return new Dictionary<StatusItem, string> {
				{ c.WiltingDomestic, ScannerTaxonomy.Subcategories.Living },
				{ c.Entombed, ScannerTaxonomy.Subcategories.Living },
				{ c.Drowning, ScannerTaxonomy.Subcategories.Living },
				{ c.Scalding, ScannerTaxonomy.Subcategories.Living },
			};
		}

		private void ScanBuildingStatuses(ScanRequest request, int worldId, List<ScanEntry> into) {
			var table = _buildingStatuses;
			// A status on a line piece joins the same status on the rest of its
			// network: by status, layer and network.
			_lineGroups.Clear();
			_lineOrder.Clear();
			// Every building of the game: those of other worlds fail the test of the cell.
			foreach (var building in Components.BuildingCompletes.Items) {
				if (!StatusesOf(building, table, _buildingKinds)) continue;
				var go = building.gameObject;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				foreach (var status in _found) {
					string subcategory = table[status];
					if (!request.Wants(ScannerTaxonomy.Categories.Warnings, subcategory)) continue;
					if (building.Def.isUtility && TryLineNetwork(building, cell, out int layer, out int networkId)) {
						var key = (status, layer, networkId);
						if (!_lineGroups.TryGetValue(key, out var group)) {
							group = NewWarning(What.LineStatus);
							group.Status = status;
							group.Layer = layer;
							group.Cells = NewCellList();
							group.Entry = Entry(ScannerTaxonomy.Categories.Warnings, subcategory, PlainName(status),
								new ScanKey("warn-line", layer, 0, status.Id));
							group.Entry.Data = group;
							_lineGroups[key] = group;
							_lineOrder.Add(group);
						}
						group.Cells.Add(cell);
						continue;
					}
					into.Add(ObjectWarning(go, cell, status, subcategory));
				}
			}
			foreach (var group in _lineOrder) into.Add(Placed(group.Entry, group.Cells, request));
			_lineGroups.Clear();
			_lineOrder.Clear();
		}

		private void ScanLifeStatuses(int worldId, List<ScanEntry> into) {
			foreach (var brain in Components.Brains.Items)
				if (brain is CreatureBrain || brain.GetComponent<CreatureBrain>() != null) AddObjectStatuses(brain, worldId, into);
			foreach (var plant in Components.Uprootables.Items) AddObjectStatuses(plant, worldId, into);
		}

		private void AddObjectStatuses(KMonoBehaviour thing, int worldId, List<ScanEntry> into) {
			if (!StatusesOf(thing, _lifeStatuses, _lifeKinds)) return;
			var go = thing.gameObject;
			int cell = TileScan.CellOf(go);
			if (!TileScan.Seen(cell, worldId)) return;
			foreach (var status in _found) into.Add(ObjectWarning(go, cell, status, _lifeStatuses[status]));
		}

		// The statuses of the table a thing shows, into _found. False for none.
		// Read from the group's own list: its enumerator is a new object each time.
		private bool StatusesOf(KMonoBehaviour thing, Dictionary<StatusItem, string> table, int kinds) {
			_found.Clear();
			var group = thing.GetComponent<KSelectable>()?.GetStatusItemGroup();
			if (group == null) return false;
			var items = group.items;
			for (int i = 0; i < items.Count; i++) {
				var item = items[i].item;
				if ((kinds & (1 << (int)item.notificationType)) == 0) continue;
				if (table.ContainsKey(item) && !_found.Contains(item)) _found.Add(item);
			}
			return _found.Count > 0;
		}

		private ScanEntry ObjectWarning(GameObject go, int cell, StatusItem status, string subcategory) {
			var entry = Entry(ScannerTaxonomy.Categories.Warnings, subcategory, PlainName(status),
				new ScanKey("warn", go.GetInstanceID(), 0, status.Id)).At(TileScan.Pos(cell));
			var warning = NewWarning(What.Status);
			warning.Thing = go;
			warning.Status = status;
			entry.Data = warning;
			return entry;
		}

		private static readonly System.Text.RegularExpressions.Regex Placeholder =
			new System.Text.RegularExpressions.Regex(@"\{[^}]*\}");

		/// <summary>
		/// What instances of a status are grouped by: its name without the
		/// placeholders the game fills per instance ("Growth Halted{Reasons}").
		/// Only for grouping; what is spoken is the game's filled-in name. Worked
		/// out once for each status on each scan.
		/// </summary>
		private string PlainName(StatusItem status) {
			if (!_plainNames.TryGetValue(status, out string name)) {
				name = Placeholder.Replace(status.Name, "").Trim();
				_plainNames[status] = name;
			}
			return name;
		}

		// The status as the game words it on this object, with its details filled in.
		private static string ResolvedName(GameObject go, StatusItem status) {
			if (go == null) return null;
			var items = go.GetComponent<KSelectable>().GetStatusItemGroup().items;
			for (int i = 0; i < items.Count; i++)
				if (items[i].item == status) return items[i].GetName();
			return null;
		}

		// The line layer and network of a wire, pipe or rail piece. False for
		// utility buildings that are not on a line layer (a tube is on the
		// Building layer).
		private static bool TryLineNetwork(BuildingComplete building, int cell, out int layer, out int networkId) {
			layer = (int)building.Def.ObjectLayer;
			networkId = -1;
			foreach (var row in ScannerNetworks.Rows) {
				if ((int)row.Type.LineLayer != layer) continue;
				var network = row.Type.Manager.GetNetworkForCell(cell);
				if (network == null) return false;
				networkId = network.id;
				return true;
			}
			return false;
		}

		// ---- networks ----

		// The game keeps no list of a pipe network's cells: they are gathered from
		// its line layer, for the networks the faults are tested on.
		private void CollectNetworkCells(int worldId) {
			_netsUsed = 0;
			for (int r = 0; r < ScannerNetworks.Rows.Length; r++) {
				var networks = _networks[r];
				networks.Clear();
				var type = ScannerNetworks.Rows[r].Type;
				if (type != UtilityNetworks.Power && !type.HasFlow) continue;
				_netById.Clear();
				_pieces.Clear();
				ScannerNetworks.Pieces(type, worldId, _pieces);
				for (int i = 0; i < _pieces.Count; i++) {
					var piece = _pieces[i];
					if (!_netById.TryGetValue(piece.NetworkId, out var net)) {
						if (_netsUsed == _netPool.Count) _netPool.Add(new Net());
						net = _netPool[_netsUsed++];
						net.Id = piece.NetworkId;
						net.Cells.Clear();
						_netById[piece.NetworkId] = net;
						networks.Add(net);
					}
					net.Cells.Add(piece.Cell);
				}
			}
			_netById.Clear();
			_pieces.Clear();
		}

		private List<Net> NetworksOf(UtilityType type) {
			for (int r = 0; r < ScannerNetworks.Rows.Length; r++)
				if (ScannerNetworks.Rows[r].Type == type) return _networks[r];
			return NoNetworks;
		}

		private void ScanCircuits(ScanRequest request, List<ScanEntry> into) {
			const string warnings = ScannerTaxonomy.Categories.Warnings;
			bool damage = request.Wants(warnings, ScannerTaxonomy.Subcategories.Damage);
			bool power = request.Wants(warnings, ScannerTaxonomy.Subcategories.Power);
			foreach (var net in NetworksOf(UtilityNetworks.Power)) {
				var cells = net.Cells;
				if (damage && IsOverloaded(cells[0]))
					into.Add(NetworkWarning(request, What.Overloaded, ScannerTaxonomy.Subcategories.Damage,
						STRINGS.MISC.NOTIFICATIONS.CIRCUIT_OVERLOADED.NAME, "overloaded", null, (int)ObjectLayer.Wire, cells));
				if (power && WireTypesOf(cells[0]).Count > 1)
					into.Add(NetworkWarning(request, What.MixedWires, ScannerTaxonomy.Subcategories.Power,
						STRINGS.ONIACCESS.SCANNER.WARNINGS.MIXED_WIRES, "mixed", null, (int)ObjectLayer.Wire, cells));
			}
		}

		private static bool IsOverloaded(int cell) {
			var manager = Game.Instance.circuitManager;
			ushort circuitId = manager.GetCircuitID(cell);
			if (circuitId == ushort.MaxValue) return false;
			float max = manager.GetMaxSafeWattageForCircuit(circuitId);
			return max > 0f && manager.GetWattsUsedByCircuit(circuitId) > max + TUNING.POWER.FLOAT_FUDGE_FACTOR;
		}

		private static int LoadPercent(int cell) {
			var manager = Game.Instance.circuitManager;
			ushort circuitId = manager.GetCircuitID(cell);
			if (circuitId == ushort.MaxValue) return 0;
			float max = manager.GetMaxSafeWattageForCircuit(circuitId);
			if (max <= 0f) return 0;
			return (int)(manager.GetWattsUsedByCircuit(circuitId) / max * 100f);
		}

		/// <summary>
		/// The names of the wire and wire bridge types on the circuit at a cell,
		/// one per wattage rating, in the order of the game's ratings. Bridges are
		/// found where they land on the circuit's wires. The list is this
		/// source's own and is filled again by the next call.
		/// </summary>
		private List<string> WireTypesOf(int cell) {
			_wireTypes.Clear();
			if (!(Game.Instance.electricalConduitSystem.GetNetworkForCell(cell) is ElectricalUtilityNetwork circuit))
				return _wireTypes;
			_ratings.Clear();
			foreach (var wire in circuit.allWires) {
				if (wire == null) continue;
				if (!_ratings.Contains(wire.MaxWattageRating))
					AddRating(wire.MaxWattageRating, wire.GetComponent<KSelectable>().GetName());
				int wireCell = Grid.PosToCell(wire.transform.GetPosition());
				var bridgeGo = Grid.Objects[wireCell, (int)ObjectLayer.WireConnectors];
				var bridge = bridgeGo != null ? bridgeGo.GetComponent<WireUtilityNetworkLink>() : null;
				if (bridge != null && !_ratings.Contains(bridge.GetMaxWattageRating()))
					AddRating(bridge.GetMaxWattageRating(), bridge.GetComponent<KSelectable>().GetName());
			}
			return _wireTypes;
		}

		// A rating not met yet, at its place among those met.
		private void AddRating(Wire.WattageRating rating, string name) {
			int at = 0;
			while (at < _ratings.Count && _ratings[at] < rating) at++;
			_ratings.Insert(at, rating);
			_wireTypes.Insert(at, name);
		}

		private void ScanBatteries(int worldId, List<ScanEntry> into) {
			foreach (var battery in Components.Batteries.Items) {
				// Transformers carry a Battery for their input side
				if (battery.GetComponent<PowerTransformer>() != null) continue;
				if (battery.JoulesAvailable >= 1f) continue;
				var go = battery.gameObject;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				var entry = Entry(ScannerTaxonomy.Categories.Warnings, ScannerTaxonomy.Subcategories.Power,
					STRINGS.ONIACCESS.SCANNER.WARNINGS.DEAD_BATTERY, new ScanKey("dead", go.GetInstanceID())).At(TileScan.Pos(cell));
				var warning = NewWarning(What.DeadBattery);
				warning.Thing = go;
				entry.Data = warning;
				into.Add(entry);
			}
		}

		private void ScanFlowNetworks(ScanRequest request, List<ScanEntry> into) {
			const string warnings = ScannerTaxonomy.Categories.Warnings;
			bool plumbing = request.Wants(warnings, ScannerTaxonomy.Subcategories.Plumbing);
			bool damage = request.Wants(warnings, ScannerTaxonomy.Subcategories.Damage);
			foreach (var type in UtilityNetworks.Conduits) {
				var manager = type.Manager;
				int layer = (int)type.LineLayer;
				foreach (var net in NetworksOf(type)) {
					var cells = net.Cells;
					var network = manager.GetNetworkForCell(cells[0]) as FlowUtilityNetwork;
					if (plumbing && network != null) {
						if (network.sinks.Count == 0 && network.sources.Count == 0)
							into.Add(NetworkWarning(request, What.Line, ScannerTaxonomy.Subcategories.Plumbing,
								STRINGS.ONIACCESS.SCANNER.WARNINGS.NO_INPUT_OR_OUTPUT, "isolated", type.Key, layer, cells));
						else if (network.sinks.Count == 0)
							into.Add(NetworkWarning(request, What.Line, ScannerTaxonomy.Subcategories.Plumbing,
								NoIntakeName(type), "nointake", type.Key, layer, cells));
					}
					// Rails are never marked with Flow Conflict.
					if (!damage || type.FluidFlow == null) continue;
					List<int> conflicts = null;
					foreach (int cell in cells) {
						if (!FlowRouting.IsFlowConflict(type, cell)) continue;
						if (conflicts == null) conflicts = NewCellList();
						conflicts.Add(cell);
					}
					if (conflicts != null)
						into.Add(NetworkWarning(request, What.Line, ScannerTaxonomy.Subcategories.Damage,
							STRINGS.UI.OVERLAYS.CONDUITFLOW.CONFLICTED, "conflict", type.Key, layer, conflicts));
				}
			}
		}

		private static string NoIntakeName(UtilityType type) {
			if (type == UtilityNetworks.Liquid) return Db.Get().BuildingStatusItems.LiquidPipeNetworkNoSink.Name;
			if (type == UtilityNetworks.Gas) return Db.Get().BuildingStatusItems.GasPipeNetworkNoSink.Name;
			return STRINGS.ONIACCESS.SCANNER.WARNINGS.CONVEYOR_NO_INTAKE;
		}

		// ---- shared ----

		private ScanEntry NetworkWarning(ScanRequest request, What what, string subcategory, string name, string kind, string network,
				int layer, List<int> cells) {
			var entry = Entry(ScannerTaxonomy.Categories.Warnings, subcategory, name, new ScanKey(kind, 0, 0, network));
			var warning = NewWarning(what);
			warning.Name = name;
			warning.Layer = layer;
			warning.Cells = cells;
			entry.Data = warning;
			return Placed(entry, cells, request);
		}

		// A warning over several cells, at the ones nearest the reference and the
		// origin. Known again by its lowest cell, not by the network's id, which
		// the game hands out afresh whenever a line of that type changes.
		private static ScanEntry Placed(ScanEntry entry, List<int> cells, ScanRequest request) {
			var nearest = new NearestCells(request);
			int lowest = int.MaxValue;
			foreach (int cell in cells) {
				nearest.Offer(cell);
				if (cell < lowest) lowest = cell;
			}
			nearest.Apply(entry);
			entry.Count = cells.Count;
			entry.Key = new ScanKey(entry.Key.Kind, entry.Key.A, lowest, entry.Key.Detail);
			return entry;
		}

		/// <summary>"Liquid Pipe" for one cell, "12 Liquid Pipe" for more.</summary>
		private static string DescribeLine(int cell, int layer, int count) {
			var piece = Grid.Objects[cell, layer];
			string name = piece != null ? piece.GetComponent<KSelectable>().GetName() : "";
			return AnnouncementFormatter.WithCount(count, name);
		}

		// The warning's name on the instance (the status's, or the mod's), and what
		// carries it, from the cell pointed to and how many cells it covers.
		public override string FormatName(ScanEntry entry) {
			var warning = (Warning)entry.Data;
			int cell = TileScan.Cell(entry.Position);
			string name, carrier;
			switch (warning.What) {
				case What.Status:
					name = ResolvedName(warning.Thing, warning.Status);
					carrier = warning.Thing.GetComponent<KSelectable>().GetName();
					break;
				case What.LineStatus:
					name = ResolvedName(Grid.Objects[cell, warning.Layer], warning.Status);
					carrier = DescribeLine(cell, warning.Layer, entry.Count);
					break;
				case What.DeadBattery:
					name = STRINGS.ONIACCESS.SCANNER.WARNINGS.DEAD_BATTERY;
					carrier = warning.Thing.GetComponent<KSelectable>().GetName();
					break;
				case What.Overloaded:
					name = warning.Name;
					carrier = string.Format((string)STRINGS.ONIACCESS.GLANCE.WIRE_LOAD_PERCENT, LoadPercent(cell))
						+ ", " + DescribeLine(cell, warning.Layer, entry.Count);
					break;
				case What.MixedWires:
					name = warning.Name;
					carrier = string.Join(", ", WireTypesOf(cell));
					break;
				default:
					name = warning.Name;
					carrier = DescribeLine(cell, warning.Layer, entry.Count);
					break;
			}
			if (string.IsNullOrEmpty(name)) name = entry.ItemName;
			return string.Format((string)STRINGS.ONIACCESS.SCANNER.WARNINGS.LABEL, name, carrier);
		}

		public override bool Covers(ScanEntry entry, ScanPos position) {
			var cells = ((Warning)entry.Data).Cells;
			return cells != null && cells.Contains(TileScan.Cell(position));
		}
	}
}
