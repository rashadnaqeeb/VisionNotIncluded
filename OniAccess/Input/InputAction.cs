using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OniAccess.Input {
	/// <summary>
	/// A named mod command: the one registration a key has. It carries the
	/// bindings, the help line and the handler, so the key list, the context
	/// help and the rebinding rows are all generated from it and cannot drift.
	/// </summary>
	public class InputAction {
		/// <summary>Stable id, e.g. "ui.activate". Saved key bindings are stored under it.</summary>
		public string Key { get; }

		// A function, not a LocString: the game replaces a LocString field's object
		// when a translation loads, so a kept reference would stay English.
		private readonly System.Func<string> _label;

		/// <summary>The help line, in the game's current language.</summary>
		public string Label => _label();

		/// <summary>The input layer this action lives in (decides when it is live and
		/// how identical chords across categories resolve; see <see cref="InputCategory"/>).</summary>
		public InputCategory Category { get; }

		private readonly List<InputBinding> _bindings = new List<InputBinding>();
		public IReadOnlyList<InputBinding> Bindings => _bindings;

		/// <summary>Fired on a press the navigator did not take.</summary>
		public event System.Action Performed;

		/// <summary>Fired whenever the binding set changes; BindingSetting saves on this.</summary>
		public event System.Action BindingsChanged;

		public string BindingsDisplay => string.Join(", ", _bindings.Select(b => b.DisplayName));

		public InputAction(string key, System.Func<string> label, InputCategory category) {
			Key = key;
			_label = label;
			Category = category;
		}

		public InputAction AddBinding(InputBinding binding) {
			_bindings.Add(binding);
			BindingsChanged?.Invoke();
			return this;
		}

		/// <summary>Add a default key combo, written the Windows way; on the Mac it
		/// becomes the Mac's combo (<see cref="KeyboardBinding.ForPlatform"/>).
		/// With <paramref name="onMac"/> false the action gets no default key on a
		/// Mac, where macOS takes the combo for itself (Alt+H would be Command+H,
		/// which hides the game). The action is still registered there: it has no
		/// key, so the key list leaves it out, and the player can give it one.</summary>
		public InputAction AddBinding(KeyCode key, bool ctrl = false, bool shift = false, bool alt = false, bool onMac = true) {
			if (!onMac && InputUtil.IsMac) return this;
			return AddBinding(KeyboardBinding.ForPlatform(key, ctrl, shift, alt, InputUtil.IsMac));
		}

		/// <summary>Drop all bindings (a rebind replaces them, or saved settings reload them).</summary>
		public void ClearBindings() {
			_bindings.Clear();
			BindingsChanged?.Invoke();
		}

		public void RemoveBinding(InputBinding binding) {
			if (_bindings.Remove(binding)) BindingsChanged?.Invoke();
		}

		/// <summary>Whether this action repeats while held (navigation and Tab).</summary>
		public bool Repeats { get; private set; }
		// Seconds of holding still to go before the next repeat, and whether this
		// hold began with a real press of this action (so it may repeat at all).
		internal float RepeatCountdown;
		internal bool RepeatArmed;

		public InputAction Repeating() {
			Repeats = true;
			return this;
		}

		/// <summary>Display-only subgroup within the category (how the key list and
		/// the rebinding rows nest); dispatch ignores it.</summary>
		public string Group { get; private set; }

		public InputAction Grouped(string group) {
			Group = group;
			return this;
		}

		/// <summary>The game's action this key does the mod's way, where the mod has
		/// taken the game's key for it: a hint the game shows for that action names
		/// this key instead (<see cref="GameKeyHint"/>). Null for a key of the mod's own.</summary>
		public global::Action? GameAction { get; private set; }

		/// <summary>Declare the game's action this key stands in for.</summary>
		public InputAction StandsFor(global::Action gameAction) {
			GameAction = gameAction;
			return this;
		}

		/// <summary>The action may not be left without a key (see <see cref="KeyClashes"/>).</summary>
		public bool IsEssential { get; private set; }

		public InputAction Essential() {
			IsEssential = true;
			return this;
		}

		/// <summary>The player cannot change this action's keys, and no other action can
		/// be given them (<see cref="InputManager.IsReserved"/>): the keys every menu
		/// or text field is worked with.</summary>
		public bool IsFixed { get; private set; }

		public InputAction Fixed() {
			IsFixed = true;
			return this;
		}

		private System.Func<bool> _yieldsToGame;

		/// <summary>While this answers true the action stands down: it neither
		/// fires nor keeps its keys from the game. For Escape over a game screen,
		/// which closes itself on the game's own Escape.</summary>
		public InputAction YieldsToGame(System.Func<bool> when) {
			_yieldsToGame = when;
			return this;
		}

		internal bool Yielding => _yieldsToGame != null && _yieldsToGame();

		internal void InvokePerformed() => Performed?.Invoke();
	}
}
