using OniAccess.Map.Extras;
using Xunit;

namespace OniAccess.Tests.Map.Extras {
	/// <summary>The path check's nearest reachable cell is said horizontal
	/// first, unlike the vertical-first distances elsewhere.</summary>
	public class PathCheckTests {
		[Fact]
		public void TheOffsetIsHorizontalFirst() {
			Assert.Equal("3 right 1 up", PathCheck.FormatOffset(3, 1));
			Assert.Equal("2 left 4 down", PathCheck.FormatOffset(-2, -4));
			Assert.Equal("5 up", PathCheck.FormatOffset(0, 5));
		}
	}
}
