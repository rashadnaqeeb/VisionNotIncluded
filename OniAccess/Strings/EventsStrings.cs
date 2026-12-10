namespace STRINGS {
	public partial class ONIACCESS {
		public partial class DEMOLIOR {
			// {0} = formatted cycles until impact
			public static LocString DISCOVERED = "Demolior detected, impact in {0}";
			public static LocString IMPACTED = "Demolior has impacted the colony";
			public static LocString DESTROYED = "Demolior destroyed";
			// {0} = health percentage (int)
			public static LocString HEALTH = "Demolior {0}%";
			// {0} = health percentage (int), {1} = formatted cycles until impact
			public static LocString STATUS = "Demolior {0}%, {1}";
		}

		// Minnow quest (Aquatic DLC) completion sequence
		public partial class MINNOW {
			// {0} = comma-joined localized reward item names, with counts
			public static LocString REWARDS = "Rewards gained: {0}";
			// {0} = item count, {1} = localized item name
			public static LocString REWARD_COUNT = "{0} {1}";
			// {0} = the quest site's localized name, {1} = distance from the cursor
			public static LocString NEXT_SITE = "{0} revealed, {1}";
		}

		// In-game notification menu
		public partial class NOTIFICATIONS {
			// {0} = notification title text, {1} = count of grouped notifications (int)
			public static LocString GROUP_COUNT = "{0} x{1}";
			// Fallback when a notification member has no name. {0} = group title, {1} = member number (1-indexed int)
			public static LocString NUMBERED_ENTRY = "{0} {1}";
			public static LocString MENU_TITLE = "Notifications";
			public static LocString EMPTY = "no notifications";
			public static LocString DISMISSED = "dismissed";
			public static LocString CANNOT_DISMISS = "cannot dismiss";
			public static LocString OPEN_MENU_HELP = "Open notifications menu";
			public static LocString DISMISS_HELP = "Dismiss notification";
			public static LocString MESSAGE_DIALOG = "Message";
			public static LocString NEXT_MESSAGE = "next message";
			public static LocString DONT_SHOW_AGAIN = "don't show again";
			public static LocString PLAY_VIDEO = "play video";
			// {0} = achievement name
			public static LocString ACHIEVEMENT_EARNED = "achievement earned: {0}";
		}

		// Game events: the settings groups and switches of the events area, and the event history
		public partial class EVENTS {
			public static LocString GROUP_COLONY = "Colony";
			public static LocString GROUP_DUPLICANTS = "Duplicants";
			public static LocString GROUP_WORLDS = "Worlds";
			public static LocString GROUP_STORY = "Story events";
			// Settings switches, one per event
			public static LocString NOTIFICATION = "New notifications";
			public static LocString SAVED = "Game saved";
			public static LocString RESOURCE_DISCOVERED = "Resource discovered";
			public static LocString DIAGNOSTIC_WORSENED = "Diagnostic worsened";
			public static LocString ACHIEVEMENT_EARNED = "Achievement earned";
			public static LocString DUPE_TRAPPED = "Duplicant trapped";
			public static LocString DUPE_FREED = "Duplicant freed";
			public static LocString WORLD_SWITCHED = "World switched";
			public static LocString WORLD_DISCOVERED = "World discovered";
			public static LocString WORLD_DIAGNOSTIC = "Other world diagnostic worsened";
			public static LocString DEMOLIOR_DETECTED = "Demolior detected";
			public static LocString DEMOLIOR_IMPACTED = "Demolior impact";
			public static LocString DEMOLIOR_DESTROYED = "Demolior destroyed";
			public static LocString DEMOLIOR_HEALTH = "Demolior health";
			public static LocString MINNOW_REWARDS = "Quest rewards";
			public static LocString MINNOW_NEXT_SITE = "Next quest site";
			// A diagnostic and what it says. {0} = diagnostic name, {1} = its message or opinion
			public static LocString DIAGNOSTIC_LINE = "{0}: {1}";
			// {0} = world name, {1} = the world's status text, {2} = opinion word
			public static LocString WORLD_STATUS_LINE = "{0}: {1}, {2}";
			// The event history (a list of what was announced)
			public static LocString HISTORY = "Event history";
			public static LocString HISTORY_HELP = "Open event history";
			public static LocString HISTORY_EMPTY = "no events";
			// Enter on a history line whose event has no place on the map
			public static LocString NO_PLACE = "no location";
			// Enter on a history line whose world is not discovered or gone
			public static LocString PLACE_UNREACHABLE = "location unavailable";
		}
	}
}
