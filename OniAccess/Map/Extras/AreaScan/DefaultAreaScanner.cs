using System.Collections.Generic;
using System.Linq;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor;

namespace OniAccess.Map.Extras.AreaScan {
	/// <summary>
	/// Area scan for the default overlay and every overlay without its own.
	/// Reports: unexplored %, solid/liquid/gas/vacuum breakdown,
	/// building count by type, dupe count, critter count,
	/// pending order count by type.
	/// </summary>
	internal static class DefaultAreaScanner {
		// The orders the scan counts, in the order a cell's orders are first met.
		private static readonly OrderKind[] CountedOrders = {
			OrderKind.Dig, OrderKind.Mop, OrderKind.Build, OrderKind.Deconstruct,
			OrderKind.Harvest, OrderKind.Uproot, OrderKind.Sweep,
		};

		internal static string Scan(CursorArea area) {
			var tokens = new List<string>();
			AreaScanUtil.AddUnexploredToken(tokens, area);

			int solid = 0, liquid = 0, gas = 0, vacuum = 0;
			var buildings = new Dictionary<string, int>();
			var seenBuildings = new HashSet<UnityEngine.GameObject>();
			int dupeCount = 0;
			int critterCount = 0;
			var orders = new Dictionary<string, int>();
			var seenOrders = new HashSet<(OrderKind, UnityEngine.GameObject)>();
			var hits = new List<OrderHit>();

			var cells = area.Cells;
			for (int i = 0; i < cells.Count; i++) {
				int cell = cells[i];
				var element = Grid.Element[cell];
				if (element.IsSolid)
					solid++;
				else if (element.IsLiquid)
					liquid++;
				else if (element.IsGas)
					gas++;
				else if (element.IsVacuum)
					vacuum++;

				CountBuildingOnLayer(cell, ObjectLayer.Building, buildings, seenBuildings);
				CountBuildingOnLayer(cell, ObjectLayer.AttachableBuilding, buildings, seenBuildings);
				CountEntities(cell, ref dupeCount, ref critterCount);
				CountOrders(cell, hits, orders, seenOrders);
			}

			AddStatePercent(tokens, STRINGS.ONIACCESS.BIG_CURSOR.SOLID, solid, area.TotalCells);
			AddStatePercent(tokens, STRINGS.ONIACCESS.BIG_CURSOR.LIQUID, liquid, area.TotalCells);
			AddStatePercent(tokens, STRINGS.ONIACCESS.BIG_CURSOR.GAS, gas, area.TotalCells);
			AddStatePercent(tokens, STRINGS.ONIACCESS.BIG_CURSOR.VACUUM, vacuum, area.TotalCells);

			foreach (var kv in buildings.OrderByDescending(kv => kv.Value))
				tokens.Add(string.Format(
					STRINGS.ONIACCESS.BIG_CURSOR.BUILDING_COUNT,
					kv.Value, kv.Key));

			if (dupeCount > 0) {
				string fmt = dupeCount == 1
					? (string)STRINGS.ONIACCESS.BIG_CURSOR.DUPE_SINGULAR
					: (string)STRINGS.ONIACCESS.BIG_CURSOR.DUPE_PLURAL;
				tokens.Add(string.Format(fmt, dupeCount));
			}
			if (critterCount > 0) {
				string fmt = critterCount == 1
					? (string)STRINGS.ONIACCESS.BIG_CURSOR.CRITTER_SINGULAR
					: (string)STRINGS.ONIACCESS.BIG_CURSOR.CRITTER_PLURAL;
				tokens.Add(string.Format(fmt, critterCount));
			}

			foreach (var kv in orders.OrderByDescending(kv => kv.Value))
				tokens.Add(string.Format(
					STRINGS.ONIACCESS.BIG_CURSOR.ORDER_COUNT,
					kv.Value, kv.Key));

			return tokens.Count > 0
				? string.Join(", ", tokens)
				: (string)STRINGS.ONIACCESS.BIG_CURSOR.EMPTY;
		}

		private static void AddStatePercent(List<string> tokens, string label,
				int count, int total) {
			if (count == 0) return;
			tokens.Add(string.Format(
				STRINGS.ONIACCESS.BIG_CURSOR.ELEMENT_PCT, label, AreaScanUtil.Percent(count, total)));
		}

		// Each building is counted once however many cells it covers. Plants
		// are left to the Crops scan, and buried objects not yet uncovered
		// (a buried geyser) are not counted.
		private static void CountBuildingOnLayer(int cell, ObjectLayer layer,
				Dictionary<string, int> buildings, HashSet<UnityEngine.GameObject> seen) {
			var go = Grid.Objects[cell, (int)layer];
			if (go == null) return;
			if (go.GetComponent<Growing>() != null) return;
			var uncoverable = go.GetComponent<Uncoverable>();
			if (uncoverable != null && !uncoverable.IsUncovered) return;
			if (!seen.Add(go)) return;
			string name = GetBuildingName(go);
			if (name == null) return;
			if (buildings.ContainsKey(name))
				buildings[name]++;
			else
				buildings[name] = 1;
		}

		// A building under construction counts under the same name as a
		// finished one. Other objects on the building layers are not buildings.
		private static string GetBuildingName(UnityEngine.GameObject go) {
			var bc = go.GetComponent<BuildingComplete>();
			if (bc != null) return bc.Def.Name;
			var buc = go.GetComponent<BuildingUnderConstruction>();
			if (buc != null) return buc.Def.Name;
			return null;
		}

		// The Minion layer holds one object per cell, so two duplicants on one
		// cell count as one.
		private static void CountEntities(int cell, ref int dupeCount,
				ref int critterCount) {
			if (Grid.Objects[cell, (int)ObjectLayer.Minion] != null)
				dupeCount++;

			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			if (go == null) return;
			for (var item = go.GetComponent<Pickupable>().objectLayerListItem;
				item != null; item = item.nextItem) {
				if (item.gameObject.GetComponent<CreatureBrain>() != null)
					critterCount++;
			}
		}

		// Each order object is counted once, so a multi-cell building or a
		// two-cell bridge is one order, not one per occupied cell.
		private static void CountOrders(int cell, List<OrderHit> hits,
				Dictionary<string, int> orders, HashSet<(OrderKind, UnityEngine.GameObject)> seen) {
			for (int k = 0; k < CountedOrders.Length; k++) {
				hits.Clear();
				Orders.Collect(cell, CountedOrders[k], hits);
				for (int h = 0; h < hits.Count; h++) {
					if (!seen.Add((CountedOrders[k], hits[h].Target))) continue;
					string label = OrderName(CountedOrders[k]);
					if (orders.ContainsKey(label))
						orders[label]++;
					else
						orders[label] = 1;
				}
			}
		}

		// The game's tool names. Uproot has no tool of its own; it is the
		// game's user menu action.
		private static string OrderName(OrderKind kind) {
			switch (kind) {
				case OrderKind.Dig: return STRINGS.UI.TOOLS.DIG.TOOLNAME;
				case OrderKind.Mop: return STRINGS.UI.TOOLS.MOP.TOOLNAME;
				case OrderKind.Build: return STRINGS.UI.TOOLS.BUILD.TOOLNAME;
				case OrderKind.Deconstruct: return STRINGS.UI.TOOLS.DECONSTRUCT.TOOLNAME;
				case OrderKind.Harvest: return STRINGS.UI.TOOLS.HARVEST.TOOLNAME;
				case OrderKind.Uproot: return STRINGS.UI.USERMENUACTIONS.UPROOT.NAME;
				case OrderKind.Sweep: return STRINGS.UI.TOOLS.MARKFORSTORAGE.TOOLNAME;
				default: throw new System.ArgumentOutOfRangeException(nameof(kind), kind, null);
			}
		}
	}
}
