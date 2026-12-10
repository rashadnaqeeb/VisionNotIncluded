using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The counts S3's side screens speak, singular at one.</summary>
	public class SideScreensThreeCountTests {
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
