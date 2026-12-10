namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The cluster map's cursor: one hex, standing in for the mouse. It is the
	/// mod's own state, not the game's: it starts on the active world's hex
	/// when the map opens, stays where it was while a screen is over the map,
	/// and is forgotten when the map closes.
	/// </summary>
	public static class HexCursor {
		/// <summary>The hex the cursor is on.</summary>
		public static AxialI Location { get; private set; }

		/// <summary>Whether the cursor has a place on this visit to the map.</summary>
		public static bool Placed { get; private set; }

		/// <summary>Put the cursor on a hex, saying nothing.</summary>
		public static void Set(AxialI location) {
			Location = location;
			Placed = true;
		}

		/// <summary>The map closed: the next visit starts on the active world again.</summary>
		public static void Forget() {
			Placed = false;
			Location = AxialI.ZERO;
		}

		/// <summary>
		/// The hex direction an arrow means from a hex. Left and Right are
		/// always west and east. The hexes are pointy-topped, so up and down
		/// alternate between the two diagonals by the parity of q: on even q Up
		/// is northeast and Down southeast, on odd q Up is northwest and Down
		/// southwest. Repeated Up zigzags north, and Down retraces the same hexes.
		/// </summary>
		public static AxialI ArrowToHexDirection(AxialI current, Arrow arrow) {
			bool evenQ = (current.q & 1) == 0;
			switch (arrow) {
				case Arrow.Left: return AxialI.WEST;
				case Arrow.Right: return AxialI.EAST;
				case Arrow.Up: return evenQ ? AxialI.NORTHEAST : AxialI.NORTHWEST;
				default: return evenQ ? AxialI.SOUTHEAST : AxialI.SOUTHWEST;
			}
		}

		public enum Arrow { Up, Down, Left, Right }
	}
}
