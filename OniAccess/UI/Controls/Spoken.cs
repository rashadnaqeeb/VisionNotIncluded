using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// What the game's live controls say, read from them at the moment of
	/// speaking: the text a control shows, the state the game shows for a toggle,
	/// a slider's value, and a control's tooltip. Nothing here is kept between
	/// calls. Game text is passed on as the game wrote it; the speech layer
	/// strips markup.
	/// </summary>
	public static class Spoken {
		// ---- text ----

		/// <summary>One text as the game shows it. The parsed text is what is on
		/// screen: <c>text</c> can still hold the prefab's placeholder after the
		/// game has set the label with <c>SetText</c>. A label the game has just
		/// written (or just made) has no parsed text of its own until its next
		/// layout, so one with changes pending is laid out first, whether or not
		/// it is active yet. Only a label that still parses to nothing falls back
		/// on <c>text</c>.</summary>
		public static string Text(LocText text) {
			if (text.havePropertiesChanged) text.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
			string parsed = text.GetParsedText();
			if (IsBlank(parsed)) {
				// Never laid out at all (made this frame, with nothing marked as changed).
				text.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
				parsed = text.GetParsedText();
			}
			return WithoutPlaceholders(IsBlank(parsed) ? text.text : parsed);
		}

		/// <summary>
		/// A parsed text without the characters TextMeshPro puts where it drew a
		/// picture (U+E000 to U+F8FF, one per sprite: the germ and freshness icons
		/// on a stored item) and the object replacement character, and without
		/// the null characters of a label it has not laid out. A voice reads them
		/// as stray symbols, and the speech filter cannot know what they stood
		/// for. The words are not changed.
		/// </summary>
		public static string WithoutPlaceholders(string text) {
			if (string.IsNullOrEmpty(text)) return text;
			int i = 0;
			while (i < text.Length && !IsPlaceholder(text[i])) i++;
			if (i == text.Length) return text;
			var sb = new StringBuilder(text.Length);
			foreach (char c in text)
				if (!IsPlaceholder(c)) sb.Append(c);
			return sb.ToString();
		}

		private static bool IsPlaceholder(char c) => (c >= '\uE000' && c <= '\uF8FF') || c == '\uFFFC' || c == '\0';

		/// <summary>The texts the game shows under one object, in its own order,
		/// joined with commas. Hidden and empty texts are left out.</summary>
		public static string Texts(Component root) {
			var texts = root.GetComponentsInChildren<LocText>(includeInactive: false);
			if (texts.Length == 1) return Text(texts[0]);
			var sb = new StringBuilder();
			foreach (var text in texts) {
				string line = Text(text);
				if (IsBlank(line)) continue;
				if (sb.Length > 0) sb.Append(", ");
				sb.Append(line);
			}
			return sb.ToString();
		}

		/// <summary>Whether a text has nothing to say: empty, white space, only
		/// zero-width and other format characters, which the game uses as
		/// placeholders, or only the null characters TextMeshPro gives for a label
		/// it has not laid out.</summary>
		public static bool IsBlank(string text) {
			if (string.IsNullOrEmpty(text)) return true;
			foreach (char c in text) {
				if (char.IsWhiteSpace(c) || char.IsControl(c)) continue;
				if (char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format) continue;
				return false;
			}
			return true;
		}

		// ---- state ----

		/// <summary>Whether the game shows a <c>KToggle</c> as on. Its picture is
		/// the truth where it has one: the game sets the picture's state without
		/// always setting <c>isOn</c>.</summary>
		public static bool IsOn(KToggle toggle) {
			var image = toggle.GetComponent<ImageToggleState>();
			return image != null ? image.GetIsActive() : toggle.isOn;
		}

		/// <summary>The words for "on" and "off".</summary>
		public static string OnOff(bool on) => on ? (string)STRINGS.ONIACCESS.STATES.ON : (string)STRINGS.ONIACCESS.STATES.OFF;

		/// <summary>The words for a condition that is met and one that is not.</summary>
		public static string Met(bool met) =>
			met ? (string)STRINGS.ONIACCESS.STATES.CONDITION_MET : (string)STRINGS.ONIACCESS.STATES.CONDITION_NOT_MET;

		/// <summary>
		/// The state a <c>MultiToggle</c> shows, in words. With four states (the
		/// receptacle and mutation panels) 0 is off, 1 selected, 2 disabled and 3
		/// selected and disabled. With two or three, 0 is off, the last is on and
		/// one between is mixed.
		/// </summary>
		public static string MultiToggleState(MultiToggle toggle) =>
			MultiToggleState(toggle.CurrentState, toggle.states != null ? toggle.states.Length : 2);

		/// <summary>The words for state <paramref name="state"/> of a toggle with <paramref name="count"/> states.</summary>
		internal static string MultiToggleState(int state, int count) {
			if (count == 4) {
				bool selected = state == 1 || state == 3;
				bool disabled = state == 2 || state == 3;
				if (selected && disabled) return STRINGS.ONIACCESS.STATES.SELECTED + ", " + STRINGS.ONIACCESS.STATES.DISABLED;
				if (selected) return STRINGS.ONIACCESS.STATES.SELECTED;
				if (disabled) return STRINGS.ONIACCESS.STATES.DISABLED;
				return STRINGS.ONIACCESS.STATES.OFF;
			}
			if (state <= 0) return STRINGS.ONIACCESS.STATES.OFF;
			if (state >= count - 1) return STRINGS.ONIACCESS.STATES.ON;
			return STRINGS.ONIACCESS.STATES.MIXED;
		}

		/// <summary>A slider's value where the game shows no text for it: a whole
		/// number, the game's percent format for a slider from 0 to at most 100,
		/// else one decimal. A maximum of 1 is not read as a percent: such a slider
		/// is as often a flow in kilograms.</summary>
		public static string SliderValue(Slider slider) {
			if (slider.wholeNumbers) return ((int)slider.value).ToString();
			if (slider.minValue >= 0f && slider.maxValue > 1f && slider.maxValue <= 100f)
				return GameUtil.GetFormattedPercent(slider.value);
			return slider.value.ToString("F1");
		}

		// ---- tooltips ----

		/// <summary>
		/// The tooltip the game shows for a control, cleaned for speech, or null
		/// when it has none. The tooltip is the first enabled one on the control's
		/// own object, then on its children, then on its parents. A disabled
		/// <c>ToolTip</c> is a prefab default the game switched off and often holds
		/// a missing-string key, so it is never read.
		/// </summary>
		public static string Tooltip(Component control) {
			var tooltip = EnabledTooltip(control.gameObject);
			return tooltip == null ? null : Tooltip(tooltip);
		}

		private static ToolTip EnabledTooltip(GameObject go) {
			var own = go.GetComponent<ToolTip>();
			if (own != null && own.enabled) return own;
			foreach (var child in go.GetComponentsInChildren<ToolTip>(includeInactive: false))
				if (child.enabled) return child;
			var above = go.GetComponentInParent<ToolTip>();
			return above != null && above.enabled ? above : null;
		}

		/// <summary>
		/// Everything one <c>ToolTip</c> says now, as sentences. A tooltip the game
		/// builds when the mouse comes over it is built first, so it is current.
		/// </summary>
		public static string Tooltip(ToolTip tooltip) {
			tooltip.RebuildDynamicTooltip();
			if (tooltip.multiStringCount == 0) return null;
			if (tooltip.multiStringCount == 1) {
				string single = CleanTooltip(tooltip.GetMultiString(0));
				return string.IsNullOrEmpty(single) ? null : single;
			}
			var sb = new StringBuilder();
			for (int i = 0; i < tooltip.multiStringCount; i++) {
				string entry = CleanTooltip(tooltip.GetMultiString(i));
				if (string.IsNullOrEmpty(entry)) continue;
				if (sb.Length > 0) {
					char last = sb[sb.Length - 1];
					if (last != '.' && last != '!' && last != '?') sb.Append('.');
					sb.Append(' ');
				}
				sb.Append(entry);
			}
			return sb.Length == 0 ? null : sb.ToString();
		}

		/// <summary>
		/// One tooltip entry with its layout turned into sentences, so a screen
		/// reader pauses between the fields: new lines and bullets become sentence
		/// breaks (<see cref="Speech.TextFilter.BreakLines"/>). The characters TextMeshPro puts in place of sprites (U+E000 to
		/// U+F8FF, and the object replacement character) are removed; a screen
		/// reader would read them as stray symbols. The words are not changed.
		/// </summary>
		public static string CleanTooltip(string text) {
			if (string.IsNullOrEmpty(text)) return text;

			text = WithoutPlaceholders(text);

			// The game separates a tooltip's fields with new lines and bullets,
			// which become pauses; a line wrapped in mid-sentence reads on.
			text = Speech.TextFilter.BreakLines(text);

			// Runs of spaces first, so an indented bullet line leaves no
			// gap that keeps the doubled breaks below from being found.
			while (text.Contains("  "))
				text = text.Replace("  ", " ");
			text = text.Replace("\t", " ");
			text = text.Replace(" ,", ",");
			text = text.TrimStart(' ', '.');
			while (text.Contains(". . "))
				text = text.Replace(". . ", ". ");
			text = text.Replace("..", ".");
			text = text.TrimEnd();

			return text;
		}
	}
}
