using OniAccess.Handlers.Screens;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>The save screen's time and date, which the game writes with
	/// nothing between them, said as two parts; any other text as it is.</summary>
	public class SaveDatesTests {
		[Theory]
		[InlineData("1:17:5810 / Dec / 2026", "1:17:58, 10 / Dec / 2026")]
		[InlineData("23:05:0101 / Jan / 2027", "23:05:01, 01 / Jan / 2027")]
		[InlineData("23.05.0101 / Jan / 2027", "23.05.01, 01 / Jan / 2027")] // a culture whose time separator is a dot
		public void TheTimeAndTheDateAreTwoParts(string text, string expected) {
			Assert.Equal(expected, SaveDates.Split(text));
		}

		[Theory]
		[InlineData("8:07:29 - 10 / Dec / 2026")] // the load screen's form, already apart
		[InlineData("10 / Dec / 2026")]
		public void OtherTextIsKept(string text) {
			Assert.Equal(text, SaveDates.Split(text));
		}
	}
}
