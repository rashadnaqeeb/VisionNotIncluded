using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The rules the receptacle and planter sections apply themselves.</summary>
	public class ReceptacleSectionTests {
		// Mealwood's preview: two cells, the plot's cell out and the one above.
		private static readonly CellOffset[] TwoTall = { new CellOffset(0, 0), new CellOffset(0, 1) };
		// A wide plant: three across, two tall.
		private static readonly CellOffset[] Wide = {
			new CellOffset(-1, 0), new CellOffset(0, 0), new CellOffset(1, 0),
			new CellOffset(-1, 1), new CellOffset(0, 1), new CellOffset(1, 1),
		};
		// Lopsided: one cell out to the left, two to the right.
		private static readonly CellOffset[] Lopsided = {
			new CellOffset(-1, 0), new CellOffset(0, 0), new CellOffset(2, 0),
		};

		[Fact]
		public void APlantGrowsOneCellMoreThanItsPreviewStandsAboveThePlot() {
			Assert.Equal("2 up", PlanterSection.ExtentWords(TwoTall, ceiling: false));
		}

		[Fact]
		public void AWidePlantSaysItsSidesAfterItsHeight() {
			Assert.Equal("2 up, 1 left, 1 right", PlanterSection.ExtentWords(Wide, ceiling: false));
		}

		[Fact]
		public void ACeilingPlotTurnsThePlantOver() {
			Assert.Equal("1 up, 1 left, 2 right", PlanterSection.ExtentWords(Lopsided, ceiling: false));
			Assert.Equal("1 down, 2 left, 1 right", PlanterSection.ExtentWords(Lopsided, ceiling: true));
		}

		[Fact]
		public void APlantOfOneCellHasNoExtent() {
			Assert.Null(PlanterSection.ExtentWords(new[] { new CellOffset(0, 0) }, ceiling: false));
		}

		[Theory]
		// The receptacle's own tooltip: name, then the description.
		[InlineData("Pedestal Item\n\nA fine thing.", "A fine thing.")]
		// The planter's: name, description, then the seeds available.
		[InlineData("Mealwood\n\nGrows in the dark.\n\n<b>3</b> seeds available", "Grows in the dark.")]
		[InlineData("Only a name", null)]
		public void AnEntrysDescriptionIsTheTooltipsSecondParagraph(string tooltip, string description) {
			Assert.Equal(description, ReceptacleLines.TooltipDescription(tooltip));
		}
	}
}
