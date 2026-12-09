using UnityEngine;

namespace OniAccess.GameHelpers {
	/// <summary>What the game's built tiles are, where a reader has to tell.</summary>
	public static class Tiles {
		/// <summary>
		/// A finished tile whose cell is no longer solid. Its material was
		/// replaced under it (the sandbox Fill tool does this), so nothing
		/// stands there any more: it is not read as a tile, and the element
		/// is read instead.
		/// </summary>
		public static bool IsHollowTile(GameObject go, int cell) {
			var occupier = go.GetComponent<SimCellOccupier>();
			return occupier != null && occupier.doReplaceElement && !Grid.Solid[cell];
		}
	}
}
