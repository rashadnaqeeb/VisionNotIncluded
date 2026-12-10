using OniAccess.Map.Extras;
using Xunit;

namespace OniAccess.Tests.Map.Extras {
	/// <summary>The path check's nearest reachable cell is said horizontal
	/// first, unlike the vertical-first distances elsewhere.</summary>
	public class PathCheckTests {
		[Fact]
		public void TheOffsetIsHorizontalFirst() {
			Assert.Equal("1 up 3 right", PathCheck.FormatOffset(3, 1));
			Assert.Equal("4 down 2 left", PathCheck.FormatOffset(-2, -4));
			Assert.Equal("5 up", PathCheck.FormatOffset(0, 5));
		}
	}
}
