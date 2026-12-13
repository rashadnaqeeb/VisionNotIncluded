using System.Collections.Generic;
using OniAccess.Handlers.Screens.ClusterMap;
using OniAccess.Handlers.Tiles.Scanner.Core;
using Xunit;

namespace OniAccess.Tests.Scanner {
	/// <summary>The cluster map's scanner: its categories, and how its things
	/// are listed by the scanner's core.</summary>
	public class ClusterScannerTests {
		[Fact]
		public void CategoryOrder() {
			var keys = new List<string>();
			foreach (var category in ClusterMapTaxonomy.Create().Categories) keys.Add(category.Key);
			Assert.Equal("All,Asteroids,Rockets,POIs,Meteors,Unknown", string.Join(",", keys));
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

		// Items by kind (the entity layer) first, then by distance.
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
			var view = new SnapBuilder().Category(taxonomy, taxonomy.Find(ClusterMapTaxonomy.Categories.Rockets), entries, new ScanPos(0, 0), new FakeGeometry());
			var names = new List<string>();
			foreach (var item in view.Subcategories[0].Items) names.Add(item.Name);
			Assert.Equal("Near,Middle,Far", string.Join(",", names));
		}
	}
}
