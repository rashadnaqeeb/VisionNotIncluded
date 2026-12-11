using OniAccess.Events;

namespace OniAccess.Map.Extras {
	/// <summary>The game events this area notices.</summary>
	internal static class ExtrasEvents {
		public static readonly EventDef Paused = new EventDef("paused");
		public static readonly EventDef Unpaused = new EventDef("unpaused");
		public static readonly EventDef SpeedChanged = new EventDef("speed_changed");
		public static readonly EventDef NewCycle = new EventDef("new_cycle");
		public static readonly EventDef RedAlert = new EventDef("red_alert");
		public static readonly EventDef YellowAlert = new EventDef("yellow_alert");
		public static readonly EventDef WorldAlert = new EventDef("world_alert");

		public static readonly EventDef FollowStatus = new EventDef("follow_status");
		public static readonly EventDef FollowErrand = new EventDef("follow_errand");
		public static readonly EventDef FollowSuit = new EventDef("follow_suit");
	}
}
