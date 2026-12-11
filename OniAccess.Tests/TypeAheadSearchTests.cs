using System.Collections.Generic;
using System.Linq;
using OniAccess.UI;
using Xunit;

namespace OniAccess.Tests {
	public class TypeAheadSearchTests {
		private static readonly string[] SearchItems =
			{ "Apple", "Apricot", "Banana", "Blue Cheese", "Cherry", null, "" };

		private readonly TypeAheadSearch search = new TypeAheadSearch();
		private readonly List<int> landed = new List<int>();
		private readonly List<string> missed = new List<string>();

		public TypeAheadSearchTests() {
			search.OnNoMatch = missed.Add;
		}

		// The candidates made of a list of labels, the same ones each time the list is searched.
		// "name, description" is a candidate with that name and that secondary text.
		private readonly Dictionary<string[], List<SearchCandidate>> made = new Dictionary<string[], List<SearchCandidate>>();
		private List<SearchCandidate> all = new List<SearchCandidate>();

		private List<SearchCandidate> Candidates(string[] items) {
			if (!made.TryGetValue(items, out var candidates)) {
				candidates = items.Select(item => {
					int comma = item == null ? -1 : item.IndexOf(", ");
					return comma < 0 ? new SearchCandidate { Label = item }
						: new SearchCandidate { Label = item.Substring(0, comma), Secondary = item.Substring(comma + 2) };
				}).ToList();
				made[items] = candidates;
			}
			return all = candidates;
		}

		// One search of the labels for the text typed so far. The place of each result landed
		// on goes to "landed".
		private void Search(string[] items) {
			var candidates = Candidates(items);
			search.Search(candidates, false, c => landed.Add(candidates.IndexOf(c)));
		}

		// Types the text the way the navigator does: one search per character.
		private void Type(string[] items, string text) {
			foreach (char c in text) {
				search.AddChar(c);
				Search(items);
			}
		}

		// The place, in the list last searched, of the result the search stands on, or -1.
		private int Selected => search.CurrentResult == null ? -1 : all.IndexOf(search.CurrentResult);

		// The results in order, as places in the list, read by stepping through them from the top.
		private int[] Order() {
			var order = new int[search.ResultCount];
			search.JumpToFirstResult();
			for (int i = 0; i < order.Length; i++) {
				order[i] = Selected;
				search.NavigateResults(1);
			}
			return order;
		}

		// ========================================
		// Matching
		// ========================================

		[Theory]
		[InlineData("wood club", "wood", 0, 0)]       // start of string, whole word
		[InlineData("wooden club", "wood", 1, 0)]     // start of string, prefix
		[InlineData("pine wood", "wood", 2, 5)]       // mid-string whole word
		[InlineData("a wooden thing", "wood", 3, 2)]  // mid-string word prefix
		[InlineData("plywood", "wood", 4, 3)]         // substring
		[InlineData("mini-pod", "pod", 2, 5)]         // the second half of a joined name is a word
		[InlineData("mini-pod", "mini", 0, 0)]        // and the first half a whole one
		[InlineData("mini-pod", "mini-p", 1, 0)]      // a hyphen in the query matches the name's
		[InlineData("russell's teapot", "russell's", 0, 0)]
		[InlineData("banana", "wood", -1, -1)]
		[InlineData("gas pipe", "ga pi", 5, 0)]       // word-prefix abbreviation
		[InlineData("gas pipe", "pi ga", -1, -1)]     // tokens are consumed in order
		[InlineData("défaut", "def", 1, 0)]           // a plain letter matches the accented one
		[InlineData("défaut", "déf", 1, 0)]           // and so does an accented query
		[InlineData("œuf", "oeuf", 0, 0)]             // the ligature is spelled out
		[InlineData("오염된 물", "물", 2, 9)]           // Korean syllables survive as their letters
		[InlineData("물", "무", 1, 0)]                 // the syllable being composed matches the finished one
		public void MatchTier(string name, string prefix, int tier, int position) {
			Assert.Equal(tier, TypeAheadSearch.MatchTier(name, prefix, out int pos));
			Assert.Equal(position, pos);
		}

		[Fact]
		public void MatchTierMultiTokenCrossSegment() {
			// An abbreviation must match within a single comma-delimited segment so the returned
			// position reliably locates the match. Here "ga pi" matches only in the effect
			// description segment, so the position is past the first comma.
			string label = "gas vent, 1x1, vents gas from pipes into a room";
			Assert.Equal(5, TypeAheadSearch.MatchTier(label, "ga pi", out int pos));
			Assert.True(pos > label.IndexOf(','), "position " + pos);
		}

		// ========================================
		// Results and their order
		// ========================================

		[Fact]
		public void SearchWordStartMatch() {
			Type(SearchItems, "a");
			// Apple and Apricot start with it; Banana only contains it.
			Assert.Equal(0, landed.Single());
			Assert.Equal(new[] { 0, 1, 2 }, Order());
		}

		[Fact]
		public void SearchMultiWordMatch() {
			Type(SearchItems, "c");
			// Cherry (start), Blue Cheese (word start), Apricot (substring).
			Assert.Equal(new[] { 4, 3, 1 }, Order());
		}

		[Fact]
		public void SearchCaseInsensitive() {
			Type(SearchItems, "B");
			Assert.Equal(new[] { 2, 3 }, Order());
		}

		[Fact]
		public void SearchMultiCharNarrowing() {
			Type(SearchItems, "a");
			Assert.Equal(3, search.ResultCount);
			Type(SearchItems, "p");
			Assert.Equal(2, search.ResultCount);
			Type(SearchItems, "r");
			Assert.Equal(new[] { 1 }, Order());
		}

		[Fact]
		public void SearchTierOrdering() {
			var items = new[] { "Plywood", "A Wooden Thing", "Pine Wood", "Wooden Axe", "Wood Club" };
			Type(items, "wood");
			// Wood Club (tier 0), Wooden Axe (1), Pine Wood (2), A Wooden Thing (3), Plywood (4).
			Assert.Equal(new[] { 4, 3, 2, 1, 0 }, Order());
		}

		[Fact]
		public void SearchTierPositionSorting() {
			// Two substring matches in names of one length: the earlier position ranks first.
			var items = new[] { "Mushroom", "Broomhut" };
			Type(items, "roo");
			Assert.Equal(new[] { 1, 0 }, Order());
		}

		[Fact]
		public void SearchNameLengthTiebreaker() {
			// Among start-of-string matches the shorter name ranks first: "wood" is closer to
			// what was typed than "wooden".
			var items = new[] { "Wood Club", "Wooden", "Wood" };
			Type(items, "w");
			Assert.Equal(new[] { 2, 1, 0 }, Order());
		}

		[Fact]
		public void SearchLengthBeatsPosition() {
			// Within a tier the shorter name ranks first even when a longer name has the earlier
			// match: Pinewood (position 4) before Oakwood Shelf (position 3).
			var items = new[] { "Oakwood Shelf", "Pinewood" };
			Type(items, "wood");
			Assert.Equal(new[] { 1, 0 }, Order());
		}

		[Fact]
		public void SearchSpaceMultiWord() {
			Type(SearchItems, "blue c");
			Assert.Equal(new[] { 3 }, Order());
		}

		[Fact]
		public void SearchTrailingSpaceIgnored() {
			Type(SearchItems, "blue ");
			Assert.Equal(new[] { 3 }, Order());
			Assert.Empty(missed);
		}

		[Fact]
		public void SearchMultiTokenAbbreviation() {
			// "Liquid Pipe" and "Gas Reservoir" each satisfy only one token.
			var items = new[] { "Gas Pipe", "Liquid Pipe", "Gas Reservoir" };
			Type(items, "ga pi");
			Assert.Equal(new[] { 0 }, Order());
		}

		[Fact]
		public void SearchSortsByNameLengthNotFullLabel() {
			// The sort keys on the name (up to the first comma), so a short name with a long
			// description ranks above a long name with a short one.
			var items = new[] {
				"Gas Pipe Element Sensor, 1x1, short desc",
				"Gas Pipe, 1x1, lots of extra padding description text here",
			};
			Type(items, "ga pi");
			Assert.Equal(new[] { 1, 0 }, Order());
		}

		[Fact]
		public void SearchNameMatchBeatsDescriptionMatch() {
			// "pipe" is a whole word in Liquid Pipe's name and in Gas Bridge's description. The
			// name match ranks first even though "gas bridge" is the shorter name.
			var items = new[] {
				"Gas Bridge, 1x1, runs one gas pipe section over another",
				"Liquid Pipe, 1x1, transports liquid",
			};
			Type(items, "pipe");
			Assert.Equal(new[] { 1, 0 }, Order());
		}

		[Fact]
		public void SearchMultiTokenNameBeatsDescription() {
			// "ga pi" abbreviates Gas Pipe's name and also matches inside Gas Vent's description
			// ("vents gas from pipes").
			var items = new[] {
				"Gas Vent, 1x1, vents gas from pipes into a room",
				"Gas Pipe, 1x1, transports gas",
			};
			Type(items, "ga pi");
			Assert.Equal(new[] { 1, 0 }, Order());
		}

		[Fact]
		public void AFoldedNameIsStillTheName() {
			// A Korean syllable folds to two or three letters, so the match in the first name
			// sits past where its comma is in the text as written. It is still a name match and
			// ranks ahead of the description match of the shorter name.
			var items = new[] { "가, 물", "오염된 물, 액체" };
			Type(items, "물");
			Assert.Equal(new[] { 1, 0 }, Order());
		}

		// ========================================
		// The same letter again
		// ========================================

		[Fact]
		public void SearchRepeatLetterCycles() {
			Type(SearchItems, "b");
			Type(SearchItems, "b");
			Assert.Equal(new[] { 2, 3 }, landed.ToArray());
			Assert.Equal("b", search.Buffer);
		}

		[Fact]
		public void SearchRepeatLetterSkipsSubstring() {
			// Apple and Apricot start with "a"; Banana only contains it and is never reached.
			Type(SearchItems, "aaa");
			Assert.Equal(new[] { 0, 1, 0 }, landed.ToArray());
		}

		[Fact]
		public void RepeatLetterStepsThroughAccentedNames() {
			var items = new[] { "Électricité", "Eau", "Mesh" };
			Type(items, "eee");
			Assert.Equal(new[] { 1, 0, 1 }, landed.ToArray());
		}

		[Fact]
		public void RepeatLetterStepsThroughEverythingWhenNoNameStartsWithIt() {
			var items = new[] { "Rubber", "Cabin" };
			Type(items, "bbb");
			Assert.Equal(new[] { 1, 0, 1 }, landed.ToArray());
		}

		// ========================================
		// Stepping through results
		// ========================================

		[Fact]
		public void SearchNavigateWraps() {
			Type(SearchItems, "a");
			search.NavigateResults(-1);
			search.NavigateResults(1);
			Assert.Equal(new[] { 0, 2, 0 }, landed.ToArray());
		}

		[Fact]
		public void SearchJumpFirstLast() {
			Type(SearchItems, "a");
			search.JumpToLastResult();
			search.JumpToFirstResult();
			Assert.Equal(new[] { 0, 2, 0 }, landed.ToArray());
		}

		// ========================================
		// No match, Backspace, staleness
		// ========================================

		private static readonly string[] Items = { "Farm", "Fig", "Fishing Hut", "Forager" };
		private static readonly string[] Menu = { "Play", "Options", "Quit" };

		[Fact]
		public void SearchNoMatch() {
			Type(SearchItems, "z");
			Assert.Equal("z", missed.Single());
			Assert.Empty(landed);
			Assert.Equal(0, search.ResultCount);
			Assert.True(search.IsSearchActive);
			// Taking the letter off leaves nothing to search for.
			Assert.False(search.Backspace());
			Assert.False(search.IsSearchActive);
		}

		[Fact]
		public void SearchOverNothingEndsTheSearch() {
			Type(new string[0], "a");
			Assert.Equal("a", missed.Single());
			Assert.False(search.IsSearchActive);
			Assert.False(search.HasBuffer);
		}

		[Fact]
		public void ALetterThatMatchesNothingIsKeptAsideAndTheSearchStays() {
			Type(Items, "fix");
			Assert.Equal(1, landed.Last());      // still on Fig, where "fi" landed
			Assert.Equal("fix", missed.Single());
			Assert.Equal("fi", search.Buffer);
			Assert.Equal(1, Selected);
			Assert.True(search.IsSearchActive);
		}

		[Fact]
		public void TypingAWordThatIsNotThereNeverWanders() {
			// "credits" at a main menu: "it" would match Quit if each failure started anew.
			Type(Menu, "credits");
			Assert.Empty(landed);
			Assert.Equal("credits", missed.Last());
		}

		[Fact]
		public void BackspaceSearchesTheShorterTextAfresh() {
			Type(Items, "fis");
			Assert.Equal(2, landed.Last());      // Fishing Hut
			Assert.True(search.Backspace());
			Assert.Equal("fi", search.Buffer);
			Search(Items);
			Assert.Equal(new[] { 1, 2 }, Order()); // Fig, then Fishing Hut again
		}

		[Fact]
		public void ARepeatedLetterIsOneLetterToTakeOff() {
			// "f", "f" steps through the matches of "f": the buffer holds one letter, so one
			// Backspace ends the search.
			Type(Items, "ff");
			Assert.Equal("f", search.Buffer);
			Assert.False(search.Backspace());
		}

		[Fact]
		public void BackspaceOnTheLastLetterLeavesNothingToSearch() {
			Type(Items, "f");
			Assert.False(search.Backspace());
			Assert.False(search.IsSearchActive);
			Assert.Equal(0, search.ResultCount);
		}

		[Fact]
		public void BackspaceTakesTheUnmatchedLettersOffFirst() {
			Type(Items, "fixy");
			Assert.True(search.Backspace());
			Assert.True(search.HasUnmatched);    // "fix"
			Assert.True(search.Backspace());
			Assert.False(search.HasUnmatched);   // "fi", on the hit
			Assert.Equal("fi", search.Typed);
			Assert.Equal(1, Selected);
		}

		// ========================================
		// Candidates
		// ========================================

		private static SearchCandidate Candidate(string label, int depth, params string[] groupPath) {
			return new SearchCandidate {
				Label = label,
				Id = new object(),
				Depth = depth,
				GroupPath = groupPath,
			};
		}

		// Tools: Dig, Mop. Base: Tiles (Tile, Mesh Tile), Doors (Manual Airlock).
		// Power: Generators (Manual Generator).
		private static readonly SearchCandidate[] Tree = {
			Candidate("Tools", 0),
			Candidate("Dig", 1, "Tools"),
			Candidate("Mop", 1, "Tools"),
			Candidate("Base", 0),
			Candidate("Tiles", 1, "Base"),
			Candidate("Tile", 2, "Base", "Tiles"),
			Candidate("Mesh Tile", 2, "Base", "Tiles"),
			Candidate("Doors", 1, "Base"),
			Candidate("Manual Airlock", 2, "Base", "Doors"),
			Candidate("Power", 0),
			Candidate("Generators", 1, "Power"),
			Candidate("Manual Generator", 2, "Power", "Generators"),
		};

		// The lines with nothing under them.
		private static readonly SearchCandidate[] Leaves = { Tree[1], Tree[2], Tree[5], Tree[6], Tree[8], Tree[11] };

		private static string[] Labels(IEnumerable<SearchCandidate> candidates) {
			return candidates.Select(c => c.Label).ToArray();
		}

		private IReadOnlyList<SearchCandidate> Type(IReadOnlyList<SearchCandidate> candidates, string text,
				List<SearchCandidate> landedOn, bool groupByRoot = false) {
			IReadOnlyList<SearchCandidate> results = null;
			foreach (char c in text) {
				search.AddChar(c);
				results = search.Search(candidates, groupByRoot, landedOn.Add);
			}
			return results;
		}

		[Fact]
		public void ALeafInsideAnUnopenedGroupIsLandedOnWithItsOwnId() {
			var landedOn = new List<SearchCandidate>();
			Type(Leaves, "air", landedOn);
			Assert.Same(Tree[8], landedOn.Last());
			Assert.Same(Tree[8], search.CurrentResult);
			Assert.Equal(new[] { "Base", "Doors" }, landedOn.Last().GroupPath);
		}

		[Fact]
		public void GroupedResultsKeepEachRootTogether() {
			// By rank alone the word start in Manual Generator beats the substring in Dig.
			Assert.Equal(new[] { "Manual Generator", "Dig" }, Labels(Type(Leaves, "g", new List<SearchCandidate>())));
			search.Clear();
			// Grouped, everything under Tools comes before anything under Power.
			Assert.Equal(new[] { "Dig", "Manual Generator" },
				Labels(Type(Leaves, "g", new List<SearchCandidate>(), groupByRoot: true)));
		}

		[Fact]
		public void ALabelMatchBeatsASecondaryMatch() {
			var bridge = new SearchCandidate { Label = "Gas Bridge", Secondary = "runs one gas pipe section over another" };
			var pipe = new SearchCandidate { Label = "Liquid Pipe", Secondary = "transports liquid" };
			var results = Type(new[] { bridge, pipe }, "pipe", new List<SearchCandidate>());
			Assert.Equal(new[] { "Liquid Pipe", "Gas Bridge" }, Labels(results));
		}

		[Fact]
		public void ACommaInALabelDoesNotEndTheName() {
			// "sage" is in the first label, after its comma, and only in the second one's
			// secondary text. The second has the shorter name, so it would come first if the
			// first label's match counted as a description match.
			var hatch = new SearchCandidate { Label = "Hatch, Sage" };
			var egg = new SearchCandidate { Label = "Egg", Secondary = "sage hatch egg" };
			var results = Type(new[] { egg, hatch }, "sage", new List<SearchCandidate>());
			Assert.Equal(new[] { "Hatch, Sage", "Egg" }, Labels(results));
		}

		[Fact]
		public void AnAbbreviationDoesNotRunFromTheLabelIntoTheSecondaryText() {
			var gas = new SearchCandidate { Label = "Gas", Secondary = "pipe thing" };
			var landedOn = new List<SearchCandidate>();
			Type(new[] { gas }, "ga pi", landedOn);
			// "g", "ga" and "ga " land on it; "ga p" matches nothing and is kept aside.
			Assert.Equal("ga p", missed.First());
			Assert.Equal("ga ", search.Buffer);
		}

		[Fact]
		public void StandingResultsDoNotShiftWhenTheCandidateListChanges() {
			var farm = new SearchCandidate { Label = "Farm" };
			var fig = new SearchCandidate { Label = "Fig" };
			var landedOn = new List<SearchCandidate>();
			Type(new[] { farm, fig }, "f", landedOn);
			// The game adds a row above, and the next letter matches nothing: the results stand.
			var added = new SearchCandidate { Label = "Fan" };
			Type(new[] { added, farm, fig }, "x", landedOn);
			search.NavigateResults(1);
			Assert.Equal(new[] { fig, farm }, landedOn.ToArray());
		}
	}
}
