using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The rules the rocket module, launch and crew sections apply
	/// themselves.</summary>
	public class RocketSectionTests {
		[Fact]
		public void EachWaitingRowFindsTheRocketOfItsName() {
			Assert.Equal(new[] { 1, 0 }, RocketSections.MatchByName(new[] { "Beta", "Alpha" }, new[] { "Alpha", "Beta" }));
		}

		[Fact]
		public void TwoRocketsOfOneNameGoToTheirRowsInOrder() {
			Assert.Equal(new[] { 0, 2 }, RocketSections.MatchByName(new[] { "Rocket", "Rocket" }, new[] { "Rocket", "Other", "Rocket" }));
		}

		[Fact]
		public void ARowWhoseRocketHasGoneStandsForNoRocket() {
			// The second row of a name the game no longer lists twice.
			Assert.Equal(new[] { 0, -1, -1 }, RocketSections.MatchByName(new[] { "Rocket", "Rocket", "Gone" }, new[] { "Rocket" }));
		}
	}
}
