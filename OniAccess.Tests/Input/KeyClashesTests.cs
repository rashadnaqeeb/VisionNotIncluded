using System.Linq;
using OniAccess.Input;
using Xunit;

namespace OniAccess.Tests.Input {
	/// <summary>Which categories may share a key, and who gives way when a new default key is one
	/// the player has given to another action.</summary>
	public class KeyClashesTests {
		// An area's categories, as a registration file declares them: the map's keys, and a
		// panel's own keys that are live together with the menu keys.
		private static readonly InputCategory Map = new InputCategory("test.map", () => "test.map", inMenus: false);
		private static readonly InputCategory OtherMap = new InputCategory("test.othermap", () => "test.othermap", inMenus: false);
		private static readonly InputCategory Panel = new InputCategory("test.panel", () => "test.panel", inMenus: true).LiveWith(InputCategory.UI);

		private static KeyClashes.ActionKeys Keys(string action, InputCategory category, bool changed, bool essential, params string[] chords)
			=> new KeyClashes.ActionKeys { Action = action, Category = category, Changed = changed, Essential = essential, Chords = chords.ToList() };

		private static string[] GiveWay(params KeyClashes.ActionKeys[] all)
			=> KeyClashes.GiveWay(all).Select(l => l.action + " " + l.chord).ToArray();

		[Fact]
		public void CategoriesThatCanBothBeLiveClash() {
			var cases = new (InputCategory a, InputCategory b, bool clash)[] {
				(InputCategory.UI, InputCategory.UI, true),
				(InputCategory.UI, Map, false),          // the higher one shadows the lower
				(Map, OtherMap, false),
				(Panel, InputCategory.UI, true),         // declared live together
				(Panel, Map, false),
				(InputCategory.Global, Map, true),       // Global is live on every screen
				(InputCategory.Global, InputCategory.UI, true),
				(InputCategory.Always, InputCategory.Global, true),
				(InputCategory.Always, Map, true),
			};
			foreach (var (a, b, clash) in cases) {
				Assert.True(KeyClashes.Clash(a, b) == clash, a + " and " + b);
				Assert.True(KeyClashes.Clash(b, a) == clash, b + " and " + a);
			}
		}

		[Fact]
		public void ANewDefaultGivesWayToThePlayersKey() {
			Assert.Equal(new[] { "new P" }, GiveWay(
				Keys("new", Map, false, false, "P"),
				Keys("mine", Map, true, false, "P")));
		}

		[Fact]
		public void OnlyTheSharedKeyIsLost() {
			var added = Keys("new", Map, false, false, "P", "F5");
			Assert.Equal(new[] { "new P" }, GiveWay(added, Keys("mine", InputCategory.Global, true, false, "P")));
			Assert.Equal(new[] { "F5" }, added.Chords.ToArray());
		}

		[Fact]
		public void AnotherScopeAndTwoDefaultsAreLeftAlone() {
			Assert.Empty(GiveWay(
				Keys("map", Map, false, false, "Enter"),
				Keys("menu", InputCategory.UI, true, true, "Enter"),
				Keys("other map", OtherMap, true, false, "Enter")));
			Assert.Empty(GiveWay(
				Keys("a", Map, false, false, "P"),
				Keys("b", Map, false, false, "P")));
		}

		[Fact]
		public void AnEssentialActionKeepsItsLastKey() {
			Assert.Equal(new[] { "mine Escape" }, GiveWay(
				Keys("back", InputCategory.UI, false, true, "Escape"),
				Keys("mine", InputCategory.Global, true, false, "Escape")));
			Assert.Empty(GiveWay(
				Keys("back", InputCategory.UI, false, true, "Escape"),
				Keys("menu", InputCategory.Global, true, true, "Escape")));
		}

		[Fact]
		public void DefaultsThatShareAComboAreFoundOnlyWhereBothCanBeLive() {
			var clashes = KeyClashes.Defaults(new[] {
				Keys("menu down", InputCategory.UI, false, false, "Down"),
				Keys("cursor down", Map, false, false, "Down"),
				Keys("help", InputCategory.Global, false, false, "Down", "F1"),
			});
			Assert.Equal(new[] { "menu down/help Down", "cursor down/help Down" },
				clashes.Select(c => c.first + "/" + c.second + " " + c.chord).ToArray());
		}
	}
}
