using OniAccess.Screens.Details;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>The moment a screen the game shows over the map has opened and closed again.</summary>
	public class OpenThenClosedTests {
		[Fact]
		public void ClosedCountsOnlyAfterItWasOpen() {
			bool open = false;
			var gate = new OpenThenClosed(() => open);
			Assert.False(gate.JustClosed()); // the map is a frame in coming
			open = true;
			Assert.False(gate.JustClosed());
			open = false;
			Assert.True(gate.JustClosed());
		}

		[Fact]
		public void NeverOpenedIsNeverClosed() {
			var gate = new OpenThenClosed(() => false);
			for (int i = 0; i < 5; i++) Assert.False(gate.JustClosed());
		}
	}
}
