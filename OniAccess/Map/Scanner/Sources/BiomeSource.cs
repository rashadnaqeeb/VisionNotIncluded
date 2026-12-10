using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Scanner.Core;
using ProcGen;

namespace OniAccess.Map.Scanner.Sources {
	/// <summary>
	/// Zones > Biomes: contiguous seen cells of one biome, spoken with the game's
	/// own name for it ("Sandstone Biome", or "12 Sandstone Biome"). A zone the
	/// game has no name for (Crystal Caverns, a rocket's interior) reads as its
	/// zone type with the mod's "{0} Biome".
	/// </summary>
	internal sealed class BiomeSource: SourceBase {
		private readonly GridFlood _flood = new GridFlood();

		public override string Name => "biomes";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Zones;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			if (!request.Wants(ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Biomes)) return;
			var zones = World.Instance.zoneRenderData;
			_flood.Run(request, cell => (int)zones.GetSubWorldZoneType(cell) + 1, null, run => {
				var zone = (SubWorld.ZoneType)(run.Key - 1);
				var entry = RunEntry(run, ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Biomes,
					NameOf(zone), new ScanKey("biome", run.Key, run.Start));
				into.Add(entry);
			});
		}

		private static string NameOf(SubWorld.ZoneType zone) =>
			BiomeNameResolver.GetGameName(zone)
			?? string.Format((string)STRINGS.ONIACCESS.SCANNER.BIOME_NAME, BiomeNameResolver.GetName(zone));

		public override bool Covers(ScanEntry entry, ScanPos position) => _flood.ClusterAt(TileScan.Cell(position)) == entry.Tag;
	}
}
