using System;
using OniAccess.Screens.SpaceCosmetics;
using Xunit;

namespace OniAccess.Tests.SpaceCosmetics {
	public class ClosetTests {
		[Fact]
		public void PairingKeepsTheGamesOrder() {
			var pairs = ClosetControls.Pair(new[] { "none", "Basic", "Fancy" }, new[] { 10, 11, 12 });
			Assert.Equal("none", pairs[0].Key);
			Assert.Equal(10, pairs[0].Value);
			Assert.Equal("Fancy", pairs[2].Key);
			Assert.Equal(12, pairs[2].Value);
		}

		[Fact]
		public void AGridThatDoesNotMatchItsListIsRefused() {
			Assert.Throws<InvalidOperationException>(() => ClosetControls.Pair(new[] { "a", "b" }, new[] { 1, 2, 3 }));
		}

		[Fact]
		public void DlcFilterButtonsAreAllThenTheActiveDlcsLastFirst() {
			var order = InventoryHelper.DlcFilterOrder(new[] { "EXPANSION1_ID", "DLC2_ID", "DLC3_ID" });
			Assert.Equal(new string[] { null, "DLC3_ID", "DLC2_ID", "EXPANSION1_ID" }, order.ToArray());
		}

		[Theory]
		[InlineData(1, 3, 1)]
		[InlineData(-1, 3, 2)]
		[InlineData(-1, 2, 1)]
		public void AForwardOnlyControlGoesBackByComingRound(int sign, int states, int clicks) {
			Assert.Equal(clicks, InventoryHelper.ClicksFor(sign, states));
		}

		[Theory]
		[InlineData(null, true)]
		[InlineData("", true)]
		[InlineData("n/a", true)]
		[InlineData(" N/A ", true)]
		[InlineData("A sturdy pair of boots.", false)]
		[InlineData("n/a, see below", false)]
		public void ThePlaceholderDescriptionIsLeftOut(string description, bool placeholder) {
			Assert.Equal(placeholder, InventoryHelper.IsPlaceholder(description));
		}

		[Theory]
		[InlineData(0, "Ownership: all")]
		[InlineData(1, "Ownership: owned only")]
		[InlineData(2, "Ownership: doubles only")]
		public void TheOwnershipFilterIsNamedByTheGamesState(int state, string spoken) {
			Assert.Equal(spoken, InventoryHelper.OwnershipFilterLabel(state));
		}
	}
}
