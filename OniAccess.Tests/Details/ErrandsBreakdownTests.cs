using OniAccess.Handlers.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The priority breakdown at the end of a duplicant errand's tooltip
	/// is found by the shape of the game's format, in any language.</summary>
	public class ErrandsBreakdownTests {
		[Fact]
		public void TheBreakdownIsTheTotalLineAndTheLinesAfterIt() {
			string format = "{Description}\n\n{Errand}: {Groups}\n\nTotal: {TotalPriority}\n    Class: {ClassPriority}\n    Job: {TypePriority}";
			string tooltip = "Dig the tile\n\nDigging: Dig\n\nTotal: 5012\n    Class: 5000\n    Job: 12";
			Assert.Equal("Total: 5012\n    Class: 5000\n    Job: 12", ErrandsBreakdown.From(tooltip, format));
		}

		[Fact]
		public void ADescriptionWithLineBreaksDoesNotMoveTheStart() {
			string format = "{Description}\n{TotalPriority} gesamt\n{ClassPriority}";
			string tooltip = "Erste Zeile\nZweite Zeile\nDritte Zeile\n77 gesamt\n70";
			Assert.Equal("77 gesamt\n70", ErrandsBreakdown.From(tooltip, format));
		}

		[Fact]
		public void AFormatThatIsOnlyTheTotalLineGivesTheLastLine() {
			Assert.Equal("9", ErrandsBreakdown.From("x\n9", "{Description}\n{TotalPriority}"));
			Assert.Equal("9", ErrandsBreakdown.From("9", "{TotalPriority}"));
		}

		[Fact]
		public void AFormatWithNoTotalGivesNothing() {
			Assert.Null(ErrandsBreakdown.From("anything", "{Description}"));
		}
	}
}
