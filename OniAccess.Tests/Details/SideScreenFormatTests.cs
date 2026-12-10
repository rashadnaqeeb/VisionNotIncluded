using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The values the side screen sections write themselves.</summary>
	public class SideScreenFormatTests {
		[Theory]
		// The units suffix carries its own space where the game wants one.
		[InlineData(5f, 1, " s", "5.0 s")]
		[InlineData(50f, 0, "%", "50%")]
		[InlineData(12.34f, 0, " W", "12 W")]
		// No decimal places asked for is a whole number, not a format error.
		[InlineData(3f, -1, "", "3")]
		public void ASliderSettingIsWrittenAsTheGameWritesItsLimits(float value, int decimals, string units, string spoken) {
			Assert.Equal(spoken, SliderLines.Format(value, decimals, units));
		}
	}
}
