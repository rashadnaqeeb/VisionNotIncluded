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
		public void TopCategoriesKeepTheGamesOrderThenSortByName() {
			var ids = new List<(string id, string sort)> {
				("ELEMENTS", "Elements"), ("PLANTS", "Plants"), ("MYLOG", "My Log"), ("BUILDINGS", "Buildings"),
				("Root", "Root"), ("EMAILS", "E-mails"), ("LESSONS", "Lessons"), ("CREATURES", "Critters"),
			};
			ids.Sort((a, b) => CodexHelper.CompareCategories(a.id, a.sort, b.id, b.sort));
			Assert.Equal(new[] { "Root", "LESSONS", "MYLOG", "EMAILS", "CREATURES", "PLANTS", "BUILDINGS", "ELEMENTS" },
				ids.ConvertAll(x => x.id).ToArray());
		}
	}
}
