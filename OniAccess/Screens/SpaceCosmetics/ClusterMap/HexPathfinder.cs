using System.Collections.Generic;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The cluster map's pathfinder (Space sets the start, D measures to the
	/// cursor): a breadth-first search over the hex grid, once through revealed
	/// hexes only and once also through fog. A visible asteroid blocks the way
	/// except at the two ends. It is the mod's own measure: it does not ask a
	/// rocket's range or whether it can fly through fog.
	/// </summary>
	public static class HexPathfinder {
		public struct PathResult {
			public int VisiblePathLength;
			public int FogPathLength;
			public int FogCellCount;
			public bool HasVisiblePath;
			public bool HasFogPath;
		}

		public static PathResult FindPath(AxialI start, AxialI end) {
			var visible = ShortestPath(start, end, allowFog: false);
			var fog = ShortestPath(start, end, allowFog: true);
			return new PathResult {
				HasVisiblePath = visible != null,
				VisiblePathLength = visible?.Count ?? 0,
				HasFogPath = fog != null,
				FogPathLength = fog?.Count ?? 0,
				FogCellCount = fog?.FindAll(hex => !ClusterGrid.Instance.IsCellVisible(hex)).Count ?? 0,
			};
		}

		/// <summary>
		/// The spoken result: the visible path, or the fog path when only it exists
		/// or it is shorter, with how many of its hexes are fogged.
		/// </summary>
		public static string FormatResult(PathResult result) {
			if (!result.HasVisiblePath && !result.HasFogPath)
				return STRINGS.ONIACCESS.CLUSTER_MAP.NO_PATH;
			if (!result.HasVisiblePath)
				return string.Format(STRINGS.ONIACCESS.CLUSTER_MAP.PATH_THROUGH_FOG, result.FogPathLength, result.FogCellCount);
			if (result.HasFogPath && result.FogPathLength < result.VisiblePathLength)
				return string.Format(STRINGS.ONIACCESS.CLUSTER_MAP.PATH_FOG_WITH_ALT,
					result.FogPathLength, result.FogCellCount, result.VisiblePathLength);
			return string.Format(STRINGS.ONIACCESS.CLUSTER_MAP.PATH_RESULT, result.VisiblePathLength);
		}

		// The hexes of a shortest path, the end included and the start not; null when there
		// is no path.
		private static List<AxialI> ShortestPath(AxialI start, AxialI end, bool allowFog) {
			var path = new List<AxialI>();
			if (start == end) return path;
			var grid = ClusterGrid.Instance;
			var cameFrom = new Dictionary<AxialI, AxialI> { [start] = start };
			var queue = new Queue<AxialI>();
			queue.Enqueue(start);
			while (queue.Count > 0) {
				var current = queue.Dequeue();
				foreach (var direction in AxialI.DIRECTIONS) {
					var next = current + direction;
					if (!grid.IsValidCell(next) || cameFrom.ContainsKey(next)) continue;
					if (next != end && grid.HasVisibleAsteroidAtCell(next)) continue;
					if (!allowFog && !grid.IsCellVisible(next)) continue;
					cameFrom[next] = current;
					if (next == end) {
						for (var hex = end; hex != start; hex = cameFrom[hex]) path.Add(hex);
						return path;
					}
					queue.Enqueue(next);
				}
			}
			return null;
		}
	}
}
