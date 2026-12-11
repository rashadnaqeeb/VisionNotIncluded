using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	public class CountedTests {
		[Theory]
		[InlineData(1, "1 item")]
		[InlineData(0, "0 items")]
		[InlineData(2, "2 items")]
		[InlineData(11, "11 items")]
		public void ACountOfOneTakesTheSingularString(int count, string spoken) {
			Assert.Equal(spoken, Counted.Of(count, STRINGS.ONIACCESS.RECEPTACLE.ITEM_COUNT_ONE, STRINGS.ONIACCESS.RECEPTACLE.ITEM_COUNT));
		}

		[Theory]
		[InlineData(1, "1 tuner")]
		[InlineData(2, "2 tuners")]
		[InlineData(5, "5 tuners")]
		public void AGeyserTargetedByOneGeotunerSaysTuner(int count, string spoken) {
			Assert.Equal(spoken, Counted.Of(count, STRINGS.ONIACCESS.GEOTUNER.TUNER_COUNT_ONE, STRINGS.ONIACCESS.GEOTUNER.TUNER_COUNT));
		}

		[Theory]
		[InlineData(1, "1 color")]
		[InlineData(56, "56 colors")]
		public void APaletteOfOneColorSaysColor(int count, string spoken) {
			Assert.Equal(spoken, Counted.Of(count, STRINGS.ONIACCESS.PIXEL_PACK.PALETTE_COUNT_ONE, STRINGS.ONIACCESS.PIXEL_PACK.PALETTE_COUNT));
		}
	}
}
