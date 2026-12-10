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

		public static bool IsOpen => _open;

		/// <summary>The settings key: open, or close from any depth.</summary>
		public static void Toggle() {
			if (_open) Close();
			else Open();
		}

		public static void Open() {
			if (ScreenManager.Suspended != null && ScreenManager.Suspended()) return; // a scene is loading: it would pop up later by itself
			_open = true;
			Press.Sound("HUD_Click_Open");
		}

		public static void Close() {
			_open = false;
			Press.Sound("HUD_Click_Close");
			Tts.Speak(STRINGS.ONIACCESS.TOOLTIP.CLOSED, SpeechKind.KeyAnswer);
		}

		internal static void Reset() => _open = false;

		public override string Key => "mod.settings";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.CONFIG;
		public override int Layer => Layers.Mod;
		public override bool IsActive() => _open;

		// A scene load took it down: it does not come back by itself.
		public override void OnPop() => _open = false;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, Close);
		}

		// The settings key opened it: its name answers the key.
		public override void OnFocus() {
			if (ScreenManager.ReturningFromChild || ScreenManager.Regained) return;
			Tts.Speak(ScreenName, SpeechKind.KeyAnswer);
		}

		public override void Build(GraphBuilder b) {
			b.BeginStop("settings");
			foreach (var section in ModSettings.Root.Children) SettingRows.Declare(b, section, "set:");
			KeyBindingRows.Declare(b, this);
		}
	}
}
