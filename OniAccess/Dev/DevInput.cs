#if DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using OniAccess.Input;
using UnityEngine;

namespace OniAccess.Dev {
	/// <summary>
	/// Key injection for the dev driver's /input. A key is injected below the mod
	/// and below the game: Harmony prefixes on Unity's own GetKeyDown, GetKey and
	/// GetKeyUp answer for the injected key (and held modifiers) during one
	/// frame, and GetKeyUp for it the frame after, so the mod's bindings and the
	/// game's own input controller both see a physical key. This is the route
	/// that shows a key reaches the mod and does not reach the game, or the
	/// other way round. Without the release the game's controller keeps the key
	/// marked down and ignores every later press of it.
	///
	///   key &lt;KeyCode&gt;[+modifier...]   ctrl, shift and alt are written the
	///       Windows way and become the Mac's keys on a Mac, exactly as default
	///       bindings do (KeyboardBinding.ForPlatform); control, option and cmd
	///       are the physical keys.
	///   action &lt;Action&gt;   a game action (Escape, Plan1...) as a KButtonEvent,
	///       dispatched through the game's own input tree as the controller does,
	///       so it reaches the mod's router and the game's screens.
	/// Patched only when the dev server is up; removed with the module's patches.
	/// </summary>
	internal static class DevInput {
		private static readonly HashSet<KeyCode> _down = new HashSet<KeyCode>();
		private static readonly HashSet<KeyCode> _held = new HashSet<KeyCode>();
		private static readonly HashSet<KeyCode> _up = new HashSet<KeyCode>();
		private static int _frame = -1;

		public static void Patch(Harmony harmony) {
			harmony.Patch(
				AccessTools.Method(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKeyDown), new[] { typeof(KeyCode) }),
				prefix: new HarmonyMethod(typeof(DevInput), nameof(GetKeyDownPrefix)));
			harmony.Patch(
				AccessTools.Method(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKey), new[] { typeof(KeyCode) }),
				prefix: new HarmonyMethod(typeof(DevInput), nameof(GetKeyPrefix)));
			harmony.Patch(
				AccessTools.Method(typeof(UnityEngine.Input), nameof(UnityEngine.Input.GetKeyUp), new[] { typeof(KeyCode) }),
				prefix: new HarmonyMethod(typeof(DevInput), nameof(GetKeyUpPrefix)));
		}

		private static bool GetKeyDownPrefix(KeyCode key, ref bool __result) {
			if (Time.frameCount != _frame || !_down.Contains(key)) return true;
			__result = true;
			return false;
		}

		private static bool GetKeyPrefix(KeyCode key, ref bool __result) {
			if (Time.frameCount != _frame || (!_held.Contains(key) && !_down.Contains(key))) return true;
			__result = true;
			return false;
		}

		private static bool GetKeyUpPrefix(KeyCode key, ref bool __result) {
			if (Time.frameCount != _frame + 1 || !_up.Contains(key)) return true;
			__result = true;
			return false;
		}

		/// <summary>Inject a raw key for the current frame. Main thread only.</summary>
		public static string Press(string spec) {
			string[] parts = spec.Split('+');
			KeyCode key;
			try {
				key = (KeyCode)Enum.Parse(typeof(KeyCode), parts[0].Trim(), true);
			} catch (ArgumentException) {
				return "[unknown key] " + parts[0] + " (UnityEngine.KeyCode names, e.g. DownArrow, Slash, F12)\n";
			}
			bool ctrl = false, shift = false, alt = false;
			var physical = new List<KeyCode>();
			for (int i = 1; i < parts.Length; i++) {
				switch (parts[i].Trim().ToLowerInvariant()) {
					case "ctrl": ctrl = true; break;
					case "shift": shift = true; break;
					case "alt": alt = true; break;
					case "control": physical.Add(KeyCode.LeftControl); break;
					case "option": physical.Add(KeyCode.LeftAlt); break;
					case "cmd": physical.Add(KeyCode.LeftCommand); break;
					default: return "[unknown modifier] " + parts[i] + " (ctrl, shift, alt, control, option, cmd)\n";
				}
			}
			var chord = KeyboardBinding.ForPlatform(key, ctrl, shift, alt, InputUtil.IsMac);
			_down.Clear();
			_held.Clear();
			_up.Clear();
			_down.Add(key);
			_up.Add(key);
			if (chord.Ctrl) _held.Add(KeyCode.LeftControl);
			if (chord.Shift) _held.Add(KeyCode.LeftShift);
			if (chord.Alt) _held.Add(KeyCode.LeftAlt);
			if (chord.Cmd) _held.Add(KeyCode.LeftCommand);
			_held.UnionWith(physical);
			_up.UnionWith(_held);
			_frame = Time.frameCount;
			return "pressed " + spec + " as " + chord.DisplayName + " (frame " + _frame + ")\n";
		}

		/// <summary>Dispatch a game action as a key down then key up through the
		/// game's input tree. Main thread only.</summary>
		public static string Action(string name) {
			global::Action action;
			try {
				action = (global::Action)Enum.Parse(typeof(global::Action), name.Trim(), true);
			} catch (ArgumentException) {
				return "[unknown action] " + name + " (game Action names, e.g. Escape, Plan1, ToggleOverlay)\n";
			}
			var controller = KInputManager.currentController ?? Global.GetInputManager().GetDefaultController();
			var handler = KInputHandler.GetInputHandler(controller);
			handler.HandleEvent(new KButtonEvent(controller, InputEventType.KeyDown, action));
			handler.HandleEvent(new KButtonEvent(controller, InputEventType.KeyUp, action));
			return "dispatched " + action + "\n";
		}

		public static string Available() {
			var sb = new StringBuilder("body: one or more of these, one per line\n  key <KeyCode>[+ctrl][+shift][+alt]      written the Windows way\n  key <KeyCode>[+control][+option][+cmd]  physical keys\n  action <Action>\nactions:\n");
			foreach (var name in Enum.GetNames(typeof(global::Action))) sb.Append("  ").Append(name).Append('\n');
			return sb.ToString();
		}
	}
}
#endif
