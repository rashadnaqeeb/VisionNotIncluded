using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>Rows that show only a name, matched to the things of that name.</summary>
	public class NamedRowsTests {
		[Fact]
		public void EachWaitingRowFindsTheRocketOfItsName() {
			Assert.Equal(new[] { 1, 0 }, NamedRows.Match(new[] { "Beta", "Alpha" }, new[] { "Alpha", "Beta" }));
		}

		[Fact]
		public void TwoRocketsOfOneNameGoToTheirRowsInOrder() {
			Assert.Equal(new[] { 0, 2 }, NamedRows.Match(new[] { "Rocket", "Rocket" }, new[] { "Rocket", "Other", "Rocket" }));
		}

		[Fact]
		public void ARowWhoseRocketHasGoneStandsForNoRocket() {
			// Two rows of the name, one rocket left with it.
			Assert.Equal(new[] { 0, -1, -1 }, NamedRows.Match(new[] { "Rocket", "Rocket", "Gone" }, new[] { "Rocket" }));
		}
	}
}
