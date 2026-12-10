using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Building.Readout {
	/// <summary>
	/// While placing a building, names what the game highlights for support
	/// buildings. Placing a support building (Kitchen Tools and the like)
	/// names the buildings it would optimize from here; placing a building
	/// that can be optimized names the support buildings whose range covers
	/// it. Boosts that do not stack skip buildings that already have one, as
	/// SupportBuildingPreview.HighlightReceptors does.
	/// </summary>
	public sealed class SupportBuildingSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var def = Placement.Def;
			if (def == null || !(PlayerController.Instance.ActiveTool is BuildTool)) return;
			int origin = Placement.OriginAt(cell);
			if (!Grid.IsValidCell(origin)) return;

			var support = def.BuildingComplete.GetComponent<SupportBuilding>();
			if (support != null) {
				Add(into, STRINGS.ONIACCESS.BUILD_MENU.SUPPORT_OPTIMIZES, ReceptorsInRange(support, origin));
				return;
			}
			var receptor = def.BuildingComplete.GetComponent<SupportBuildingReceptor>();
			if (receptor != null)
				Add(into, STRINGS.ONIACCESS.BUILD_MENU.SUPPORT_OPTIMIZED_BY, SupportBuildingsCovering(def, receptor, origin));
		}

		private static void Add(List<string> into, LocString format, List<string> names) {
			if (names.Count > 0) into.Add(string.Format(format, string.Join(", ", names)));
		}

		// Built buildings in range of a support building placed at origin that
		// it would optimize.
		private static List<string> ReceptorsInRange(SupportBuilding support, int origin) {
			var names = new List<string>();
			var boost = support.GetBoostData();
			foreach (var receptor in SupportBuildingRange.CompatibleReceptors(support, origin)) {
				if (!boost.CanStack && receptor.GetAppliedBoostWithID(boost.Id) != null) continue;
				names.Add(receptor.GetComponent<KSelectable>().GetName());
			}
			return names;
		}

		// Support buildings, built or under construction, whose range reaches
		// any cell of the building being placed at origin. The search box spans
		// the widest support range among the game's buildings.
		private static List<string> SupportBuildingsCovering(BuildingDef def, SupportBuildingReceptor receptor, int origin) {
			var names = new List<string>();
			var orientation = Placement.CurrentOrientation();
			var footprint = new List<int>();
			foreach (var offset in def.PlacementOffsets) {
				int c = Grid.OffsetCell(origin, Rotatable.GetRotatedCellOffset(offset, orientation));
				if (Grid.IsValidCell(c)) footprint.Add(c);
			}
			if (footprint.Count == 0) return names;

			int reach = SupportBuildingRange.MaxReach();
			int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
			foreach (int c in footprint) {
				Grid.CellToXY(c, out int x, out int y);
				if (x < minX) minX = x;
				if (y < minY) minY = y;
				if (x > maxX) maxX = x;
				if (y > maxY) maxY = y;
			}

			var seen = new HashSet<UnityEngine.GameObject>();
			for (int x = minX - reach; x <= maxX + reach; x++) {
				for (int y = minY - reach; y <= maxY + reach; y++) {
					int c = Grid.XYToCell(x, y);
					if (!Grid.IsValidCell(c)) continue;
					var go = Grid.Objects[c, (int)ObjectLayer.Building];
					if (go == null || !seen.Add(go)) continue;
					var support = go.GetComponent<SupportBuilding>();
					if (support == null || !support.GetBoostData().IsReceptorCompatible(support, receptor)) continue;
					if (!SupportBuildingRange.Covers(support, Grid.PosToCell(support), footprint)) continue;
					names.Add(Bridges.ConstructionName(go, go.GetComponent<KSelectable>()));
				}
			}
			return names;
		}
	}
}
