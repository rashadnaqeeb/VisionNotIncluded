using OniAccess.Map.Extras;
using Xunit;

namespace OniAccess.Tests.Map.Extras {
	/// <summary>What arriving on a world says of its alert.</summary>
	public class GameStateMonitorTests {
		[Fact]
		public void RedAlertIsSaidOverYellowAndACalmWorldSaysNothing() {
			Assert.Equal((string)STRINGS.MISC.NOTIFICATIONS.REDALERT.NAME, GameStateMonitor.ArrivalAlert(true, true));
			Assert.Equal((string)STRINGS.MISC.NOTIFICATIONS.YELLOWALERT.NAME, GameStateMonitor.ArrivalAlert(false, true));
			Assert.Null(GameStateMonitor.ArrivalAlert(false, false));
		}
	}
}
