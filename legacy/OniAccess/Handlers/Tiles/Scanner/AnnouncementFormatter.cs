namespace OniAccess.Handlers.Tiles.Scanner {
	/// <summary>
	/// Static methods for building scanner speech strings.
	/// Distance is exact tile offset from cursor, vertical first then horizontal.
	/// </summary>
	public static class AnnouncementFormatter {
		public static string FormatEntityInstance(
			string name, int cursorCell, int targetCell, int index, int count,
			string massInfo = null) {
			string distance = FormatDistance(cursorCell, targetCell);
			string position = string.Format(
				(string)STRINGS.ONIACCESS.SCANNER.INSTANCE_OF, index, count);
			if (massInfo != null) {
				if (distance.Length > 0)
					return string.Format(
						(string)STRINGS.ONIACCESS.SCANNER.INSTANCE_WITH_DISTANCE_MASS,
						name, distance, massInfo, position);
				return string.Format(
					(string)STRINGS.ONIACCESS.SCANNER.INSTANCE_NO_DISTANCE_MASS,
					name, massInfo, position);
			}
			if (distance.Length > 0)
				return string.Format(
					(string)STRINGS.ONIACCESS.SCANNER.INSTANCE_WITH_DISTANCE,
					name, distance, position);
			return string.Format(
				(string)STRINGS.ONIACCESS.SCANNER.INSTANCE_NO_DISTANCE,
				name, position);
		}

		public static string FormatClusterInstance(
			int tileCount, string name, int cursorCell, int targetCell,
			int index, int count) {
			if (tileCount == 1)
				return FormatEntityInstance(name, cursorCell, targetCell, index, count);
			string label = string.Format(
				(string)STRINGS.ONIACCESS.SCANNER.CLUSTER_LABEL, tileCount, name);
			return FormatEntityInstance(label, cursorCell, targetCell, index, count);
		}

		public static string FormatOrderClusterInstance(
			int tileCount, string orderType, string targetName,
			int cursorCell, int targetCell, int index, int count) {
			string label;
			if (tileCount == 1)
				label = string.Format(
					(string)STRINGS.ONIACCESS.SCANNER.ORDER_LABEL,
					orderType, targetName);
			else
				label = string.Format(
					(string)STRINGS.ONIACCESS.SCANNER.ORDER_CLUSTER_LABEL,
					tileCount, orderType, targetName);
			return FormatEntityInstance(label, cursorCell, targetCell, index, count);
		}

		// FormatDistance is in OniAccess/Game/GridDistance.cs.
	}
}
