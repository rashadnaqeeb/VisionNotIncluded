using System.Collections.Generic;
using OniAccess.Map.Scanner.Core;
using OniAccess.Screens.SpaceCosmetics;
using OniAccess.Tests.Map.Scanner;
using Xunit;

namespace OniAccess.Tests.SpaceCosmetics {
	public class ClusterMapTests {
		// ---- hex math ----

		[Fact]
		public void CompassNamesAllEightDirections() {
			var origin = new AxialI(0, 0);
			// AxialI(r, q): the map's y is -1.5 q, so q is the row.
			Assert.Equal(0, HexCoordinates.CompassIndex(origin, new AxialI(1, -2)));  // north
			Assert.Equal(1, HexCoordinates.CompassIndex(origin, AxialI.NORTHEAST));
			Assert.Equal(2, HexCoordinates.CompassIndex(origin, AxialI.EAST));
			Assert.Equal(3, HexCoordinates.CompassIndex(origin, AxialI.SOUTHEAST));
			Assert.Equal(4, HexCoordinates.CompassIndex(origin, new AxialI(-1, 2)));  // south
			Assert.Equal(5, HexCoordinates.CompassIndex(origin, AxialI.SOUTHWEST));
			Assert.Equal(6, HexCoordinates.CompassIndex(origin, AxialI.WEST));
			Assert.Equal(7, HexCoordinates.CompassIndex(origin, AxialI.NORTHWEST));
		}

		[Fact]
		public void SameHexIsHereAndHasNoDirection() {
			var hex = new AxialI(3, -2);
			Assert.Equal((string)STRINGS.ONIACCESS.SCANNER.HERE, HexCoordinates.Format(hex, hex));
			Assert.Equal("", HexCoordinates.Direction(hex, hex));
		}

		[Fact]
		public void DistanceComesBeforeDirection() {
			Assert.Equal("2 east", HexCoordinates.Format(new AxialI(0, 0), new AxialI(2, 0)));
		}

		// Down retraces the hexes Up went through, from either parity of q.
		[Fact]
		public void UpThenDownComesBack() {
			foreach (var start in new[] { new AxialI(0, 0), new AxialI(0, 1), new AxialI(2, -3) }) {
				var at = start;
				var path = new List<AxialI>();
				for (int i = 0; i < 4; i++) {
					path.Add(at);
					at += HexCursor.ArrowToHexDirection(at, HexCursor.Arrow.Up);
				}
				for (int i = 3; i >= 0; i--) {
					at += HexCursor.ArrowToHexDirection(at, HexCursor.Arrow.Down);
					Assert.Equal(path[i], at);
				}
			}
		}

		[Fact]
		public void RepeatedUpGoesNorthInAZigzag() {
			var at = new AxialI(0, 0);
			at += HexCursor.ArrowToHexDirection(at, HexCursor.Arrow.Up);
			at += HexCursor.ArrowToHexDirection(at, HexCursor.Arrow.Up);
			Assert.Equal(0, HexCoordinates.CompassIndex(new AxialI(0, 0), at));
		}

		// ---- the pathfinder's line ----

		[Fact]
		public void PathResultLines() {
			Assert.Equal((string)STRINGS.ONIACCESS.CLUSTER_MAP.NO_PATH,
				HexPathfinder.FormatResult(new HexPathfinder.PathResult()));
			Assert.Equal("path: 4", HexPathfinder.FormatResult(new HexPathfinder.PathResult {
				HasVisiblePath = true, VisiblePathLength = 4 }));
			Assert.Equal("path: 5, 2 through fog", HexPathfinder.FormatResult(new HexPathfinder.PathResult {
				HasFogPath = true, FogPathLength = 5, FogCellCount = 2 }));
			Assert.Equal("path: 3, 1 through fog. Without scanner: 6", HexPathfinder.FormatResult(new HexPathfinder.PathResult {
				HasVisiblePath = true, VisiblePathLength = 6, HasFogPath = true, FogPathLength = 3, FogCellCount = 1 }));
			Assert.Equal("path: 3", HexPathfinder.FormatResult(new HexPathfinder.PathResult {
				HasVisiblePath = true, VisiblePathLength = 3, HasFogPath = true, FogPathLength = 3, FogCellCount = 0 }));
		}

		// ---- the scanner ----

		[Fact]
		public void CategoryOrderAndUnknownKeyLast() {
			var keys = new List<string>();
			foreach (var category in ClusterMapTaxonomy.Create().Categories) keys.Add(category.Key);
			Assert.Equal("All,Asteroids,Rockets,POIs,Meteors,Unknown", string.Join(",", keys));
			for (int i = 0; i < keys.Count; i++) Assert.Equal(i, ClusterMapTaxonomy.CategorySortIndex(keys[i]));
			Assert.Equal(keys.Count, ClusterMapTaxonomy.CategorySortIndex("Elsewhere"));
		}

		[Fact]
		public void LayersGoToTheirCategories() {
			Assert.Equal(ClusterMapTaxonomy.Categories.Asteroids, ClusterMapTaxonomy.LayerToCategory(EntityLayer.Asteroid));
			Assert.Equal(ClusterMapTaxonomy.Categories.Rockets, ClusterMapTaxonomy.LayerToCategory(EntityLayer.Craft));
			Assert.Equal(ClusterMapTaxonomy.Categories.Rockets, ClusterMapTaxonomy.LayerToCategory(EntityLayer.Payload));
			Assert.Equal(ClusterMapTaxonomy.Categories.POIs, ClusterMapTaxonomy.LayerToCategory(EntityLayer.POI));
			// Harvestable resource containers that hold something.
			Assert.Equal(ClusterMapTaxonomy.Categories.POIs, ClusterMapTaxonomy.LayerToCategory(EntityLayer.Debri));
			Assert.Equal(ClusterMapTaxonomy.Categories.Meteors, ClusterMapTaxonomy.LayerToCategory(EntityLayer.Meteor));
			Assert.Null(ClusterMapTaxonomy.LayerToCategory(EntityLayer.Telescope));
			Assert.Null(ClusterMapTaxonomy.LayerToCategory(EntityLayer.FX));
		}

		// A source that finds things on a hex map by the scanner's own rule.
		private sealed class HexSource: IScanSource {
			public readonly List<(string Category, string Name, ScanPos At, int Rank)> Things = new List<(string, string, ScanPos, int)>();
			public string Name => "hex";
			public bool Produces(string category) => true;
			public void Scan(ScanRequest request, List<ScanEntry> into) {
				foreach (var thing in Things)
					ClusterScanner.Emit(this, into, request, thing.Category, thing.Name, thing.Name + "@" + thing.At, thing.At, null, thing.Rank);
			}
			public string FormatName(ScanEntry entry) => entry.ItemName;
			public string FormatDetail(ScanEntry entry) => null;
			public bool Covers(ScanEntry entry, ScanPos position) => false;
		}

		private static ScanNav Nav(HexSource source) {
			var nav = new ScanNav(ClusterMapTaxonomy.Create(), new FakeGeometry(), new FakeHost());
			nav.AddSource(source);
			return nav;
		}

		[Fact]
		public void AllListsEverythingAndEachCategoryItsOwn() {
			var source = new HexSource();
			source.Things.Add((ClusterMapTaxonomy.Categories.Asteroids, "Terra", new ScanPos(0, 0), 0));
			source.Things.Add((ClusterMapTaxonomy.Categories.Rockets, "Rocket", new ScanPos(2, 0), 1));
			var nav = Nav(source);

			var all = nav.CycleCategory(1);
			Assert.Equal(ClusterMapTaxonomy.Categories.All, nav.CategoryKey);
			Assert.Equal(2, nav.View.Subcategories[0].Items.Count);
			Assert.Equal("All", all.Lines[0]);

			nav.CycleCategory(1);
			Assert.Equal(ClusterMapTaxonomy.Categories.Asteroids, nav.CategoryKey);
			Assert.Single(nav.View.Subcategories[0].Items);
			nav.CycleCategory(1);
			Assert.Equal(ClusterMapTaxonomy.Categories.Rockets, nav.CategoryKey);
			// Empty categories are passed over: back round to All.
			var wrapped = nav.CycleCategory(1);
			Assert.Equal(ClusterMapTaxonomy.Categories.All, nav.CategoryKey);
			Assert.True(wrapped.Wrapped);
		}

		[Fact]
		public void SearchFindsEachThingOnce() {
			var source = new HexSource();
			source.Things.Add((ClusterMapTaxonomy.Categories.Asteroids, "Terra", new ScanPos(0, 0), 0));
			source.Things.Add((ClusterMapTaxonomy.Categories.POIs, "Terra Debris", new ScanPos(1, 0), 2));
			var nav = Nav(source);
			var answer = nav.Search("terra");
			Assert.False(answer.Refused);
			Assert.Equal(2, nav.View.Subcategories[0].Items.Count);
			Assert.Single(nav.View.Subcategories[0].Items[0].Instances);
		}
	
		// 1.8.2's order: items by kind (the entity layer) first, then by distance.
		[Fact]
		public void AllListsByKindThenDistance() {
			var source = new HexSource();
			source.Things.Add((ClusterMapTaxonomy.Categories.POIs, "Far Field", new ScanPos(9, 0), (int)EntityLayer.POI));
			source.Things.Add((ClusterMapTaxonomy.Categories.Rockets, "Rocket", new ScanPos(5, 0), (int)EntityLayer.Craft));
			source.Things.Add((ClusterMapTaxonomy.Categories.POIs, "Near Field", new ScanPos(1, 0), (int)EntityLayer.POI));
			source.Things.Add((ClusterMapTaxonomy.Categories.Asteroids, "Terra", new ScanPos(7, 0), (int)EntityLayer.Asteroid));
			source.Things.Add((ClusterMapTaxonomy.Categories.Unknown, "Unknown", new ScanPos(0, 1), ClusterScanner.UnknownRank));
			var nav = Nav(source);
			nav.CycleCategory(1);
			var names = new List<string>();
			foreach (var item in nav.View.Subcategories[0].Items) names.Add(item.Name);
			Assert.Equal("Terra,Rocket,Near Field,Far Field,Unknown", string.Join(",", names));
		}

		// A source with no order of its own (every tile source) gives rank 0: distance alone decides.
		[Fact]
		public void RankZeroKeepsTheDistanceOrder() {
			var taxonomy = ClusterMapTaxonomy.Create();
			var entries = new List<ScanEntry>();
			foreach (var (name, x) in new[] { ("Far", 9), ("Near", 1), ("Middle", 4) })
				entries.Add(new ScanEntry { Category = ClusterMapTaxonomy.Categories.Rockets, Subcategory = ScanTaxonomy.All,
					ItemName = name, Key = name }.At(new ScanPos(x, 0)));
			var view = ScanSnap.Category(taxonomy, taxonomy.Find(ClusterMapTaxonomy.Categories.Rockets), entries, new ScanPos(0, 0), new FakeGeometry());
			var names = new List<string>();
			foreach (var item in view.Subcategories[0].Items) names.Add(item.Name);
			Assert.Equal("Near,Middle,Far", string.Join(",", names));
		}
	}
}
