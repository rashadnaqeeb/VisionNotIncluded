using System.Linq;
using OniAccess.UI.Controls;
using Xunit;

namespace OniAccess.Tests.Controls {
	/// <summary>The links of a rich text: each link's id and shown text, in order.</summary>
	public class TextLinksTests {
		private static string Flat(string richText) =>
			string.Join(" | ", TextLinks.In(richText).Select(l => l.Id + "=" + l.Text));

		[Theory]
		[InlineData(null)]
		[InlineData("")]
		[InlineData("Plain text with no links.")]
		// Other markup is not a link.
		[InlineData("<b>Bold</b> and <color=#FF0000>red</color>")]
		// A closing tag alone is not a link.
		[InlineData("stray</link> text")]
		public void NoLinks(string richText) {
			Assert.Equal(0, TextLinks.In(richText).Count);
		}

		[Fact]
		public void OneLinkAsTheGameWritesIt() {
			Assert.Equal("OXYGEN=Oxygen", Flat("Produces <link=\"OXYGEN\">Oxygen</link> from water."));
		}

		[Fact]
		public void TwoLinksInOneSentenceComeInOrder() {
			Assert.Equal("COAL=Coal | POWER=Power",
				Flat("Burns <link=\"COAL\">Coal</link> to make <link=\"POWER\">Power</link>."));
		}

		[Theory]
		// The game's keyword style inside a link.
		[InlineData("<link=\"HEAT\"><style=\"KKeyword\">Heat</style></link>", "HEAT=Heat")]
		// Bold and colour, nested in each other.
		[InlineData("<link=\"FP\"><b><color=#F44A47>Food</color> Poisoning</b></link>", "FP=Food Poisoning")]
		// Markup around a link does not leak into it.
		[InlineData("<b><link=\"ALGAE\">Algae</link></b>", "ALGAE=Algae")]
		public void MarkupInsideALinkIsRemovedFromItsText(string richText, string expected) {
			Assert.Equal(expected, Flat(richText));
		}

		[Theory]
		[InlineData("<link='SAND'>Sand</link>", "SAND=Sand")]
		[InlineData("<link=SAND>Sand</link>", "SAND=Sand")]
		[InlineData("<link= \"SAND\" >Sand</link>", "SAND=Sand")]
		[InlineData("<LINK=\"SAND\">Sand</LINK>", "SAND=Sand")]
		public void TheIdIsReadWithAnyQuotesOrNone(string richText, string expected) {
			Assert.Equal(expected, Flat(richText));
		}

		[Fact]
		public void AnUnclosedLinkIsNotALink() {
			Assert.Equal(0, TextLinks.In("See <link=\"DIRT\">Dirt for more.").Count);
		}

		[Fact]
		public void LinksBeforeAnUnclosedOneAreKept() {
			Assert.Equal("A=one", Flat("<link=\"A\">one</link> then <link=\"B\">two"));
		}

		[Fact]
		public void AnOpeningTagWithNoEndIsNotALink() {
			Assert.Equal(0, TextLinks.In("broken <link=\"A").Count);
		}

		[Fact]
		public void ALinkOpenedInsideAnotherBelongsToTheOuterOne() {
			// TextMeshPro does not nest links: the first closing tag ends the outer link.
			Assert.Equal("A=foo bar", Flat("<link=\"A\">foo <link=\"B\">bar</link> rest"));
		}

		[Fact]
		public void ARepeatedIdIsReturnedEachTime() {
			Assert.Equal("WATER=Water | WATER=water",
				Flat("<link=\"WATER\">Water</link> is <link=\"WATER\">water</link>."));
		}

		[Fact]
		public void ALinkThatShowsOnlyAPictureHasEmptyText() {
			var links = TextLinks.In("<link=\"GERMS\"><sprite name=\"germs\"></link>");
			Assert.Equal(1, links.Count);
			Assert.Equal("GERMS", links[0].Id);
			Assert.Equal("", links[0].Text);
		}

		[Fact]
		public void ABracketThatIsNotATagStaysInTheText() {
			Assert.Equal("TEMP=Below <0 degrees", Flat("<link=\"TEMP\">Below <0 degrees</link>"));
		}

		[Fact]
		public void TextAroundTheLinksIsNotPartOfThem() {
			// A status line with a germ count, as the old mod's tests had it.
			Assert.Equal("FP=Food Poisoning",
				Flat("Nutrient Bar. <sprite=\"oni_sprite_assets\" name=\"germs\"> 2,125 germs [<link=\"FP\">Food Poisoning</link>]."));
		}
	}
}
