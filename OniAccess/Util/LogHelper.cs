using System;
using System.Collections.Generic;

namespace OniAccess.Util {
	/// <summary>
	/// Logging with swappable backend. Defaults to Console so tests can run
	/// without Unity. Mod.OnLoad() installs the Unity backend for in-game use.
	/// </summary>
	public static class Log {
		private const string Prefix = "[OniAccess]";

		internal static Action<string> LogFn = msg => Console.WriteLine(msg);
		internal static Action<string> WarnFn = msg => Console.WriteLine(msg);
		internal static Action<string> ErrorFn = msg => Console.Error.WriteLine(msg);

		public static void Debug(string msg) => LogFn($"{Prefix} [DEBUG] {msg}");
		public static void Info(string msg) => LogFn($"{Prefix} {msg}");
		public static void Warn(string msg) => WarnFn($"{Prefix} {msg}");
		public static void Error(string msg) => ErrorFn($"{Prefix} {msg}");
	}

	/// <summary>
	/// Which failures of the per-frame steps are news: a step that throws the
	/// same thing every frame is logged once, not sixty times a second.
	/// </summary>
	public sealed class FailureLog {
		private readonly Dictionary<string, string> _last = new Dictionary<string, string>();

		/// <summary>Whether this failure of the step differs from its last one.</summary>
		public bool IsNew(string step, Exception e) {
			string message = e.GetType().Name + ": " + e.Message;
			if (_last.TryGetValue(step, out string last) && last == message) return false;
			_last[step] = message;
			return true;
		}

		public void Clear() => _last.Clear();
	}
}
