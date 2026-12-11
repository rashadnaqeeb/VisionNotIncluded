using System.Linq;
using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>Indented lines of a details panel are spoken with the line before them.</summary>
	public class IndentFoldTests {
		private static string[] Fold(params string[] lines) =>
			IndentFold.Runs(lines).Select(run => IndentFold.Join(lines.Skip(run.start).Take(run.end - run.start).ToArray())).ToArray();

		[Fact]
		public void IndentedLinesJoinTheLineBeforeThem() {
			Assert.Equal<System.Collections.Generic.IEnumerable<string>>(
				new[] { "Requires power, 120 W", "Stores water, 20 kg, 5 kg/s", "Decor" },
				Fold("Requires power", "    120 W", "Stores water", "  20 kg", "  5 kg/s", "Decor"));
		}

		[Fact]
		public void ALineEndingInAColonLeadsIntoTheNext() {
			Assert.Equal<System.Collections.Generic.IEnumerable<string>>(
				new[] { "Inputs: Water: 1000 g/s, Dirt: 10 g/s" }, Fold("Inputs:", "    Water: 1000 g/s", "    Dirt: 10 g/s"));
		}

		[Fact]
		public void AnIndentedFirstLineStandsAlone() {
			Assert.Equal<System.Collections.Generic.IEnumerable<string>>(new[] { " orphan", "next" }, Fold(" orphan", "next"));
		}

		[Fact]
		public void BlankIndentedLinesAddNothing() {
			Assert.Equal<System.Collections.Generic.IEnumerable<string>>(new[] { "Head, tail" }, Fold("Head", "   ", " tail"));
		}

		[Fact]
		public void AnEmptyLineIsNotIndented() {
			Assert.Equal(3, IndentFold.Runs(new[] { "a", "", "b" }).Count);
			Assert.Equal(0, IndentFold.Runs(new string[0]).Count);
		}
	}
}
