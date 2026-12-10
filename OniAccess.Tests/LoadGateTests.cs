using OniAccess.Util;
using Xunit;

namespace OniAccess.Tests {
	public class LoadGateTests {
		private static (string, bool, string) Assert(string name, bool ok, string detail = "") => (name, ok, ok ? "OK" : detail);

		// The gate asks for the loaded game; none here.
		static LoadGateTests() {
			LoadGate.CurrentGame = () => null;
		}

		private static void SetupLoadGate(float time, bool paused) {
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
		}

		private static void CleanupLoadGate() {
			LoadGate.Reset();
			LoadGate.TimeSource = () => 0f;
			LoadGate.IsPaused = () => false;
		}

		[Fact]
		public static (string, bool, string) LoadGateStartsNotReady() {
			SetupLoadGate(0f, true);
			bool ok = !LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateStartsNotReady", ok, $"IsReady={LoadGate.IsReady}");
		}

		[Fact]
		public static (string, bool, string) LoadGateStaysGatedWhilePaused() {
			float time = 0f;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => true;
			time = 100f;
			LoadGate.Tick();
			LoadGate.Tick();
			bool ok = !LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateStaysGatedWhilePaused", ok, $"IsReady after paused ticks");
		}

		[Fact]
		public static (string, bool, string) LoadGateNotReadyAtPointNineSeconds() {
			float time = 0f;
			bool paused = true;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
			// Unpause at time 10
			paused = false;
			time = 10f;
			LoadGate.Tick();
			// Advance to 10.9s (0.9s after unpause)
			time = 10.9f;
			LoadGate.Tick();
			bool ok = !LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateNotReadyAtPointNineSeconds", ok, $"IsReady={LoadGate.IsReady}");
		}

		[Fact]
		public static (string, bool, string) LoadGateReadyAt1Second() {
			float time = 0f;
			bool paused = true;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
			// Unpause at time 10
			paused = false;
			time = 10f;
			LoadGate.Tick();
			// Advance to 11s (1s after unpause)
			time = 11f;
			LoadGate.Tick();
			bool ok = LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateReadyAt1Second", ok, $"IsReady={LoadGate.IsReady}");
		}

		[Fact]
		public static (string, bool, string) LoadGateResetRequiresFullCycle() {
			float time = 0f;
			bool paused = false;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
			// Open the gate: first tick records unpause, second tick after 1s opens
			LoadGate.Tick();
			time = 1f;
			LoadGate.Tick();
			bool openedFirst = LoadGate.IsReady;
			// Reset and verify gated again
			LoadGate.Reset();
			bool gatedAfterReset = !LoadGate.IsReady;
			// Tick while paused -- should stay gated
			paused = true;
			LoadGate.Tick();
			bool stillGated = !LoadGate.IsReady;
			// Unpause and wait full 1s
			paused = false;
			time = 10f;
			LoadGate.Tick();
			time = 11f;
			LoadGate.Tick();
			bool reopened = LoadGate.IsReady;
			bool ok = openedFirst && gatedAfterReset && stillGated && reopened;
			CleanupLoadGate();
			return Assert("LoadGateResetRequiresFullCycle", ok,
				$"opened={openedFirst}, gated={gatedAfterReset}, still={stillGated}, reopened={reopened}");
		}

		[Fact]
		public static (string, bool, string) LoadGateStartingUnpausedStillWaits() {
			float time = 0f;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => false;
			// First tick at time 0 records unpause
			LoadGate.Tick();
			bool notYet = !LoadGate.IsReady;
			// 0.9s later -- not ready
			time = 0.9f;
			LoadGate.Tick();
			bool still = !LoadGate.IsReady;
			// 1s -- ready
			time = 1f;
			LoadGate.Tick();
			bool ready = LoadGate.IsReady;
			bool ok = notYet && still && ready;
			CleanupLoadGate();
			return Assert("LoadGateStartingUnpausedStillWaits", ok,
				$"notYet={notYet}, still={still}, ready={ready}");
		}

		[Fact]
		public static (string, bool, string) LoadGateClosesForAnotherGame() {
			float time = 0f;
			object game = "first";
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => false;
			LoadGate.CurrentGame = () => game;
			LoadGate.Tick();
			time = 5f;
			LoadGate.Tick();
			bool openFirst = LoadGate.IsReady;
			// A save loaded with no tick seeing the load: the next game is new.
			game = "second";
			LoadGate.IsPaused = () => true;
			time = 10f;
			LoadGate.Tick();
			bool closedSecond = !LoadGate.IsReady;
			LoadGate.CurrentGame = () => null;
			CleanupLoadGate();
			return Assert("LoadGateClosesForAnotherGame", openFirst && closedSecond, $"open first={openFirst}, closed second={closedSecond}");
		}

		[Fact]
		public static (string, bool, string) LoadGateNeedsASecondRunningWithoutAPause() {
			float time = 0f;
			bool paused = false;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
			// Running for a moment as the game comes up, then paused.
			LoadGate.Tick();
			time = 0.5f;
			paused = true;
			LoadGate.Tick();
			time = 5f;
			LoadGate.Tick();
			bool closedWhilePaused = !LoadGate.IsReady;
			paused = false;
			LoadGate.Tick();
			time = 5.9f;
			LoadGate.Tick();
			bool closedBeforeSecond = !LoadGate.IsReady;
			time = 6f;
			LoadGate.Tick();
			bool open = LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateNeedsASecondRunningWithoutAPause", closedWhilePaused && closedBeforeSecond && open,
				$"{closedWhilePaused} {closedBeforeSecond} {open}");
		}

		[Fact]
		public static (string, bool, string) LoadGateIsClosedForAGameNoTickHasSeen() {
			float time = 0f;
			object game = null;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => false;
			LoadGate.CurrentGame = () => game;
			LoadGate.Tick();
			time = 5f;
			LoadGate.Tick();
			bool openInMenu = LoadGate.IsReady;
			// The save's objects spawn and restore their state before the next tick.
			game = "loaded";
			bool closedAtOnce = !LoadGate.IsReady;
			LoadGate.CurrentGame = () => null;
			CleanupLoadGate();
			return Assert("LoadGateIsClosedForAGameNoTickHasSeen", openInMenu && closedAtOnce, $"{openInMenu} {closedAtOnce}");
		}

		// The game's loading flag is up for part of one frame, after the module's
		// tick: no tick sees it. The swap itself must close the gate and tell
		// the listeners, with the same game (none, in the front end) before and after.
		[Fact]
		public static (string, bool, string) LoadGateClosesAtASceneSwapNoTickSawLoading() {
			float time = 0f;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => false;
			LoadGate.Tick();
			time = 5f;
			LoadGate.Tick();
			bool open = LoadGate.IsReady;
			int told = 0;
			System.Action listener = () => told++;
			LoadGate.BeforeSceneLoad += listener;
			LoadGate.SceneLoading();
			LoadGate.BeforeSceneLoad -= listener;
			bool closed = !LoadGate.IsReady;
			time = 5.5f;
			LoadGate.Tick();
			bool stillClosed = !LoadGate.IsReady;
			time = 6.5f;
			LoadGate.Tick();
			bool reopened = LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateClosesAtASceneSwapNoTickSawLoading", open && closed && told == 1 && stillClosed && reopened,
				$"open={open} closed={closed} told={told} stillClosed={stillClosed} reopened={reopened}");
		}

		[Fact]
		public static (string, bool, string) LoadGateOpensASecondAfterTheFirstUnpauseEvenIfPausedAgain() {
			float time = 0f;
			bool paused = true;
			LoadGate.Reset();
			LoadGate.TimeSource = () => time;
			LoadGate.IsPaused = () => paused;
			LoadGate.Tick();
			time = 10f;
			paused = false;
			LoadGate.Tick();
			time = 10.5f;
			paused = true;
			LoadGate.Tick();
			time = 10.9f;
			LoadGate.Tick();
			bool closed = !LoadGate.IsReady;
			time = 11f;
			LoadGate.Tick();
			bool open = LoadGate.IsReady;
			CleanupLoadGate();
			return Assert("LoadGateOpensASecondAfterTheFirstUnpauseEvenIfPausedAgain", closed && open, $"{closed} {open}");
		}
	}
}
