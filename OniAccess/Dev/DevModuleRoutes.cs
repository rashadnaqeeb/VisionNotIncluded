#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.Speech;
using OniAccess.UI;

namespace OniAccess.Dev {
	/// <summary>
	/// The module's routes on the host's dev server: everything that needs module
	/// or game types. Registered from the module's Load and removed in its
	/// Dispose, so a reload swaps the handlers with the code they call. Inert
	/// unless the server started.
	///
	///   POST /input     body = lines of "key &lt;KeyCode&gt;[+modifier...]" or "action &lt;Action&gt;",
	///                   injected one per frame in order (see <see cref="DevInput"/>). The reply
	///                   ends with what was spoken. Empty body lists the forms.
	///   POST /type      body = characters, as if typed: into the game text field being
	///                   edited, or else into the type-ahead search.
	///   GET  /state     the scene, the mod's screen stack, the live key categories.
	///   GET  /graph     the focused screen as it would be spoken, one line per control
	///                   (<see cref="GraphDump"/>); edges=1 adds where each arrow leads.
	///   GET  /gui       the game's screen stack; with path=NAME the live UI under it
	///                   (<see cref="GuiInspector"/>).
	///   GET  /keys      the keys live right now, as the context help would list them.
	///   GET  /speechinfo  the speech layer's own account of itself.
	///   GET  /prismprobe  open ONI's direct Prism backend as a second Prism context beside
	///                   Loadstar's, say what it reports, and close it. Nothing is spoken.
	///   GET  /measure   what declaring a long list on every render costs (<see cref="RebuildMeter"/>).
	///   POST /loadsave  body = a save file path, or empty for the newest save. From the
	///                   main menu only; blocks until the colony is interactive.
	/// </summary>
	internal static class DevModuleRoutes {
		private static readonly string[] Routes = { "/input", "/type", "/state", "/graph", "/gui", "/keys", "/speechinfo", "/prismprobe", "/measure", "/loadsave" };

		public static void Register(HarmonyLib.Harmony harmony) {
			var s = DevServer.Instance;
			if (!s.Enabled) return;
			DevInput.Patch(harmony);
			s.RegisterRoute("/input", (method, body, query) => Input(body, query));
			s.RegisterRoute("/type", (method, body, query) => Type(body, query));
			s.RegisterRoute("/state", (method, body, query) => s.OnMain(State));
			s.RegisterRoute("/graph", (method, body, query) => s.OnMain(() => GraphDump.Dump(query)));
			s.RegisterRoute("/gui", (method, body, query) => s.OnMain(() => GuiInspector.Dump(query)));
			s.RegisterRoute("/keys", (method, body, query) => s.OnMain(Keys));
			s.RegisterRoute("/speechinfo", (method, body, query) => s.OnMain(() => SpeechManager.Describe() + "\n"));
			s.RegisterRoute("/prismprobe", (method, body, query) => s.OnMain(PrismProbe));
			s.RegisterRoute("/measure", (method, body, query) => s.OnMain(() => RebuildMeter.Run(query), 120));
			s.RegisterRoute("/loadsave", (method, body, query) => LoadSave(body));
		}

		public static void Unregister() {
			foreach (string route in Routes) DevServer.Instance.UnregisterRoute(route);
		}

		/// <summary>Every frame while the server is up: the game ignores clicks and
		/// keys while its window is not focused, and the driver's window never is.</summary>
		public static void Tick() {
			if (DevServer.Instance.Enabled && DevServer.Instance.DriverQuiet) App.hasFocus = true;
		}

		private static int Settle(string query) {
			var q = DevServer.Query(query);
			return q.TryGetValue("settle", out string v) && int.TryParse(v, out int ms) && ms >= 0 ? ms : 150;
		}

		private static string Input(string body, string query) {
			var s = DevServer.Instance;
			var lines = (body ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			if (lines.Length == 0) return DevInput.Available();
			long cursor = s.SpeechCursor;
			var sb = new StringBuilder();
			foreach (string raw in lines) {
				string spec = raw.Trim();
				string result;
				if (spec.StartsWith("key ", StringComparison.OrdinalIgnoreCase))
					result = s.OnMain(() => DevInput.Press(spec.Substring(4).Trim()));
				else if (spec.StartsWith("action ", StringComparison.OrdinalIgnoreCase))
					result = s.OnMain(() => DevInput.Action(spec.Substring(7).Trim()));
				else
					return sb.Append("[bad line] ").Append(spec).Append('\n').Append(DevInput.Available()).ToString();
				sb.Append(result);
				if (result.StartsWith("[")) break;
				// The injected key is seen by the frame that follows the pump, and
				// its release by the one after: let both pass before the next key.
				s.OnMain(() => "");
				s.OnMain(() => "");
			}
			return sb.Append(s.SpokenSince(cursor, Settle(query))).ToString();
		}

		private static string Type(string body, string query) {
			string chars = (body ?? "").Trim('\r', '\n');
			if (chars.Length == 0) return "[empty] POST the characters to type as the body\n";
			var s = DevServer.Instance;
			long cursor = s.SpeechCursor;
			// A game text field being edited reads key events, not the typed-text
			// buffer: the characters go to it as the keys the keyboard would send.
			// With no edit under way they go to the type-ahead search.
			string where = s.OnMain(() => {
				if (UI.Controls.TextEdit.DevType(chars)) return "into the edited field";
				TypedText.Inject(chars);
				return "for the type-ahead search";
			});
			s.OnMain(() => ""); // one more frame: the characters were read in the previous one
			return "typed " + where + ": " + chars + "\n" + s.SpokenSince(cursor, Settle(query));
		}

		private static string PrismProbe() {
			var prism = new PrismBackend();
			bool ok = prism.Initialize(out string reason);
			string report = "second prism context: " + (ok ? "opened" : "did not open: " + reason) + "\n";
			if (ok) {
				report += "its backend: " + prism.Name + (prism.IsScreenReader ? " (screen reader)" : " (voice)") + "\n";
				prism.Shutdown();
				report += "closed again\n";
			}
			return report + SpeechManager.Describe() + "\n";
		}

		private static readonly List<Screen> _screens = new List<Screen>();

		private static string State() {
			var sb = new StringBuilder();
			sb.Append("scene: ").Append(DevApi.Scene()).Append('\n');
			sb.Append("game build: ").Append(BuildWatermark.GetBuildText()).Append('\n');
			sb.Append("mod: ").Append(ModToggle.IsEnabled ? "on" : "off").Append('\n');
			sb.Append("paused: ").Append(SpeedControlScreen.Instance != null && SpeedControlScreen.Instance.IsPaused ? "yes" : "no").Append('\n');
			sb.Append("live key categories: ").Append(string.Join(", ", InputManager.LiveCategories));
			sb.Append(InputManager.Exclusive ? " (a menu owns the keyboard)" : "").Append('\n');
			sb.Append("navigator has focus: ").Append(Navigation.HasFocus ? "yes" : "no").Append('\n');
			var current = ScreenManager.Current;
			sb.Append("mod screens, focused first:\n");
			ScreenManager.FocusedFirst(_screens);
			if (_screens.Count == 0) sb.Append("  (none)\n");
			foreach (var screen in _screens) {
				sb.Append(ReferenceEquals(screen, current) ? "> " : "  ");
				sb.Append(screen.Key).Append(" | layer ").Append(screen.Layer).Append(" | ").Append(screen.ScreenName ?? "(no name)");
				if (screen.ParentScreen != null) sb.Append(" | child of ").Append(screen.ParentScreen.Key);
				sb.Append('\n');
			}
			return sb.ToString();
		}

		private static readonly List<InputAction> _liveActions = new List<InputAction>();

		private static string Keys() {
			InputManager.LiveActions(_liveActions);
			var sb = new StringBuilder();
			foreach (var action in _liveActions)
				sb.Append(action.Category).Append(" | ").Append(action.Key).Append(" | ").Append(action.BindingsDisplay).Append(" | ").Append(action.Label).Append('\n');
			return sb.Length == 0 ? "(no live keys)\n" : sb.ToString();
		}

		// Load a save from the main menu and block until the colony is
		// interactive, so the driver can script "drop me in the game" in one call.
		private static string LoadSave(string body) {
			var s = DevServer.Instance;
			string sel = (body ?? "").Trim();
			string kick = s.OnMain(() => {
				if (Game.Instance != null) return "[not ready] a colony is already loaded; load only from the main menu\n";
				if (MainMenu.Instance == null) return "[not ready] not at the main menu; retry\n";
				string path = sel.Length > 0 ? sel : SaveLoader.GetLatestSaveForCurrentDLC();
				if (string.IsNullOrEmpty(path) || !File.Exists(path))
					return "[no save] " + (sel.Length > 0 ? sel : "no save exists for the current DLC") + "\n";
				// The Resume button's own path (MainMenu.ResumeGame): the loading overlay, then the scene load.
				KCrashReporter.MOST_RECENT_SAVEFILE = path;
				SaveLoader.SetActiveSaveFilePath(path);
				LoadingOverlay.Load(SaveLoader.LoadScene);
				return "ok " + path + "\n";
			});
			if (!kick.StartsWith("ok ")) return kick;

			var timer = Stopwatch.StartNew();
			while (timer.Elapsed.TotalSeconds < 180) {
				string status = s.OnMain(() => DevApi.Scene() == "ingame" ? "loaded: " + DevApi.Screen() + "\n" : "");
				if (status.StartsWith("loaded")) return status;
				Thread.Sleep(250);
			}
			return "[timeout] the colony did not become interactive within 180s\n";
		}
	}
}
#endif
