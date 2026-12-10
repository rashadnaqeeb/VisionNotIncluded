using System.Collections.Generic;
using OniAccess.Screens.Knowledge;
using Xunit;

namespace OniAccess.Tests.Knowledge {
	/// <summary>The codex's own rules for laying out lines and categories.</summary>
	public class CodexTextTests {
		[Fact]
		public void SubBulletsJoinTheirParentLine() {
			var lines = CodexWidgetText.MergeSubBullets(new[] {
				"    • Atmosphere:",
				"        • Carbon Dioxide",
				"        • Oxygen",
				"    • Temperature: 30 °C",
			});
			Assert.Equal(new List<string> {
				"    • Atmosphere: Carbon Dioxide, Oxygen",
				"    • Temperature: 30 °C",
			}, lines);
		}

		[Fact]
		public void AnEmptySubBulletIsDroppedAndALeadingOneKept() {
			var lines = CodexWidgetText.MergeSubBullets(new[] {
				"        • Orphan",
				"Parent:",
				"        • ",
				"        • Child",
			});
			Assert.Equal(new List<string> { "        • Orphan", "Parent: Child" }, lines);
		}

		[Fact]
		public void TopCategoriesKeepTheGamesHeaderOrderThenSortByName() {
			// The game's header places; a category with no header goes first, by its sort string.
			int none = CodexHelper.NoHeader;
			var ids = new List<(string id, int place, string sort)> {
				("ELEMENTS", 7, "Elements"), ("PLANTS", 5, "Plants"), ("MYLOG", 2, "My Log"), ("STANDIN", none, "Zeta"),
				("Root", 0, "Root"), ("OTHER", none, "Alpha"), ("LESSONS", 1, "Lessons"), ("CREATURES", 4, "Critters"),
			};
			ids.Sort((a, b) => CodexHelper.CompareCategories(a.place, a.sort, b.place, b.sort));
			Assert.Equal(new[] { "OTHER", "STANDIN", "Root", "LESSONS", "MYLOG", "CREATURES", "PLANTS", "ELEMENTS" },
				ids.ConvertAll(x => x.id).ToArray());
		}
	}
}
