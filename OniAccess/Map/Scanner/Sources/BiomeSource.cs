using System;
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
		private readonly Action<FloodCluster> _onRun;
		private List<ScanEntry> _into;

		public BiomeSource() {
			_onRun = OnRun;
		}

		public override string Name => "biomes";

		public override bool Produces(string category) => category == ScannerTaxonomy.Categories.Zones;

		protected override void Find(ScanRequest request, List<ScanEntry> into) {
			if (!request.Wants(ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Biomes)) return;
			var zones = World.Instance.zoneRenderData;
			int worldId = TileScan.WorldId;
			int width = Grid.WidthInCells;
			var keys = _flood.Begin(out int x0, out int y0, out int x1, out int y1);
			for (int y = y0; y < y1; y++) {
				int cell = y * width + x0;
				for (int x = x0; x < x1; x++, cell++)
					keys[cell] = TileScan.Seen(cell, worldId) ? (int)zones.GetSubWorldZoneType(cell) + 1 : 0;
			}
			ScanProbe.Mark("biomes.keys");
			_into = into;
			_flood.Flood(request, _onRun);
			_into = null;
		}

		private void OnRun(FloodCluster run) {
			var zone = (SubWorld.ZoneType)(run.Key - 1);
			_into.Add(RunEntry(run, ScannerTaxonomy.Categories.Zones, ScannerTaxonomy.Subcategories.Biomes,
				NameOf(zone), new ScanKey("biome", run.Key, run.Start)));
		}

		private static string NameOf(SubWorld.ZoneType zone) =>
			BiomeNameResolver.GetGameName(zone)
			?? string.Format((string)STRINGS.ONIACCESS.SCANNER.BIOME_NAME, BiomeNameResolver.GetName(zone));

		public override bool Covers(ScanEntry entry, ScanPos position) => _flood.ClusterAt(TileScan.Cell(position)) == entry.Tag;
	}
}
