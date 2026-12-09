using System.Collections.Generic;
using OniAccess.Screens;
using UnityEngine;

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

		/// <summary>Whether printable keys are the mod's right now (the type-ahead
		/// search of a focused menu), so the game must not act on them.</summary>
		public static System.Func<bool> TakesTypedText;

		/// <summary>Register a key: its id, its help line (a function, read when
		/// spoken: <c>() =&gt; STRINGS.ONIACCESS.HELP.X</c>), its category and its handler.</summary>
		public static InputAction Register(string key, System.Func<string> label, InputCategory category, System.Action onPerformed = null) {
			for (int i = 0; i < _actions.Count; i++)
				if (_actions[i].Key == key) throw new System.ArgumentException("input action registered twice: " + key);
			var action = new InputAction(key, label, category);
			if (onPerformed != null) action.Performed += onPerformed;
			_actions.Add(action);
			return action;
		}

		public static InputAction Find(string key) {
			for (int i = 0; i < _actions.Count; i++)
				if (_actions[i].Key == key) return _actions[i];
			return null;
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

		/// <summary>Whether the key the game sees as <paramref name="key"/> with
		/// these modifiers is one of the mod's right now.</summary>
		public static bool Claims(KeyCode key, bool ctrl, bool shift, bool alt) {
			for (int i = 0; i < _liveKeys.Count; i++)
				if (_liveKeys[i].IsGameChord(key, ctrl, shift, alt)) return true;
			if (!ctrl && !alt && IsTextKey(key) && TakesTypedText != null && TakesTypedText()) return true;
			return false;
		}

		private static bool IsTextKey(KeyCode key) =>
			(key >= KeyCode.A && key <= KeyCode.Z) || (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
			|| (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9) || key == KeyCode.Space || key == KeyCode.Backspace
			|| key == KeyCode.Minus || key == KeyCode.Period || key == KeyCode.Comma || key == KeyCode.Quote;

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
		// focus-first, stopping at the first exclusive screen; then Global. Then
		// walk the categories in priority order marking bindings live, shadowing
		// any identical chord already claimed by a higher category.
		private static void RebuildLive() {
			_activeCats.Clear();
			Exclusive = false;
			_activeCats.Add(InputCategory.Always);
			if (ModToggle.IsEnabled && !(TypingInGameField != null && TypingInGameField())) {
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
					if (!_activeCats.Contains(InputCategory.Global)) _activeCats.Add(InputCategory.Global);
				}
			}

			_live.Clear();
			_liveKeys.Clear();
			_chordRank.Clear();
			for (int rank = 0; rank < _activeCats.Count; rank++) {
				var cat = _activeCats[rank];
				for (int i = 0; i < _actions.Count; i++) {
					var a = _actions[i];
					if (a.Category != cat || a.Yielding) continue;
					for (int j = 0; j < a.Bindings.Count; j++) {
						var b = a.Bindings[j];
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

		public static void Tick() {
			RebuildLive();

			// Repeat while held: fire once, pause, then repeat, at the player's own
			// keyboard delay and rate.
			float now = Time.unscaledTime;
			float initialDelay = OsKeyboard.InitialDelay;
			float repeatInterval = OsKeyboard.RepeatInterval;
			for (int i = 0; i < _actions.Count; i++) {
				var action = _actions[i];
				bool held = HeldLive(action);

				bool fire = false;
				if (JustPressedLive(action)) {
					fire = true;
					action.NextRepeatTime = now + initialDelay;
				} else if (action.Repeats && held && action.NextRepeatTime > 0f && now >= action.NextRepeatTime) {
					// Held past the delay. The NextRepeatTime guard means only an
					// action that was pressed in this hold repeats, not one that became
					// held because a shared key's modifier was released (letting go of
					// Shift while holding Tab must not fire a forward Tab).
					fire = true;
					action.NextRepeatTime = now + repeatInterval;
				}
				if (!held) action.NextRepeatTime = 0f;

				if (!fire) continue;
				bool consumed = action.Category == InputCategory.UI && UiDispatch != null && UiDispatch(action);
				if (!consumed) action.InvokePerformed();
			}
		}

		/// <summary>Forget every action and hook. Called from the module's Dispose.</summary>
		public static void Reset() {
			_actions.Clear();
			_screens.Clear();
			_activeCats.Clear();
			_live.Clear();
			_liveKeys.Clear();
			_chordRank.Clear();
			Exclusive = false;
			UiDispatch = null;
			TypingInGameField = null;
			TakesTypedText = null;
		}
	}
}
