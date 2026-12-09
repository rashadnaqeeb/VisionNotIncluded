namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// Whether the line sections say a line's shape ("horizontal", "up right
	/// corner"). They do unless something else tells the player the shape: the
	/// audio area sets <see cref="ShapesSpoken"/> to follow its pipe shape
	/// sounds, so the readout does not say what was just played.
	/// </summary>
	public static class LineShapes {
		public static System.Func<bool> ShapesSpoken = () => true;

		internal static void Reset() => ShapesSpoken = () => true;
	}
}
