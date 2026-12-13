namespace OniAccess.Input {
	public class TextEditHelper {
		public bool IsEditing { get; private set; }
		/// <summary>
		/// True if the most recent edit ended via Escape (Cancel), false if via
		/// Enter (Confirm). Reset to false on each Begin(). Lets callers in
		/// onEnd distinguish confirm from cancel without having to peek at
		/// KButtonEvents themselves.
		/// </summary>
		public bool WasCancelled { get; private set; }
		// The helper that began the latest edit.
		private static TextEditHelper _latest;

		/// <summary>
		/// True while one of the mod's text edits has the keyboard: it has begun,
		/// has not ended, and its field is still focused. Keys that open a
		/// screen from anywhere (F12, ?) stand aside then, so that typed
		/// characters stay in the field.
		/// </summary>
		public static bool AnyEditing {
			get {
				if (_latest == null || !_latest.IsEditing) return false;
				var input = _latest._fieldAccessor();
				return input != null && input.isFocused;
			}
		}

		private string _cachedValue;
		private System.Func<KInputTextField> _fieldAccessor;
		private System.Action _onEnd;

		private string _lastText;
		private int _lastCaret;
		private int _lastAnchor;
		private bool _suppressNextDiff;

		public void Begin(KInputTextField field, System.Action onEnd = null) {
			_cachedValue = field.text;
			_fieldAccessor = () => field;
			_onEnd = onEnd;
			IsEditing = true;
			_latest = this;
			WasCancelled = false;
			field.ActivateInputField();
			Speech.SpeechPipeline.SpeakInterrupt($"{STRINGS.ONIACCESS.TEXT_EDIT.EDITING}, {field.text}");
			ResetBaseline(field);
		}

		public void Begin(System.Func<KInputTextField> accessor, string initialText = null, System.Action onEnd = null) {
			var field = accessor();
			if (field == null) return;
			// Bypassing the game's SetEditingState leaves field.text stale from the previous
			// edit session, so callers that know the current value (e.g. schedule.name) must
			// pass it here. Otherwise pressing Enter submits the wrong value to onEndEdit.
			_cachedValue = initialText ?? field.text;
			_fieldAccessor = accessor;
			_onEnd = onEnd;
			IsEditing = true;
			_latest = this;
			WasCancelled = false;
			field.gameObject.SetActive(true);
			field.text = _cachedValue;
			field.Select();
			field.ActivateInputField();
			Speech.SpeechPipeline.SpeakInterrupt($"{STRINGS.ONIACCESS.TEXT_EDIT.EDITING}, {_cachedValue}");
			ResetBaseline(field);
		}

		/// <summary>
		/// Call from the owner's Tick(). Returns true while editing (caller should
		/// block further input). Handles Enter to confirm, Ctrl+C/V (Command on Mac), Up/Down to
		/// re-read, and observes caret/text/selection changes to announce them.
		/// </summary>
		public bool HandleTick() {
			if (!IsEditing) return false;
			var field = _fieldAccessor?.Invoke();
			if (field == null) return true;

			bool clipboardHeld = InputUtil.CtrlCmdHeld();

			if (clipboardHeld && UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.C)) {
				int anchor = field.selectionAnchorPosition;
				int caret = field.caretPosition;
				string text = field.text;
				if (anchor != caret) {
					int start = System.Math.Min(anchor, caret);
					int len = System.Math.Abs(caret - anchor);
					UnityEngine.GUIUtility.systemCopyBuffer = text.Substring(start, len);
				} else {
					UnityEngine.GUIUtility.systemCopyBuffer = text;
				}
				Speech.SpeechPipeline.SpeakInterrupt((string)STRINGS.ONIACCESS.TEXT_EDIT.COPIED);
				return true;
			}

			if (clipboardHeld && UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.V)) {
				field.text = UnityEngine.GUIUtility.systemCopyBuffer;
				Speech.SpeechPipeline.SpeakInterrupt($"{STRINGS.ONIACCESS.TEXT_EDIT.PASTED}, {field.text}");
				ResetBaseline(field);
				return true;
			}

			if (UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.Return)) {
				Confirm();
				_onEnd?.Invoke();
				return true;
			}

			// Modified Up/Down belong to the field (Command+Up/Down jump to start and end on Mac).
			if (!InputUtil.AnyCtrlHeld() && !clipboardHeld
				&& (UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.UpArrow)
					|| UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.DownArrow))) {
				string text = field.text;
				if (string.IsNullOrEmpty(text)) {
					Speech.SpeechPipeline.SpeakInterrupt((string)STRINGS.ONIACCESS.TEXT_EDIT.BLANK);
				} else {
					Speech.SpeechPipeline.SpeakInterrupt(text);
				}
				ResetBaseline(field);
				return true;
			}

			if (_suppressNextDiff) {
				_suppressNextDiff = false;
				_lastText = field.text;
				_lastCaret = field.caretPosition;
				_lastAnchor = field.selectionAnchorPosition;
				return true;
			}

			// Ctrl+Left/Right (Option on Mac, see TMP_InputField_KeyPressed_Patch) move by word.
			DiffAndAnnounce(field, InputUtil.CtrlOptionHeld());
			return true;
		}

		/// <summary>
		/// Call from the owner's HandleKeyDown(). Returns true if the event was
		/// consumed (Escape to cancel).
		/// </summary>
		public bool HandleKeyDown(KButtonEvent e) {
			if (!IsEditing) return false;
			if (e.TryConsume(Action.Escape)) {
				Cancel();
				_onEnd?.Invoke();
				return true;
			}
			return false;
		}

		public void Confirm() {
			IsEditing = false;
			var field = _fieldAccessor?.Invoke();
			if (field != null) {
				field.DeactivateInputField();
			} else {
				Util.Log.Warn("TextEditHelper.Confirm: field accessor returned null, treating as cancel");
				Speech.SpeechPipeline.SpeakInterrupt($"{STRINGS.ONIACCESS.TEXT_EDIT.CANCELLED}, {_cachedValue}");
			}
		}

		public void Cancel() {
			IsEditing = false;
			WasCancelled = true;
			var field = _fieldAccessor?.Invoke();
			if (field != null) {
				field.text = _cachedValue;
				field.DeactivateInputField();
				Speech.SpeechPipeline.SpeakInterrupt($"{STRINGS.ONIACCESS.TEXT_EDIT.CANCELLED}, {field.text}");
			} else {
				Util.Log.Warn("TextEditHelper.Cancel: field accessor returned null");
				Speech.SpeechPipeline.SpeakInterrupt((string)STRINGS.ONIACCESS.TEXT_EDIT.CANCELLED);
			}
		}

		private void ResetBaseline(KInputTextField field) {
			_lastText = field.text;
			_lastCaret = field.caretPosition;
			_lastAnchor = field.selectionAnchorPosition;
			_suppressNextDiff = true;
		}

		private void DiffAndAnnounce(KInputTextField field, bool ctrlHeld) {
			string text = field.text;
			int caret = field.caretPosition;
			int anchor = field.selectionAnchorPosition;

			if (text == _lastText && caret == _lastCaret && anchor == _lastAnchor) {
				return;
			}

			if (text != _lastText) {
				int p = CommonPrefixLength(_lastText, text);
				int maxSuffix = System.Math.Min(_lastText.Length - p, text.Length - p);
				int s = CommonSuffixLength(_lastText, text, maxSuffix);
				int removedLen = _lastText.Length - p - s;
				int insertedLen = text.Length - p - s;
				if (removedLen > 0 && insertedLen == 0) {
					string removed = _lastText.Substring(p, removedLen);
					AnnounceDeletion(removed);
				}
				// insertion-only or replace: silent (typing rule; users review with Up/Down)
			} else {
				bool wasSelecting = _lastAnchor != _lastCaret;
				bool isSelecting = anchor != caret;
				if (isSelecting) {
					AnnounceSelectionChange(_lastAnchor, _lastCaret, anchor, caret, text);
				} else if (wasSelecting) {
					// Selection collapsed via plain arrow; announce where the caret landed
					AnnounceCharToRight(caret, text);
				} else {
					AnnounceCaretMove(caret, text, ctrlHeld);
				}
			}

			_lastText = text;
			_lastCaret = caret;
			_lastAnchor = anchor;
		}

		private static int CommonPrefixLength(string a, string b) {
			int n = System.Math.Min(a.Length, b.Length);
			int i = 0;
			while (i < n && a[i] == b[i]) i++;
			return i;
		}

		private static int CommonSuffixLength(string a, string b, int maxLen) {
			int i = 0;
			while (i < maxLen && a[a.Length - 1 - i] == b[b.Length - 1 - i]) i++;
			return i;
		}

		private static void AnnounceCaretMove(int newCaret, string text, bool ctrlHeld) {
			string toSpeak;
			if (ctrlHeld) {
				toSpeak = GetWordToRight(text, newCaret);
			} else if (newCaret >= text.Length) {
				toSpeak = (string)STRINGS.ONIACCESS.TEXT_EDIT.BLANK;
			} else {
				toSpeak = FormatChar(text[newCaret]);
			}
			Speech.SpeechPipeline.SpeakInterrupt(toSpeak);
		}

		private static void AnnounceCharToRight(int newCaret, string text) {
			string toSpeak = newCaret >= text.Length
				? (string)STRINGS.ONIACCESS.TEXT_EDIT.BLANK
				: FormatChar(text[newCaret]);
			Speech.SpeechPipeline.SpeakInterrupt(toSpeak);
		}

		private static void AnnounceDeletion(string removed) {
			Speech.SpeechPipeline.SpeakInterrupt(FormatSubstring(removed));
		}

		private static void AnnounceSelectionChange(int oldAnchor, int oldCaret, int newAnchor, int newCaret, string text) {
			string substr;
			if (oldAnchor == newAnchor) {
				int start = System.Math.Min(oldCaret, newCaret);
				int len = System.Math.Abs(newCaret - oldCaret);
				if (len == 0) return;
				substr = text.Substring(start, len);
			} else {
				int start = System.Math.Min(newAnchor, newCaret);
				int len = System.Math.Abs(newCaret - newAnchor);
				if (len == 0) return;
				substr = text.Substring(start, len);
			}
			Speech.SpeechPipeline.SpeakInterrupt(FormatSubstring(substr));
		}

		private static string FormatChar(char c) {
			return c == ' ' ? (string)STRINGS.ONIACCESS.TEXT_EDIT.SPACE : c.ToString();
		}

		private static string FormatSubstring(string s) {
			return s.Length == 1 ? FormatChar(s[0]) : s;
		}

		private static string GetWordToRight(string text, int caret) {
			int i = caret;
			while (i < text.Length && !char.IsLetterOrDigit(text[i])) i++;
			if (i >= text.Length) return (string)STRINGS.ONIACCESS.TEXT_EDIT.BLANK;
			int start = i;
			while (i < text.Length && char.IsLetterOrDigit(text[i])) i++;
			return text.Substring(start, i - start);
		}
	}
}
