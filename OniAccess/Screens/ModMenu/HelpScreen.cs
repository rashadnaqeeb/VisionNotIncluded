using System.Collections.Generic;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The help list, on the help key from anywhere the mod is on: one line per
	/// key that worked when the key was pressed (<see cref="KeyHelp"/>), "keys:
	/// what they do". Type-ahead finds a line by its keys or its words. The help
	/// key again or Escape closes it, and the screen under it is read again.
	/// </summary>
	internal sealed class HelpScreen: Screen {
		private static List<string> _lines; // null while closed

		/// <summary>The help key.</summary>
		public static void Toggle() {
			if (_lines != null) {
				Close();
				return;
			}
			if (ScreenManager.Suspended != null && ScreenManager.Suspended()) return;
			_lines = KeyHelp.Capture();
			MenuSound.Play("HUD_Click_Open");
		}

		private static void Close() {
			_lines = null;
			MenuSound.Play("HUD_Click_Close");
			Tts.Speak(STRINGS.ONIACCESS.TOOLTIP.CLOSED, SpeechKind.KeyAnswer);
		}

		internal static void Reset() => _lines = null;

		public override string Key => "mod.help";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.HELP;
		public override int Layer => Layers.Mod + 20; // over the settings and their lists
		public override bool IsActive() => _lines != null;

		// A scene load took it down: it does not come back by itself.
		public override void OnPop() => _lines = null;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Close);
		}

		// The help key opened it: its name answers the key.
		public override void OnFocus() {
			if (ScreenManager.ReturningFromChild || ScreenManager.Regained) return;
			Tts.Speak(ScreenName, SpeechKind.KeyAnswer);
		}

		public override void Build(GraphBuilder b) {
			var lines = _lines;
			if (lines == null) return;
			if (lines.Count == 0) {
				b.AddItem(ControlId.Structural("help:none"), GraphNodes.Text(() => STRINGS.ONIACCESS.SPEECH.NO_COMMANDS));
				return;
			}
			for (int i = 0; i < lines.Count; i++) {
				string line = lines[i];
				b.AddItem(ControlId.Structural("help:" + line), GraphNodes.Text(() => line));
			}
		}
	}
}
