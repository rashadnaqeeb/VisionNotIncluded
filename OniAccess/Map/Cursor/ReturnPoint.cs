namespace OniAccess.Map.Cursor {
	/// <summary>
	/// The cell the Backspace key returns to: where the cursor was before its
	/// last jump. One level only. Any feature that jumps the cursor (a scanner
	/// teleport, home, a bookmark, a duplicant, fast travel, a jump from
	/// another screen) arms it with the cell the cursor is leaving.
	/// </summary>
	public static class ReturnPoint {
		private static int _cell = Grid.InvalidCell;
		private static int _worldId = -1;

		/// <summary>Whether Backspace has somewhere to go on the active world.</summary>
		public static bool Armed => _cell != Grid.InvalidCell && _worldId == ClusterManager.Instance.activeWorldId;

		/// <summary>
		/// Arm Backspace to return to <paramref name="fromCell"/>, the cell the
		/// cursor was on before a jump. Call it before the jump to arm whether
		/// or not the cursor moves (a scanner teleport, a duplicant jump), or
		/// after it through <see cref="ArmIfMoved"/> so that a jump that went
		/// nowhere keeps the earlier return point (home, bookmarks, fast travel).
		/// </summary>
		public static void Arm(int fromCell) {
			_cell = fromCell;
			_worldId = ClusterManager.Instance.activeWorldId;
		}

		/// <summary>Arm Backspace to return to <paramref name="fromCell"/>, unless
		/// the cursor is still on it.</summary>
		public static void ArmIfMoved(int fromCell) {
			if (TileCursor.Cell != fromCell) Arm(fromCell);
		}

		/// <summary>The Backspace key: go back and disarm. Says so when there is nowhere to go.</summary>
		internal static void Return() {
			if (!Armed) {
				MapInput.Refuse(STRINGS.ONIACCESS.TILE_CURSOR.NO_RETURN_POINT);
				return;
			}
			int cell = _cell;
			Clear();
			TileCursor.JumpTo(cell, MoveCause.Jump);
		}

		internal static void Clear() {
			_cell = Grid.InvalidCell;
			_worldId = -1;
		}
	}
}
