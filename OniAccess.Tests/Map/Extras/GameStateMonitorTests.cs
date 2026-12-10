using OniAccess.Map.Extras;
using Xunit;

namespace OniAccess.Tests.Map.Extras {
	/// <summary>What arriving on another world says of the alerts.</summary>
	public class GameStateMonitorTests {
		private static string Red => STRINGS.MISC.NOTIFICATIONS.REDALERT.NAME;
		private static string Yellow => STRINGS.MISC.NOTIFICATIONS.YELLOWALERT.NAME;
		private static string RedOff => STRINGS.ONIACCESS.GAME_STATE.RED_ALERT_OFF;
		private static string YellowOff => STRINGS.ONIACCESS.GAME_STATE.YELLOW_ALERT_OFF;

		[Fact]
		public void TheNewWorldsAlertIsSaidRedOverYellow() {
			Assert.Equal(new[] { Red }, GameStateMonitor.ArrivalAlerts(false, false, true, true).ToArray());
			Assert.Equal(new[] { Yellow }, GameStateMonitor.ArrivalAlerts(false, false, false, true).ToArray());
			Assert.Equal(new[] { Red }, GameStateMonitor.ArrivalAlerts(true, false, true, false).ToArray());
		}

		[Fact]
		public void TheOldWorldsAlertIsSaidOffFirst() {
			Assert.Equal(new[] { RedOff }, GameStateMonitor.ArrivalAlerts(true, false, false, false).ToArray());
			Assert.Equal(new[] { RedOff, Yellow }, GameStateMonitor.ArrivalAlerts(true, false, false, true).ToArray());
			Assert.Equal(new[] { YellowOff }, GameStateMonitor.ArrivalAlerts(false, true, false, false).ToArray());
		}

		[Fact]
		public void CalmToCalmSaysNothing() {
			Assert.Empty(GameStateMonitor.ArrivalAlerts(false, false, false, false));
		}
	}
}
