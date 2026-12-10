using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.GameHelpers {
	/// <summary>The orders a player can leave on the map.</summary>
	public enum OrderKind {
		Build, Replace, Deconstruct, Dig, Mop, Sweep, Harvest, Uproot, Disinfect, Attack, Capture, EmptyPipe,
	}

	/// <summary>How a list of orders groups one kind: by the box the player
	/// dragged, by what is ordered (one entry per building type), or one by one.</summary>
	public enum OrderGrouping { Box, SameType, Individual }

	/// <summary>One kind of order: its word and how lists group it.</summary>
	public sealed class OrderType {
		public OrderKind Kind { get; }
		public OrderGrouping Grouping { get; }

		// A function, not the LocString: the game replaces a LocString field's
		// object when a translation loads.
		private readonly System.Func<string> _label;

		/// <summary>The order's word ("dig", "sweep"), in the game's current language.</summary>
		public string Label => _label();

		internal OrderType(OrderKind kind, OrderGrouping grouping, System.Func<string> label) {
			Kind = kind;
			Grouping = grouping;
			_label = label;
		}
	}

	/// <summary>One order found on a cell: its kind and the game object that carries it.</summary>
	public readonly struct OrderHit {
		public readonly OrderType Type;
		public readonly GameObject Target;

		public OrderHit(OrderType type, GameObject target) {
			Type = type;
			Target = target;
		}
	}

	/// <summary>
	/// The one place that knows how each order is found on a cell. The tile
	/// readout, the scanner, the area readout and the tool readouts all ask
	/// here; none of them tests a layer or a component for an order itself.
	/// </summary>
	public static class Orders {
		public static readonly OrderType Build = new OrderType(OrderKind.Build, OrderGrouping.SameType, () => STRINGS.ONIACCESS.GLANCE.ORDER_BUILD);
		public static readonly OrderType Replace = new OrderType(OrderKind.Replace, OrderGrouping.SameType, () => STRINGS.ONIACCESS.GLANCE.ORDER_REPLACE);
		public static readonly OrderType Deconstruct = new OrderType(OrderKind.Deconstruct, OrderGrouping.SameType, () => STRINGS.ONIACCESS.GLANCE.ORDER_DECONSTRUCT);
		public static readonly OrderType Dig = new OrderType(OrderKind.Dig, OrderGrouping.Box, () => STRINGS.ONIACCESS.GLANCE.ORDER_DIG);
		public static readonly OrderType Mop = new OrderType(OrderKind.Mop, OrderGrouping.Box, () => STRINGS.ONIACCESS.GLANCE.ORDER_MOP);
		public static readonly OrderType Sweep = new OrderType(OrderKind.Sweep, OrderGrouping.Box, () => STRINGS.ONIACCESS.GLANCE.ORDER_SWEEP);
		public static readonly OrderType Harvest = new OrderType(OrderKind.Harvest, OrderGrouping.SameType, () => STRINGS.ONIACCESS.GLANCE.ORDER_HARVEST);
		public static readonly OrderType Uproot = new OrderType(OrderKind.Uproot, OrderGrouping.SameType, () => STRINGS.ONIACCESS.GLANCE.ORDER_UPROOT);
		public static readonly OrderType Disinfect = new OrderType(OrderKind.Disinfect, OrderGrouping.Box, () => STRINGS.ONIACCESS.GLANCE.ORDER_DISINFECT);
		public static readonly OrderType Attack = new OrderType(OrderKind.Attack, OrderGrouping.Individual, () => STRINGS.ONIACCESS.GLANCE.ORDER_ATTACK);
		public static readonly OrderType Capture = new OrderType(OrderKind.Capture, OrderGrouping.Individual, () => STRINGS.ONIACCESS.GLANCE.ORDER_CAPTURE);
		public static readonly OrderType EmptyPipe = new OrderType(OrderKind.EmptyPipe, OrderGrouping.Individual, () => STRINGS.ONIACCESS.GLANCE.ORDER_EMPTY_PIPE);

		/// <summary>Every order type, indexed by <see cref="OrderKind"/>.</summary>
		public static readonly IReadOnlyList<OrderType> All = new[] {
			Build, Replace, Deconstruct, Dig, Mop, Sweep, Harvest, Uproot, Disinfect, Attack, Capture, EmptyPipe,
		};

		public static OrderType Of(OrderKind kind) => All[(int)kind];

		/// <summary>
		/// The layers a building can be on, built or planned. A build order is
		/// a Constructable on one of these, a deconstruct order a Deconstructable
		/// marked for deconstruction. Wires, pipes, rails, bridges and tubes
		/// each have their own layer, so the Building layer alone would miss
		/// their orders.
		/// </summary>
		public static readonly IReadOnlyList<int> BuildingLayers = BuildBuildingLayers();

		/// <summary>
		/// The layers a planned replacement is on. The piece being replaced
		/// stays on its own layer, built and unmarked, while the replacement's
		/// Constructable waits here.
		/// </summary>
		public static readonly IReadOnlyList<int> ReplacementLayers = BuildReplacementLayers();

		private static int[] BuildBuildingLayers() {
			var layers = new List<int> {
				(int)ObjectLayer.Building,
				(int)ObjectLayer.AttachableBuilding,
				(int)ObjectLayer.FoundationTile,
				(int)ObjectLayer.Backwall,
				(int)ObjectLayer.Gantry,
			};
			foreach (var network in UtilityNetworks.All) {
				layers.Add((int)network.LineLayer);
				layers.Add((int)network.ConnectionLayer);
			}
			return layers.ToArray();
		}

		private static int[] BuildReplacementLayers() {
			var layers = new List<int>();
			foreach (var network in UtilityNetworks.All) layers.Add((int)network.ReplacementLayer);
			layers.Add((int)ObjectLayer.ReplacementTile);
			layers.Add((int)ObjectLayer.ReplacementLadder);
			layers.Add((int)ObjectLayer.ReplacementBackwall);
			return layers.ToArray();
		}

		/// <summary>
		/// Every order on a cell, added to <paramref name="into"/> in the order
		/// the tile readout speaks them: build, replace, deconstruct, dig, mop,
		/// sweep, harvest, uproot, disinfect, attack, capture, empty pipe.
		///
		/// One hit per carrying object, except sweep, of which only the first
		/// marked item on the cell is reported (a pile is one order to the
		/// player). Every build, replace and deconstruct order on the cell is
		/// reported: a building, a pipe and a wire can each carry one. The
		/// caller clears the list.
		/// </summary>
		public static void Collect(int cell, List<OrderHit> into) {
			for (int i = 0; i < All.Count; i++) Collect(cell, All[i].Kind, into);
		}

		/// <summary>The orders of one kind on a cell, added to <paramref name="into"/>.</summary>
		public static void Collect(int cell, OrderKind kind, List<OrderHit> into) {
			switch (kind) {
				case OrderKind.Build:
					AddEach(Build, cell, BuildingLayers, go => go.GetComponent<Constructable>() != null, into);
					break;
				case OrderKind.Replace:
					AddEach(Replace, cell, ReplacementLayers, go => go.GetComponent<Constructable>() != null, into);
					break;
				case OrderKind.Deconstruct:
					AddEach(Deconstruct, cell, BuildingLayers, IsMarkedForDeconstruction, into);
					break;
				case OrderKind.Dig: {
					var go = Grid.Objects[cell, (int)ObjectLayer.DigPlacer];
					if (go != null && go.GetComponent<Diggable>() != null) into.Add(new OrderHit(Dig, go));
					break;
				}
				case OrderKind.Mop: {
					var go = Grid.Objects[cell, (int)ObjectLayer.MopPlacer];
					if (go != null && go.GetComponent<Moppable>() != null) into.Add(new OrderHit(Mop, go));
					break;
				}
				case OrderKind.Sweep:
					for (var item = FirstPickupable(cell); item != null; item = item.nextItem) {
						if (!IsMarkedForSweep(item.gameObject)) continue;
						into.Add(new OrderHit(Sweep, item.gameObject));
						break;
					}
					break;
				case OrderKind.Harvest: {
					var go = Grid.Objects[cell, (int)ObjectLayer.Building];
					if (go == null) break;
					var harvest = go.GetComponent<HarvestDesignatable>();
					if (harvest != null && harvest.MarkedForHarvest) into.Add(new OrderHit(Harvest, go));
					break;
				}
				case OrderKind.Uproot: {
					var go = Grid.Objects[cell, (int)ObjectLayer.Building];
					if (go == null) break;
					var uproot = go.GetComponent<Uprootable>();
					if (uproot != null && uproot.IsMarkedForUproot) into.Add(new OrderHit(Uproot, go));
					break;
				}
				case OrderKind.Disinfect:
					AddDisinfect(Grid.Objects[cell, (int)ObjectLayer.Building], into);
					AddDisinfect(Grid.Objects[cell, (int)ObjectLayer.FoundationTile], into);
					AddDisinfect(Grid.Objects[cell, (int)ObjectLayer.Pickupables], into);
					break;
				case OrderKind.Attack:
					for (var item = FirstPickupable(cell); item != null; item = item.nextItem) {
						var faction = item.gameObject.GetComponent<FactionAlignment>();
						if (faction != null && faction.IsPlayerTargeted()) into.Add(new OrderHit(Attack, item.gameObject));
					}
					break;
				case OrderKind.Capture:
					for (var item = FirstPickupable(cell); item != null; item = item.nextItem) {
						var capturable = item.gameObject.GetComponent<Capturable>();
						if (capturable != null && capturable.IsMarkedForCapture) into.Add(new OrderHit(Capture, item.gameObject));
					}
					break;
				case OrderKind.EmptyPipe:
					// Gas, liquid, conveyor: the order the readout has always spoken them in.
					AddEmptyPipe(cell, UtilityNetworks.Gas, into);
					AddEmptyPipe(cell, UtilityNetworks.Liquid, into);
					AddEmptyPipe(cell, UtilityNetworks.Conveyor, into);
					break;
			}
		}

		/// <summary>Whether a cell carries an order of this kind.</summary>
		public static bool Has(int cell, OrderKind kind) => Find(cell, kind) != null;

		/// <summary>The first object on a cell that carries an order of this kind, or null.</summary>
		public static GameObject Find(int cell, OrderKind kind) {
			_scratch.Clear();
			Collect(cell, kind, _scratch);
			var found = _scratch.Count > 0 ? _scratch[0].Target : null;
			_scratch.Clear();
			return found;
		}

		// One list for the single-kind lookups, which run for every cell of a scan.
		private static readonly List<OrderHit> _scratch = new List<OrderHit>();

		// One hit for each object on the layers that carries the order; an
		// object on two of the layers (a bridge) is one hit.
		private static void AddEach(OrderType type, int cell, IReadOnlyList<int> layers, System.Func<GameObject, bool> carries, List<OrderHit> into) {
			int first = into.Count;
			for (int i = 0; i < layers.Count; i++) {
				var go = Grid.Objects[cell, layers[i]];
				if (go == null || !carries(go)) continue;
				bool seen = false;
				for (int j = first; j < into.Count && !seen; j++) seen = into[j].Target == go;
				if (!seen) into.Add(new OrderHit(type, go));
			}
		}

		private static ObjectLayerListItem FirstPickupable(int cell) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return null;
			var pickupable = go.GetComponent<Pickupable>();
			return pickupable != null ? pickupable.objectLayerListItem : null;
		}

		/// <summary>A deconstruct order: a building marked for deconstruction, or a
		/// Gravitas building marked for demolition, which the deconstruct tool
		/// also marks (<c>DeconstructTool.DeconstructCell</c>).</summary>
		public static bool IsMarkedForDeconstruction(GameObject go) {
			var deconstructable = go.GetComponent<Deconstructable>();
			if (deconstructable != null && deconstructable.IsMarkedForDeconstruction()) return true;
			var demolishable = go.GetComponent<Demolishable>();
			return demolishable != null && demolishable.chore != null;
		}

		private static void AddDisinfect(GameObject go, List<OrderHit> into) {
			if (go != null && IsMarkedForDisinfect(go)) into.Add(new OrderHit(Disinfect, go));
		}

		private static void AddEmptyPipe(int cell, UtilityType network, List<OrderHit> into) {
			var go = Grid.Objects[cell, (int)network.LineLayer];
			if (go != null && IsMarkedForEmptying(go)) into.Add(new OrderHit(EmptyPipe, go));
		}

		/// <summary>The game marks an item for sweeping with the Garbage tag (<c>Clearable.MarkForClear</c>).</summary>
		public static bool IsMarkedForSweep(GameObject go) {
			var clearable = go.GetComponent<Clearable>();
			return clearable != null && clearable.HasTag(GameTags.Garbage);
		}

		/// <summary>A disinfect order shows only as the game's Marked For Disinfection status item.</summary>
		public static bool IsMarkedForDisinfect(GameObject go) {
			if (go.GetComponent<Disinfectable>() == null) return false;
			var selectable = go.GetComponent<KSelectable>();
			return selectable != null && selectable.HasStatusItem(Db.Get().MiscStatusItems.MarkedForDisinfection);
		}

		/// <summary>An empty-pipe order is the chore its workable holds until
		/// the pipe has been emptied or the order cancelled.</summary>
		public static bool IsMarkedForEmptying(GameObject go) {
			var fluid = go.GetComponent<EmptyConduitWorkable>();
			if (fluid != null) return fluid.chore != null;
			var solid = go.GetComponent<EmptySolidConduitWorkable>();
			return solid != null && solid.chore != null;
		}

		/// <summary>
		/// The word for a dig order: plain "dig" when it removes everything
		/// diggable on the cell; "dig tile" or "dig backwall" when the cell has
		/// both a solid tile and a natural backwall and the order takes only one.
		/// </summary>
		public static string DigLabel(int cell, Diggable diggable) {
			if (!Grid.Solid[cell] || !BackwallManager.HasBackwall(cell))
				return STRINGS.ONIACCESS.GLANCE.ORDER_DIG;
			bool digsTile = diggable.WillDigTile();
			bool digsBackwall = diggable.WillDigBackwall();
			if (digsTile && !digsBackwall) return STRINGS.ONIACCESS.GLANCE.ORDER_DIG_TILE;
			if (digsBackwall && !digsTile) return STRINGS.ONIACCESS.GLANCE.ORDER_DIG_BACKWALL;
			return STRINGS.ONIACCESS.GLANCE.ORDER_DIG;
		}

		/// <summary>
		/// The name of what a dig order on this cell removes, for a list that
		/// groups dig orders by material. Mirrors <c>Diggable.OnSolidChanged</c>:
		/// an order can take the solid tile, the natural backwall behind it, or
		/// both, and the tile goes first, so it names the order when present.
		/// </summary>
		public static string DigTargetName(int cell) {
			var go = Grid.Objects[cell, (int)ObjectLayer.DigPlacer];
			var diggable = go != null ? go.GetComponent<Diggable>() : null;
			if (diggable != null) {
				if (diggable.WillDigTile() && Grid.IsSolidCell(cell)) return Grid.Element[cell].name;
				if (diggable.WillDigBackwall() && BackwallManager.HasBackwall(cell))
					return ElementFormat.FormatBackwallName(BackwallManager.At(cell).Element);
			}
			return Grid.Element[cell].name;
		}

		/// <summary>
		/// The key that groups a build, replace or deconstruct order with others
		/// of the same building, and a harvest or uproot order with others of
		/// the same plant: the prefab id. Null for an order with no such key.
		/// </summary>
		public static string SameTypeKey(OrderHit hit) {
			switch (hit.Type.Kind) {
				case OrderKind.Build:
				case OrderKind.Replace:
				case OrderKind.Deconstruct:
					return hit.Target.GetComponent<Building>().Def.PrefabID;
				case OrderKind.Harvest:
				case OrderKind.Uproot:
					return hit.Target.GetComponent<KPrefabID>().PrefabTag.Name;
				default:
					return null;
			}
		}
	}
}
