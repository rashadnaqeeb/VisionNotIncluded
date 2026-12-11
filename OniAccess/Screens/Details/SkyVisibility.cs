using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// Which cells of the sky a telescope, a space scanner or mission control
	/// needs, and which of them are blocked. The game shows this as an overlay
	/// of the scanned cells and tells only a percentage in words.
	///
	/// The scan is the game's own shape (<c>SkyVisibilityInfo</c>): from a
	/// cell of the building outwards to the left and to the right, flat for the
	/// telescopes and mission control, rising one row per column for the space
	/// scanner. The game stops counting at the first blocked cell on each
	/// side; every blocked cell is listed here, so the player knows what to dig.
	/// </summary>
	internal static class SkyVisibility {
		/// <summary>The scan of a building that needs the sky. False for anything else.</summary>
		internal static bool TryGetSkyVisibilityInfo(GameObject target, out SkyVisibilityInfo info) {
			var skyMon = target.GetSMI<SkyVisibilityMonitor.Instance>();
			if (skyMon != null) {
				info = skyMon.def.skyVisibilityInfo;
				return true;
			}

			var telescope = target.GetSMI<ClusterTelescope.Instance>();
			if (telescope != null) {
				info = telescope.def.skyVisibilityInfo;
				return true;
			}

			if (target.GetComponent<Telescope>() != null) {
				info = TelescopeConfig.SKY_VISIBILITY_INFO;
				return true;
			}

			if (target.GetSMI<ClusterCometDetector.Instance>() != null
				|| target.GetSMI<CometDetector.Instance>() != null) {
				info = CometDetectorConfig.SKY_VISIBILITY_INFO;
				return true;
			}

			info = default;
			return false;
		}

		/// <summary>The line for the Properties tab: the sky is clear, or the
		/// blocked cells. A flat scan gives its height once and then the columns.</summary>
		internal static string Describe(GameObject target, SkyVisibilityInfo info) {
			var blocked = BlockedCells(target, info);
			bool flat = info.verticalStep == 0;
			int origin = GridCoordinates.OriginCell();
			int height = Grid.CellRow(Grid.OffsetCell(Grid.PosToCell(target), info.scanLeftOffset)) - Grid.CellRow(origin);

			if (blocked.Count == 0) {
				return flat
					? string.Format(STRINGS.ONIACCESS.DETAILS.SKY_CLEAR_AT_HEIGHT, height)
					: (string)STRINGS.ONIACCESS.DETAILS.SKY_CLEAR;
			}

			var cells = new List<string>(blocked.Count);
			if (flat) {
				int originX = Grid.CellColumn(origin);
				foreach (var (x, _) in blocked) cells.Add((x - originX).ToString());
				return string.Format(STRINGS.ONIACCESS.DETAILS.SKY_BLOCKED_AT_HEIGHT, height, string.Join(", ", cells));
			}
			foreach (var (x, y) in blocked) cells.Add(GridCoordinates.Format(x, y));
			return string.Format(STRINGS.ONIACCESS.DETAILS.SKY_BLOCKED, string.Join("; ", cells));
		}

		/// <summary>The blocked cells of the scan, as grid columns and rows: the
		/// left side from the building outwards, then the right side. Inside a
		/// rocket nothing is blocked, as in the game.</summary>
		private static List<(int x, int y)> BlockedCells(GameObject target, SkyVisibilityInfo info) {
			var blocked = new List<(int, int)>();
			int centerCell = Grid.PosToCell(target);
			WorldContainer world = ClusterManager.Instance.GetWorld(Grid.WorldIdx[centerCell]);
			if (world.IsModuleInterior) return blocked;

			Collect(Grid.OffsetCell(centerCell, info.scanLeftOffset), -1, 0, info.scanLeftCount);
			// Where both sides start at one cell, the left side has it.
			int rightStart = info.scanLeftOffset == info.scanRightOffset ? 1 : 0;
			Collect(Grid.OffsetCell(centerCell, info.scanRightOffset), 1, rightStart, info.scanRightCount);
			return blocked;

			void Collect(int origin, int side, int first, int last) {
				for (int i = first; i <= last; i++) {
					int cell = Grid.OffsetCell(origin, i * side, i * info.verticalStep);
					if (!SkyVisibilityInfo.IsVisible(cell, world))
						blocked.Add((Grid.CellColumn(cell), Grid.CellRow(cell)));
				}
			}
		}
	}
}
