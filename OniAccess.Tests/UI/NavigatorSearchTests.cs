using System;
using OniAccess.UI;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.UI {
	/// <summary>Type-ahead through the navigator: which typed characters are the search's, where
	/// a hit lands and what is said, and which keys a search holds while it lasts.</summary>
	public class NavigatorSearchTests: IDisposable {
		private NavKit _nav;

		public void Dispose() => _nav?.Dispose();

		private static ControlId Id(string key) => ControlId.Structural(key);
		private static NodeVtable Line(string text) => GraphNodes.Text(() => text);

		// A top level of total, food (meat, flour) and fuel (coal, copper ore, wood).
		private static void Goods(GraphBuilder b) {
			b.AddItem(Id("total"), Line("total"));
			b.BeginGroup(Id("food"), GraphNodes.Group(() => "food")).AddItem(Id("meat"), Line("meat")).AddItem(Id("flour"), Line("flour")).EndGroup();
			b.BeginGroup(Id("fuel"), GraphNodes.Group(() => "fuel"))
				.AddItem(Id("coal"), Line("coal")).AddItem(Id("copper ore"), Line("copper ore")).AddItem(Id("wood"), Line("wood")).EndGroup();
		}

		private NavKit Open(TestScreen screen) {
			_nav = new NavKit(screen);
			_nav.Take();
			return _nav;
		}

		[Fact]
		public void ALetterFindsALineInsideAGroupThatWasNeverOpenedAndReadsItAlone() {
			Open(new TestScreen { Content = Goods });
			_nav.Type("w");
			Assert.Equal("wood", _nav.At);
			// No sound, and the group it is in is not named: the player asked for the line.
			Assert.Equal(new[] { "KeyAnswer: wood" }, _nav.Take());
			Assert.Empty(_nav.TakeSounds());
		}

		[Fact]
		public void TheGroupThePlayerIsInLeadsEachKindOfMatch() {
			// A storage filter: categories searched inside, the player on Granite in Raw Mineral.
			var expanded = new System.Collections.Generic.HashSet<ControlId>();
			Open(new TestScreen {
				Scope = SearchScope.CurrentLevel,
				Content = b => {
					b.BeginGroup(Id("filtration"), GraphNodes.Group(() => "Filtration Medium", searchInside: true))
						.AddItem(Id("sand"), Line("Sand")).EndGroup();
					b.BeginGroup(Id("raw"), GraphNodes.Group(() => "Raw Mineral", searchInside: true))
						.AddItem(Id("granite"), Line("Granite")).AddItem(Id("igneous"), Line("Igneous Rock"))
						.AddItem(Id("sandstone"), Line("Sandstone")).EndGroup();
				},
			});
			_nav.Type("g");
			Assert.Equal("granite", _nav.At);
			_nav.Press("ui.back"); // the search ends; focus stays on Granite
			_nav.Take();
			// "Sand" is the shorter match, but Sandstone is in the group the player is in.
			_nav.Type("s");
			Assert.Equal("sandstone", _nav.At);
			// A better match elsewhere comes before a weaker one in the group.
			_nav.Press("ui.down");
			Assert.Equal("sand", _nav.At);
			_nav.Press("ui.down");
			Assert.Equal("igneous", _nav.At);
		}

		[Fact]
		public void TheKeyThatOpenedAScreenIsNotSearchedOnItsFirstFrame() {
			_nav = new NavKit();
			_nav.Open(new TestScreen { Content = Goods }, typedThatFrame: "w");
			Assert.Equal("total", _nav.At);
			_nav.Type("w");
			Assert.Equal("wood", _nav.At);
		}

		[Fact]
		public void UpAndDownStepThroughTheHitsWhileASearchLastsWithNoSound() {
			Open(new TestScreen { Content = Goods });
			_nav.Type("c");
			Assert.Equal("coal", _nav.At);
			_nav.Take();
			Assert.True(_nav.Press("ui.down"));
			Assert.Equal("copper ore", _nav.At);
			_nav.Press("ui.down"); // round to the first hit
			Assert.Equal("coal", _nav.At);
			_nav.Press("ui.end");
			Assert.Equal("copper ore", _nav.At);
			Assert.Equal(new[] { "KeyAnswer: copper ore", "KeyAnswer: coal", "KeyAnswer: copper ore" }, _nav.Take());
			Assert.Empty(_nav.TakeSounds());
		}

		[Fact]
		public void EscapeEndsTheSearchAndDoesNotCloseTheScreen() {
			var screen = new TestScreen { Content = Goods, GoesToGame = true };
			Open(screen);
			Assert.True(Navigation.BackGoesToGame);
			_nav.Type("c");
			_nav.Take();
			Assert.False(Navigation.BackGoesToGame); // the game must not get this Escape
			_nav.Press("ui.back");
			Assert.Equal(new[] { "KeyAnswer: Search cleared" }, _nav.Take());
			Assert.Equal("coal", _nav.At);
			Assert.Equal(0, screen.BackCalls);
			_nav.Press("ui.down"); // an ordinary Down again, on coal's own level
			Assert.Equal("copper ore", _nav.At);
			Assert.Equal(new[] { "step" }, _nav.TakeSounds());
		}

		[Fact]
		public void BackspaceTakesALetterOffAndTheLastOneEndsTheSearch() {
			Open(new TestScreen { Content = Goods });
			_nav.Type("c");
			_nav.Type("o");
			_nav.Type("p");
			Assert.Equal("copper ore", _nav.At);
			_nav.Take();
			_nav.Type("\b");
			Assert.Equal(new[] { "KeyAnswer: coal" }, _nav.Take()); // "co" again: the shorter name first
			_nav.Type("\b");
			_nav.Take();
			_nav.Type("\b");
			Assert.Equal(new[] { "KeyAnswer: Search cleared" }, _nav.Take());
			Assert.False(_nav.Nav.Searching);
		}

		[Fact]
		public void SpaceJoinsASearchButDoesNotStartOne() {
			Open(new TestScreen { Content = Goods });
			_nav.Type(" ");
			Assert.False(_nav.Nav.Searching);
			_nav.Type("c");
			_nav.Type("o");
			_nav.Type("p");
			_nav.Type("p");
			_nav.Type("e");
			_nav.Type("r");
			_nav.Type(" ");
			_nav.Type("o");
			Assert.Equal("copper ore", _nav.At);
			Assert.True(_nav.Nav.Searching);
		}

		[Fact]
		public void TheMarksAndDigitsInANameJoinASearchButDoNotStartOne() {
			Open(new TestScreen {
				Content = b => {
					b.AddItem(Id("top"), Line("top"));
					b.AddItem(Id("minimum"), Line("Minimum"));
					b.AddItem(Id("pod"), Line("Mini-Pod"));
					b.AddItem(Id("teapot"), Line("Russell's Teapot"));
					b.AddItem(Id("b824"), Line("Journal B824"));
				},
			});
			// With no search under way these are not the search's.
			_nav.Type("-");
			_nav.Type("8");
			Assert.Equal("top", _nav.At);
			Assert.Empty(_nav.Take());

			foreach (char c in "mini-") _nav.Type(c.ToString());
			Assert.Equal("pod", _nav.At);
			_nav.Press("ui.back");
			foreach (char c in "russell's") _nav.Type(c.ToString());
			Assert.Equal("teapot", _nav.At);
			_nav.Press("ui.back");
			foreach (char c in "b82") _nav.Type(c.ToString());
			Assert.Equal("b824", _nav.At);
			Assert.Empty(_nav.Errors);
		}

		[Theory]
		[InlineData('-', true)]
		[InlineData('\'', true)]
		[InlineData('\u2019', true)] // a typographic apostrophe
		[InlineData('&', true)]
		[InlineData('.', true)]
		[InlineData('7', true)]
		[InlineData(' ', true)]
		[InlineData('\t', false)]
		[InlineData('\b', false)]
		public void WhatJoinsASearch(char c, bool joins) {
			Assert.Equal(joins, GraphNavigator.JoinsSearch(c));
		}

		[Fact]
		public void AGroupFoundByItsNameIsAHitAsWellAsTheLinesInsideIt() {
			Open(new TestScreen {
				Content = b => {
					b.AddItem(Id("total"), Line("total"));
					b.BeginGroup(Id("plants"), GraphNodes.Group(() => "Plants", foundByName: true))
						.AddItem(Id("mealwood"), Line("Mealwood")).AddItem(Id("pincha"), Line("Pincha Pepperplant")).EndGroup();
					b.BeginGroup(Id("critters"), GraphNodes.Group(() => "Critters"))
						.AddItem(Id("pacu"), Line("Pacu")).EndGroup();
				},
			});
			_nav.Type("p");
			_nav.Type("l");
			Assert.Equal("plants", _nav.At); // the group's own line, not a line inside it
			_nav.Press("ui.back");
			// A group without the flag is still only a way to its lines.
			_nav.Take();
			foreach (char c in "cri") _nav.Type(c.ToString());
			Assert.NotEqual("critters", _nav.At);
			Assert.Contains("KeyAnswer: No match for cri", _nav.Take());
			_nav.Press("ui.back");
			_nav.Type("p");
			_nav.Type("a");
			Assert.Equal("pacu", _nav.At);
		}

		[Fact]
		public void ALetterThatMatchesNothingSaysSoAndFocusStays() {
			Open(new TestScreen { Content = Goods });
			_nav.Type("c");
			_nav.Take();
			_nav.Type("z");
			Assert.Equal(new[] { "KeyAnswer: No match for cz" }, _nav.Take());
			Assert.Equal("coal", _nav.At);
		}

		[Fact]
		public void LettersTypedWithACommandKeyHeldAreNotSearched() {
			Open(new TestScreen { Content = Goods });
			_nav.ChordHeld = true;
			_nav.Type("w");
			Assert.Equal("total", _nav.At);
			Assert.False(_nav.Nav.Searching);
		}

		[Fact]
		public void AScreenThatTurnsTheSearchOffKeepsItsLetters() {
			Open(new TestScreen { Content = Goods, Typeahead = false });
			Assert.False(_nav.Nav.TypeaheadLive);
			_nav.Type("w");
			Assert.Equal("total", _nav.At);
		}

		[Fact]
		public void APartWithNothingSearchableLeavesLettersToTheScreensOwnKeys() {
			Open(new TestScreen {
				Content = b => {
					var only = Line("clear all");
					only.ExcludeFromSearch = true;
					b.AddItem(Id("clear"), only);
				},
			});
			Assert.False(_nav.Nav.TypeaheadLive);
		}

		[Fact]
		public void EnterIntoAGroupEndsTheSearch() {
			Open(new TestScreen { Content = Goods, Scope = SearchScope.Roots });
			_nav.Type("f");
			Assert.Equal("food", _nav.At);
			_nav.Press("ui.activate");
			Assert.Equal("meat", _nav.At);
			Assert.False(_nav.Nav.Searching); // Space and Backspace are ordinary keys again
		}

		[Fact]
		public void ALineMarkedOutOfTheSearchIsNotFound() {
			Open(new TestScreen {
				Content = b => {
					var command = Line("clear all");
					command.ExcludeFromSearch = true;
					b.AddItem(Id("clear"), command).AddItem(Id("coal"), Line("coal")).AddItem(Id("sand"), Line("sand"));
				},
			});
			_nav.Press("ui.end");
			_nav.Type("c");
			Assert.Equal("coal", _nav.At);
			_nav.Press("ui.down"); // the only hit
			Assert.Equal("coal", _nav.At);
		}

		[Fact]
		public void TheScopeTheScreenStatesDecidesWhatIsSearched() {
			Open(new TestScreen { Content = Goods, Scope = SearchScope.Roots });
			_nav.Press("ui.down");
			_nav.Press("ui.right"); // on meat, inside food
			_nav.Type("f");
			Assert.Equal("food", _nav.At); // not flour: only the top level, and focus goes back out to it
			_nav.Press("ui.down");
			Assert.Equal("fuel", _nav.At);
			_nav.Dispose();

			Open(new TestScreen { Content = Goods, Scope = SearchScope.CurrentLevel });
			_nav.Type("f"); // on the top level
			Assert.Equal("food", _nav.At);
			_nav.Press("ui.back");
			_nav.Press("ui.right");
			_nav.Type("f"); // one level down
			Assert.Equal("flour", _nav.At);
		}

		[Fact]
		public void ASearchOnTheCurrentLevelStaysInsideTheSectionWhenTheScreenSaysSo() {
			Open(new TestScreen {
				Scope = SearchScope.CurrentLevel, Cross = CrossingScope.WithinGrandparent,
				Content = b => {
					b.BeginGroup(Id("north"), GraphNodes.Group(() => "north"));
					b.BeginGroup(Id("bin"), GraphNodes.Group(() => "bin")).AddItem(Id("sand"), Line("sand")).EndGroup();
					b.EndGroup();
					b.BeginGroup(Id("south"), GraphNodes.Group(() => "south"));
					b.BeginGroup(Id("crate"), GraphNodes.Group(() => "crate")).AddItem(Id("salt"), Line("salt")).EndGroup();
					b.EndGroup();
				},
			});
			_nav.Press("ui.right");
			_nav.Press("ui.right");
			Assert.Equal("sand", _nav.At);
			_nav.Type("s");
			_nav.Type("a");
			_nav.Type("l"); // salt is in the other section
			Assert.Equal("sand", _nav.At);
		}

		[Fact]
		public void ADescriptionIsFoundAfterEveryName() {
			Open(new TestScreen {
				Content = b => {
					var smelter = Line("Smelter");
					smelter.SearchSecondary = () => "refines iron ore";
					b.AddItem(Id("smelter"), smelter).AddItem(Id("iron"), Line("Iron")).AddItem(Id("sand"), Line("Sand"));
				},
			});
			_nav.Press("ui.end");
			_nav.Type("i");
			Assert.Equal("iron", _nav.At);
			_nav.Type("r");
			_nav.Type("o");
			_nav.Type("n");
			_nav.Press("ui.down");
			Assert.Equal("smelter", _nav.At);
		}

		[Fact]
		public void MovingAwayEndsTheSearchSoTheNextLetterStartsAnother() {
			Open(new TestScreen { Content = Goods });
			_nav.Type("c");
			_nav.Press("ui.left"); // out of fuel: no longer a search key
			Assert.False(_nav.Nav.Searching);
			_nav.Type("m");
			Assert.Equal("meat", _nav.At);
		}
	}
}
