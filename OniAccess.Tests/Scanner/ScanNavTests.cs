using OniAccess.Handlers.Tiles.Scanner;
using OniAccess.Handlers.Tiles.Scanner.Core;
using Xunit;
using C = OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy.Categories;
using S = OniAccess.Handlers.Tiles.Scanner.ScannerTaxonomy.Subcategories;

namespace OniAccess.Tests.Scanner {
	/// <summary>The scanner's navigator over sources with no game behind them.</summary>
	public class ScanNavTests {
		private readonly FakeHost _host = new FakeHost();
		private readonly FakeSource _solids = new FakeSource(C.Solids);
		private readonly FakeSource _buildings = new FakeSource(C.Buildings);
		private readonly FakeSource _life = new FakeSource(C.Life);

		private ScanNav Nav() => ScanFixture.Nav(_host, _solids, _buildings, _life);

		private static string Line(ScanAnswer answer) => string.Join(" | ", answer.Lines);

		[Fact]
		public void CategoryKeySkipsEmptyCategoriesAndSaysTheNameThenTheNearest() {
			_solids.Add(C.Solids, S.Ores, "Copper Ore", 5, 0);
			_solids.Add(C.Solids, S.Ores, "Copper Ore", 2, 0);
			_life.Add(C.Life, S.TameCritters, "Hatch", 0, 3);
			var nav = Nav();

			Assert.Equal("Solids | Copper Ore, 2 0, 1 of 2", Line(nav.CycleCategory(1)));
			// Liquids to Buildings are empty: Life is next.
			Assert.Equal("Life | Hatch, 0 3, 1 of 1", Line(nav.CycleCategory(1)));
			var wrapped = nav.CycleCategory(1);
			Assert.Equal("Solids | Copper Ore, 2 0, 1 of 2", Line(wrapped));
			Assert.True(wrapped.Wrapped);
		}

		[Fact]
		public void ACategoryAloneDoesNotWrapOntoItself() {
			_solids.Add(C.Solids, S.Ores, "Copper Ore", 1, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			var again = nav.CycleCategory(1);
			Assert.False(again.Wrapped);
			Assert.Equal("Solids | Copper Ore, 1 0, 1 of 1", Line(again));
		}

		[Fact]
		public void AnItemKeyBeforeAnyCategoryLandsOnTheFirstCategoryAndSaysIt() {
			_life.Add(C.Life, S.TameCritters, "Hatch", 0, 3);
			var nav = Nav();
			Assert.Equal("Life | Hatch, 0 3, 1 of 1", Line(nav.CycleItem(1)));
		}

		[Fact]
		public void NothingAnywhereIsRefusedWithNoResults() {
			var answer = Nav().CycleCategory(1);
			Assert.True(answer.Refused);
			Assert.Equal("no results", Line(answer));
		}

		[Fact]
		public void ItemsAreInOrderOfTheirNearestInstanceAndWrap() {
			_solids.Add(C.Solids, S.Ores, "Gold", 9, 0);
			_solids.Add(C.Solids, S.Stone, "Granite", 4, 0);
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			var nav = Nav();
			Assert.Equal("Solids | Iron, 1 0, 1 of 1", Line(nav.CycleCategory(1)));
			Assert.Equal("Granite, 4 0, 1 of 1", Line(nav.CycleItem(1)));
			Assert.Equal("Gold, 9 0, 1 of 1", Line(nav.CycleItem(1)));
			var wrapped = nav.CycleItem(1);
			Assert.True(wrapped.Wrapped);
			Assert.Equal("Iron, 1 0, 1 of 1", Line(wrapped));
			Assert.Equal("Gold, 9 0, 1 of 1", Line(nav.CycleItem(-1)));
		}

		[Fact]
		public void FocusStaysOnTheSameThingWhenSomethingNearerAppears() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			_solids.Add(C.Solids, S.Ores, "Gold", 5, 0);
			_solids.Add(C.Solids, S.Ores, "Lead", 9, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			nav.CycleItem(1); // Gold
			// Something new is found between Iron and Gold: the step goes on from Gold.
			_solids.Add(C.Solids, S.Ores, "Copper", 2, 0);
			Assert.Equal("Lead, 9 0, 1 of 1", Line(nav.CycleItem(1)));
			Assert.Equal("Gold, 5 0, 1 of 1", Line(nav.CycleItem(-1)));
			Assert.Equal("Copper, 2 0, 1 of 1", Line(nav.CycleItem(-1)));
		}

		[Fact]
		public void AGoneItemStepsToItsNeighbourInEitherDirection() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			var gold = _solids.Add(C.Solids, S.Ores, "Gold", 5, 0);
			_solids.Add(C.Solids, S.Ores, "Lead", 9, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			nav.CycleItem(1); // Gold
			_solids.Things.Remove(gold);
			Assert.Equal("Lead, 9 0, 1 of 1", Line(nav.CycleItem(1)));

			_solids.Things.Add(gold);
			nav.CycleItem(-1); // Gold
			_solids.Things.Remove(gold);
			Assert.Equal("Iron, 1 0, 1 of 1", Line(nav.CycleItem(-1)));
		}

		[Fact]
		public void AnInstanceKeyOnAGoneItemGoesOnToItsNeighbour() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			var gold = _solids.Add(C.Solids, S.Ores, "Gold", 5, 0);
			_solids.Add(C.Solids, S.Ores, "Lead", 9, 0);
			_solids.Add(C.Solids, S.Ores, "Lead", 12, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			nav.CycleItem(1); // Gold
			_solids.Things.Remove(gold);
			var answer = nav.CycleInstance(1);
			Assert.False(answer.Refused);
			Assert.Equal("Lead, 9 0, 1 of 2", Line(answer));
			Assert.Equal("Lead, 12 0, 2 of 2", Line(nav.CycleInstance(1)));
		}

		[Fact]
		public void HomeOnAThingThatIsGoneSaysGone() {
			var iron = _solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			Assert.Equal(new ScanPos(1, 0), nav.Current().Entry.Position);
			_solids.Things.Remove(iron);
			var answer = nav.Current();
			Assert.Null(answer.Entry);
			Assert.True(answer.Refused);
			Assert.Equal("gone", Line(answer));
		}

		[Fact]
		public void HomeOnTheEntrysOwnPlaceSaysHereAndMovesNothing() {
			_solids.Add(C.Solids, S.Ores, "Iron", 2, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			var away = nav.Teleport();
			Assert.False(away.Here);
			Assert.Equal(new ScanPos(2, 0), away.Entry.Position);
			Assert.Empty(away.Lines);
			_host.Cursor = new ScanPos(2, 0);
			var here = nav.Teleport();
			Assert.True(here.Here);
			Assert.False(here.Refused);
			Assert.Equal("here", Line(here));
		}

		[Fact]
		public void HomeWithNothingChosenSaysNoResults() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			var answer = Nav().Current();
			Assert.True(answer.Refused);
			Assert.Equal("no results", Line(answer));
		}

		[Fact]
		public void AClusterWhoseKeyChangedIsFoundAgainByThePlaceItCovered() {
			var water = _solids.Add(C.Solids, S.Ores, "Iron", 3, 0, key: "iron:a");
			water.Covers.Add(new ScanPos(4, 0));
			var nav = Nav();
			nav.CycleCategory(1);
			// The run changed shape: a new key, still over the place the scanner pointed at.
			water.Key = "iron:b";
			Assert.NotNull(nav.Current().Entry);
		}

		[Fact]
		public void InstancesAreNearestFirstAndCounted() {
			_solids.Add(C.Solids, S.Ores, "Iron", 6, 0);
			_solids.Add(C.Solids, S.Ores, "Iron", 2, 0);
			_solids.Add(C.Solids, S.Ores, "Iron", 4, 0);
			var nav = Nav();
			Assert.Equal("Solids | Iron, 2 0, 1 of 3", Line(nav.CycleCategory(1)));
			Assert.Equal("Iron, 4 0, 2 of 3", Line(nav.CycleInstance(1)));
			Assert.Equal("Iron, 6 0, 3 of 3", Line(nav.CycleInstance(1)));
			var wrapped = nav.CycleInstance(1);
			Assert.True(wrapped.Wrapped);
			Assert.Equal("Iron, 2 0, 1 of 3", Line(wrapped));
		}

		[Fact]
		public void OnTheReferencePlaceNoDistanceIsSpoken() {
			_solids.Add(C.Solids, S.Ores, "Iron", 0, 0);
			Assert.Equal("Solids | Iron, 1 of 1", Line(Nav().CycleCategory(1)));
		}

		[Fact]
		public void SubcategoriesSkipTheEmptyOnesAndWrapThroughAll() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			_solids.Add(C.Solids, S.Refined, "Steel", 2, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			Assert.Equal("Ores | Iron, 1 0, 1 of 1", Line(nav.CycleSubcategory(1)));
			Assert.Equal("Refined | Steel, 2 0, 1 of 1", Line(nav.CycleSubcategory(1)));
			var wrapped = nav.CycleSubcategory(1);
			Assert.True(wrapped.Wrapped);
			Assert.Equal("all | Iron, 1 0, 1 of 1", Line(wrapped));
			Assert.Equal("Refined | Steel, 2 0, 1 of 1", Line(nav.CycleSubcategory(-1)));
		}

		[Fact]
		public void ASubcategoryStepScansOnlyItsCategory() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			_buildings.Add(C.Buildings, S.Oxygen, "Electrolyzer", 3, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			int buildingScans = _buildings.Scans;
			nav.CycleItem(1);
			nav.CycleInstance(1);
			nav.CycleSubcategory(1);
			Assert.Equal(buildingScans, _buildings.Scans);
		}

		[Fact]
		public void AFailedScanIsNotEmptyAndLeavesThePlayerWhereTheyWere() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			_solids.Add(C.Solids, S.Ores, "Gold", 3, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			_solids.Throws = true;
			var failed = nav.CycleItem(1);
			Assert.True(failed.Refused);
			Assert.Equal("scan failed", Line(failed));
			Assert.Equal(1, _host.Errors.Count);
			_solids.Throws = false;
			Assert.Equal("Gold, 3 0, 1 of 1", Line(nav.CycleItem(1)));
		}

		[Fact]
		public void DuplicantsAreLeftOutOfBrowsingAndFoundBySearch() {
			_life.Add(C.Life, S.Duplicants, "Meep", 1, 0);
			_life.Add(C.Life, S.TameCritters, "Hatch", 2, 0);
			var nav = Nav();
			Assert.Equal("Life | Hatch, 2 0, 1 of 1", Line(nav.CycleCategory(1)));
			Assert.Equal("Hatch, 2 0, 1 of 1", Line(nav.CycleItem(1)));
			Assert.Equal("meep | Meep, 1 0, 1 of 1", Line(nav.Search("meep")));
		}

		[Fact]
		public void ASearchHoldsUntilACategoryKeyWhichGoesOnFromWhereItBegan() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			_buildings.Add(C.Buildings, S.Oxygen, "Electrolyzer", 3, 0);
			_life.Add(C.Life, S.TameCritters, "Hatch", 2, 0);
			_life.Add(C.Life, S.WildCritters, "Hatch", 6, 0);
			var nav = Nav();
			nav.CycleCategory(1); // Solids
			// A wild and a tame critter of one species are one item in the search.
			Assert.Equal("hatch | Hatch, 2 0, 1 of 2", Line(nav.Search("hatch")));
			int solidScans = _solids.Scans;
			Assert.Equal("Hatch, 6 0, 2 of 2", Line(nav.CycleInstance(1)));
			// A step through the results scans only where the matches came from.
			Assert.Equal(solidScans, _solids.Scans);
			Assert.Equal("Life | Hatch, 2 0, 1 of 2", Line(nav.CycleSubcategory(1)));
			Assert.Equal("Buildings | Electrolyzer, 3 0, 1 of 1", Line(nav.CycleCategory(1)));
			Assert.False(nav.InSearch);
		}

		[Fact]
		public void AKeywordCategoryIsReadInFullOnEntryAndItsStepsReadOnlyWhereItsThingsAre() {
			_solids.Add(C.Solids, S.Ores, "Copper Ore", 1, 0);
			_solids.Add(C.Solids, S.Ores, "Copper Ore", 3, 0);
			_buildings.Add(C.Buildings, S.Oxygen, "Electrolyzer", 5, 0);
			var def = new ScanCustomDef { Key = "custom:a", Name = "Metals" };
			def.Keywords.Add("copper");
			_host.Custom.Add(def);
			var nav = Nav();
			Assert.Equal("Metals | Copper Ore, 1 0, 1 of 2", Line(nav.CycleCategory(1)));
			int buildingScans = _buildings.Scans;
			Assert.Equal("Copper Ore, 3 0, 2 of 2", Line(nav.CycleInstance(1)));
			Assert.Equal(buildingScans, _buildings.Scans);
		}

		[Fact]
		public void ASearchWithNoMatchKeepsThePlayerWhereTheyWere() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			var answer = nav.Search("zzz");
			Assert.True(answer.Refused);
			Assert.Equal("No match for zzz", Line(answer));
			Assert.Equal(C.Solids, nav.CategoryKey);
		}

		[Fact]
		public void AnotherMapStartsAfresh() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			_solids.Add(C.Solids, S.Ores, "Gold", 3, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			nav.CycleItem(1);
			_host.MapId = 7;
			Assert.Null(nav.Current().Entry);
			Assert.Null(nav.CategoryKey);
		}

		[Fact]
		public void TheLandingMomentIsGivenForCyclesNotForHomeOrSearch() {
			_solids.Add(C.Solids, S.Ores, "Iron", 1, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			nav.CycleItem(1);
			Assert.Equal(2, _host.Landings.Count);
			Assert.Equal((new ScanPos(0, 0), new ScanPos(1, 0)), _host.Landings[0]);
			nav.Current();
			nav.Orient();
			nav.Search("iron");
			Assert.Equal(2, _host.Landings.Count);
		}

		[Fact]
		public void AutoMoveMovesTheCursorAndMeasuresFromWhereTheWalkBegan() {
			_host.AutoMove = true;
			_solids.Add(C.Solids, S.Ores, "Iron", 2, 0);
			_solids.Add(C.Solids, S.Stone, "Granite", 5, 0);
			_solids.Add(C.Solids, S.Refined, "Steel", 0, 7);
			var nav = Nav();
			Assert.Equal("Solids | Iron, 2 0, 1 of 1", Line(nav.CycleCategory(1)));
			Assert.Equal(new ScanPos(2, 0), _host.Cursor);
			// The cursor is on Iron, but distance is still from where the walk began.
			Assert.Equal("Granite, 5 0, 1 of 1", Line(nav.CycleItem(1)));
			// A subcategory key in mid-walk does not sort from the moved cursor.
			Assert.Equal("Ores | Iron, 2 0, 1 of 1", Line(nav.CycleSubcategory(1)));
			Assert.Equal(new ScanPos(0, 0), nav.Origin);
			// The player moved the cursor: the next sort is from there.
			_host.Cursor = new ScanPos(0, 3);
			Assert.Equal("Stone | Granite, 5 -3, 1 of 1", Line(nav.CycleSubcategory(1)));
			Assert.Equal(new ScanPos(0, 3), nav.Origin);
		}

		[Fact]
		public void OrientSaysTheDistanceFromTheCursorThenTheName() {
			_solids.Add(C.Solids, S.Ores, "Iron", 2, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			_host.Cursor = new ScanPos(2, 3);
			Assert.Equal("0 -3, Iron", Line(nav.Orient()));
			_host.Cursor = new ScanPos(2, 0);
			Assert.Equal("here, Iron", Line(nav.Orient()));
		}

		[Fact]
		public void AnUnknownSubcategoryGetsOneOfItsOwnAtTheEnd() {
			_buildings.Add(C.Buildings, "Gizmos", "Widget", 1, 0);
			var nav = Nav();
			nav.CycleCategory(1);
			Assert.Equal("Gizmos | Widget, 1 0, 1 of 1", Line(nav.CycleSubcategory(1)));
		}

		[Fact]
		public void NextMatchingGoesRoundAndSkips() {
			bool[] full = { false, true, false, true };
			Assert.Equal(3, ScanNav.NextMatching(4, 1, 1, i => full[i], out bool wrapped, out _));
			Assert.False(wrapped);
			Assert.Equal(1, ScanNav.NextMatching(4, 3, 1, i => full[i], out wrapped, out _));
			Assert.True(wrapped);
			Assert.Equal(3, ScanNav.NextMatching(4, 1, -1, i => full[i], out wrapped, out _));
			Assert.True(wrapped);
			Assert.Equal(1, ScanNav.NextMatching(4, -1, 1, i => full[i], out wrapped, out _));
			Assert.False(wrapped);
			Assert.Equal(-1, ScanNav.NextMatching(4, 0, 1, i => false, out _, out _));
			Assert.Equal(-1, ScanNav.NextMatching(4, 0, 1, i => null, out _, out bool failed));
			Assert.True(failed);
		}
	}
}
