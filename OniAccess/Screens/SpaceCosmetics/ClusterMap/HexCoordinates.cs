namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// Hex distance and compass direction on the cluster map: "5 northeast".
	/// The direction is the angle between the two hexes' places on the map,
	/// north at the top, in eight buckets of 45 degrees.
	/// </summary>
	public static class HexCoordinates {
		private static string Compass(int index) {
			switch (index) {
				case 0: return STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS.NORTH;
				case 1: return STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS.NORTHEAST;
				case 2: return STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS.EAST;
				case 3: return STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS.SOUTHEAST;
				case 4: return STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS.SOUTH;
				case 5: return STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS.SOUTHWEST;
				case 6: return STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS.WEST;
				default: return STRINGS.ONIACCESS.CLUSTER_MAP.COMPASS.NORTHWEST;
			}
		}

		/// <summary>Distance and direction from one hex to another, or "here" for the same hex.</summary>
		public static string Format(AxialI origin, AxialI target) {
			string way = Direction(origin, target);
			return way.Length == 0 ? (string)STRINGS.ONIACCESS.SCANNER.HERE : way;
		}

		/// <summary>Distance and direction, or empty for the same hex.</summary>
		public static string Direction(AxialI origin, AxialI target) {
			int distance = AxialUtil.GetDistance(origin, target);
			if (distance == 0) return "";
			return string.Format(STRINGS.ONIACCESS.CLUSTER_MAP.HEX_COORDINATES, distance, GetCompassDirection(origin, target));
		}

		/// <summary>One of the eight compass words, from the angle between the
		/// two hexes' places on the map.</summary>
		public static string GetCompassDirection(AxialI origin, AxialI target) => Compass(CompassIndex(origin, target));

		/// <summary>0 for north, going clockwise to 7 for northwest.</summary>
		internal static int CompassIndex(AxialI origin, AxialI target) {
			var from = AxialUtil.AxialToWorld(origin.r, origin.q);
			var to = AxialUtil.AxialToWorld(target.r, target.q);
			float angle = UnityEngine.Mathf.Atan2(to.y - from.y, to.x - from.x) * UnityEngine.Mathf.Rad2Deg;
			if (angle < 0f) angle += 360f;
			// Turned so north (+y, 90 degrees) is 0 and the angle grows clockwise.
			float fromNorth = (450f - angle) % 360f;
			return (int)((fromNorth + 22.5f) / 45f) % 8;
		}
	}
}
