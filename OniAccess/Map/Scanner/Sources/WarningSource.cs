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
	/// </summary>
	internal sealed class WarningSource: SourceBase {
		private sealed class Warning {
			/// <summary>The status's name, or the mod's: what the warning is called on the instance.</summary>
			public System.Func<int, string> Name;
			/// <summary>What carries it, from the cell pointed to and how many cells it covers.</summary>
			public System.Func<int, int, string> Describe;
			public List<int> Cells;
		}

		private readonly List<BuildingComplete> _buildings = new List<BuildingComplete>();
		private readonly List<Brain> _brains = new List<Brain>();
		private readonly List<Uprootable> _plants = new List<Uprootable>();
		private readonly List<Battery> _batteries = new List<Battery>();
		private readonly List<StatusItem> _found = new List<StatusItem>();
		// Per row of ScannerNetworks: the seen cells of each network, by network id.
		private readonly Dictionary<int, List<int>>[] _networkCells = new Dictionary<int, List<int>>[ScannerNetworks.Rows.Length];

		public override string Name => "warnings";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Warnings;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			const string warnings = ScannerTaxonomy.Categories.Warnings;
			if (!request.Wants(warnings)) return;
			int worldId = TileScan.WorldId;
			// Built on each scan: a table kept in a static outlives the game it was read from.
			var buildingStatuses = BuildingStatuses();
			var lifeStatuses = LifeStatuses();
			ScanProbe.Mark("warnings.tables");
			CollectNetworkCells(worldId);
			ScanProbe.Mark("warnings.netcells");
			ScanBuildingStatuses(request, worldId, buildingStatuses, into);
			ScanProbe.Mark("warnings.buildings");
			if (request.Wants(warnings, ScannerTaxonomy.Subcategories.Living))
				ScanLifeStatuses(request, worldId, lifeStatuses, into);
			ScanProbe.Mark("warnings.life");
			ScanCircuits(request, into);
			ScanProbe.Mark("warnings.circuits");
			if (request.Wants(warnings, ScannerTaxonomy.Subcategories.Power))
				ScanBatteries(worldId, into);
			ScanProbe.Mark("warnings.batteries");
			ScanFlowNetworks(request, into);
			ScanProbe.Mark("warnings.flow");
		}

		// ---- status items ----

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

		private void ScanBuildingStatuses(ScanRequest request, int worldId, Dictionary<StatusItem, string> table, List<ScanEntry> into) {
			// A status on a line piece joins the same status on the rest of its
			// network: by status, layer and network.
			var lineGroups = new Dictionary<(StatusItem, int, int), Warning>();
			var lineEntries = new Dictionary<Warning, ScanEntry>();
			_buildings.Clear();
			Components.BuildingCompletes.GetWorldItems(_buildings, worldId);
			foreach (var building in _buildings) {
				var go = building.gameObject;
				if (!StatusesOf(go, table)) continue;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				foreach (var status in _found) {
					string subcategory = table[status];
					if (!request.Wants(ScannerTaxonomy.Categories.Warnings, subcategory)) continue;
					if (building.Def.isUtility && TryLineNetwork(building, cell, out int layer, out int networkId)) {
						var key = (status, layer, networkId);
						if (!lineGroups.TryGetValue(key, out var group)) {
							var s = status;
							int l = layer;
							group = new Warning {
								Name = at => ResolvedName(Grid.Objects[at, l], s),
								Describe = (at, count) => DescribeLine(at, l, count),
								Cells = new List<int>(),
							};
							lineGroups[key] = group;
							var entry = Entry(ScannerTaxonomy.Categories.Warnings, subcategory, PlainName(status),
								new ScanKey("warn-line", layer, 0, status.Id));
							entry.Data = group;
							lineEntries[group] = entry;
						}
						group.Cells.Add(cell);
						continue;
					}
					into.Add(ObjectWarning(go, cell, status, subcategory));
				}
			}
			foreach (var pair in lineEntries) into.Add(Placed(pair.Value, pair.Key.Cells, request));
		}

		private void ScanLifeStatuses(ScanRequest request, int worldId, Dictionary<StatusItem, string> table, List<ScanEntry> into) {
			_brains.Clear();
			Components.Brains.GetWorldItems(_brains, worldId);
			foreach (var brain in _brains)
				if (brain.GetComponent<CreatureBrain>() != null) AddObjectStatuses(brain.gameObject, worldId, table, into);
			_plants.Clear();
			Components.Uprootables.GetWorldItems(_plants, worldId);
			foreach (var plant in _plants) AddObjectStatuses(plant.gameObject, worldId, table, into);
		}

		private void AddObjectStatuses(GameObject go, int worldId, Dictionary<StatusItem, string> table, List<ScanEntry> into) {
			if (!StatusesOf(go, table)) return;
			int cell = TileScan.CellOf(go);
			if (!TileScan.Seen(cell, worldId)) return;
			foreach (var status in _found) into.Add(ObjectWarning(go, cell, status, table[status]));
		}

		// The statuses of the table an object shows, into _found. False for none.
		private bool StatusesOf(GameObject go, Dictionary<StatusItem, string> table) {
			_found.Clear();
			var group = go.GetComponent<KSelectable>()?.GetStatusItemGroup();
			if (group == null) return false;
			var enumerator = group.GetEnumerator();
			try {
				while (enumerator.MoveNext()) {
					var item = enumerator.Current.item;
					if (table.ContainsKey(item) && !_found.Contains(item)) _found.Add(item);
				}
			} finally {
				enumerator.Dispose();
			}
			return _found.Count > 0;
		}

		private ScanEntry ObjectWarning(GameObject go, int cell, StatusItem status, string subcategory) {
			var entry = Entry(ScannerTaxonomy.Categories.Warnings, subcategory, PlainName(status),
				new ScanKey("warn", go.GetInstanceID(), 0, status.Id)).At(TileScan.Pos(cell));
			entry.Data = new Warning {
				Name = _ => ResolvedName(go, status),
				Describe = (_, __) => go.GetComponent<KSelectable>().GetName(),
			};
			return entry;
		}

		private static readonly System.Text.RegularExpressions.Regex Placeholder =
			new System.Text.RegularExpressions.Regex(@"\{[^}]*\}");

		/// <summary>
		/// What instances of a status are grouped by: its name without the
		/// placeholders the game fills per instance ("Growth Halted{Reasons}").
		/// Only for grouping; what is spoken is the game's filled-in name.
		/// </summary>
		private static string PlainName(StatusItem status) => Placeholder.Replace(status.Name, "").Trim();

		// The status as the game words it on this object, with its details filled in.
		private static string ResolvedName(GameObject go, StatusItem status) {
			if (go == null) return null;
			var group = go.GetComponent<KSelectable>().GetStatusItemGroup();
			var enumerator = group.GetEnumerator();
			try {
				while (enumerator.MoveNext())
					if (enumerator.Current.item == status) return enumerator.Current.GetName();
			} finally {
				enumerator.Dispose();
			}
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
			for (int r = 0; r < ScannerNetworks.Rows.Length; r++) {
				var type = ScannerNetworks.Rows[r].Type;
				if (type != UtilityNetworks.Power && !type.HasFlow) {
					_networkCells[r] = null;
					continue;
				}
				var byNetwork = new Dictionary<int, List<int>>();
				ScannerNetworks.Pieces(type, worldId, (cell, go, networkId) => {
					if (!byNetwork.TryGetValue(networkId, out var cells)) {
						cells = new List<int>();
						byNetwork[networkId] = cells;
					}
					cells.Add(cell);
				});
				_networkCells[r] = byNetwork;
			}
		}

		private IEnumerable<KeyValuePair<int, List<int>>> NetworksOf(UtilityType type) {
			for (int r = 0; r < ScannerNetworks.Rows.Length; r++)
				if (ScannerNetworks.Rows[r].Type == type && _networkCells[r] != null)
					return _networkCells[r];
			return new Dictionary<int, List<int>>();
		}

		private void ScanCircuits(ScanRequest request, List<ScanEntry> into) {
			const string warnings = ScannerTaxonomy.Categories.Warnings;
			int layer = (int)ObjectLayer.Wire;
			foreach (var pair in NetworksOf(UtilityNetworks.Power)) {
				var cells = pair.Value;
				if (request.Wants(warnings, ScannerTaxonomy.Subcategories.Damage) && IsOverloaded(cells[0]))
					into.Add(NetworkWarning(request, ScannerTaxonomy.Subcategories.Damage,
						STRINGS.MISC.NOTIFICATIONS.CIRCUIT_OVERLOADED.NAME, "overloaded", null, cells,
						(cell, count) => string.Format((string)STRINGS.ONIACCESS.GLANCE.WIRE_LOAD_PERCENT, LoadPercent(cell))
							+ ", " + DescribeLine(cell, layer, count)));
				if (request.Wants(warnings, ScannerTaxonomy.Subcategories.Power) && WireTypesOf(cells[0]).Count > 1)
					into.Add(NetworkWarning(request, ScannerTaxonomy.Subcategories.Power,
						STRINGS.ONIACCESS.SCANNER.WARNINGS.MIXED_WIRES, "mixed", null, cells,
						(cell, _) => string.Join(", ", WireTypesOf(cell))));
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
		/// one per wattage rating, weakest first. Bridges are found where they
		/// land on the circuit's wires.
		/// </summary>
		private static List<string> WireTypesOf(int cell) {
			var names = new List<string>();
			if (!(Game.Instance.electricalConduitSystem.GetNetworkForCell(cell) is ElectricalUtilityNetwork circuit))
				return names;
			var byRating = new SortedDictionary<Wire.WattageRating, string>();
			foreach (var wire in circuit.allWires) {
				if (wire == null) continue;
				if (!byRating.ContainsKey(wire.MaxWattageRating))
					byRating[wire.MaxWattageRating] = wire.GetComponent<KSelectable>().GetName();
				int wireCell = Grid.PosToCell(wire.transform.GetPosition());
				var bridgeGo = Grid.Objects[wireCell, (int)ObjectLayer.WireConnectors];
				var bridge = bridgeGo != null ? bridgeGo.GetComponent<WireUtilityNetworkLink>() : null;
				if (bridge != null && !byRating.ContainsKey(bridge.GetMaxWattageRating()))
					byRating[bridge.GetMaxWattageRating()] = bridge.GetComponent<KSelectable>().GetName();
			}
			names.AddRange(byRating.Values);
			return names;
		}

		private void ScanBatteries(int worldId, List<ScanEntry> into) {
			_batteries.Clear();
			Components.Batteries.GetWorldItems(_batteries, worldId);
			foreach (var battery in _batteries) {
				// Transformers carry a Battery for their input side
				if (battery.GetComponent<PowerTransformer>() != null) continue;
				if (battery.JoulesAvailable >= 1f) continue;
				var go = battery.gameObject;
				int cell = TileScan.CellOf(go);
				if (!TileScan.Seen(cell, worldId)) continue;
				var entry = Entry(ScannerTaxonomy.Categories.Warnings, ScannerTaxonomy.Subcategories.Power,
					STRINGS.ONIACCESS.SCANNER.WARNINGS.DEAD_BATTERY, new ScanKey("dead", go.GetInstanceID())).At(TileScan.Pos(cell));
				entry.Data = new Warning {
					Name = _ => STRINGS.ONIACCESS.SCANNER.WARNINGS.DEAD_BATTERY,
					Describe = (_, __) => go.GetComponent<KSelectable>().GetName(),
				};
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
				foreach (var pair in NetworksOf(type)) {
					var cells = pair.Value;
					var network = manager.GetNetworkForCell(cells[0]) as FlowUtilityNetwork;
					if (plumbing && network != null) {
						if (network.sinks.Count == 0 && network.sources.Count == 0)
							into.Add(NetworkWarning(request, ScannerTaxonomy.Subcategories.Plumbing,
								STRINGS.ONIACCESS.SCANNER.WARNINGS.NO_INPUT_OR_OUTPUT, "isolated", type.Key, cells,
								(cell, count) => DescribeLine(cell, layer, count)));
						else if (network.sinks.Count == 0)
							into.Add(NetworkWarning(request, ScannerTaxonomy.Subcategories.Plumbing,
								NoIntakeName(type), "nointake", type.Key, cells,
								(cell, count) => DescribeLine(cell, layer, count)));
					}
					// Rails are never marked with Flow Conflict.
					if (!damage || type.FluidFlow == null) continue;
					var conflicts = cells.FindAll(c => FlowRouting.IsFlowConflict(type, c));
					if (conflicts.Count > 0)
						into.Add(NetworkWarning(request, ScannerTaxonomy.Subcategories.Damage,
							STRINGS.UI.OVERLAYS.CONDUITFLOW.CONFLICTED, "conflict", type.Key, conflicts,
							(cell, count) => DescribeLine(cell, layer, count)));
				}
			}
		}

		private static string NoIntakeName(UtilityType type) {
			if (type == UtilityNetworks.Liquid) return Db.Get().BuildingStatusItems.LiquidPipeNetworkNoSink.Name;
			if (type == UtilityNetworks.Gas) return Db.Get().BuildingStatusItems.GasPipeNetworkNoSink.Name;
			return STRINGS.ONIACCESS.SCANNER.WARNINGS.CONVEYOR_NO_INTAKE;
		}

		// ---- shared ----

		private ScanEntry NetworkWarning(ScanRequest request, string subcategory, string name, string kind, string network,
				List<int> cells, System.Func<int, int, string> describe) {
			var entry = Entry(ScannerTaxonomy.Categories.Warnings, subcategory, name, new ScanKey(kind, 0, 0, network));
			entry.Data = new Warning { Name = _ => name, Describe = describe, Cells = cells };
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

		public override string FormatName(ScanEntry entry) {
			var warning = (Warning)entry.Data;
			int cell = TileScan.Cell(entry.Position);
			string name = warning.Name(cell);
			if (string.IsNullOrEmpty(name)) name = entry.ItemName;
			return string.Format((string)STRINGS.ONIACCESS.SCANNER.WARNINGS.LABEL, name, warning.Describe(cell, entry.Count));
		}

		public override bool Covers(ScanEntry entry, ScanPos position) {
			var cells = ((Warning)entry.Data).Cells;
			return cells != null && cells.Contains(TileScan.Cell(position));
		}
	}
}
