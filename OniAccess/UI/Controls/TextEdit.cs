using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.Speech;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.UI.Controls {
	/// <summary>
	/// Typing into one of the game's own text fields. The field gets the real
	/// keyboard focus, so letters, the caret keys, selection and deletion are
	/// handled by the game's field exactly as for a sighted player, typed text
	/// goes through the input method editor, and the game's own end-of-edit
	/// listeners decide what the text does. The mod speaks: "Editing" and the
	/// text when the edit starts, the character or word at the caret when it
	/// moves, what a selection gained or lost, and what was deleted. Typing is
	/// silent; Up or Down reads the whole text.
	///
	/// While an edit runs, the keys of the screen under it are off: the edit is
	/// a screen of its own, on top of everything, with five keys. Enter confirms
	/// (the field is deactivated, so the game's end-of-edit runs), Escape puts
	/// the old text back and cancels, Up and Down read the text, and copy and
	/// paste use the clipboard. No other mod key is live: what is typed is text.
	///
	/// One edit at a time. The only state is the edit under way: a reference to
	/// the live field, the text to put back on Escape, and the text, caret and
	/// selection of the last frame, kept to tell what changed.
	/// </summary>
	public static class TextEdit {
		/// <summary>The keys of an edit under way.</summary>
		public static readonly InputCategory Category = new InputCategory("text_edit", () => STRINGS.ONIACCESS.KEY_CATEGORIES.TEXT_EDIT, inMenus: true);

		// The edit under way, or null.
		private sealed class Edit {
			public KInputTextField Field;
			public string Original; // the text as the game showed it when the edit began
			public string Restore;  // what Escape puts back: the same, as the field can read it
			public System.Action<bool> OnEnd;
			// Where focus was when the edit began (the field's line, on the screen under the edit).
			public ControlId Line;
			public Screen LineScreen;
			// Whether the field has had the keyboard since the edit began.
			public bool HadFocus;
		}

		private static Edit _edit;
		private static readonly TextChanges _changes = new TextChanges();

		/// <summary>Whether an edit is under way.</summary>
		public static bool Active => _edit != null;

		/// <summary>The edit as a screen. Called once per module load, from the common area's registration.</summary>
		public static void RegisterScreens() => ScreenManager.Register(new EditScreen());

		/// <summary>The edit keys. Called once per module load, from the common area's registration.</summary>
		public static void RegisterInput() {
			InputManager.Register("text.confirm", () => STRINGS.ONIACCESS.TEXT_EDIT.HELP_CONFIRM, Category, Confirm)
				.AddBinding(KeyCode.Return).AddBinding(KeyCode.KeypadEnter).Essential();
			InputManager.Register("text.cancel", () => STRINGS.ONIACCESS.TEXT_EDIT.HELP_CANCEL, Category, Cancel)
				.AddBinding(KeyCode.Escape).Essential();
			// With a modifier, Up and Down are the field's own (Command with them
			// goes to the start and the end of the text on a Mac).
			InputManager.Register("text.read", () => STRINGS.ONIACCESS.TEXT_EDIT.HELP_READ, Category, ReadAll)
				.AddBinding(KeyCode.UpArrow).AddBinding(KeyCode.DownArrow);
			// The clipboard keys are Command on a Mac, as everywhere there.
			InputManager.Register("text.copy", () => STRINGS.ONIACCESS.TEXT_EDIT.HELP_COPY, Category, Copy)
				.AddBinding(new KeyboardBinding(KeyCode.C, ctrl: !InputUtil.IsMac, cmd: InputUtil.IsMac));
			InputManager.Register("text.paste", () => STRINGS.ONIACCESS.TEXT_EDIT.HELP_PASTE, Category, Paste)
				.AddBinding(new KeyboardBinding(KeyCode.V, ctrl: !InputUtil.IsMac, cmd: InputUtil.IsMac));
		}

		/// <summary>
		/// Start editing a field. <paramref name="onEnd"/> is told how the edit
		/// ended: true for Enter, false for Escape or a field that went away.
		///
		/// Pass <paramref name="currentText"/> for a field the game normally puts
		/// into edit mode itself (a name that becomes a field when clicked): the
		/// field is then shown and given this text first, because its own text is
		/// left over from its last edit and Enter would submit that.
		///
		/// False when the field cannot be used, or an edit is already under way.
		/// </summary>
		public static bool Begin(KInputTextField field, System.Action<bool> onEnd = null, string currentText = null) {
			if (Active) return false;
			if (currentText != null) {
				field.gameObject.SetActive(true);
				field.text = currentText;
				field.Select();
			}
			if (!Press.Enabled(field)) {
				Press.Refused();
				return false;
			}
			var edit = new Edit { Field = field, Original = field.text };
			// A number field the game writes its units into ("1000 g") cannot read its own
			// text back: on any end of the edit, Enter, Escape or the game's own, it parses
			// the text, fails, and applies its stale number (often 0) to the setting. So the
			// edit starts from the bare number, which the field parses to the value it shows.
			// The player hears the text as the game showed it.
			if (field.GetComponentInParent<KNumberInputField>() is KNumberInputField number && number.field == field) {
				string bare = BareNumber(field.text);
				if (bare != null && bare != field.text) field.text = bare;
			}
			edit.Restore = field.text;
			edit.OnEnd = onEnd;
			edit.Line = Navigation.FocusedIdentity as ControlId;
			edit.LineScreen = ScreenManager.Current;
			_edit = edit;
			field.ActivateInputField();
			Tts.Speak(WithText(STRINGS.ONIACCESS.TEXT_EDIT.EDITING, _edit.Original), SpeechKind.KeyAnswer);
			Baseline();
			return true;
		}

		/// <summary>Every frame, from the common area's tick: say what changed in
		/// the field, and notice an edit that ended without the mod's keys.</summary>
		public static void Tick() {
			if (!Active) return;
			if (_edit.Field == null) {
				// The game destroyed the field under the edit: the game's doing, so queued.
				Log.Warn("TextEdit: the field went away during an edit; treated as cancelled");
				Tts.Speak(WithText(STRINGS.ONIACCESS.TEXT_EDIT.CANCELLED, _edit.Original), SpeechKind.LiveChange);
				BackQuietly();
				Finish(confirmed: false);
				return;
			}
			if (!ModToggle.IsEnabled) {
				Reset();
				return;
			}
			if (_edit.Field.isFocused) {
				if (!_edit.HadFocus) {
					// The field has just taken the keyboard, and with it selected all
					// its text: that is not the player's doing, and is not read out.
					_edit.HadFocus = true;
					Baseline();
					return;
				}
			} else if (_edit.HadFocus) {
				// The field let go by itself: its own Enter or Escape reached it
				// before the mod's keys did, or the game deactivated it.
				bool cancelled = _edit.Field.wasCanceled;
				if (cancelled) {
					Tts.Speak(WithText(STRINGS.ONIACCESS.TEXT_EDIT.CANCELLED, _edit.Original), SpeechKind.KeyAnswer);
					BackQuietly();
				}
				Finish(confirmed: !cancelled);
				return;
			}
			// The key that moves by a word: Ctrl, or Option on a Mac (see
			// TMP_InputField_KeyPressed_Patch). Only the wording depends on it.
			bool byWord = InputUtil.IsMac ? KeyboardBinding.AltHeld : KeyboardBinding.CtrlHeld;
			string say = _changes.Observe(_edit.Field.text, _edit.Field.caretPosition, _edit.Field.selectionAnchorPosition, byWord);
			if (say != null) Tts.Speak(say, SpeechKind.KeyAnswer);
		}

#if DEBUG
		/// <summary>Type characters into the field being edited, each as the key event the
		/// keyboard would send it, so the field's own limits and listeners apply. For the dev
		/// server, whose injected text otherwise reaches only the type-ahead search. False when
		/// no edit is under way.</summary>
		public static bool DevType(string chars) {
			if (_edit?.Field == null) return false;
			foreach (char c in chars) _edit.Field.ProcessEvent(new Event { type = EventType.KeyDown, character = c });
			_edit.Field.ForceLabelUpdate();
			return true;
		}
#endif

		/// <summary>End any edit without a word (module unload, the mod switched off).</summary>
		public static void Reset() {
			if (!Active) return;
			Finish(confirmed: false, deactivate: _edit.Field, tell: false);
		}

		// A cancelled edit has said the line's text with "Cancelled": focus goes back to the
		// line without reading it again. A confirmed one says nothing of its own, and the line
		// is read with its new text when focus comes back to it.
		private static void BackQuietly() {
			if (_edit.Line != null && _edit.LineScreen != null) Navigation.FocusNode(_edit.Line, quiet: true, on: _edit.LineScreen);
		}

		private static void Confirm() {
			if (_edit?.Field == null) return; // Tick ends an edit whose field is gone
			var field = _edit.Field;
			Finish(confirmed: true, deactivate: field);
		}

		private static void Cancel() {
			if (_edit?.Field == null) return;
			var field = _edit.Field;
			field.text = _edit.Restore;
			// The text as the game showed it: a number field's units are back once the game
			// takes the edit's end.
			Tts.Speak(WithText(STRINGS.ONIACCESS.TEXT_EDIT.CANCELLED, _edit.Original), SpeechKind.KeyAnswer);
			BackQuietly();
			Finish(confirmed: false, deactivate: field);
		}

		private static void ReadAll() {
			if (_edit?.Field == null) return;
			string text = _edit.Field.text;
			Tts.Speak(string.IsNullOrEmpty(text) ? (string)STRINGS.ONIACCESS.TEXT_EDIT.BLANK : text, SpeechKind.KeyAnswer);
			Baseline();
		}

		private static void Copy() {
			if (_edit?.Field == null) return;
			int anchor = _edit.Field.selectionAnchorPosition;
			int caret = _edit.Field.caretPosition;
			string text = _edit.Field.text;
			GUIUtility.systemCopyBuffer = anchor != caret
				? text.Substring(System.Math.Min(anchor, caret), System.Math.Abs(caret - anchor))
				: text;
			Tts.Speak(STRINGS.ONIACCESS.TEXT_EDIT.COPIED, SpeechKind.KeyAnswer);
		}

		private static void Paste() {
			if (_edit?.Field == null) return;
			_edit.Field.text = GUIUtility.systemCopyBuffer;
			Tts.Speak(WithText(STRINGS.ONIACCESS.TEXT_EDIT.PASTED, _edit.Field.text), SpeechKind.KeyAnswer);
			Baseline();
		}

		// The edit is over: forget it first, so nothing the game's end-of-edit
		// listeners do can come back into an edit that is ending, then let the
		// field go, then tell the caller. The edit's screen leaves the stack on
		// the screen manager's next look, in this same frame, and the screen under
		// it comes back with what the caller changed already in place.
		private static void Finish(bool confirmed, KInputTextField deactivate = null, bool tell = true) {
			var edit = _edit;
			_edit = null;
			if (deactivate != null) deactivate.DeactivateInputField();
			// However the edit ended (the mod's Enter or Escape, the field's own, the game).
			if (edit.Field != null) Press.Unselect(edit.Field);
			if (tell) edit.OnEnd?.Invoke(confirmed);
		}

		// What the next change is measured against. The frame after it is not
		// compared: the field settles its caret and selection then (on taking
		// the focus, after a paste), and that is not the player's doing.
		private static void Baseline() =>
			_changes.Baseline(_edit.Field.text, _edit.Field.caretPosition, _edit.Field.selectionAnchorPosition);

		/// <summary>
		/// What changed in a field from one frame to the next, and what that says.
		/// It holds the text, caret and selection of the last frame and nothing
		/// else, and has no game or Unity type, so the offline tests drive it.
		///
		/// - A deletion says what went; typing and replacing are silent.
		/// - A selection that grew or shrank says the text gained or lost.
		/// - A caret that moved says the character to its right, or the word when
		///   it moved by a word.
		/// - After the text changed, the field moves its caret and gives up its
		///   selection over the next frames (it reports them from the laid-out
		///   text, a frame or two behind the text itself). Those moves are the
		///   edit's own, not a key of the player's, and say nothing: without this
		///   a character typed over a selection was answered with "blank".
		/// </summary>
		internal sealed class TextChanges {
			// Frames after a change of the text in which the caret and the selection settle.
			private const int SettleFrames = 2;

			private string _text;
			private int _caret;
			private int _anchor;
			private int _skip;    // frames in which nothing is compared
			private int _settle;  // frames in which a caret or selection move says nothing

			/// <summary>Start afresh from this state; the next frame is not compared.</summary>
			public void Baseline(string text, int caret, int anchor) {
				Keep(text, caret, anchor);
				_skip = 1;
				_settle = 0;
			}

			/// <summary>This frame's state: what to say, or null.</summary>
			public string Observe(string text, int caret, int anchor, bool byWord) {
				if (_skip > 0) {
					_skip--;
					Keep(text, caret, anchor);
					return null;
				}
				string say = null;
				if (text != _text) {
					say = Changed(_text, text, _anchor, _caret);
					_settle = SettleFrames;
				} else if (caret == _caret && anchor == _anchor) {
					if (_settle > 0) _settle--;
					return null;
				} else if (_settle > 0) {
					_settle--;
				} else if (anchor != caret) {
					say = SelectionChange(_anchor, _caret, anchor, caret, text);
				} else if (_anchor != _caret) {
					say = CharAt(text, caret); // a selection collapsed: where the caret landed
				} else {
					say = byWord ? WordAt(text, caret) : CharAt(text, caret);
				}
				Keep(text, caret, anchor);
				return say;
			}

			private void Keep(string text, int caret, int anchor) {
				_text = text;
				_caret = caret;
				_anchor = anchor;
			}
		}

		// ---- what a change says; no game or Unity type below, so the offline tests cover it ----

		/// <summary>
		/// What a change of the text says: what was deleted, or null for typing
		/// and for a replacement. With a selection before the change
		/// (<paramref name="anchor"/> differs from <paramref name="caret"/>) the
		/// change happened to the selection: deleted, it is what is said; typed
		/// over, nothing is. Comparing the texts alone cannot tell those apart:
		/// "27" selected and 7 typed leaves "7", which looks like the 2 deleted.
		/// </summary>
		internal static string Changed(string before, string after, int anchor, int caret) {
			int start = System.Math.Min(anchor, caret);
			int length = System.Math.Abs(caret - anchor);
			if (length == 0 || start + length > before.Length) return Removed(before, after);
			return after.Length == before.Length - length ? Run(before.Substring(start, length)) : null;
		}

		/// <summary>What was deleted between two texts, or null when the change
		/// was not a plain deletion (typing, a replacement).</summary>
		internal static string Removed(string before, string after) {
			int prefix = 0;
			int shorter = System.Math.Min(before.Length, after.Length);
			while (prefix < shorter && before[prefix] == after[prefix]) prefix++;
			int suffix = 0;
			while (suffix < shorter - prefix && before[before.Length - 1 - suffix] == after[after.Length - 1 - suffix]) suffix++;
			int removed = before.Length - prefix - suffix;
			int inserted = after.Length - prefix - suffix;
			return removed > 0 && inserted == 0 ? Run(before.Substring(prefix, removed)) : null;
		}

		/// <summary>The text a selection gained or lost when it changed, or null
		/// when it did not change in size.</summary>
		internal static string SelectionChange(int oldAnchor, int oldCaret, int anchor, int caret, string text) {
			int from = oldAnchor == anchor ? oldCaret : anchor;
			int length = System.Math.Abs(caret - from);
			return length == 0 ? null : Run(text.Substring(System.Math.Min(from, caret), length));
		}

		/// <summary>The character to the right of the caret: "space" for a space, "blank" at the end.</summary>
		internal static string CharAt(string text, int caret) =>
			caret >= text.Length ? (string)STRINGS.ONIACCESS.TEXT_EDIT.BLANK : Char(text[caret]);

		/// <summary>The word to the right of the caret, or "blank" when there is none.</summary>
		internal static string WordAt(string text, int caret) {
			int i = caret;
			while (i < text.Length && !char.IsLetterOrDigit(text[i])) i++;
			if (i >= text.Length) return STRINGS.ONIACCESS.TEXT_EDIT.BLANK;
			int start = i;
			while (i < text.Length && char.IsLetterOrDigit(text[i])) i++;
			return text.Substring(start, i - start);
		}

		/// <summary>
		/// The number a number field's text starts with, as the field writes it ("1000" of
		/// "1000 g", "-5.5" of "-5.5 °C"), or null when the text does not start with one.
		/// Grouping commas and the decimal point are kept, as the field's parse takes them.
		/// </summary>
		internal static string BareNumber(string text) {
			if (string.IsNullOrEmpty(text)) return null;
			int start = 0;
			while (start < text.Length && char.IsWhiteSpace(text[start])) start++;
			int i = start;
			if (i < text.Length && (text[i] == '-' || text[i] == '+')) i++;
			int digits = 0;
			while (i < text.Length && (char.IsDigit(text[i]) || text[i] == '.' || text[i] == ',')) {
				if (char.IsDigit(text[i])) digits++;
				i++;
			}
			if (digits == 0) return null;
			return text.Substring(start, i - start).TrimEnd('.', ',');
		}

		/// <summary>A word about the edit and the field's text after it ("Editing, abc"). With
		/// no text, the word alone: no comma left hanging.</summary>
		internal static string WithText(string word, string text) =>
			string.IsNullOrEmpty(text) ? word : word + ", " + text;

		private static string Char(char c) => c == ' ' ? (string)STRINGS.ONIACCESS.TEXT_EDIT.SPACE : c.ToString();

		private static string Run(string s) => s.Length == 1 ? Char(s[0]) : s;

		/// <summary>
		/// The edit as a screen, on top of every other while an edit runs. It has
		/// no content and no name. It holds the edit's keys and takes every other
		/// key away, and when it leaves, focus is back where it was: on the field's
		/// line, which is read again with its new text.
		/// </summary>
		private sealed class EditScreen: Screen {
			private static readonly InputCategory[] Keys = { Category };

			public override string Key => "text.edit";
			public override bool IsActive() => Active;
			public override int Layer => Layers.Overlay;
			public override IReadOnlyList<InputCategory> InputCategories => Keys;
			public override bool AllowsTypeahead => false;
			// What is typed is text: the settings key and the help key are not live in a field.
			public override bool BlocksGlobalKeys => true;
		}
	}
}
