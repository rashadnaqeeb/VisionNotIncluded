using System.Collections.Generic;
using OniAccess.Input;

namespace OniAccess.Events {
	/// <summary>
	/// Whether the player has just pressed a key or clicked, for code that is
	/// told something happened and must decide whether it answers the player
	/// (spoken at once) or is the game's own doing (queued).
	///
	/// Two sources. A key of the mod's going down this frame: the mod handles
	/// its keys before the game's input controller has looked at the keyboard
	/// this frame, so the game cannot know yet. And the game's own record of
	/// user activity, which every key its input controller queues stamps: the
	/// game's hotkeys, a moment before.
	/// </summary>
	public static class PlayerInput {
		// Long enough to cover the frame of a game hotkey and the frame after;
		// short enough that the game's own doing a moment later is not taken
		// for an answer.
		private const long WindowTicks = 250 * System.TimeSpan.TicksPerMillisecond;

		private static readonly List<InputAction> _live = new List<InputAction>();

		public static bool JustActed => ModKeyDown() || System.DateTime.Now.Ticks - KInputManager.lastUserActionTicks < WindowTicks;

		private static bool ModKeyDown() {
			InputManager.LiveActions(_live);
			foreach (var action in _live)
				foreach (var binding in action.Bindings)
					if (binding.JustPressed()) return true;
			return false;
		}
	}
}
