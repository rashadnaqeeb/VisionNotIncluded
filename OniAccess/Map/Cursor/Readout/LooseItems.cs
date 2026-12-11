namespace OniAccess.Map.Cursor.Readout {
	/// <summary>
	/// The things on a cell that the game keeps as pickupables: loose items,
	/// critters and duplicants. The grid holds the first; the rest hang off it.
	/// </summary>
	internal static class LooseItems {
		/// <summary>The first on a cell, or null; step through them with <c>nextItem</c>.</summary>
		public static ObjectLayerListItem First(int cell) {
			var go = Grid.Objects[cell, (int)ObjectLayer.Pickupables];
			return go == null ? null : go.GetComponent<Pickupable>().objectLayerListItem;
		}
	}
}
