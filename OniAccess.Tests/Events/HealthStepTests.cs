using OniAccess.Events.Story;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>Demolior's health line: one line per 10 percent band entered, going down.</summary>
	public class HealthStepTests {
		[Theory]
		[InlineData(100, 95, 90)]
		[InlineData(95, 91, -1)]
		[InlineData(95, 89, 80)]
		[InlineData(100, 50, 50)]
		[InlineData(15, 0, -1)]
		[InlineData(50, 60, -1)]
		[InlineData(1000, 999, 90)]
		public void SaysTheBandEntered(int before, int after, int expected) {
			Assert.Equal(expected, HealthStep.Crossed(before, after, before > 100 ? 1000 : 100));
		}
	}
}
