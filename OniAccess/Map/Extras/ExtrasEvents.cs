using OniAccess.Events;

namespace OniAccess.Map.Extras {
	/// <summary>
	/// The game events this area notices, each with its switch under "Game
	/// events" in the settings. The keys are saved paths
	/// (<c>events.&lt;group&gt;.&lt;event&gt;.enabled</c>): never rename them.
	/// </summary>
	internal static class ExtrasEvents {
		public static readonly EventGroup GameState = new EventGroup("game_state", () => STRINGS.ONIACCESS.EVENTS.GROUP_GAME_STATE, 1);
		public static readonly EventGroup Following = new EventGroup("following", () => STRINGS.ONIACCESS.EVENTS.GROUP_FOLLOWING, 3);

		public static EventDef Paused, Unpaused, SpeedChanged, NewCycle, RedAlert, YellowAlert, WorldAlert;
		public static EventDef FollowStatus, FollowErrand, FollowSuit;

		internal static void Register() {
			Paused = EventRegistry.Register(new EventDef("paused", GameState, () => STRINGS.ONIACCESS.EVENTS.PAUSED));
			Unpaused = EventRegistry.Register(new EventDef("unpaused", GameState, () => STRINGS.ONIACCESS.EVENTS.UNPAUSED));
			SpeedChanged = EventRegistry.Register(new EventDef("speed_changed", GameState, () => STRINGS.ONIACCESS.EVENTS.SPEED_CHANGED));
			NewCycle = EventRegistry.Register(new EventDef("new_cycle", GameState, () => STRINGS.ONIACCESS.EVENTS.NEW_CYCLE));
			RedAlert = EventRegistry.Register(new EventDef("red_alert", GameState, () => STRINGS.ONIACCESS.EVENTS.RED_ALERT));
			YellowAlert = EventRegistry.Register(new EventDef("yellow_alert", GameState, () => STRINGS.ONIACCESS.EVENTS.YELLOW_ALERT));
			WorldAlert = EventRegistry.Register(new EventDef("world_alert", GameState, () => STRINGS.ONIACCESS.EVENTS.WORLD_ALERT));

			// A status that flickers (low oxygen at a doorway) is said once in a while, not on every flicker.
			FollowStatus = EventRegistry.Register(new EventDef("status", Following, () => STRINGS.ONIACCESS.EVENTS.FOLLOW_STATUS, repeatSeconds: 10));
			FollowErrand = EventRegistry.Register(new EventDef("errand", Following, () => STRINGS.ONIACCESS.EVENTS.FOLLOW_ERRAND));
			FollowSuit = EventRegistry.Register(new EventDef("suit", Following, () => STRINGS.ONIACCESS.EVENTS.FOLLOW_SUIT));
		}

		internal static void Reset() {
			Paused = Unpaused = SpeedChanged = NewCycle = RedAlert = YellowAlert = WorldAlert = null;
			FollowStatus = FollowErrand = FollowSuit = null;
		}
	}
}
