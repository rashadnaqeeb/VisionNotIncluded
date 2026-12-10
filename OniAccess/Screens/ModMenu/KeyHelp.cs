using System.Collections.Generic;
using System.Linq;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.UI;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The keys that do something right now, generated from the registrations:
	/// every mod key whose combo is live, the focused screen's first, then the
	/// keys that work everywhere; Escape over a game screen, which the game
	/// handles; the menus' type-ahead; and on the map the
	/// game's own hotkeys the map leaves to the game
	/// (<see cref="MapInput.GameKeys"/>), named by the key the player has bound.
	/// Keys with the same help line share one line ("Up, Down: Navigate items").
	/// Nothing here names a screen or a feature, so a key another area registers
	/// is listed by itself.
	/// </summary>
	internal static class KeyHelp {
		/// <summary>One line of the list, before it is put into words.</summary>
		internal sealed class Line {
			public string Label;
			public readonly List<string> Keys = new List<string>();
			public override string ToString() => string.Format(STRINGS.ONIACCESS.MOD_MENU.HELP_LINE, string.Join(", ", Keys), Label);
		}

		/// <summary>Collects lines, keeping the first place a help line was seen.</summary>
		internal sealed class Lines {
			private readonly List<Line> _lines = new List<Line>();

			public void Add(string label, string key) {
				var line = _lines.FirstOrDefault(l => l.Label == label);
				if (line == null) _lines.Add(line = new Line { Label = label });
				if (!line.Keys.Contains(key)) line.Keys.Add(key);
			}

			public void AddAll(Lines other) {
				foreach (var line in other._lines)
					foreach (var key in line.Keys) Add(line.Label, key);
			}

			public List<string> Spoken() => _lines.Select(l => l.ToString()).ToList();
		}

		/// <summary>Read the live keys now, before the help list itself takes the keyboard.</summary>
		public static List<string> Capture() {
			var live = new List<InputAction>();
			InputManager.LiveActions(live);
			var nav = Navigation.Active as GraphNavigator;
			var focused = nav?.FocusedNodeId == null ? null : nav.CurrentRender?.NodeAt(nav.FocusedNodeId);
			bool adjusts = focused?.Vtable.OnAdjust != null;

			var lines = Compose(live, InputManager.IsLive, adjusts, out var everywhere);
			// Over one of the game's screens Escape is the game's, which closes it.
			if (Navigation.BackGoesToGame)
				lines.Add(STRINGS.ONIACCESS.HELP.CLOSE, GameKeyName(Action.Escape));
			if (nav != null && nav.TypeaheadLive)
				lines.Add(STRINGS.ONIACCESS.HELP.TYPE_SEARCH, STRINGS.ONIACCESS.MOD_MENU.LETTERS);
			if (MapInput.Live)
				foreach (var key in MapInput.GameKeys) lines.Add(key.Label(), GameKeyName(key.Action));
			lines.AddAll(everywhere);
			return lines.Spoken();
		}

		/// <summary>The lines of the live mod keys: the screens' keys in
		/// <paramref name="ordered"/>, then (with <paramref name="adjusts"/>) the
		/// step sizes Left and Right have on the focused value; and apart, the keys
		/// that work everywhere, which close the list.</summary>
		internal static Lines Compose(IReadOnlyList<InputAction> ordered, System.Func<InputBinding, bool> isLive, bool adjusts, out Lines everywhere) {
			var lines = new Lines();
			var steps = new Lines();
			everywhere = new Lines();
			var global = new Lines();
			foreach (var action in ordered) {
				var into = action.Category == InputCategory.Always ? everywhere
					: action.Category == InputCategory.Global ? global : lines;
				bool hasSteps = action.Bindings.Any(b => KeyRebinding.IsVariant(action, b, action.Bindings));
				foreach (var binding in action.Bindings) {
					if (!isLive(binding)) continue;
					if (KeyRebinding.IsVariant(action, binding, action.Bindings)) {
						if (adjusts && binding is KeyboardBinding key) steps.Add(StepLabel(Navigation.StepFor(key)), binding.DisplayName);
						continue;
					}
					into.Add(action.Label, binding.DisplayName);
					if (adjusts && hasSteps) steps.Add(StepLabel(AdjustStep.Small), binding.DisplayName);
				}
			}
			lines.AddAll(steps);
			global.AddAll(everywhere);
			everywhere = global;
			return lines;
		}

		// The step sizes of a value, as the owner set them for whole numbers and
		// for every other range.
		private static string StepLabel(AdjustStep step) {
			switch (step) {
				case AdjustStep.Small: return STRINGS.ONIACCESS.HELP.ADJUST_VALUE;
				case AdjustStep.Medium: return STRINGS.ONIACCESS.HELP.ADJUST_VALUE_LARGE;
				case AdjustStep.Large: return STRINGS.ONIACCESS.HELP.ADJUST_VALUE_LARGER;
				default: return STRINGS.ONIACCESS.HELP.ADJUST_VALUE_LARGEST;
			}
		}

		/// <summary>The key the player has bound to one of the game's actions, named
		/// as the mod names its own keys.</summary>
		private static string GameKeyName(Action action) {
			foreach (var entry in GameInputMapping.KeyBindings) {
				if (entry.mAction != action) continue;
				if (entry.mKeyCode == KKeyCode.None) return STRINGS.ONIACCESS.KEY_BINDINGS.UNBOUND;
				switch (entry.mModifier) {
					case Modifier.None:
					case Modifier.Ctrl:
					case Modifier.Shift:
					case Modifier.Alt:
						return new KeyboardBinding((UnityEngine.KeyCode)entry.mKeyCode,
							entry.mModifier == Modifier.Ctrl, entry.mModifier == Modifier.Shift, entry.mModifier == Modifier.Alt).DisplayName;
					default:
						// The game's other modifiers (Caps Lock, the backtick): its own words.
						return GameUtil.GetActionString(action);
				}
			}
			return STRINGS.ONIACCESS.KEY_BINDINGS.UNBOUND;
		}
	}
}
