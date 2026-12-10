using System.Collections.Generic;
using OniAccess.Screens;
using UnityEngine;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Input {
	/// <summary>
	/// The registry of the mod's keys and their per-frame poll, ticked from the
	/// module's Tick. Actions live in categories (<see cref="InputCategory"/>):
	/// each frame the live categories are the union of every active screen's
	/// declared list, walked focus-first (the focused screen's deepest child down
	/// to the base screen) so a deeper screen's categories take priority, until
	/// an <see cref="Screen.Exclusive"/> screen, which blocks everything below
	/// it; plus Global. A screen claims only its own categories and lets lower
	/// screens' categories pass through. An identical chord in two live
	/// categories resolves to the higher-priority one.
	///
	/// The game keeps its own hotkeys: the mod takes only the keys that are live
	/// right now. <see cref="ModInputRouter"/>, which sits in the game's input
	/// tree, asks <see cref="Claims"/> for each key the game is about to act on.
	///
	/// UI presses go to the navigator; every other category fires its handler.
	/// </summary>
	public static class InputManager {
		private static readonly List<InputAction> _actions = new List<InputAction>();
		public static IReadOnlyList<InputAction> Actions => _actions;

		/// <summary>The navigator's entry for a UI press. Answers whether it took the press.</summary>
		public static System.Func<InputAction, bool> UiDispatch;

		/// <summary>Whether the player is typing in one of the game's text fields:
		/// the mod's keys stand down, and the keys reach the field.</summary>
		public static System.Func<bool> TypingInGameField;

		/// <summary>Whether typed keys are the mod's right now (the type-ahead
		/// search of a focused menu), so the game must not act on them. While it
		/// holds, a bare letter is search text: no action bound to a bare letter
		/// fires, as when the search itself had bound it. Every other key that
		/// types a character joins a search that is under way, unless a mod action
		/// is live on it: then the action has the key, and its character never
		/// reaches the search.</summary>
		public static System.Func<bool> TakesTypedText;

		/// <summary>Whether an input method is composing: every key is the input
		/// method's then (Space picks a candidate), and no action but the always-live
		/// ones fires. Set by the navigation layer; null for never.</summary>
		public static System.Func<bool> Composing;

		/// <summary>Whether a type-ahead search is under way. Space and Backspace are
		/// then part of the search text, and no action bound to bare Space or
		/// Backspace fires. Without a search they are ordinary keys.</summary>
		public static System.Func<bool> Searching;

		/// <summary>Register a key: its id, its help line (a function, read when
		/// spoken: <c>() =&gt; STRINGS.ONIACCESS.HELP.X</c>), its category and its handler.</summary>
		public static InputAction Register(string key, System.Func<string> label, InputCategory category, System.Action onPerformed = null) {
			if (_closed) throw new System.InvalidOperationException("input action '" + key + "' registered too late: register keys in the area's RegisterInput, so each gets its saved binding");
			for (int i = 0; i < _actions.Count; i++)
				if (_actions[i].Key == key) throw new System.ArgumentException("input action registered twice: " + key);
			var action = new InputAction(key, label, category);
			if (onPerformed != null) action.Performed += onPerformed;
			_actions.Add(action);
			return action;
		}

		private static bool _closed;

		/// <summary>No key may register from here on. Called once every area has
		/// registered its keys and each has its binding setting: a key registered
		/// later would have none, so a rebind of it would be lost at the next launch
		/// without a word.</summary>
		public static void CloseRegistration() => _closed = true;

		public static InputAction Find(string key) {
			for (int i = 0; i < _actions.Count; i++)
				if (_actions[i].Key == key) return _actions[i];
			return null;
		}

		/// <summary>The name of the first key an action has now ("Enter"), for a
		/// line that tells the player what to press: a mod key can be rebound, so
		/// no text names one as a fixed key. The game's word for "unbound" when it
		/// has none.</summary>
		public static string KeyOf(string actionKey) {
			var action = Find(actionKey);
			if (action == null) throw new System.ArgumentException("no such input action: " + actionKey);
			return action.Bindings.Count == 0 ? (string)STRINGS.ONIACCESS.KEY_BINDINGS.UNBOUND : action.Bindings[0].DisplayName;
		}

		// The frame's live state, rebuilt at the top of Tick.
		private static readonly List<Screen> _screens = new List<Screen>();
		private static readonly List<InputCategory> _activeCats = new List<InputCategory>();
		private static readonly HashSet<InputBinding> _live = new HashSet<InputBinding>();
		private static readonly List<KeyboardBinding> _liveKeys = new List<KeyboardBinding>();
		private static readonly Dictionary<string, int> _chordRank = new Dictionary<string, int>();

		/// <summary>Whether an exclusive screen is up: a menu that owns the keyboard,
		/// so no key reaches the game's hotkeys.</summary>
		public static bool Exclusive { get; private set; }

		/// <summary>The categories live this frame, highest priority first.</summary>
		public static IReadOnlyList<InputCategory> LiveCategories => _activeCats;

		/// <summary>Whether a binding would fire its action this frame: its category
		/// is live and no higher claim has taken the combo.</summary>
		public static bool IsLive(InputBinding binding) => _live.Contains(binding);

		/// <summary>Why the mod's keys other than the on and off key are not live
		/// this frame, or null when they are. For the dev server's state route.</summary>
		public static string StandDownReason() {
			if (!ModToggle.IsEnabled) return "the mod is switched off";
			if (Mod.CrashDialogUp) return "the game's crash dialog is up; the host reads it";
			if (TypingInGameField != null && TypingInGameField()) return "typing in a game text field";
			ScreenManager.FocusedFirst(_screens);
			if (_screens.Count > 0 && _screens[0].CapturesRawInput) return "screen " + _screens[0].Key + " takes the raw keyboard";
			return null;
		}

		/// <summary>Whether the action with this key is held through a live binding,
		/// for per-frame polling (a cursor moving while an arrow is held). A held key
		/// stops counting the moment a higher claim takes the chord.</summary>
		public static bool Held(string key) {
			var action = Find(key);
			return action != null && HeldLive(action);
		}

		private static bool JustPressedLive(InputAction a) {
			for (int i = 0; i < a.Bindings.Count; i++)
				if (_live.Contains(a.Bindings[i]) && a.Bindings[i].JustPressed()) return true;
			return false;
		}

		private static bool HeldLive(InputAction a) {
			for (int i = 0; i < a.Bindings.Count; i++)
				if (_live.Contains(a.Bindings[i]) && a.Bindings[i].Held()) return true;
			return false;
		}

		/// <summary>Whether the key the game sees as <paramref name="key"/> with these
		/// modifiers is one of the mod's once the menus are closed: the keys live
		/// everywhere and those of the screens up that do not own the keyboard (the
		/// map, a tool over it). A menu's own keys and its type-ahead letters do not
		/// count: they last only while the menu is open.</summary>
		public static bool ClaimsOutsideMenus(KeyCode key, bool ctrl, bool shift, bool alt) {
			var cats = new List<InputCategory> { InputCategory.Always, InputCategory.Global };
			var screens = new List<Screen>();
			ScreenManager.FocusedFirst(screens);
			foreach (var screen in screens) {
				if (screen.Exclusive || screen.CapturesRawInput) continue;
				foreach (var cat in screen.InputCategories) if (!cats.Contains(cat)) cats.Add(cat);
			}
			foreach (var action in _actions) {
				if (!cats.Contains(action.Category) || action.Yielding) continue;
				foreach (var binding in action.Bindings)
					if (binding is KeyboardBinding k && k.IsGameChord(key, ctrl, shift, alt)) return true;
			}
			return false;
		}

		/// <summary>Whether the key the game sees as <paramref name="key"/> with
		/// these modifiers is one of the mod's right now.</summary>
		public static bool Claims(KeyCode key, bool ctrl, bool shift, bool alt) {
			for (int i = 0; i < _liveKeys.Count; i++)
				if (_liveKeys[i].IsGameChord(key, ctrl, shift, alt)) return true;
			if (ctrl || alt || TakesTypedText == null || !TakesTypedText()) return false;
			if (IsTextKey(key)) return true;
			// Any other key that types a character joins a search that is under way.
			return TypesCharacter(key) && Searching != null && Searching();
		}

		// Keys the type-ahead owns whenever a menu takes typed text: the letters,
		// which start a search, and the keys a search has always edited with.
		private static bool IsTextKey(KeyCode key) =>
			(key >= KeyCode.A && key <= KeyCode.Z) || (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
			|| (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9) || key == KeyCode.Space || key == KeyCode.Backspace
			|| key == KeyCode.Minus || key == KeyCode.Period || key == KeyCode.Comma || key == KeyCode.Quote;

		// Keys that type a character: Unity numbers the main block as the
		// characters themselves (Space to Tilde), and the number pad's digits and
		// signs follow in a block of their own.
		private static bool TypesCharacter(KeyCode key) =>
			(key >= KeyCode.Space && key <= KeyCode.Tilde)
			|| (key >= KeyCode.Keypad0 && key <= KeyCode.KeypadPlus) || key == KeyCode.KeypadEquals;

		// Whether a key that types a character is down this frame and a mod action
		// is live on it (0 to 5 on the priorities table, Backslash on the details
		// screen). Letters never get here: a letter with a mod action on it is not
		// live while a menu takes typed text, and neither are Space and Backspace
		// while a search runs.
		private static bool LiveKeyTyped() {
			for (int i = 0; i < _liveKeys.Count; i++) {
				var k = _liveKeys[i];
				if (k.Ctrl || k.Alt || k.Cmd || !TypesCharacter(k.Key)) continue;
				if (IsDown(k)) return true;
			}
			return false;
		}

		/// <summary>Whether a binding's key is down with its modifiers. A seam: the
		/// offline tests have no keyboard.</summary>
		internal static System.Func<KeyboardBinding, bool> IsDown = LiveIsDown;

		private static bool LiveIsDown(KeyboardBinding binding) => binding.JustPressed() || binding.Held();

		/// <summary>The start of a frame: this frame's typed characters, then which
		/// keys are live. A mod action that is live on a key that types a character
		/// has that key: the action acts, and what the key typed is withheld from
		/// the typed text, so the type-ahead never sees it and need not ask.</summary>
		internal static void BeginFrame() {
			TypedText.Tick(); // before any handler may spend a character
			RebuildLive();
			if (LiveKeyTyped()) TypedText.SpendKey();
		}

		/// <summary>The actions that have a live key this frame, in priority order:
		/// what the context help lists.</summary>
		public static void LiveActions(List<InputAction> into) {
			into.Clear();
			for (int rank = 0; rank < _activeCats.Count; rank++) {
				for (int i = 0; i < _actions.Count; i++) {
					var a = _actions[i];
					if (a.Category != _activeCats[rank] || a.Yielding) continue;
					for (int j = 0; j < a.Bindings.Count; j++) {
						if (!_live.Contains(a.Bindings[j])) continue;
						into.Add(a);
						break;
					}
				}
			}
		}

		// Live categories: Always; then, with the mod on and the keyboard not in a
		// text field, the union of every active screen's declaration, walked
		// focus-first, stopping at the first exclusive screen; then Global, unless
		// the focused screen is one the player types into. Then
		// walk the categories in priority order marking bindings live, shadowing
		// any identical chord already claimed by a higher category.
		internal static void RebuildLive() {
			_activeCats.Clear();
			Exclusive = false;
			_activeCats.Add(InputCategory.Always);
			// While the game's crash dialog is up the host reads it and has the keys.
			if (ModToggle.IsEnabled && !Mod.CrashDialogUp && !(TypingInGameField != null && TypingInGameField())) {
				ScreenManager.FocusedFirst(_screens);
				bool raw = _screens.Count > 0 && _screens[0].CapturesRawInput;
				if (!raw) {
					for (int s = 0; s < _screens.Count; s++) {
						var cats = _screens[s].InputCategories;
						for (int c = 0; c < cats.Count; c++)
							if (!_activeCats.Contains(cats[c])) _activeCats.Add(cats[c]);
						if (_screens[s].Exclusive) {
							Exclusive = true;
							break;
						}
					}
					// Global keys are off while the focused screen is one the player types into.
					bool typingScreen = _screens.Count > 0 && _screens[0].BlocksGlobalKeys;
					if (typingScreen) _activeCats.Remove(InputCategory.Global);
					else if (!_activeCats.Contains(InputCategory.Global)) _activeCats.Add(InputCategory.Global);
				}
			}

			_live.Clear();
			_liveKeys.Clear();
			_chordRank.Clear();
			bool typing = TakesTypedText != null && TakesTypedText();
			bool searching = typing && Searching != null && Searching();
			for (int rank = 0; rank < _activeCats.Count; rank++) {
				var cat = _activeCats[rank];
				for (int i = 0; i < _actions.Count; i++) {
					var a = _actions[i];
					if (a.Category != cat || a.Yielding) continue;
					for (int j = 0; j < a.Bindings.Count; j++) {
						var b = a.Bindings[j];
						if (typing && IsSearchText(b, searching)) continue; // the search has the key
						if (_chordRank.TryGetValue(b.Chord, out int owner)) {
							if (owner < rank) continue; // shadowed by a higher category
						} else {
							_chordRank[b.Chord] = rank;
						}
						_live.Add(b);
						if (b is KeyboardBinding k) _liveKeys.Add(k);
					}
				}
			}
		}

		// A bare letter is search text while a menu's type-ahead takes typed text;
		// bare Space and Backspace only once a search is under way.
		private static bool IsSearchText(InputBinding binding, bool searching) {
			if (!(binding is KeyboardBinding k) || k.Ctrl || k.Shift || k.Alt || k.Cmd) return false;
			if (k.Key >= KeyCode.A && k.Key <= KeyCode.Z) return true;
			return searching && (k.Key == KeyCode.Space || k.Key == KeyCode.Backspace);
		}

		// The most held time one frame may count towards a key repeat, in seconds.
		private const float MaxRepeatStep = 0.1f;

		public static void Tick() {
			BeginFrame();
			if (Captured()) return;

			// Repeat while held: fire once, pause, then repeat, at the player's own
			// keyboard delay and rate. The pause is counted in held time, a frame at
			// a time, and one frame counts for at most MaxRepeatStep: a single long
			// frame (a screen that is slow to build on the very press being handled)
			// must not look like the key was held that long and fire a repeat the
			// player never asked for.
			float step = Mathf.Min(Time.unscaledDeltaTime, MaxRepeatStep);
			float initialDelay = OsKeyboard.InitialDelay;
			float repeatInterval = OsKeyboard.RepeatInterval;
			bool composing = Composing != null && Composing();
			for (int i = 0; i < _actions.Count; i++) {
				var action = _actions[i];
				bool held = HeldLive(action);

				bool fire = false;
				if (JustPressedLive(action)) {
					fire = true;
					action.RepeatArmed = true;
					action.RepeatCountdown = initialDelay;
				} else if (action.Repeats && held && action.RepeatArmed) {
					// Held past the delay. RepeatArmed means only an action that was
					// pressed in this hold repeats, not one that became held because a
					// shared key's modifier was released (letting go of Shift while
					// holding Tab must not fire a forward Tab).
					action.RepeatCountdown -= step;
					if (action.RepeatCountdown <= 0f) {
						fire = true;
						action.RepeatCountdown = repeatInterval;
					}
				}
				if (!held) action.RepeatArmed = false;

				if (!fire) continue;
				if (composing && action.Category != InputCategory.Always) continue;
				Speech.SpeechManager.KeyPressed();
				bool consumed = action.Category == InputCategory.UI && UiDispatch != null && UiDispatch(action);
				if (!consumed) action.InvokePerformed();
			}
		}

		/// <summary>Forget every action and hook. Called from the module's Dispose.</summary>
		public static void Reset() {
			_actions.Clear();
			_closed = false;
			_screens.Clear();
			_activeCats.Clear();
			_live.Clear();
			_liveKeys.Clear();
			_chordRank.Clear();
			Exclusive = false;
			UiDispatch = null;
			TypingInGameField = null;
			TakesTypedText = null;
			Searching = null;
			Composing = null;
			IsDown = LiveIsDown;
			_capture = null;
			KeyPressedNow = UnityEngine.Input.GetKeyDown;
			WithHeldModifiers = LiveWithHeldModifiers;
		}

		// ---- capturing the next key ----

		private static System.Action<KeyboardBinding> _capture;

		/// <summary>Whether a capture is waiting for a key.</summary>
		public static bool Capturing => _capture != null;

		/// <summary>
		/// Hand the next key the player presses, with the modifiers held, to
		/// <paramref name="onKey"/>, once; no action fires on it. Every key a
		/// combination can be made of counts (the main block, the number pad, the
		/// arrows and the keys above them, the function keys), but not a modifier on
		/// its own, and not Escape, which stays a key of its own so the capture can
		/// be cancelled. The key that asked for the capture is not taken: the
		/// capture starts with the next frame's keys. For a key bindings row; a
		/// registered key cannot stand for "any key".
		/// </summary>
		public static void CaptureNext(System.Action<KeyboardBinding> onKey) => _capture = onKey;

		/// <summary>Drop a capture that is waiting.</summary>
		public static void StopCapture() => _capture = null;

		/// <summary>Whether a key went down this frame. Injectable for offline testing.</summary>
		internal static System.Func<KeyCode, bool> KeyPressedNow = UnityEngine.Input.GetKeyDown;

		/// <summary>The key with the modifiers held now. Injectable for offline testing.</summary>
		internal static System.Func<KeyCode, KeyboardBinding> WithHeldModifiers = LiveWithHeldModifiers;

		private static KeyboardBinding LiveWithHeldModifiers(KeyCode key) =>
			new KeyboardBinding(key, KeyboardBinding.CtrlHeld, KeyboardBinding.ShiftHeld, KeyboardBinding.AltHeld, KeyboardBinding.CmdHeld);

		private static readonly KeyCode[] Capturable = MakeCapturable();

		private static KeyCode[] MakeCapturable() {
			var keys = new List<KeyCode>();
			foreach (KeyCode key in System.Enum.GetValues(typeof(KeyCode))) {
				if (key == KeyCode.Escape || key == KeyCode.None) continue;
				if ((int)key > (int)KeyCode.F15) continue; // modifiers, lock keys, mouse and joystick buttons
				if (!keys.Contains(key)) keys.Add(key);
			}
			return keys.ToArray();
		}

		// A waiting capture takes the frame's first capturable key, and with it the
		// frame: no action fires on that key.
		internal static bool Captured() {
			var onKey = _capture;
			if (onKey == null) return false;
			foreach (var key in Capturable) {
				if (!KeyPressedNow(key)) continue;
				_capture = null;
				onKey(WithHeldModifiers(key));
				return true;
			}
			return false;
		}
	}
}
