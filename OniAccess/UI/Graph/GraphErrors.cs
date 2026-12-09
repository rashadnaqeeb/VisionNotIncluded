using System;
using System.Collections.Generic;

namespace OniAccess.UI.Graph {
	/// <summary>
	/// The graph core's error channel. The core uses only the base class library, so it cannot log:
	/// it reports a failure it contained (a throwing announcement part, a duplicate control id) here,
	/// and the module decides what to do with it. Containing the failure keeps the rest of the frame
	/// coherent: one broken label does not abort the build of every other screen on the stack.
	///
	/// Every report is a fault that costs the player speech or a stable focus, so the module maps
	/// <see cref="OnError"/> to <c>Log.Error</c>. With no hook installed nothing is contained: the
	/// report throws, so a fault can never pass unseen.
	/// </summary>
	public static class GraphErrors {
		/// <summary>Receives each contained failure as one line.</summary>
		public static Action<string> OnError;

		private static readonly HashSet<string> _seen = new HashSet<string>();

		// The most distinct faults remembered. Past it the memory starts over, so a fault is passed
		// on again rather than dropped.
		private const int MaxSeen = 256;

		/// <summary>A failure with its exception. The same fault in the same place is passed on once:
		/// its full text, with the stack, is only written then, not every time it throws (a part that
		/// throws throws on every frame it is read).</summary>
		public static void Report(string what, Exception e) {
			if (OnError == null) throw new InvalidOperationException(what + " (GraphErrors.OnError is not set)", e);
			if (FirstTime(what + "|" + Brief(e))) OnError(what + ": " + e);
		}

		/// <summary>A failure with no exception behind it. The same message is passed on once (a
		/// screen with a duplicate id declares it again on every render).</summary>
		public static void Report(string message) {
			if (OnError == null) throw new InvalidOperationException(message + " (GraphErrors.OnError is not set)");
			if (FirstTime(message)) OnError(message);
		}

		private static bool FirstTime(string key) {
			lock (_seen) {
				if (_seen.Count >= MaxSeen) _seen.Clear();
				return _seen.Add(key);
			}
		}

		/// <summary>An exception told apart without formatting its stack: its type, message and
		/// the method that threw.</summary>
		public static string Brief(Exception e) {
			if (e == null) return "";
			string site = e.TargetSite?.Name;
			return e.GetType().Name + ": " + e.Message + (site != null ? " in " + site : "");
		}

		/// <summary>Forget which faults were already passed on, so each is passed on again.</summary>
		public static void Reset() {
			lock (_seen) _seen.Clear();
		}
	}
}
