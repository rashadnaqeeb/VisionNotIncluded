namespace OniAccess.GameHelpers {
	/// <summary>
	/// The fog of war. Nothing under an unrevealed cell is read, by any reader:
	/// this is the one test they all use.
	///
	/// <c>Grid.IsVisible</c> is the game's own test: it also answers true
	/// everywhere when the fog is switched off (debug, a revealed sandbox map).
	/// <c>Grid.Visible</c> alone does not, so the two disagree there.
	/// </summary>
	public static class Fog {
		/// <summary>Whether the player has seen this cell. False for a cell off the grid.</summary>
		public static bool IsRevealed(int cell) => Grid.IsValidCell(cell) && Grid.IsVisible(cell);
	}
}
