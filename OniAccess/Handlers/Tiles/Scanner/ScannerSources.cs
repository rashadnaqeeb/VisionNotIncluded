using OniAccess.Handlers.Tiles.Scanner.Core;
using OniAccess.Handlers.Tiles.Scanner.Sources;

namespace OniAccess.Handlers.Tiles.Scanner {
	/// <summary>
	/// The tile map scanner's sources, as a table: one row per kind of thing,
	/// each saying which categories it fills. A key scans only the rows of the
	/// category being browsed. Within a category, things at the same distance
	/// keep the order of this table.
	/// </summary>
	internal static class ScannerSources {
		private static ScanTaxonomy _taxonomy;

		/// <summary>The taxonomy, built once; its names are read when spoken.</summary>
		public static ScanTaxonomy Taxonomy => _taxonomy ?? (_taxonomy = ScannerTaxonomy.Build());

		public static IScanSource[] Create() => new IScanSource[] {
			new ElementSource(),   // Solids, Liquids, Gases: elements and natural backwall
			new TileSource(),      // Solids > Tiles
			new NetworkSource(),   // the line runs of Networks and Automation > Wires
			new OrderSource(),     // Zones > Orders
			new BiomeSource(),     // Zones > Biomes
			new BuildingSource(),  // Buildings, and the buildings of Networks and Automation
			new DebrisSource(),    // Debris
			new LifeSource(),      // Life
			new GeyserSource(),    // Geysers
			new RoomSource(),      // Zones > Rooms
			new WarningSource(),   // Warnings
		};

		internal static void Reset() {
			_taxonomy = null;
			BuildingSource.Reset();
			CellSetFlood.Release();
		}
	}
}
