namespace OniAccess.Events {
	/// <summary>The events of this area: the ones with no other home.</summary>
	public static class GameEvents {
		// What stands at a load is still news once the game runs.
		public static readonly EventDef Notification = new EventDef("notification", heldAtLoad: true);

		public static readonly EventDef Saved = new EventDef("saved");
		// The game restores these while a save settles, which is no news: dropped then.
		public static readonly EventDef ResourceDiscovered = new EventDef("resource_discovered", gatedAtLoad: true);
		public static readonly EventDef DiagnosticWorsened = new EventDef("diagnostic_worsened", gatedAtLoad: true);

		// A duplicant walled in at a load must still be told once the game runs, and
		// freed after it, in order: both wait for the game to run.
		public static readonly EventDef DupeTrapped = new EventDef("trapped", heldAtLoad: true);
		public static readonly EventDef DupeFreed = new EventDef("freed", heldAtLoad: true);

		public static readonly EventDef WorldSwitched = new EventDef("world_switched");
		public static readonly EventDef WorldDiscovered = new EventDef("world_discovered", gatedAtLoad: true);
		public static readonly EventDef WorldDiagnostic = new EventDef("world_diagnostic", gatedAtLoad: true);

		public static readonly EventDef DemoliorDetected = new EventDef("demolior_detected");
		public static readonly EventDef DemoliorImpacted = new EventDef("demolior_impacted");
		public static readonly EventDef DemoliorDestroyed = new EventDef("demolior_destroyed");
		public static readonly EventDef DemoliorHealth = new EventDef("demolior_health");
		public static readonly EventDef MinnowRewards = new EventDef("quest_rewards");
		public static readonly EventDef MinnowNextSite = new EventDef("quest_next_site");
	}
}
