using System.Collections.Generic;
using OniAccess.Settings;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The mod's settings, on the settings key (F12) from anywhere the mod is on;
	/// the key again or Escape closes it. One group per section of the settings
	/// tree, in the order the areas registered them, then the mod's own keys
	/// (<see cref="KeyBindingRows"/>). Each change applies and is saved at once.
	/// The screens its rows open (the voice list, a key's options, the custom
	/// scanner categories) return to the row that opened them.
	/// </summary>
	internal sealed class SettingsScreen: Screen {
		private static bool _open;
		// Raised above the mod's other screens when the settings key is pressed
		// under one of them, as 1.8.2 put settings on top of whatever was up.
		private static int _layer = Layers.Mod;
		// The settings key brought settings back to the top: its name answers it.
		private static bool _announce;

		public static bool IsOpen => _open;

		/// <summary>The settings key. From settings or a screen it opened, it closes
		/// settings. Anywhere else it ends in settings: the help list is closed, and
		/// settings comes above any other mod screen over it (the custom scanner
		/// categories), from where Escape goes back to that screen.</summary>
		public static void Toggle() {
			HelpScreen.Reset(); // whatever the key does, the help list is no longer wanted
			if (!_open) {
				Open();
				return;
			}
			if (HasFocus()) {
				Close();
				return;
			}
			_layer = AboveTheRest();
			_announce = true;
			MenuSound.Play("HUD_Click_Open");
		}

		public static void Open() {
			if (ScreenManager.Suspended != null && ScreenManager.Suspended()) return; // a scene is loading: it would pop up later by itself
			_open = true;
			_layer = AboveTheRest();
			MenuSound.Play("HUD_Click_Open");
		}

		public static void Close() {
			_open = false;
			_layer = Layers.Mod;
			MenuSound.Play("HUD_Click_Close");
			Tts.Speak(STRINGS.ONIACCESS.TOOLTIP.CLOSED, SpeechKind.KeyAnswer);
		}

		// Whether the focused screen is settings or a screen settings opened.
		private static bool HasFocus() {
			for (var s = ScreenManager.Focused; s != null; s = s.ParentScreen)
				if (s is SettingsScreen) return true;
			return false;
		}

		// The mod's layer, or just above the highest mod screen showing besides
		// settings and the help list. Never above what the game shows over
		// everything (its error dialog).
		private static int AboveTheRest() {
			int layer = Layers.Mod;
			foreach (var s in ScreenManager.Stack) {
				if (s is SettingsScreen || s is HelpScreen) continue;
				int theirs = s.Layer;
				if (theirs >= layer && theirs < Layers.Overlay - 1) layer = theirs + 1;
			}
			return layer;
		}

		internal static void Reset() {
			_open = false;
			_layer = Layers.Mod;
			_announce = false;
		}

		public override string Key => "mod.settings";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.CONFIG;
		public override int Layer => _layer;
		public override bool IsActive() => _open;

		// A scene load took it down: it does not come back by itself.
		public override void OnPop() => Reset();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Close);
		}

		// The settings key opened it, or brought it back to the top: its name
		// answers the key.
		public override void OnFocus() {
			bool announce = _announce;
			_announce = false;
			if (!announce && (ScreenManager.ReturningFromChild || ScreenManager.Regained)) return;
			Tts.Speak(ScreenName, SpeechKind.KeyAnswer);
		}

		public override void Build(GraphBuilder b) {
			b.BeginStop("settings");
			foreach (var section in ModSettings.Root.Children) SettingRows.Declare(b, section, "set:");
			KeyBindingRows.Declare(b, this);
		}
	}
}
