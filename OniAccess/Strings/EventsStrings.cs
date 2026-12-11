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

		// Game events: what the game does by itself, announced as it happens
		public partial class EVENTS {
			// A diagnostic and what it says. {0} = diagnostic name, {1} = its message or opinion
			public static LocString DIAGNOSTIC_LINE = "{0}: {1}";
			// {0} = world name, {1} = the world's status text, {2} = opinion word
			public static LocString WORLD_STATUS_LINE = "{0}: {1}, {2}";
		}
	}
}
