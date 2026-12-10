using System.Collections.Generic;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// What the cluster map says of a hex, read live from the game's grid.
	/// - A hidden hex is "unexplored".
	/// - A peeked hex says the game's "UNKNOWN OBJECT DETECTED!" when an object
	///   the telescope has peeked is there (an entity that is visible and whose
	///   own reveal level is Peeked), never its name; otherwise "unseen".
	/// - A visible hex names what is there. Empty harvestable resource containers
	///   are entities the game makes unselectable, and are left out like
	///   everything the player cannot select. Nothing left is the game's
	///   "EMPTY SPACE".
	/// </summary>
	public static class HexAnnouncer {
		/// <summary>The hex's readout.</summary>
		public static string AnnounceHex(AxialI location) {
			switch (ClusterGrid.Instance.GetCellRevealLevel(location)) {
				case ClusterRevealLevel.Hidden:
					return STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED;
				case ClusterRevealLevel.Peeked:
					return AnnouncePeeked(location);
				default:
					return Join(Listed(location), ", ", entity => entity.Name);
			}
		}

		/// <summary>The I key: each thing's name with the names of its status
		/// items. Fog reads as in the readout.</summary>
		public static string AnnounceDetails(AxialI location) {
			switch (ClusterGrid.Instance.GetCellRevealLevel(location)) {
				case ClusterRevealLevel.Hidden:
					return STRINGS.ONIACCESS.TILE_CURSOR.UNEXPLORED;
				case ClusterRevealLevel.Peeked:
					return AnnouncePeeked(location);
				default:
					return Join(Listed(location), ". ", Details);
			}
		}

		/// <summary>The things on a visible hex the player can select, in the
		/// game's order. Empty on a hex that is not revealed.</summary>
		public static List<ClusterGridEntity> Listed(AxialI location) {
			var listed = new List<ClusterGridEntity>();
			foreach (var entity in ClusterGrid.Instance.GetVisibleEntitiesAtCell(location))
				if (IsListed(entity)) listed.Add(entity);
			return listed;
		}

		/// <summary>Whether a visible thing is named and selectable on the map.</summary>
		public static bool IsListed(ClusterGridEntity entity) {
			if (!entity.IsVisible) return false;
			var selectable = entity.GetComponent<KSelectable>();
			return selectable == null || selectable.IsSelectable;
		}

		/// <summary>Whether a peeked hex holds an object the telescope has peeked.</summary>
		public static bool HasPeekedObject(AxialI location) {
			foreach (var entity in ClusterGrid.Instance.GetEntitiesOnCell(location))
				if (entity.IsVisible && entity.IsVisibleInFOW == ClusterRevealLevel.Peeked) return true;
			return false;
		}

		private static string AnnouncePeeked(AxialI location) =>
			HasPeekedObject(location)
				? (string)STRINGS.UI.CLUSTERMAP.TOOLTIP_PEEKED_HEX_WITH_OBJECT
				: (string)STRINGS.ONIACCESS.CLUSTER_MAP.UNSEEN;

		private static string Join(List<ClusterGridEntity> entities, string separator, System.Func<ClusterGridEntity, string> line) {
			if (entities.Count == 0) return STRINGS.UI.CLUSTERMAP.TOOLTIP_EMPTY_HEX;
			var parts = new List<string>(entities.Count);
			foreach (var entity in entities) parts.Add(line(entity));
			return string.Join(separator, parts);
		}

		private static string Details(ClusterGridEntity entity) {
			var parts = new List<string> { entity.Name };
			var selectable = entity.GetComponent<KSelectable>();
			if (selectable != null) {
				foreach (var status in selectable.GetStatusItemGroup()) {
					string name = status.GetName();
					if (!string.IsNullOrEmpty(name)) parts.Add(name);
				}
			}
			return string.Join(", ", parts);
		}
	}
}
