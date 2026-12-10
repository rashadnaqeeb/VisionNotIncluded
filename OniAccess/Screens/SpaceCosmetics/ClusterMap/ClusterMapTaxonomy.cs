using OniAccess.Map.Scanner.Core;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// The cluster map scanner's categories, in spoken order: All, then
	/// Asteroids, Rockets, Points of interest, Meteor showers, Unknown. All
	/// holds everything the others hold. None has subcategories.
	/// </summary>
	public static class ClusterMapTaxonomy {
		public static class Categories {
			public const string All = "All";
			public const string Asteroids = "Asteroids";
			public const string Rockets = "Rockets";
			public const string POIs = "POIs";
			public const string Meteors = "Meteors";
			public const string Unknown = "Unknown";
		}

		private static readonly string[] _categoryOrder = {
			Categories.All,
			Categories.Asteroids,
			Categories.Rockets,
			Categories.POIs,
			Categories.Meteors,
			Categories.Unknown,
		};

		/// <summary>A category's place in the order; an unknown key comes last.</summary>
		public static int CategorySortIndex(string name) {
			for (int i = 0; i < _categoryOrder.Length; i++) {
				if (_categoryOrder[i] == name) return i;
			}
			return _categoryOrder.Length;
		}

		/// <summary>The categories as the scanner's core takes them.</summary>
		public static ScanTaxonomy Create() {
			var t = new ScanTaxonomy(() => STRINGS.ONIACCESS.CLUSTER_MAP.CATEGORIES.ALL);
			t.Add(new ScanCategoryDef(Categories.All, () => STRINGS.ONIACCESS.CLUSTER_MAP.CATEGORIES.ALL));
			t.Add(new ScanCategoryDef(Categories.Asteroids, () => STRINGS.ONIACCESS.CLUSTER_MAP.CATEGORIES.ASTEROIDS));
			t.Add(new ScanCategoryDef(Categories.Rockets, () => STRINGS.ONIACCESS.CLUSTER_MAP.CATEGORIES.ROCKETS));
			t.Add(new ScanCategoryDef(Categories.POIs, () => STRINGS.ONIACCESS.CLUSTER_MAP.CATEGORIES.POIS));
			t.Add(new ScanCategoryDef(Categories.Meteors, () => STRINGS.ONIACCESS.CLUSTER_MAP.CATEGORIES.METEORS));
			t.Add(new ScanCategoryDef(Categories.Unknown, () => STRINGS.ONIACCESS.CLUSTER_MAP.CATEGORIES.UNKNOWN));
			return t;
		}

		/// <summary>The category of a thing on the map by its layer, or null for a
		/// layer the scanner does not list (telescope targets, effects).
		/// Harvestable resource containers that hold something are on the Debri
		/// layer and belong with the points of interest.</summary>
		public static string LayerToCategory(EntityLayer layer) {
			switch (layer) {
				case EntityLayer.Asteroid:
					return Categories.Asteroids;
				case EntityLayer.Craft:
				case EntityLayer.Payload:
					return Categories.Rockets;
				case EntityLayer.POI:
				case EntityLayer.Debri:
					return Categories.POIs;
				case EntityLayer.Meteor:
					return Categories.Meteors;
				default:
					return null;
			}
		}
	}
}
