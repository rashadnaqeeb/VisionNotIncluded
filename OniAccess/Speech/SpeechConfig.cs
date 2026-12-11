using System.Collections.Generic;
using OniAccess.Settings;

namespace OniAccess.Speech {
	/// <summary>
	/// How the mod speaks, as the player set it: the output (the screen reader
	/// or the system voice), and for the system voice its voice, rate and
	/// volume. It builds the Speech settings and reads them at the moment of
	/// speaking.
	///
	/// The voice is saved three ways, because what can find it again differs:
	/// a pick (<see cref="SpeechVoices"/>, the lasting id where the voice has
	/// one), and the name and language it had when picked, which find it where
	/// there is no id (SAPI through Prism) and name it when it is gone. No
	/// voice saved means the operating system's own.
	///
	/// The rate's default is the operating system's rate, read when the
	/// settings are built. Only values that differ from their default are
	/// saved, so a rate the player never moved follows the system, and the
	/// slider shows the speed that is heard.
	/// </summary>
	public sealed class SpeechConfig {
		public const string ScreenReaderId = "screen_reader";
		public const string SystemVoiceId = "system_voice";

		private readonly ChoiceSetting _output;
		private readonly StringSetting _voice;
		private readonly StringSetting _voiceName;
		private readonly StringSetting _voiceLanguage;
		private readonly IntSetting _rate;
		private readonly IntSetting _volume;

		/// <summary>The row that opens the voice list. The screen that shows the
		/// list sets its <see cref="ActionSetting.Run"/>.</summary>
		public ActionSetting VoiceRow { get; }

		/// <summary>Counts every change, so what was worked out from the settings can be thrown away.</summary>
		public int Serial { get; private set; }

		/// <summary>
		/// Build the Speech settings into <paramref name="into"/>.
		/// <paramref name="systemRate"/> is the operating system's rate, 0 to 100.
		/// </summary>
		public SpeechConfig(CategorySetting into, int systemRate) {
			_output = new ChoiceSetting("output", STRINGS.ONIACCESS.CONFIG.SPEECH_OUTPUT, new List<Choice> {
				new Choice(ScreenReaderId, STRINGS.ONIACCESS.CONFIG.SPEECH_OUTPUT_SCREEN_READER),
				new Choice(SystemVoiceId, STRINGS.ONIACCESS.CONFIG.SPEECH_OUTPUT_SYSTEM_VOICE),
			}, ScreenReaderId);
			_voice = new StringSetting("voice", STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE) { Hidden = true };
			_voiceName = new StringSetting("voice_name", STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE) { Hidden = true };
			_voiceLanguage = new StringSetting("voice_language", STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE) { Hidden = true };
			VoiceRow = new ActionSetting("voice_pick", STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE) {
				Value = () => SpeechManager.CurrentVoiceLabel,
				VisibleWhen = () => SpeechManager.VoiceSettingsApply,
			};
			_rate = new IntSetting("rate", STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE_RATE, systemRate, 0, 100) {
				VisibleWhen = () => SpeechManager.VoiceSettingsApply,
			};
			_volume = new IntSetting("volume", STRINGS.ONIACCESS.CONFIG.SYSTEM_VOICE_VOLUME, SpeechOutputSelector.VolumeDefault, 0, 100) {
				VisibleWhen = () => SpeechManager.VoiceSettingsApply,
			};
			into.Add(_output).Add(_voice).Add(_voiceName).Add(_voiceLanguage).Add(VoiceRow).Add(_rate).Add(_volume);

			_output.Changed += _ => Serial++;
			_voice.Changed += _ => Serial++;
			_voiceName.Changed += _ => Serial++;
			_voiceLanguage.Changed += _ => Serial++;
			_rate.Changed += _ => Serial++;
			_volume.Changed += _ => Serial++;
		}

		public SpeechOutputMode Mode =>
			_output.ValueId == SystemVoiceId ? SpeechOutputMode.SystemVoice : SpeechOutputMode.ScreenReader;

		/// <summary>The saved voice's pick; empty when none is saved or the voice has no lasting id.</summary>
		public string VoicePick => _voice.Value;
		public string VoiceName => _voiceName.Value;
		public string VoiceLanguage => _voiceLanguage.Value;

		/// <summary>False while the operating system's own voice is in use.</summary>
		public bool HasSavedVoice => _voice.Value.Length > 0 || _voiceName.Value.Length > 0;

		/// <summary>The saved voice, or null while the operating system's own is in use.</summary>
		public VoiceOffer SavedVoice => HasSavedVoice ? new VoiceOffer(VoicePick, VoiceName, VoiceLanguage) : null;

		/// <summary>0 to 100.</summary>
		public int Rate => _rate.Value;

		/// <summary>The player has not moved the rate: it is the operating system's.</summary>
		public bool RateIsSystems => _rate.IsDefault;

		/// <summary>0 to 100.</summary>
		public int Volume => _volume.Value;

		/// <summary>Save a voice from the voice list as the system voice.</summary>
		public void KeepVoice(VoiceOffer voice) {
			ModSettings.Batch(() => {
				_voice.Set(voice.Pick);
				_voiceName.Set(voice.Name);
				_voiceLanguage.Set(voice.Language);
			});
		}

		/// <summary>
		/// Take over how version 1.8.2 spoke. The values are set, not made defaults,
		/// so they are saved. Its voice identifier is AVSpeech's (only the Mac had
		/// one), which Loadstar hashes into the voice's id; a rate it never set stays
		/// the operating system's.
		/// </summary>
		public void Import(LegacyImport.SpeechValues old) {
			_output.Set(old.SpeechOutput == LegacySpeechOutput.SystemVoice ? SystemVoiceId : ScreenReaderId);
			_voice.Set(old.SystemVoiceIdentifier.Length == 0 ? ""
				: SpeechVoices.Leaf(SpeechVoices.VoiceId(SpeechVoices.AvSpeechBackend, old.SystemVoiceIdentifier)));
			_voiceName.Set(old.SystemVoice);
			_voiceLanguage.Set(old.SystemVoiceLanguage);
			if (old.SystemVoiceRate != LegacyImport.RateUnset) _rate.Set(old.SystemVoiceRate);
			_volume.Set(old.SystemVoiceVolume);
		}
	}
}
