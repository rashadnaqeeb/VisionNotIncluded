using OniAccess.GameHelpers;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>How a priority is spoken, and which priority a digit key sets.</summary>
	public class PriorityFormatTests {
		[Fact]
		public void ZeroIsTheEmergencyPriorityAndOtherDigitsTheirNumber() {
			var zero = PriorityFormat.ForDigit(0);
			Assert.Equal(PriorityScreen.PriorityClass.topPriority, zero.priority_class);
			Assert.Equal(1, zero.priority_value);
			for (int d = 1; d <= 9; d++) {
				var p = PriorityFormat.ForDigit(d);
				Assert.Equal(PriorityScreen.PriorityClass.basic, p.priority_class);
				Assert.Equal(d, p.priority_value);
			}
		}

		[Fact]
		public void TheLevelAloneIsTheNumberOrTheEmergencyWords() {
			Assert.Equal("7", PriorityFormat.FormatLevel(PriorityFormat.ForDigit(7)));
			Assert.Equal((string)STRINGS.ONIACCESS.TOOLS.PRIORITY_EMERGENCY, PriorityFormat.FormatLevel(PriorityFormat.ForDigit(0)));
		}

		[Fact]
		public void TheFullPriorityNamesTheWordPriority() {
			Assert.Equal(string.Format(STRINGS.ONIACCESS.TOOLS.PRIORITY_BASIC, 3), PriorityFormat.FormatPriority(PriorityFormat.ForDigit(3)));
			Assert.Equal((string)STRINGS.ONIACCESS.TOOLS.PRIORITY_EMERGENCY, PriorityFormat.FormatPriority(PriorityFormat.ForDigit(0)));
		}
	}
}
