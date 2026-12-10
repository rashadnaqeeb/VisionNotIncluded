using System.Collections.Generic;
using System.Text.RegularExpressions;
using OniAccess.Util;

namespace OniAccess.Speech {
	/// <summary>
	/// Rich text filtering pipeline for speech output.
	/// Strips Unity Rich Text, TextMeshPro, and ONI-specific markup,
	/// converting meaningful tags to spoken text and silently removing decorative ones.
	///
	/// Every line passes through FilterForSpeech in <see cref="SpeechManager.Output"/>.
	/// Filter order is critical -- sprite conversion must happen before tag stripping.
	/// </summary>
	public static class TextFilter {
		// Sprite tag: <sprite name=warning> or <sprite name="warning"/> or <sprite name="warning" />
		private static readonly Regex SpriteTagRegex =
			new Regex(@"<sprite\s+name=""?([^"">]+)""?\s*/?>", RegexOptions.Compiled | RegexOptions.IgnoreCase);

		// Link tag: <link="LINK_ID">display text</link>
		private static readonly Regex LinkTagRegex =
			new Regex(@"<link=""[^""]*"">(.*?)</link>", RegexOptions.Compiled);

		// Hotkey placeholder: strip from {Hotkey} onward
		private static readonly Regex HotkeyPlaceholderRegex =
			new Regex(@"\s*\{Hotkey\}.*", RegexOptions.Compiled);

		// Catch-all for remaining rich text tags (bold, color, size, style, etc.)
		private static readonly Regex RichTextTagsRegex =
			new Regex("<[^>]+>", RegexOptions.Compiled);

		// Numeric bracket content like [45%] from status items
		private static readonly Regex NumericBracketRegex =
			new Regex(@"\[(\d[^\]]*)\]", RegexOptions.Compiled);

		// A sprite token like [icon_name]: an identifier in lower case with an
		// underscore, with the spaces after it but not a line break, which is a
		// pause of its own. Nothing else in brackets is a token: the game writes
		// words in them ("[REDACTED]", "[LOG BEGINS]") and its key names.
		private static readonly Regex TmpSpriteTagRegex =
			new Regex(@"\[[a-z0-9]+(?:_[a-z0-9]+)+\][ \t]*", RegexOptions.Compiled);

		// Any other bracketed text on one line, looked at for a key name
		private static readonly Regex BracketRegex =
			new Regex(@"\[([^\[\]\r\n]+)\]", RegexOptions.Compiled);

		// Temperature unit suffixes (°C, °F). Kelvin (" K") skipped — too
		// likely to false-match. Players pick a unit once; repeating it on
		// every temperature readout is noise.
		// Strip just the unit letter after the degree sign, keeping ° so
		// screen readers still say "degrees". Not in a compound unit, where the
		// degree is a divisor ("(DTU/g)/°C"): there the letter is part of the
		// unit's name, and without it the unit ends in a bare sign.
		private static readonly Regex TempUnitRegex =
			new Regex(@"(?<=(?<!/)°)[CF]\b", RegexOptions.Compiled);

		// A "- " that starts a line: the game's other way of writing a bullet
		// ("- Basic Black Shoes"). Not a hyphen or minus elsewhere, nor one with no
		// space after it ("-5 °C").
		private static readonly Regex DashBulletRegex =
			new Regex(@"(^|[\r\n])[ \t]*- (?=\S)", RegexOptions.Compiled);

		// Normalize whitespace (collapse multiple spaces/newlines/tabs)
		private static readonly Regex WhitespaceRegex =
			new Regex(@"\s+", RegexOptions.Compiled);

		// Sprite name -> spoken text. The text is read when a line is filtered:
		// the game replaces a translated string's object when a translation loads.
		private static readonly Dictionary<string, System.Func<string>> _spriteTextMap =
			new Dictionary<string, System.Func<string>> {
				{ "warning", () => STRINGS.ONIACCESS.SPRITES.WARNING },
				{ "logic_signal_green", () => STRINGS.ONIACCESS.SPRITES.LOGIC_GREEN },
				{ "logic_signal_red", () => STRINGS.ONIACCESS.SPRITES.LOGIC_RED },
			};

		// Sprites already warned about (suppress repeated log spam)
		private static readonly HashSet<string> _warnedSprites = new HashSet<string>();

		// " (Original)" suffix the game appends to every non-mutated plant once
		// any mutation is discovered for that species, built from the game's own
		// word for it and rebuilt when that word changes (a translation loading).
		private static string _originalMutationLabel;
		private static string _originalMutationSuffix;

		// The names the game gives keys ("ENTER", "MOUSE SCROLL UP", "NUM +"),
		// in upper case as it writes them in a hotkey, built from its own table
		// and rebuilt when its words change (a translation loading).
		private static string _keyNamesFor;
		private static HashSet<string> _keyNames;

		/// <summary>The game's name for a key. Injectable for the offline tests:
		/// the game's own table brings up its tag registry, which other tests
		/// must find untouched.</summary>
		internal static System.Func<KKeyCode, string> KeyName = key => GameUtil.GetKeycodeLocalized(key);

		/// <summary>The suffix to strip for the game's "original plant" label <paramref name="label"/>.</summary>
		private static string OriginalMutationSuffix(string label) {
			if (!ReferenceEquals(label, _originalMutationLabel)) {
				_originalMutationLabel = label;
				_originalMutationSuffix = string.IsNullOrEmpty(label) ? null : " (" + label + ")";
			}
			return _originalMutationSuffix;
		}

		/// <summary>
		/// Main filtering pipeline. Strips all rich text markup and converts
		/// meaningful sprites to spoken words.
		///
		/// Filter order (critical):
		/// 1. Convert known sprite tags to spoken text (before stripping tags)
		/// 2. Extract link display text (before stripping tags)
		/// 3. Strip hotkey placeholders
		/// 4. Strip all remaining rich text tags
		/// 5. Extract numeric bracket content (e.g., [45%] -> 45%)
		/// 6. Strip bracket sprite tokens; a key name in brackets loses the
		///    brackets, or goes altogether where it is a hint after a label;
		///    other bracketed text is the game's and stays
		/// 7. Clean up empty brackets/parens
		/// 8. Line breaks and bullets become pauses; normalize whitespace
		/// 9. Trim, and close a gap left in front of a comma
		/// </summary>
		public static string FilterForSpeech(string text) {
			if (string.IsNullOrEmpty(text)) return "";

			// Strip control characters (null bytes, etc.) that can truncate
			// speech output. TMP's GetParsedText() emits \x00 for empty fields.
			text = StripControlChars(text);
			if (text.Length == 0) return "";

			// Replace masculine ordinal indicator (º, U+00BA) with degree sign (°, U+00B0).
			// Screen readers mispronounce º; ONI uses it in temperature strings.
			text = text.Replace('\u00BA', '\u00B0');

			// Strip temperature unit suffixes now that º is normalized to °.
			text = TempUnitRegex.Replace(text, "");

			// Strip "(Original)" mutation label the game appends to non-mutated
			// plants once any mutation is discovered for that species.
			string originalSuffix = OriginalMutationSuffix(STRINGS.CREATURES.PLANT_MUTATIONS.NONE.NAME);
			if (originalSuffix != null)
				text = text.Replace(originalSuffix, "");

			// Resolve game template placeholders: {Hotkey/ActionName} → key name,
			// (ClickType/click) → "click" or "press" depending on controller.
			// LocText normally does this at render time; we read raw data.
			LocText.ParseText(text, out text);

			// Fast path: skip regex pipeline for plain text (no markup)
			if (text.IndexOf('<') < 0 && text.IndexOf('[') < 0 && text.IndexOf('{') < 0)
				return Tidy(WhitespaceRegex.Replace(BreakLines(text), " "));

			// 1. Convert known sprite tags to spoken text, log unrecognized ones
			text = SpriteTagRegex.Replace(text, match => {
				string spriteName = match.Groups[1].Value.Trim().ToLowerInvariant();
				if (_spriteTextMap.TryGetValue(spriteName, out var word)) {
					string spoken = word();
					// Append space after spoken text so it separates from following content;
					// whitespace normalization in step 7 will collapse any extra spaces
					return string.IsNullOrEmpty(spoken) ? "" : spoken + " ";
				}
				if (_warnedSprites.Add(spriteName))
					Log.Debug($"Unrecognized sprite tag: {spriteName}");
				return "";
			});

			// 2. Extract link display text (keep inner text, remove link wrapper)
			text = LinkTagRegex.Replace(text, "$1");

			// 3. Strip hotkey placeholders (from {Hotkey} onward)
			text = HotkeyPlaceholderRegex.Replace(text, "");

			// 4. Strip all remaining rich text tags
			text = RichTextTagsRegex.Replace(text, "");

			// 4b. A colon followed by a period (e.g. "<b>Effects:</b>. Morale")
			// leaves ":." after tag stripping. The colon is already punctuation.
			text = text.Replace(":.", ":");

			// 5. Extract numeric bracket content (e.g., [45%] -> 45%)
			text = NumericBracketRegex.Replace(text, "$1");

			// 6. Strip bracket sprite tokens, then see to the key names
			text = TmpSpriteTagRegex.Replace(text, "");
			if (text.IndexOf('[') >= 0) text = KeyNames(text);

			// 7. Clean up empty brackets/parens left behind
			text = text.Replace("[]", "");
			text = text.Replace("()", "");

			// 8. Line breaks and bullets become pauses, now that no tag stands
			// between a break and the words around it; then normalize whitespace
			text = WhitespaceRegex.Replace(BreakLines(text), " ");

			// 9. Trim
			return Tidy(text);
		}

		/// <summary>
		/// The game writes a hotkey as its key name in brackets ("[ENTER]",
		/// "[CTRL + Z]"). Where one ends a line that has words before it, it is
		/// the hint the game hangs on a label or the first line of a tooltip
		/// ("Halt the use of this building [ENTER]"): it is spoken as
		/// <see cref="HintKey"/> says, or dropped. Anywhere
		/// else it is part of a sentence ("I can use [A] and [D] to pan my
		/// view") and the name is spoken, without the brackets. Bracketed text
		/// that is not a key name is left as it is.
		/// </summary>
		private static string KeyNames(string text) {
			string source = text;
			return BracketRegex.Replace(source, match => {
				if (!IsKeyName(match.Groups[1].Value)) return match.Value;
				if (!EndsItsLine(source, match.Index + match.Length) || !HasWordsBefore(source, match.Index))
					return match.Groups[1].Value;
				string spoken = HintKey?.Invoke(match.Groups[1].Value);
				return spoken == null ? "" : spoken;
			});
		}

		/// <summary>The key a hint at the end of a line is spoken as, given the key's name
		/// as the game wrote it, or null to drop the hint. Set by the module from the
		/// input layer (the game's key if it still works, else the mod's key standing in);
		/// null drops every hint.</summary>
		public static System.Func<string, string> HintKey;

		/// <summary>
		/// The key hint that ends one line of the game's text, seen past the markup
		/// around it ("Halt the use of this building [ENTER]" in bold and colour):
		/// <paramref name="rest"/> is the line without it, its markup left for the
		/// speech filter, and <paramref name="keyName"/> the key as the game wrote it
		/// ("ENTER", "SHIFT + Z"). False for a line with no such hint; a key name in
		/// the middle of a line is part of a sentence, not a hint. For a caller that
		/// joins a text's lines before it is spoken, which hides where each ended.
		/// </summary>
		public static bool SplitKeyHint(string line, out string rest, out string keyName) {
			rest = line;
			keyName = null;
			if (string.IsNullOrEmpty(line) || line.IndexOf('[') < 0) return false;
			var match = BracketRegex.Match(line);
			Match last = null;
			for (; match.Success; match = match.NextMatch()) last = match;
			if (last == null || !IsKeyName(last.Groups[1].Value)) return false;
			int end = last.Index + last.Length;
			if (!EndsItsLine(line, end) || !HasWordsBefore(line, last.Index)) return false;
			// The space before the hint goes with it, also where the hint's own markup
			// stands between them: what follows the line must not find a gap before it.
			int start = last.Index;
			while (start > 0 && line[start - 1] == '>') {
				int open = line.LastIndexOf('<', start - 1);
				if (open < 0) break;
				start = open;
			}
			rest = (line.Substring(0, start).TrimEnd() + line.Substring(start, last.Index - start) + line.Substring(end)).TrimEnd();
			keyName = last.Groups[1].Value;
			return true;
		}

		// Whether only white space and markup tags follow until the line ends.
		private static bool EndsItsLine(string text, int from) {
			for (int i = from; i < text.Length; i++) {
				char c = text[i];
				if (c == '\n' || c == '\r') return true;
				if (c == '<') {
					int close = text.IndexOf('>', i);
					if (close < 0) return false;
					i = close;
					continue;
				}
				if (c != ' ' && c != '\t') return false;
			}
			return true;
		}

		// Whether the line has words before this point, markup tags aside.
		private static bool HasWordsBefore(string text, int before) {
			for (int i = before - 1; i >= 0; i--) {
				char c = text[i];
				if (c == '\n' || c == '\r') return false;
				if (c == '>') {
					int open = text.LastIndexOf('<', i);
					if (open < 0) return true;
					i = open;
					continue;
				}
				if (!char.IsWhiteSpace(c) && c != '\u2022') return true;
			}
			return false;
		}

		/// <summary>Whether <paramref name="token"/> is how the game writes a
		/// key: a key's name, or a modifier, " + " and a key's name.</summary>
		private static bool IsKeyName(string token) {
			string names = STRINGS.INPUT.ENTER;
			if (_keyNames == null || !ReferenceEquals(names, _keyNamesFor)) {
				_keyNamesFor = names;
				_keyNames = new HashSet<string> {
					((string)STRINGS.INPUT.SHIFT).ToUpper(),
					((string)STRINGS.INPUT.CTRL).ToUpper(),
					((string)STRINGS.INPUT.ALT).ToUpper(),
				};
				foreach (KKeyCode key in System.Enum.GetValues(typeof(KKeyCode)))
					_keyNames.Add(KeyName(key).ToUpper());
			}
			token = token.ToUpper();
			int plus = token.IndexOf(" + ", System.StringComparison.Ordinal);
			return plus > 0
				? _keyNames.Contains(token.Substring(0, plus)) && _keyNames.Contains(token.Substring(plus + 3))
				: _keyNames.Contains(token);
		}

		/// <summary>
		/// Turn the line breaks and bullets (U+2022) of a text into pauses. The
		/// game lays several facts out in one label, one per line or per bullet
		/// ("Atmosphere:", then a gas on each line); spoken with plain spaces
		/// they run together. A screen reader would also say "bullet".
		///
		/// A break becomes a full stop and a space, except:
		/// - at the start and the end of the text, where it is dropped;
		/// - after punctuation that already pauses (. ! ? : ; ,), where a space
		///   is enough;
		/// - a line break (not a bullet) before a lower-case letter, which is a
		///   sentence the game wrapped by hand and reads on with a space.
		/// </summary>
		public static string BreakLines(string text) {
			if (text.IndexOf("- ", System.StringComparison.Ordinal) >= 0) text = DashBulletRegex.Replace(text, "$1\u2022 ");
			if (text.IndexOf('\n') < 0 && text.IndexOf('\u2022') < 0 && text.IndexOf('\r') < 0) return text;
			var sb = new System.Text.StringBuilder(text.Length + 8);
			int i = 0;
			while (i < text.Length) {
				char c = text[i];
				if (c != '\n' && c != '\r' && c != '\u2022') {
					sb.Append(c);
					i++;
					continue;
				}
				// The whole gap: the white space before the break, the breaks and
				// bullets, and the white space after.
				while (sb.Length > 0 && char.IsWhiteSpace(sb[sb.Length - 1])) sb.Length--;
				bool bullet = false;
				while (i < text.Length && (char.IsWhiteSpace(text[i]) || text[i] == '\u2022')) {
					if (text[i] == '\u2022') bullet = true;
					i++;
				}
				if (sb.Length == 0 || i >= text.Length) continue;
				char before = sb[sb.Length - 1];
				bool pauses = before == '.' || before == '!' || before == '?' || before == ':' || before == ';' || before == ',';
				bool readsOn = !bullet && char.IsLower(text[i]);
				sb.Append(pauses || readsOn ? " " : ". ");
			}
			return sb.ToString();
		}

		// Trim, and close the gap a removed tag, key hint or icon leaves in
		// front of a comma ("Halt the use of this building , Disabled").
		private static string Tidy(string text) {
			text = text.Trim();
			if (text.IndexOf(" ,", System.StringComparison.Ordinal) >= 0) text = text.Replace(" ,", ",");
			// The same gap before a full stop that ends a sentence (a dropped key hint
			// before ". "), not one before a decimal or a dotted name.
			if (text.IndexOf(" . ", System.StringComparison.Ordinal) >= 0) text = text.Replace(" . ", ". ");
			if (text.EndsWith(" .", System.StringComparison.Ordinal)) text = text.Substring(0, text.Length - 2) + ".";
			return text;
		}

		// Characters that are never heard: control characters (TMP's empty fields give
		// \x00), invisible format characters (a zero-width space, a soft hyphen, a byte
		// order mark), and the private-use characters TextMeshPro leaves where a sprite
		// was. Left in, one between two spaces keeps them from collapsing into one.
		private static bool Unheard(char c) {
			if (c < 0x20) return c != '\n' && c != '\r' && c != '\t';
			if (c < 0xAD) return false;
			if (c >= '\uE000' && c <= '\uF8FF') return true;
			// The soft hyphen by name: older Unicode tables do not call it a format character.
			return c == '\u00AD' || c == '\uFFFC' || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format;
		}

		private static string StripControlChars(string text) {
			int i = 0;
			for (; i < text.Length; i++)
				if (Unheard(text[i])) break;
			if (i == text.Length) return text;

			var sb = new System.Text.StringBuilder(text.Length);
			if (i > 0) sb.Append(text, 0, i);
			for (; i < text.Length; i++)
				if (!Unheard(text[i])) sb.Append(text[i]);
			return sb.ToString();
		}
	}
}
