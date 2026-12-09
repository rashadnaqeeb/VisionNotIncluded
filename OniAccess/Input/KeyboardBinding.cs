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
		/// with these modifiers. The game cannot see Command.</summary>
		public bool IsGameChord(KeyCode key, bool ctrl, bool shift, bool alt) =>
			Key == key && Ctrl == ctrl && Shift == shift && Alt == alt;

		public override string DisplayName {
			get {
				var s = "";
				if (Ctrl) s += "Ctrl+";
				if (Shift) s += "Shift+";
				if (Alt) s += InputUtil.IsMac ? "Option+" : "Alt+";
				if (Cmd) s += "Cmd+";
				return s + Key;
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
