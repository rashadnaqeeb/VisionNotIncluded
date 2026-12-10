using System;
using System.Collections.Generic;
using OniAccess.Speech;

namespace OniAccess.Input {
	/// <summary>
	/// The key hint the game puts at the end of a control's tooltip
	/// ("Halt the use of this building [ENTER]"), as the player is to hear it
	/// under the mod. Decided at speech time from the live registrations:
	/// - one of the mod's keys stands for a game action bound to that key
	///   (<see cref="InputAction.StandsFor"/>, declared where the mod took the
	///   game's key): the mod's key is spoken;
	/// - else, the game's key still works under the mod (no live mod key has it,
	///   the router does not block it): the hint is spoken as the game wrote it;
	/// - otherwise, or where it cannot be told (the key name is not the game's,
	///   or the game's actions on that key have stand-ins with different keys),
	///   the hint is left out.
	/// </summary>
	public static class GameKeyHint {
		/// <summary>The key and modifiers the game writes as this name, or null.
		/// Injectable for offline testing.</summary>
		internal static Func<string, (KKeyCode key, Modifier modifier)?> Parse = LiveParse;

		/// <summary>Whether a press of the key would reach the game now. Injectable.</summary>
		internal static Func<KKeyCode, Modifier, bool> GameReceives = ModInputRouter.GameReceives;

		/// <summary>The game's actions bound to the key. Injectable.</summary>
		internal static Func<KKeyCode, Modifier, IEnumerable<global::Action>> ActionsOn = LiveActionsOn;

		/// <summary>One line of a tooltip, its hint as it is to be heard.</summary>
		public static string Resolve(string line) {
			if (!TextFilter.SplitKeyHint(line, out string rest, out string keyName)) return line;
			// Out of its brackets: in them at the end of a line, the speech filter would take
			// it for a hint again.
			string spoken = ForKey(keyName);
			return spoken == null ? rest : rest + " " + spoken;
		}

		/// <summary>The key a hint naming <paramref name="keyName"/> ("ENTER", "SHIFT + Z")
		/// is to be spoken as: the game's name for it, the mod's key that stands in, or
		/// null to leave the hint out. Also the speech filter's answer for a hint that
		/// ends a line (<see cref="TextFilter.HintKey"/>).</summary>
		public static string ForKey(string keyName) {
			var key = Parse(keyName);
			if (key == null) return null;
			// A stand-in first: it is declared only where the mod took the game's key, and
			// it works where the game's key does not (the details screen owns the
			// keyboard, so the game's Copy Building key does nothing there).
			string modKey = null;
			foreach (var gameAction in ActionsOn(key.Value.key, key.Value.modifier)) {
				foreach (var action in InputManager.Actions) {
					if (action.GameAction != gameAction || action.Bindings.Count == 0) continue;
					// The key as help and the key list name it.
					string shown = InputManager.KeyOf(action.Key);
					if (modKey == null) modKey = shown;
					else if (modKey != shown) return null; // two stand-ins: which one is meant cannot be told
				}
			}
			if (modKey != null) return modKey;
			return GameReceives(key.Value.key, key.Value.modifier) ? keyName : null;
		}

		private static IEnumerable<global::Action> LiveActionsOn(KKeyCode key, Modifier modifier) {
			foreach (var binding in GameInputMapping.KeyBindings)
				if (binding.mKeyCode == key && binding.mModifier == modifier) yield return binding.mAction;
		}

		// The game's names for keys and modifiers as it writes them in a hint, upper
		// case, rebuilt when its words change (a translation loading).
		private static string _namesFor;
		private static Dictionary<string, KKeyCode> _keys;
		private static Dictionary<string, Modifier> _modifiers;

		private static (KKeyCode, Modifier)? LiveParse(string name) {
			string marker = STRINGS.INPUT.ENTER;
			if (_keys == null || !ReferenceEquals(marker, _namesFor)) {
				_namesFor = marker;
				_keys = new Dictionary<string, KKeyCode>();
				foreach (KKeyCode key in Enum.GetValues(typeof(KKeyCode))) {
					string shown = GameUtil.GetKeycodeLocalized(key).ToUpper();
					if (!_keys.ContainsKey(shown)) _keys[shown] = key;
				}
				// As GameUtil.GetActionString writes a modifier.
				_modifiers = new Dictionary<string, Modifier> {
					[((string)STRINGS.INPUT.SHIFT).ToUpper()] = Modifier.Shift,
					[((string)STRINGS.INPUT.CTRL).ToUpper()] = Modifier.Ctrl,
					[((string)STRINGS.INPUT.ALT).ToUpper()] = Modifier.Alt,
					[GameUtil.GetKeycodeLocalized(KKeyCode.CapsLock).ToUpper()] = Modifier.CapsLock,
					[GameUtil.GetKeycodeLocalized(KKeyCode.BackQuote).ToUpper()] = Modifier.Backtick,
				};
			}
			name = name.ToUpper();
			var modifier = Modifier.None;
			int plus = name.IndexOf(" + ", StringComparison.Ordinal);
			if (plus > 0) {
				if (!_modifiers.TryGetValue(name.Substring(0, plus), out modifier)) return null;
				name = name.Substring(plus + 3);
			}
			return _keys.TryGetValue(name, out var found) ? (found, modifier) : ((KKeyCode, Modifier)?)null;
		}
	}
}
