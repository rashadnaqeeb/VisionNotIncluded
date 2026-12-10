using System.Collections.Generic;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The system voices, opened from the Voice row of the settings: those that
	/// speak the game's language, or all of them when none does. Each line is
	/// "name, language" and focus starts on the voice in use. Landing on a line
	/// switches speech to that voice before the line is spoken, so every line is
	/// its own sample. Enter keeps the voice and goes back to the Voice row;
	/// Escape puts back the voice that was in use.
	///
	/// The list is taken when the picker opens: it is the operating system's,
	/// not the game's, and does not change under the player.
	/// </summary>
	internal sealed class VoicePickerScreen: Screen {
		private readonly SettingsScreen _host;
		private readonly List<VoiceOffer> _voices;
		private ControlId _previewed;

		private VoicePickerScreen(SettingsScreen host, List<VoiceOffer> voices) {
			_host = host;
			_voices = voices;
		}

		/// <summary>The Voice row's action, run from the settings screen.</summary>
		public static void Open() {
			var host = (SettingsScreen)ScreenManager.Focused;
			MenuSound.Play("HUD_Click_Open");
			host.PushChild(new VoicePickerScreen(host, SpeechManager.SystemVoices(Localization.GetCurrentLanguageCode())));
		}

		public override string Key => "mod.voices";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.VOICE_PICKER;
		public override int Layer => Layers.Mod;
		public override bool IsActive() => true;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => {
				MenuSound.Play("HUD_Click_Close");
				Leave();
			});
		}

		public override void OnPop() => SpeechManager.PreviewVoice(null);

		private static ControlId Id(VoiceOffer voice) => ControlId.Structural("voice:" + voice.Pick + "/" + voice.Name + "/" + voice.Language);

		public override void Build(GraphBuilder b) {
			var config = SpeechManager.Default;
			// With no voice saved the operating system's own is in use.
			string inUse = config.HasSavedVoice ? null : SpeechManager.CurrentVoiceLabel;
			foreach (var voice in _voices) {
				var v = voice;
				b.AddItem(Id(v), GraphNodes.ChoiceOption(() => v.Label, () => IsSaved(config, v), () => Keep(v)));
				if (IsSaved(config, v) || v.Label == inUse) b.SetStart(Id(v));
			}
		}

		// The saved voice: by its lasting id where it has one, else by name and language.
		private static bool IsSaved(SpeechConfig config, VoiceOffer voice) =>
			!config.HasSavedVoice ? false
			: config.VoicePick.Length > 0 ? config.VoicePick == voice.Pick
				: config.VoiceName == voice.Name && config.VoiceLanguage == voice.Language;

		// The line focus lands on is spoken at the end of this frame, after this:
		// switching here makes it speak in its own voice.
		public override void OnUpdate() {
			var id = Navigation.FocusedIdentity as ControlId;
			if (id == null || id.Equals(_previewed)) return;
			_previewed = id;
			foreach (var voice in _voices)
				if (Id(voice).Equals(id)) SpeechManager.PreviewVoice(voice);
		}

		private void Keep(VoiceOffer voice) {
			SpeechManager.Default.KeepVoice(voice);
			MenuSound.Play("HUD_Click");
			Leave();
		}

		// Back to the saved voice (the one just kept, or the one in use before).
		private void Leave() {
			SpeechManager.PreviewVoice(null);
			_host.RemoveChild(this);
		}
	}
}
