using OniAccess.Map.Extras.AreaScan;
using Xunit;

namespace OniAccess.Tests.Map.Extras {
	/// <summary>The germ area scan averages over germ sources, as 1.8.2 did:
	/// a cell's water and the pipe over it are two sources, not one cell.</summary>
	public class GermAverageTests {
		[Fact]
		public void EachSourceCountsOnce() {
			var totals = new GermAverage();
			totals.Add(2, 1000); // the cell's surface
			totals.Add(2, 1000); // the pipe on the same cell
			Assert.Equal(1000, totals.Average(0));
		}

		[Fact]
		public void NoGermsIsNotASource() {
			var totals = new GermAverage();
			totals.Add(byte.MaxValue, 500);
			totals.Add(3, 0);
			totals.Add(3, 600);
			Assert.Single(totals.Types);
			Assert.Equal(600, totals.Average(0));
		}

		[Fact]
		public void TypesKeepTheOrderTheyWereMet() {
			var totals = new GermAverage();
			totals.Add(4, 10);
			totals.Add(1, 20);
			totals.Add(4, 30);
			Assert.Equal(new byte[] { 4, 1 }, totals.Types.ToArray());
			Assert.Equal(20, totals.Average(0));
		}
	}
}
