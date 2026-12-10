using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>A Status tab row's texts joined into one line.</summary>
	public class StatusPanelRowsTests {
		[Fact]
		public void TheSpaceTheGameLeavesBeforeAnIconIsNotHeardBeforeTheComma() {
			Assert.Equal("• Nutrient Bar, 19.9 °C, 1000 g", StatusPanelRows.Join("• Nutrient Bar ", "19.9 °C", "1000 g"));
		}

		[Fact]
		public void BlankAndMissingPartsAreSkipped() {
			Assert.Equal("Sandstone, 50 kg", StatusPanelRows.Join("Sandstone", null, "  ", "50 kg"));
			Assert.Equal("", StatusPanelRows.Join(null, ""));
		}
	}
}
