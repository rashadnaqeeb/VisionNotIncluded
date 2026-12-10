namespace OniAccess.Events {
	/// <summary>
	/// Whether the player has just pressed a key or clicked, for code that is
	/// told something happened and must decide whether it answers the player
	/// (spoken at once) or is the game's own doing (queued). Read from the
	/// game's own record of user activity: every key the game's input
	/// controller queues and every click on its buttons and toggles stamps it,
	/// including a key the mod handles and a click the mod sends.
	/// </summary>
	public static class PlayerInput {
		// Long enough to cover the frame of the key and a click sent the frame
		// after; short enough that the game's own doing a moment later is not
		// taken for an answer.
		private const long WindowTicks = 250 * System.TimeSpan.TicksPerMillisecond;

		public static bool JustActed => System.DateTime.Now.Ticks - KInputManager.lastUserActionTicks < WindowTicks;
	}
}
