namespace OniAccess.GameHelpers {
	/// <summary>The four ways the tile cursor steps. (The game has a global
	/// type named Direction, which would win over one of that name here.)</summary>
	public enum StepDirection { Up, Down, Left, Right }

	/// <summary>Direction words, shared by every readout.</summary>
	public static class DirectionNames {
		/// <summary>"up", "down", "left" or "right".</summary>
		public static string Name(StepDirection direction) {
			switch (direction) {
				case StepDirection.Up: return STRINGS.ONIACCESS.SCANNER.DIRECTION_UP;
				case StepDirection.Down: return STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN;
				case StepDirection.Left: return STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT;
				default: return STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT;
			}
		}

		/// <summary>The cell next to <paramref name="cell"/> on the whole grid, or
		/// <c>Grid.InvalidCell</c> at the grid's edge. A world's edge on the
		/// shared grid is not the grid's: see the cursor's bounds.</summary>
		public static int Neighbor(int cell, StepDirection direction) {
			switch (direction) {
				case StepDirection.Up: return Grid.CellAbove(cell);
				case StepDirection.Down: return Grid.CellBelow(cell);
				case StepDirection.Left: return Grid.CellLeft(cell);
				default: return Grid.CellRight(cell);
			}
		}

		public static string EightDirectionToString(EightDirection dir) {
			switch (dir) {
				case EightDirection.Up: return (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_UP;
				case EightDirection.UpLeft: return (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_UP_LEFT;
				case EightDirection.Left: return (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_LEFT;
				case EightDirection.DownLeft: return (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN_LEFT;
				case EightDirection.Down: return (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN;
				case EightDirection.DownRight: return (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_DOWN_RIGHT;
				case EightDirection.Right: return (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_RIGHT;
				case EightDirection.UpRight: return (string)STRINGS.ONIACCESS.SCANNER.DIRECTION_UP_RIGHT;
				default: return dir.ToString();
			}
		}
	}
}
