#if DEBUG
using HarmonyLib;
using OniAccess.Util;

namespace OniAccess.Dev {
	/// <summary>
	/// Keeps the tester's game alive through errors. For a player, an error or an
	/// exception in the log opens the game's crash dialog and ends the session,
	/// and the mod relies on that: <c>Log.Error</c> is how a lost feature is made
	/// visible. A tester would need a restart and a save load for every module
	/// bug, so while the dev server is enabled the crash reporter's log handler
	/// is switched off. The errors still reach the log and are read with
	/// GET /log?level=error; /health counts them.
	///
	/// Installed only by the dev server, which exists only in Debug builds and
	/// starts only with its marker file or environment variable.
	/// </summary>
	internal static class CrashGuard {
		public static bool Installed { get; private set; }

		public static void Install(Harmony harmony) {
			// The host is compiled against the unpublicized game assembly, so the
			// private handler is found by name; a rename is reported here at once.
			var target = AccessTools.Method(typeof(KCrashReporter), "HandleLog");
			if (target == null) {
				Log.Warn("Dev server: KCrashReporter.HandleLog not found; errors will end the session as they do for players");
				return;
			}
			harmony.Patch(target, prefix: new HarmonyMethod(typeof(CrashGuard), nameof(SkipCrashDialog)));
			Installed = true;
			Log.Info("Dev server: crash guard on, errors are logged and do not end the session");
		}

		private static bool SkipCrashDialog() => false;
	}
}
#endif
