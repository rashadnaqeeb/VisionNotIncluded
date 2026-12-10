using UnityEngine;

namespace OniAccess.Input {
	/// <summary>
	/// A keyboard combo polled against Unity's input. The modifiers are the
	/// physical keys: Control, Shift, Alt (labelled Option on the Mac) and the
	/// Mac's Command. <see cref="ForPlatform"/> turns a combo written the Windows
	/// way into the one the Mac uses.
	/// </summary>
	public class KeyboardBinding: InputBinding {
		public KeyCode Key { get; }
		public bool Ctrl { get; }
		public bool Shift { get; }
		public bool Alt { get; }
		/// <summary>The Mac's Command key; never held on Windows.</summary>
		public bool Cmd { get; }

		public KeyboardBinding(KeyCode key, bool ctrl = false, bool shift = false, bool alt = false, bool cmd = false) {
			Key = key;
			Ctrl = ctrl;
			Shift = shift;
			Alt = alt;
			Cmd = cmd;
		}

		/// <summary>
		/// A default combo as it is written in code and help, the Windows way,
		/// turned into the keys of this platform. On the Mac, Ctrl stays Control
		/// except where macOS or Mac habit claims the combo: Ctrl with an arrow
		/// key or Space is Option (Control with arrows switches Spaces and opens
		/// Mission Control, Control with Space switches the input source), Ctrl+F
		/// is Command, and Alt is Command.
		/// </summary>
		public static KeyboardBinding ForPlatform(KeyCode key, bool ctrl, bool shift, bool alt, bool isMac) {
			if (!isMac) return new KeyboardBinding(key, ctrl, shift, alt);
			bool cmd = alt;
			bool option = false;
			if (ctrl && (IsArrow(key) || key == KeyCode.Space)) {
				ctrl = false;
				option = true;
			} else if (ctrl && key == KeyCode.F) {
				ctrl = false;
				cmd = true;
			}
			return new KeyboardBinding(key, ctrl, shift, option, cmd);
		}

		private static bool IsArrow(KeyCode k) =>
			k == KeyCode.UpArrow || k == KeyCode.DownArrow || k == KeyCode.LeftArrow || k == KeyCode.RightArrow;

		internal static bool CtrlHeld =>
			UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl);
		internal static bool ShiftHeld =>
			UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
		internal static bool AltHeld =>
			UnityEngine.Input.GetKey(KeyCode.LeftAlt) || UnityEngine.Input.GetKey(KeyCode.RightAlt);
		internal static bool CmdHeld => InputUtil.IsMac &&
			(UnityEngine.Input.GetKey(KeyCode.LeftCommand) || UnityEngine.Input.GetKey(KeyCode.RightCommand));

		// Modifiers must match exactly, so Ctrl+A does not also fire a bare A.
		private bool ModifiersMatch() => Ctrl == CtrlHeld && Shift == ShiftHeld && Alt == AltHeld && Cmd == CmdHeld;

		public override bool JustPressed() => ModifiersMatch() && UnityEngine.Input.GetKeyDown(Key);
		public override bool Held() => ModifiersMatch() && UnityEngine.Input.GetKey(Key);
		public override bool Released() => ModifiersMatch() && UnityEngine.Input.GetKeyUp(Key);

		/// <summary>Whether this is the combo the game sees as <paramref name="key"/>
		/// with these modifiers. Never for a combo with Command: the game cannot see
		/// Command, so it would take Command+F for a bare F, and the bare key is the
		/// game's (F opens Consumables). The router keeps every key from the game
		/// while Command is held, so the Command combo needs no claim of its own.</summary>
		public bool IsGameChord(KeyCode key, bool ctrl, bool shift, bool alt) =>
			!Cmd && Key == key && Ctrl == ctrl && Shift == shift && Alt == alt;

		/// <summary>The combo as spoken and shown ("Ctrl+Shift+F12"). The binding
		/// holds the physical keys of this platform, so on a Mac it says Option and
		/// Command where the player presses them. Modifier and key names are the
		/// game's own where the game has one.</summary>
		public override string DisplayName {
			get {
				var s = new System.Text.StringBuilder();
				if (Ctrl) s.Append((string)global::STRINGS.INPUT.CTRL).Append('+');
				if (Shift) s.Append((string)global::STRINGS.INPUT.SHIFT).Append('+');
				if (Alt) s.Append(InputUtil.IsMac ? (string)global::STRINGS.ONIACCESS.HELP.MAC_OPTION : (string)global::STRINGS.INPUT.ALT).Append('+');
				if (Cmd) s.Append((string)global::STRINGS.ONIACCESS.HELP.MAC_COMMAND).Append('+');
				return s.Append(KeyName(Key)).ToString();
			}
		}

		/// <summary>The name of one key: the mod's for the keys the game has no name
		/// for (the arrows, Home, End, the page keys, Delete), else the game's
		/// (<see cref="GameUtil.GetKeycodeLocalized"/>), else the key code's own name.</summary>
		public static string KeyName(KeyCode key) {
			switch (key) {
				case KeyCode.UpArrow: return global::STRINGS.ONIACCESS.KEY_NAMES.UP;
				case KeyCode.DownArrow: return global::STRINGS.ONIACCESS.KEY_NAMES.DOWN;
				case KeyCode.LeftArrow: return global::STRINGS.ONIACCESS.KEY_NAMES.LEFT;
				case KeyCode.RightArrow: return global::STRINGS.ONIACCESS.KEY_NAMES.RIGHT;
				case KeyCode.Home: return global::STRINGS.ONIACCESS.KEY_NAMES.HOME;
				case KeyCode.End: return global::STRINGS.ONIACCESS.KEY_NAMES.END;
				case KeyCode.PageUp: return global::STRINGS.ONIACCESS.KEY_NAMES.PAGE_UP;
				case KeyCode.PageDown: return global::STRINGS.ONIACCESS.KEY_NAMES.PAGE_DOWN;
				case KeyCode.Delete: return global::STRINGS.ONIACCESS.KEY_NAMES.DELETE;
			}
			return GameNames(key) ? GameUtil.GetKeycodeLocalized((KKeyCode)key) : key.ToString();
		}

		// The keys GameUtil.GetKeycodeLocalized has a name for. For any other key it
		// logs a warning and answers the key code's name, which is asked for here
		// without the warning. KKeyCode has Unity's values for the keyboard's keys.
		private static bool GameNames(KeyCode key) {
			if (key >= KeyCode.A && key <= KeyCode.Z) return true;
			if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return true;
			if (key >= KeyCode.F1 && key <= KeyCode.F12) return true;
			if (key >= KeyCode.Keypad0 && key <= KeyCode.KeypadEnter) return true;
			switch (key) {
				case KeyCode.Return:
				case KeyCode.Escape:
				case KeyCode.Backspace:
				case KeyCode.Space:
				case KeyCode.Tab:
				case KeyCode.Insert:
				case KeyCode.CapsLock:
				case KeyCode.Period:
				case KeyCode.Comma:
				case KeyCode.BackQuote:
				case KeyCode.Backslash:
				case KeyCode.Slash:
				case KeyCode.Plus:
				case KeyCode.Minus:
				case KeyCode.Equals:
				case KeyCode.LeftBracket:
				case KeyCode.RightBracket:
				case KeyCode.Semicolon:
				case KeyCode.Colon:
					return true;
				default:
					return false;
			}
		}

		public override string Type => "keyboard";

		// "A|ctrl,shift": the KeyCode, then a comma list of held modifiers (left out when none).
		public override string Serialize() {
			var mods = new System.Collections.Generic.List<string>();
			if (Ctrl) mods.Add("ctrl");
			if (Shift) mods.Add("shift");
			if (Alt) mods.Add("alt");
			if (Cmd) mods.Add("cmd");
			return mods.Count == 0 ? Key.ToString() : Key + "|" + string.Join(",", mods);
		}

		public static KeyboardBinding Deserialize(string data) {
			if (string.IsNullOrEmpty(data)) return null;
			var parts = data.Split('|');
			if (!System.Enum.TryParse(parts[0], out KeyCode key)) return null;
			bool ctrl = false, shift = false, alt = false, cmd = false;
			if (parts.Length > 1) {
				foreach (var m in parts[1].Split(',')) {
					switch (m) {
						case "ctrl": ctrl = true; break;
						case "shift": shift = true; break;
						case "alt": alt = true; break;
						case "cmd": cmd = true; break;
						default: return null;
					}
				}
			}
			return new KeyboardBinding(key, ctrl, shift, alt, cmd);
		}
	}
}
