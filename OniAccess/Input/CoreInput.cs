using System;
using UnityEngine;

namespace OniAccess.Input {
	/// <summary>
	/// The keys every screen shares: the menu keys, dispatched into the navigator, and the key
	/// that switches the mod on and off. Areas register their own keys from their registration
	/// files.
	///
	/// The defaults are a table (<see cref="Defaults"/>), so the offline tests can check them
	/// without the game: no two keys that can be live together may share a combo. Combos are
	/// written the Windows way and become the Mac's through
	/// <see cref="KeyboardBinding.ForPlatform"/>.
	/// </summary>
	public static class CoreInput {
		/// <summary>One default key combo, written the Windows way.</summary>
		public struct Combo {
			public KeyCode Key;
			public bool Ctrl, Shift, Alt;

			public Combo(KeyCode key, bool ctrl = false, bool shift = false, bool alt = false) {
				Key = key;
				Ctrl = ctrl;
				Shift = shift;
				Alt = alt;
			}
		}

		/// <summary>One shared key: its id, its help line, its category, its default combos, and
		/// whether it repeats while held.</summary>
		public sealed class Default {
			public string Key;
			public Func<string> Label;
			public InputCategory Category;
			public Combo[] Combos;
			public bool Repeats;
		}

		// Every shared key is essential: a menu cannot be used without it, so a clash after
		// loading saved keys never leaves one of these with no key (see KeyClashes).

		// Left and Right carry four combos each: the modifiers held with them choose the size
		// of the step when a value is focused (none, Shift, Ctrl, Ctrl+Shift, smallest first).
		private static Combo[] WithStepSizes(KeyCode key) => new[] {
			new Combo(key), new Combo(key, shift: true), new Combo(key, ctrl: true), new Combo(key, ctrl: true, shift: true),
		};

		/// <summary>The shared keys and their defaults. The help lines are functions, read when
		/// spoken: the game replaces a LocString field's object when a translation loads.</summary>
		public static readonly Default[] Defaults = {
			new Default {
				Key = "mod.toggle", Label = () => STRINGS.ONIACCESS.HOTKEYS.TOGGLE_MOD, Category = InputCategory.Always,
				Combos = new[] { new Combo(KeyCode.F12, ctrl: true, shift: true) },
			},
			new Default {
				Key = "ui.up", Label = () => STRINGS.ONIACCESS.HELP.NAVIGATE_ITEMS, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.UpArrow) }, Repeats = true,
			},
			new Default {
				Key = "ui.down", Label = () => STRINGS.ONIACCESS.HELP.NAVIGATE_ITEMS, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.DownArrow) }, Repeats = true,
			},
			new Default {
				Key = "ui.left", Label = () => STRINGS.ONIACCESS.HELP.MENU_LEFT, Category = InputCategory.UI,
				Combos = WithStepSizes(KeyCode.LeftArrow), Repeats = true,
			},
			new Default {
				Key = "ui.right", Label = () => STRINGS.ONIACCESS.HELP.MENU_RIGHT, Category = InputCategory.UI,
				Combos = WithStepSizes(KeyCode.RightArrow), Repeats = true,
			},
			new Default {
				Key = "ui.next", Label = () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.Tab) }, Repeats = true,
			},
			new Default {
				Key = "ui.prev", Label = () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.Tab, shift: true) }, Repeats = true,
			},
			new Default {
				Key = "ui.activate", Label = () => STRINGS.ONIACCESS.HELP.SELECT_ITEM, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.Return), new Combo(KeyCode.KeypadEnter) },
			},
			new Default {
				Key = "ui.back", Label = () => STRINGS.ONIACCESS.HELP.CLOSE, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.Escape) },
			},
			new Default {
				Key = "ui.home", Label = () => STRINGS.ONIACCESS.HELP.JUMP_FIRST_LAST, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.Home) },
			},
			new Default {
				Key = "ui.end", Label = () => STRINGS.ONIACCESS.HELP.JUMP_FIRST_LAST, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.End) },
			},
			new Default {
				Key = "ui.groupPrev", Label = () => STRINGS.ONIACCESS.HELP.JUMP_GROUP, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.UpArrow, ctrl: true) }, Repeats = true,
			},
			new Default {
				Key = "ui.groupNext", Label = () => STRINGS.ONIACCESS.HELP.JUMP_GROUP, Category = InputCategory.UI,
				Combos = new[] { new Combo(KeyCode.DownArrow, ctrl: true) }, Repeats = true,
			},
		};

		/// <summary>Register the shared keys and start the navigator. Called once per module
		/// load, before the settings (so saved key bindings load onto these) and before any
		/// screen is built.</summary>
		public static void Register() {
			UI.Navigation.Start();
			foreach (var d in Defaults) {
				var action = InputManager.Register(d.Key, d.Label, d.Category);
				foreach (var combo in d.Combos) action.AddBinding(combo.Key, combo.Ctrl, combo.Shift, combo.Alt);
				if (d.Repeats) action.Repeating();
				action.Essential();
			}
			InputManager.Find("mod.toggle").Performed += ModToggle.Toggle;
			// Escape is left to the game while the focused screen closes itself on the game's own
			// Escape and the navigator has nothing of its own to close first.
			InputManager.Find("ui.back").YieldsToGame(() => UI.Navigation.BackGoesToGame);
		}
	}
}
