using System.Collections.Generic;
using System.Linq;
using OniAccess.Map.Scanner;
using OniAccess.Map.Scanner.Core;
using OniAccess.Map.Scanner.Custom;
using Xunit;
using C = OniAccess.Map.Scanner.ScannerTaxonomy.Categories;
using S = OniAccess.Map.Scanner.ScannerTaxonomy.Subcategories;

namespace OniAccess.Tests.Map.Scanner {
	/// <summary>How a typed word matches a name: the search, keywords and the cluster map's search.</summary>
	public class ScannerSearchTests {
		[Fact]
		public void APrefixRanksZeroAWholeWordOneAWordStartTwo() {
			Assert.Equal(0, ScannerSearch.MatchSortKey("Copper Ore", "cop"));
			Assert.Equal(1, ScannerSearch.MatchSortKey("Raw Copper", "copper"));
			Assert.Equal(2, ScannerSearch.MatchSortKey("Raw Copper", "cop"));
			Assert.Equal(-1, ScannerSearch.MatchSortKey("Copper Ore", "gold"));
			// Inside a word is no match.
			Assert.Equal(-1, ScannerSearch.MatchSortKey("Sandstone", "stone"));
		}

		[Fact]
		public void TheBestRankOverEveryPositionWins() {
			Assert.Equal(1, ScannerSearch.MatchSortKey("X Generators Gen", "gen"));
		}

		[Fact]
		public void CaseAndDiacriticsDoNotCount() {
			Assert.Equal(0, ScannerSearch.MatchSortKey("COPPER", "copper"));
			Assert.Equal(0, ScannerSearch.MatchSortKey("Catégorie", "categ"));
		}

		[Fact]
		public void HangulSurvives() {
			Assert.Equal(1, ScannerSearch.MatchSortKey("오염된 물", "물"));
		}

		[Fact]
		public void LinkMarkupIsStrippedFromTheName() {
			Assert.Equal(0, new ScannerSearch.NameMatcher("coal").Match("<link=\"ELEMENT\">Coal</link>"));
			Assert.Equal(-1, new ScannerSearch.NameMatcher("element").Match("<link=\"ELEMENT\">Coal</link>"));
		}
	}

	/// <summary>The taxonomy's keys are saved in players' custom categories: they never change.</summary>
	public class ScannerTaxonomyTests {
		[Fact]
		public void TheKeysAreAsPlayersSavedThem() {
			var t = ScannerTaxonomy.Build();
			var lines = t.Categories.Select(c => c.Key + ": " + string.Join(", ", c.Subcategories.Select(s => s.Key))).ToList();
			Assert.Equal(new List<string> {
				"Solids: Ores, Stone, Consumables, Organics, Ice, Refined, Tiles",
				"Liquids: Waters, Fuels, Molten, Misc",
				"Gases: Safe, Unsafe",
				"Buildings: Oxygen, Generators, Farming, Production, Storage, Refining, Temperature, Wellness, Morale, Infrastructure, Rocketry, Gravitas, Other",
				"Networks: Power, Liquid, Gas, Conveyor, Transport",
				"Automation: Sensors, Gates, Controls, Wires",
				"Debris: Materials, Food, Items, Bottles",
				"Zones: Orders, Rooms, Biomes",
				"Geysers: Gas, Liquid, Molten, Geothermal",
				"Life: Duplicants, Robots, Tame Critters, Wild Critters, Wild Plants, Farm Plants",
				"Warnings: Damage, Power, Plumbing, Placement, Living, Unconfigured",
			}, lines);
			Assert.Equal("all", ScanTaxonomy.All);
		}

		[Fact]
		public void LivingIsSpokenLifeAndAnUnknownKeyAsItself() {
			var t = ScannerTaxonomy.Build();
			Assert.Equal("Life", t.SubcategoryLabel(C.Warnings, S.Living));
			Assert.Equal("Tame Critters", t.SubcategoryLabel(C.Life, S.TameCritters));
			Assert.Equal("Gizmos", t.SubcategoryLabel(C.Buildings, "Gizmos"));
			Assert.Equal("Gizmos", t.CategoryLabel("Gizmos"));
		}

		[Fact]
		public void OnlyDuplicantsAreHidden() {
			var t = ScannerTaxonomy.Build();
			var hidden = t.Categories.SelectMany(c => c.Subcategories).Where(s => s.Hidden).Select(s => s.Key).ToList();
			Assert.Equal(new List<string> { S.Duplicants }, hidden);
		}
	}

	/// <summary>The selector and keyword rules of the player's own categories.</summary>
	public class CustomCategoryRuleTests {
		private static CustomScannerCategory New() => new CustomScannerCategory { Id = "a", Name = "Mine" };

		[Fact]
		public void AllOnIsOneSelectorThatReadsEverySubcategoryOn() {
			var c = New();
			CustomCategoryStore.ApplySub(c, C.Solids, S.Ores, true);
			CustomCategoryStore.ApplyAll(c, C.Solids, true);
			Assert.Equal(1, c.Selectors.Count);
			Assert.True(CustomCategoryStore.IsSubSelected(c, C.Solids, S.Stone));
		}

		[Fact]
		public void TurningOneOffUnderAllSpellsOutTheOthers() {
			var c = New();
			CustomCategoryStore.ApplyAll(c, C.Gases, true);
			CustomCategoryStore.ApplySub(c, C.Gases, S.Safe, false);
			Assert.False(CustomCategoryStore.IsAllSelected(c, C.Gases));
			Assert.False(CustomCategoryStore.IsSubSelected(c, C.Gases, S.Safe));
			Assert.True(CustomCategoryStore.IsSubSelected(c, C.Gases, S.Unsafe));
		}

		[Fact]
		public void ASubcategoryTogglesOnAndOff() {
			var c = New();
			CustomCategoryStore.ApplySub(c, C.Debris, S.Food, true);
			CustomCategoryStore.ApplySub(c, C.Debris, S.Food, true);
			Assert.Equal(1, c.Selectors.Count);
			CustomCategoryStore.ApplySub(c, C.Debris, S.Food, false);
			Assert.Equal(0, c.Selectors.Count);
		}

		[Fact]
		public void AllOffClearsTheCategory() {
			var c = New();
			CustomCategoryStore.ApplySub(c, C.Debris, S.Food, true);
			CustomCategoryStore.ApplySub(c, C.Solids, S.Ores, true);
			CustomCategoryStore.ApplyAll(c, C.Debris, false);
			Assert.Equal(1, c.Selectors.Count);
			Assert.Equal(C.Solids, c.Selectors[0].Category);
		}

		[Fact]
		public void KeywordsAreTrimmedAndABlankOrADuplicateIsRefused() {
			var c = New();
			Assert.Equal(CustomCategoryStore.KeywordResult.Added, CustomCategoryStore.ApplyAddKeyword(c, "  copper "));
			Assert.Equal(CustomCategoryStore.KeywordResult.Duplicate, CustomCategoryStore.ApplyAddKeyword(c, "COPPER"));
			Assert.Equal(CustomCategoryStore.KeywordResult.Blank, CustomCategoryStore.ApplyAddKeyword(c, "   "));
			Assert.Equal(new List<string> { "copper" }, c.Keywords);
		}
	}

	/// <summary>The scanner's line.</summary>
	public class AnnouncementFormatterTests {
		[Fact]
		public void TheLineIsNameDistanceDetailAndCount() {
			Assert.Equal("Water, 3 up, 1.5 t, 2 of 4", AnnouncementFormatter.FormatInstance("Water", "3 up", "1.5 t", 2, 4));
			Assert.Equal("Water, 1.5 t, 2 of 4", AnnouncementFormatter.FormatInstance("Water", "", "1.5 t", 2, 4));
			Assert.Equal("Water, 3 up, 1 of 1", AnnouncementFormatter.FormatInstance("Water", "3 up", null, 1, 1));
			Assert.Equal("Water, 1 of 1", AnnouncementFormatter.FormatInstance("Water", "", null, 1, 1));
		}

		[Fact]
		public void ACountIsSaidOnlyForMoreThanOne() {
			Assert.Equal("Sandstone", AnnouncementFormatter.WithCount(1, "Sandstone"));
			Assert.Equal("12 Sandstone", AnnouncementFormatter.WithCount(12, "Sandstone"));
		}
	}
}
