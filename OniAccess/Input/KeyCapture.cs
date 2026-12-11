using System.Collections.Generic;
using UnityEngine;

namespace OniAccess.Input {
	/// <summary>
	/// The next key the player presses, taken whole, for a key bindings row: a registered key
	/// cannot stand for "any key". <see cref="InputManager.Tick"/> asks <see cref="Taken"/> before
	/// any action fires.
	/// </summary>
	public static class KeyCapture {
		private static System.Action<KeyboardBinding> _waiting;

		/// <summary>
		/// Hand the next key the player presses, with the modifiers held, to
		/// <paramref name="onKey"/>, once; no action fires on it. Every key a
		/// combination can be made of counts (the main block, the number pad, the
		/// arrows and the keys above them, the function keys), but not a modifier on
		/// its own, and not Escape, which stays a key of its own so the capture can
		/// be cancelled. The key that asked for the capture is not taken: the
		/// capture starts with the next frame's keys.
		/// </summary>
		public static void Next(System.Action<KeyboardBinding> onKey) => _waiting = onKey;

		/// <summary>Drop a capture that is waiting.</summary>
		public static void Stop() => _waiting = null;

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

		/// <summary>A waiting capture takes the frame's first capturable key, and with it the
		/// frame: no action fires on that key.</summary>
		internal static bool Taken() {
			var onKey = _waiting;
			if (onKey == null) return false;
			foreach (var key in Capturable) {
				if (!KeyPressedNow(key)) continue;
				_waiting = null;
				onKey(WithHeldModifiers(key));
				return true;
			}
			return false;
		}

		/// <summary>Forget a waiting capture and the hooks (with <see cref="InputManager.Reset"/>).</summary>
		internal static void Reset() {
			_waiting = null;
			KeyPressedNow = UnityEngine.Input.GetKeyDown;
			WithHeldModifiers = LiveWithHeldModifiers;
		}
	}
}
