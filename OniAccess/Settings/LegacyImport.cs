using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using OniAccess.Util;
using YamlDotNet.Serialization;

namespace OniAccess.Settings {
	/// <summary>How version 1.8.2 spoke: through whatever Prism ranks best (the running screen
	/// reader, or the system voice when none runs), or always through the system voice.</summary>
	public enum LegacySpeechOutput {
		ScreenReader,
		SystemVoice,
	}

	/// <summary>
	/// The one-time import from version 1.8.2, which kept its settings in
	/// <c>oni-access-config.yml</c> in the same folder. On a first run (no <c>settings.json</c>) the
	/// old file is read and only two things are taken over: how the mod speaks, and the player's
	/// custom scanner categories. Everything else starts fresh. The old file is only ever opened for
	/// reading, so a player can go back to 1.8.2 with their settings as they left them.
	///
	/// The order at module load: <see cref="Read"/>, then every area registers its settings (the
	/// speech layer takes <see cref="Result.Speech"/> and Sets its own settings from it, so they are
	/// saved), then <see cref="ModSettings.Initialize"/> with the same result, which stores the
	/// categories and writes <c>settings.json</c>. From then on Read returns null.
	/// </summary>
	public static class LegacyImport {
		public const string FileName = "oni-access-config.yml";

		/// <summary>
		/// Where the imported custom scanner categories are stored in <c>settings.json</c>: the path of
		/// a <see cref="JsonSetting"/> with the key <c>custom_categories</c> in a category with the key
		/// <c>scanner</c>. The value is an array of objects in the shape 1.8.2's
		/// <c>CustomScannerCategory</c> had: <c>Id</c> (text), <c>Name</c> (text), <c>Selectors</c>
		/// (an array of <c>{ Category, Subcategory }</c>, both scanner taxonomy keys exactly as they
		/// were, Subcategory possibly the literal "all") and <c>Keywords</c> (an array of text).
		/// </summary>
		public const string CustomCategoriesKey = "scanner.custom_categories";

		/// <summary>The value of <see cref="SpeechValues.SystemVoiceRate"/> that means "keep the
		/// operating system's rate".</summary>
		public const int RateUnset = -1;

		/// <summary>What the old file held, of the things that are taken over.</summary>
		public sealed class Result {
			public SpeechValues Speech { get; }

			/// <summary>The custom categories in the stored shape (see
			/// <see cref="CustomCategoriesKey"/>). Empty when the player had none.</summary>
			public JArray CustomScannerCategories { get; }

			public Result(SpeechValues speech, JArray customScannerCategories) {
				Speech = speech;
				CustomScannerCategories = customScannerCategories;
			}
		}

		/// <summary>The six speech values of 1.8.2, with its defaults where the old file had none.
		/// To carry them over, Set the new settings from them: a value used as a setting's default is
		/// never written to the file and is gone on the second run.</summary>
		public sealed class SpeechValues {
			public LegacySpeechOutput SpeechOutput { get; }
			/// <summary>The voice's name. Empty means the operating system's own voice.</summary>
			public string SystemVoice { get; }
			public string SystemVoiceLanguage { get; }
			/// <summary>The speech backend's own id for the voice where it has one (AVSpeech on the
			/// Mac); to be preferred over the name, which is not unique.</summary>
			public string SystemVoiceIdentifier { get; }
			/// <summary>0 to 100, or <see cref="RateUnset"/>.</summary>
			public int SystemVoiceRate { get; }
			/// <summary>0 to 100.</summary>
			public int SystemVoiceVolume { get; }

			public SpeechValues(LegacySpeechOutput speechOutput, string systemVoice, string systemVoiceLanguage,
				string systemVoiceIdentifier, int systemVoiceRate, int systemVoiceVolume) {
				SpeechOutput = speechOutput;
				SystemVoice = systemVoice;
				SystemVoiceLanguage = systemVoiceLanguage;
				SystemVoiceIdentifier = systemVoiceIdentifier;
				SystemVoiceRate = systemVoiceRate;
				SystemVoiceVolume = systemVoiceVolume;
			}
		}

		/// <summary>
		/// The old file's values when this is the first run of the new settings in
		/// <paramref name="settingsDir"/>: there is no <c>settings.json</c> and there is an old file.
		/// Null otherwise, and null (after an error) when the old file cannot be read.
		/// </summary>
		public static Result Read(string settingsDir) {
			if (File.Exists(Path.Combine(settingsDir, ModSettings.FileName))) return null;
			string path = Path.Combine(settingsDir, FileName);
			if (!File.Exists(path)) return null;
			try {
				var result = Parse(File.ReadAllText(path));
				Log.Info("Settings: imported the speech settings and " + result.CustomScannerCategories.Count
					+ " custom scanner categories from " + path);
				return result;
			} catch (Exception e) {
				// An error: the player's speech output and scanner categories do not come along.
				Log.Error("Settings: could not import " + path + " (starting from defaults): " + e);
				return null;
			}
		}

		/// <summary>The values in an old file's text. Throws on text 1.8.2 could not have read
		/// either.</summary>
		public static Result Parse(string yaml) {
			// The game's own loader, which 1.8.2 read this file with, turns tabs into spaces first.
			var old = new DeserializerBuilder().IgnoreUnmatchedProperties().Build()
				.Deserialize<OldConfig>(new StringReader(yaml.Replace("\t", "    "))) ?? new OldConfig();

			var categories = new JArray();
			foreach (var category in old.CustomScannerCategories ?? new List<OldCategory>()) {
				var selectors = new JArray();
				foreach (var selector in category.Selectors ?? new List<OldSelector>())
					selectors.Add(new JObject { ["Category"] = selector.Category, ["Subcategory"] = selector.Subcategory });
				categories.Add(new JObject {
					["Id"] = category.Id,
					["Name"] = category.Name,
					["Selectors"] = selectors,
					["Keywords"] = new JArray(category.Keywords ?? new List<string>()),
				});
			}
			var speech = new SpeechValues(old.SpeechOutput, old.SystemVoice ?? "", old.SystemVoiceLanguage ?? "",
				old.SystemVoiceIdentifier ?? "", old.SystemVoiceRate, old.SystemVoiceVolume);
			return new Result(speech, categories);
		}

		// The part of 1.8.2's ModConfig that is taken over, with its property names and defaults.
		// Every other key in the file is passed over.
		private sealed class OldConfig {
			public LegacySpeechOutput SpeechOutput { get; set; } = LegacySpeechOutput.ScreenReader;
			public string SystemVoice { get; set; } = "";
			public string SystemVoiceLanguage { get; set; } = "";
			public string SystemVoiceIdentifier { get; set; } = "";
			public int SystemVoiceRate { get; set; } = RateUnset;
			public int SystemVoiceVolume { get; set; } = 100;
			public List<OldCategory> CustomScannerCategories { get; set; }
		}

		private sealed class OldCategory {
			public string Id { get; set; }
			public string Name { get; set; }
			public List<OldSelector> Selectors { get; set; }
			public List<string> Keywords { get; set; }
		}

		private sealed class OldSelector {
			public string Category { get; set; }
			public string Subcategory { get; set; }
		}
	}
}
