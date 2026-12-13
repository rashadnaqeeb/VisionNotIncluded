using System.Collections.Generic;
using System.Linq;
using OniAccess.Handlers.Tiles.Scanner;
using OniAccess.Handlers.Tiles.Scanner.Core;
using Xunit;
using C = OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy.Categories;
using S = OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy.Subcategories;

namespace OniAccess.Tests.Scanner {
	/// <summary>How the lists are built: the player's own categories, and the
	/// search. Custom categories are imported from players' settings, so these
	/// rules must hold as they did.</summary>
	public class ScanSnapTests {
		private readonly ScanTaxonomy _taxonomy = ScannerTaxonomy.Build();
		private readonly FakeGeometry _geometry = new FakeGeometry();
		private readonly List<ScanEntry> _entries = new List<ScanEntry>();

		private ScanEntry Add(string category, string subcategory, string name, int x) {
			var entry = new ScanEntry { Category = category, Subcategory = subcategory, ItemName = name, Key = name + x }.At(new ScanPos(x, 0));
			_entries.Add(entry);
			return entry;
		}

		private SnapCategory Custom(List<string> keywords, params (string, string)[] selectors) {
			var def = new ScanCustomDef { Key = "custom:x", Name = "Mine" };
			foreach (var (category, sub) in selectors) def.Selectors.Add(new ScanSelector { Category = category, Subcategory = sub });
			if (keywords != null) def.Keywords.AddRange(keywords);
			return new SnapBuilder().Custom(_taxonomy, def, _entries, default, _geometry);
		}

		private static List<string> Names(SnapSubcategory sub) => sub.Items.Select(i => i.Name).ToList();
		private static List<string> SubLabels(SnapCategory c) => c.Subcategories.Select(s => s.Label()).ToList();

		[Fact]
		public void AnAllSelectorGathersEverySubcategoryAndIsNamedForItsCategory() {
			Add(C.Solids, S.Ores, "Iron", 1);
			Add(C.Solids, S.Stone, "Granite", 2);
			Add(C.Liquids, S.Waters, "Water", 3);
			var custom = Custom(null, (C.Solids, ScanTaxonomy.All));
			Assert.Equal(new List<string> { "all", "Solids" }, SubLabels(custom));
			Assert.Equal(new List<string> { "Iron", "Granite" }, Names(custom.Subcategories[1]));
		}

		[Fact]
		public void ANamedSelectorTakesOnlyItsSubcategory() {
			Add(C.Solids, S.Ores, "Iron", 1);
			Add(C.Solids, S.Stone, "Granite", 2);
			var custom = Custom(null, (C.Solids, S.Stone));
			Assert.Equal(new List<string> { "Granite" }, Names(custom.Subcategories[0]));
			Assert.Equal("Stone", custom.Subcategories[1].Label());
		}

		[Fact]
		public void KeywordsComeBeforeSelectorsAndRankByHowWellTheyMatch() {
			Add(C.Debris, S.Food, "Mush Bar", 1);
			Add(C.Life, S.WildPlants, "Bristle Blossom", 2);
			Add(C.Buildings, S.Production, "Microbe Musher", 3);
			var custom = Custom(new List<string> { "mush" }, (C.Debris, ScanTaxonomy.All));
			Assert.Equal(new List<string> { "all", "mush", "Debris" }, SubLabels(custom));
			// A name that starts with the word before one with it later.
			Assert.Equal(new List<string> { "Mush Bar", "Microbe Musher" }, Names(custom.Subcategories[1]));
		}

		[Fact]
		public void AThingMatchedByAKeywordAndASelectorIsOneItemInAll() {
			Add(C.Debris, S.Food, "Mush Bar", 1);
			var custom = Custom(new List<string> { "mush" }, (C.Debris, S.Food));
			Assert.Equal(1, custom.Subcategories[0].Items.Count);
			Assert.Same(custom.Subcategories[1].Items[0], custom.Subcategories[2].Items[0]);
			Assert.Equal(1, custom.Subcategories[0].Items[0].Instances.Count);
		}

		[Fact]
		public void TheSameNameUnderTwoSubcategoriesStaysTwoItems() {
			Add(C.Life, S.TameCritters, "Hatch", 1);
			Add(C.Life, S.WildCritters, "Hatch", 2);
			var custom = Custom(null, (C.Life, ScanTaxonomy.All));
			Assert.Equal(2, custom.Subcategories[0].Items.Count);
		}

		[Fact]
		public void AKeywordDoesNotCarryAnotherCategorysThingIntoASelector() {
			Add(C.Solids, S.Ores, "Copper Ore", 1);
			Add(C.Debris, S.Materials, "Copper Ore", 2);
			var custom = Custom(new List<string> { "copper" }, (C.Solids, S.Ores));
			var selector = custom.Subcategories[2];
			Assert.Equal(1, selector.Items.Count);
			Assert.Equal(1, selector.Items[0].Instances.Count);
			Assert.Equal(new ScanPos(1, 0), selector.Items[0].Instances[0].Entry.Position);
		}

		[Fact]
		public void DuplicantsAreInACustomCategoryByLifeAllTheirSelectorOrAKeyword() {
			Add(C.Life, S.Duplicants, "Meep", 1);
			Add(C.Life, S.TameCritters, "Hatch", 2);
			Assert.Contains("Meep", Names(Custom(null, (C.Life, ScanTaxonomy.All)).Subcategories[0]));
			Assert.Equal(new List<string> { "Meep" }, Names(Custom(null, (C.Life, S.Duplicants)).Subcategories[0]));
			Assert.Equal(new List<string> { "Meep" }, Names(Custom(new List<string> { "meep" }).Subcategories[0]));
		}

		[Fact]
		public void DuplicantsAreNotInTheBuiltInLife() {
			Add(C.Life, S.Duplicants, "Meep", 1);
			Add(C.Life, S.TameCritters, "Hatch", 2);
			var life = new SnapBuilder().Category(_taxonomy, _taxonomy.Find(C.Life), _entries, default, _geometry);
			Assert.Equal(new List<string> { "Hatch" }, Names(life.Subcategories[0]));
			Assert.Equal(-1, life.IndexOfSub(S.Duplicants));
		}

		[Fact]
		public void SelectorsAreInTheTaxonomysOrderWhateverOrderTheyWereSet() {
			Add(C.Solids, S.Ores, "Iron", 1);
			Add(C.Solids, S.Stone, "Granite", 2);
			Add(C.Liquids, S.Waters, "Water", 3);
			var custom = Custom(null, (C.Liquids, S.Waters), (C.Solids, S.Stone), (C.Solids, S.Ores));
			Assert.Equal(new List<string> { "all", "Ores", "Stone", "Waters" }, SubLabels(custom));
		}

		[Fact]
		public void TheBuiltInAllSharesItemsWithTheNamedSubcategories() {
			Add(C.Solids, S.Ores, "Iron", 1);
			var solids = new SnapBuilder().Category(_taxonomy, _taxonomy.Find(C.Solids), _entries, default, _geometry);
			Assert.Same(solids.Subcategories[0].Items[0], solids.Subcategories[solids.IndexOfSub(S.Ores)].Items[0]);
		}

		[Fact]
		public void TheSearchRanksBeforeDistanceAndListsCategoriesInTaxonomyOrder() {
			Add(C.Life, S.WildPlants, "Mealwood", 1);
			Add(C.Debris, S.Food, "Meal Lice", 5);
			Add(C.Buildings, S.Production, "Food Meal Station", 2);
			var search = new SnapBuilder().Search(_taxonomy, "meal", _entries, default, _geometry);
			Assert.Equal(new List<string> { "Mealwood", "Meal Lice", "Food Meal Station" }, Names(search.Subcategories[0]));
			Assert.Equal(new List<string> { "all", "Buildings", "Debris", "Life" }, SubLabels(search));
		}

		[Fact]
		public void TheSearchFindsNothingAsNull() {
			Add(C.Solids, S.Ores, "Iron", 1);
			Assert.Null(new SnapBuilder().Search(_taxonomy, "gold", _entries, default, _geometry));
		}

		[Fact]
		public void ThingsAtTheSameDistanceKeepTheOrderTheyWereFound() {
			Add(C.Solids, S.Ores, "Iron", 2);
			Add(C.Solids, S.Ores, "Gold", -2);
			var solids = new SnapBuilder().Category(_taxonomy, _taxonomy.Find(C.Solids), _entries, default, _geometry);
			Assert.Equal(new List<string> { "Iron", "Gold" }, Names(solids.Subcategories[0]));
		}
	}
}
