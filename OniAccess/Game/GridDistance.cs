namespace OniAccess.GameHelpers {
	/// <summary>
	/// The offset from one cell to another as spoken: vertical first, then
	/// horizontal ("3 up 2 left"). Empty when both cells are the same.
	/// </summary>
	public static class GridDistance {
		public static string FormatDistance(int cursorCell, int targetCell) {
			int cursorRow = Grid.CellRow(cursorCell);
			int cursorCol = Grid.CellColumn(cursorCell);
			int targetRow = Grid.CellRow(targetCell);
			int targetCol = Grid.CellColumn(targetCell);

			int dy = targetRow - cursorRow;
			int dx = targetCol - cursorCol;

			string vertical = FormatAxis(dy,
				(string)STRINGS.ONIACCESS.SCANNER.DISTANCE_VERTICAL,
				(string)STRINGS.ONIACCESS.SCANNER.DIRECTION_UP,
				(string)STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN);
			string horizontal = FormatAxis(dx,
				(string)STRINGS.ONIACCESS.SCANNER.DISTANCE_HORIZONTAL,
				(string)STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT,
				(string)STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT);

			if (vertical != null && horizontal != null)
				return string.Format(
					(string)STRINGS.ONIACCESS.SCANNER.DISTANCE_BOTH,
					vertical, horizontal);
			if (vertical != null)
				return vertical;
			if (horizontal != null)
				return horizontal;
			return "";
		}

		private static string FormatAxis(
				int delta, string format, string positive, string negative) {
			if (delta > 0)
				return string.Format(format, delta, positive);
			if (delta < 0)
				return string.Format(format, -delta, negative);
			return null;
		}
	}
}
