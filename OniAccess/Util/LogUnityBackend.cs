namespace OniAccess.Util {
	/// <summary>
	/// Installs Unity's Debug.Log as the logging backend.
	/// Separated from Log so that UnityEngine types are never resolved
	/// unless this class is actually used (enables standalone test runs).
	/// </summary>
	internal static class LogUnityBackend {
		public static void Install() => Install(UnityEngine.Debug.Log, UnityEngine.Debug.LogWarning, UnityEngine.Debug.LogError);

		// The sinks by level. An error must reach Unity's error sink: the game's
		// crash reporter acts on it, and that is how a lost feature is found.
		internal static void Install(System.Action<object> log, System.Action<object> warning, System.Action<object> error) {
			Log.LogFn = msg => log(msg);
			Log.WarnFn = msg => warning(msg);
			Log.ErrorFn = msg => error(msg);
		}
	}
}
