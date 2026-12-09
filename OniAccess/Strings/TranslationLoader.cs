using System.Collections.Generic;
using System.IO;
using System.Reflection;
using OniAccess.Util;

namespace OniAccess {
	/// <summary>
	/// The mod's strings in the game's language. The game generates the template
	/// from <c>STRINGS.ONIACCESS</c> and overloads the fields itself once the
	/// class is registered; this loads the mod's own <c>.po</c> file for the
	/// current language from the mod's <c>translations</c> folder.
	/// </summary>
	internal static class TranslationLoader {
		/// <summary>Register the strings class with the game. Once per module generation.</summary>
		public static void Register() {
			ModUtil.RegisterForTranslation(typeof(STRINGS.ONIACCESS));
		}

		/// <summary>Load the translation for the game's current language and
		/// rebuild the string keys from it. Called when the game has loaded its
		/// language, and again by a reloaded module, for which that moment has passed.</summary>
		public static void Apply() {
			LoadModTranslations();
			// OverloadStrings updates the LocString fields but not the global
			// Strings table. Creating the keys again adds each entry with its
			// translated text, so a lookup by key returns the translation too.
			LocString.CreateLocStringKeys(typeof(STRINGS.ONIACCESS), "STRINGS.");
		}

		private static void LoadModTranslations() {
			try {
				var code = Localization.GetCurrentLanguageCode();
				if (string.IsNullOrEmpty(code) || code == "en") return;

				var translationsDir = Path.Combine(Mod.ModDir, "translations");
				var poPath = Path.Combine(translationsDir, code + ".po");

				if (!File.Exists(poPath)) {
					// Strip the _klei suffix (ru_klei is ru)
					int underscore = code.IndexOf('_');
					if (underscore > 0) {
						poPath = Path.Combine(translationsDir, code.Substring(0, underscore) + ".po");
					}
				}

				if (!File.Exists(poPath)) {
					Log.Info($"No translation file found for language '{code}'");
					return;
				}

				var lines = File.ReadAllLines(poPath);
				Localization.LoadTranslation(lines);
				Log.Info($"Loaded translation from {Path.GetFileName(poPath)}");
			} catch (System.Exception ex) {
				// The mod speaks English instead: every feature still works.
				Log.Warn($"Failed to load mod translations: {ex}");
			}
		}

		/// <summary>The game keeps every registered assembly in a list; take a
		/// disposed module generation out of it, so a language change only
		/// touches live types.</summary>
		public static void Unregister() {
			Dictionary<string, List<Assembly>> table = Localization.translatable_assemblies;
			if (table.TryGetValue(typeof(STRINGS.ONIACCESS).Namespace, out var list))
				list.Remove(typeof(TranslationLoader).Assembly);
		}
	}
}
