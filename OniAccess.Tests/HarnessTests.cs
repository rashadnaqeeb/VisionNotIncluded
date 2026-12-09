using Xunit;

namespace OniAccess.Tests {
	public class HarnessTests {
		[Theory]
		[InlineData(2, 3, 5)]
		[InlineData(-1, 1, 0)]
		public void TheoryRowsReachTheMethod(int a, int b, int sum) {
			Assert.Equal(sum, a + b);
		}
	}
}
