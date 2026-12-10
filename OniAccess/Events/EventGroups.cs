namespace OniAccess.Events {
	/// <summary>
	/// The settings groups the game events are listed under, one object per
	/// topic. An area that registers an event on one of these topics uses the
	/// group from here, so two areas never make the same group twice with
	/// different labels. The map group is the map core's
	/// (<see cref="Map.Cursor.MapOverlay.Group"/>, order 2).
	///
	/// The keys are part of the saved settings paths: never rename them.
	/// </summary>
	public static class EventGroups {
		public static readonly EventGroup Notifications = new EventGroup("notifications", () => STRINGS.ONIACCESS.NOTIFICATIONS.MENU_TITLE, 0);
		public static readonly EventGroup Colony = new EventGroup("colony", () => STRINGS.ONIACCESS.EVENTS.GROUP_COLONY, 1);
		public static readonly EventGroup Duplicants = new EventGroup("duplicants", () => STRINGS.ONIACCESS.EVENTS.GROUP_DUPLICANTS, 3);
		public static readonly EventGroup Worlds = new EventGroup("worlds", () => STRINGS.ONIACCESS.EVENTS.GROUP_WORLDS, 4);
		public static readonly EventGroup Story = new EventGroup("story", () => STRINGS.ONIACCESS.EVENTS.GROUP_STORY, 5);
	}

	/// <summary>
	/// The events of this area: the ones with no other home. Each is its own
	/// switch in the settings; the key is the last part of its saved path.
	/// Registered before the saved settings load, forgotten on unload.
	/// </summary>
	public static class GameEvents {
		public static EventDef Notification { get; private set; }
		public static EventDef Saved { get; private set; }
		public static EventDef ResourceDiscovered { get; private set; }
		public static EventDef DiagnosticWorsened { get; private set; }
		public static EventDef AchievementEarned { get; private set; }
		public static EventDef DupeTrapped { get; private set; }
		public static EventDef DupeFreed { get; private set; }
		public static EventDef WorldSwitched { get; private set; }
		public static EventDef WorldDiscovered { get; private set; }
		public static EventDef WorldDiagnostic { get; private set; }
		public static EventDef DemoliorDetected { get; private set; }
		public static EventDef DemoliorImpacted { get; private set; }
		public static EventDef DemoliorDestroyed { get; private set; }
		public static EventDef DemoliorHealth { get; private set; }
		public static EventDef MinnowRewards { get; private set; }
		public static EventDef MinnowNextSite { get; private set; }

		internal static void Register() {
			// What stands at a load is still news once the game runs.
			Notification = Def("notification", EventGroups.Notifications, () => STRINGS.ONIACCESS.EVENTS.NOTIFICATION, heldAtLoad: true);

			Saved = Def("saved", EventGroups.Colony, () => STRINGS.ONIACCESS.EVENTS.SAVED);
			ResourceDiscovered = Def("resource_discovered", EventGroups.Colony, () => STRINGS.ONIACCESS.EVENTS.RESOURCE_DISCOVERED);
			DiagnosticWorsened = Def("diagnostic_worsened", EventGroups.Colony, () => STRINGS.ONIACCESS.EVENTS.DIAGNOSTIC_WORSENED);
			AchievementEarned = Def("achievement_earned", EventGroups.Colony, () => STRINGS.ONIACCESS.EVENTS.ACHIEVEMENT_EARNED);

			// A duplicant walled in at a load must still be told once the game runs.
			DupeTrapped = Def("trapped", EventGroups.Duplicants, () => STRINGS.ONIACCESS.EVENTS.DUPE_TRAPPED, heldAtLoad: true);
			DupeFreed = Def("freed", EventGroups.Duplicants, () => STRINGS.ONIACCESS.EVENTS.DUPE_FREED);

			WorldSwitched = Def("world_switched", Map.Cursor.MapOverlay.Group, () => STRINGS.ONIACCESS.EVENTS.WORLD_SWITCHED);
			WorldDiscovered = Def("world_discovered", EventGroups.Worlds, () => STRINGS.ONIACCESS.EVENTS.WORLD_DISCOVERED);
			WorldDiagnostic = Def("world_diagnostic", EventGroups.Worlds, () => STRINGS.ONIACCESS.EVENTS.WORLD_DIAGNOSTIC);

			DemoliorDetected = Def("demolior_detected", EventGroups.Story, () => STRINGS.ONIACCESS.EVENTS.DEMOLIOR_DETECTED);
			DemoliorImpacted = Def("demolior_impacted", EventGroups.Story, () => STRINGS.ONIACCESS.EVENTS.DEMOLIOR_IMPACTED);
			DemoliorDestroyed = Def("demolior_destroyed", EventGroups.Story, () => STRINGS.ONIACCESS.EVENTS.DEMOLIOR_DESTROYED);
			DemoliorHealth = Def("demolior_health", EventGroups.Story, () => STRINGS.ONIACCESS.EVENTS.DEMOLIOR_HEALTH);
			MinnowRewards = Def("quest_rewards", EventGroups.Story, () => STRINGS.ONIACCESS.EVENTS.MINNOW_REWARDS);
			MinnowNextSite = Def("quest_next_site", EventGroups.Story, () => STRINGS.ONIACCESS.EVENTS.MINNOW_NEXT_SITE);
		}

		private static EventDef Def(string key, EventGroup group, System.Func<string> label, bool heldAtLoad = false)
			=> EventRegistry.Register(new EventDef(key, group, label, heldAtLoad: heldAtLoad));

		internal static void Reset() {
			Notification = Saved = ResourceDiscovered = DiagnosticWorsened = AchievementEarned = null;
			DupeTrapped = DupeFreed = WorldSwitched = WorldDiscovered = WorldDiagnostic = null;
			DemoliorDetected = DemoliorImpacted = DemoliorDestroyed = DemoliorHealth = null;
			MinnowRewards = MinnowNextSite = null;
		}
	}
}
