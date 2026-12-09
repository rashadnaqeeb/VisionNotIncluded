#if DEBUG
using System.Reflection;
using OniAccess.Screens;
using OniAccess.Speech;

namespace OniAccess.Dev {
	/// <summary>
	/// A small public surface for evaluated code. An eval runs in its own dynamic
	/// assembly, compiled against the game's real assemblies, so it sees only
	/// public members of the game and of the mod; this gives it the module
	/// assembly to reflect into and a few probes.
	/// </summary>
	public static class DevApi {
		/// <summary>The current module assembly, for reflection into internals.</summary>
		public static Assembly Asm => typeof(DevApi).Assembly;

		/// <summary>Speak a probe line through the real speech path (it lands in /speech).</summary>
		public static void Say(string text) => Tts.Speak(text, SpeechKind.KeyAnswer);

		/// <summary>The game's state in one word: menu, loading or ingame.</summary>
		public static string Scene() {
			if (App.isLoading) return "loading";
			if (Game.Instance == null) return "menu";
			return Game.Instance.GameStarted() && !Game.Instance.IsLoading() ? "ingame" : "loading";
		}

		/// <summary>The focused mod screen's key, or "(none)".</summary>
		public static string Screen() => ScreenManager.Current?.Key ?? "(none)";
	}
}
#endif
