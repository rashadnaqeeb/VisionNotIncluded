namespace STRINGS {
	public partial class ONIACCESS {
		// Labels for colony summary statistics
		public partial class COLONY_STATS {
			// Label preceding the most recent cycle's value (e.g. "Population, last cycle 12")
			public static LocString LAST_CYCLE = "last cycle";
			// Label preceding the all-time high value (e.g. "peak 15")
			public static LocString PEAK = "peak";
		}

		// Priorities table screen
		public partial class PRIORITY_SCREEN {
			public static LocString HANDLER_NAME = "Priorities table";
			public static LocString TOOLBAR = "Toolbar";
			// {0} = skill level (int) for the chore group
			public static LocString SKILL = "skill {0}";
			// {0} = trait name that disables this chore group
			public static LocString DISABLED_TRAIT = "Disabled, {0}";
			// Announced after adjusting all priorities in a row/column
			public static LocString ROW_INCREASED = "row increased";
			public static LocString ROW_DECREASED = "row decreased";
			public static LocString COLUMN_INCREASED = "column increased";
			public static LocString COLUMN_DECREASED = "column decreased";
			// {0} = priority name (e.g. "Very High")
			public static LocString COLUMN_SET = "column set to {0}";
			public static LocString PROXIMITY_ON = "Proximity, on";
			public static LocString PROXIMITY_OFF = "Proximity, off";
			// {0} = comma-joined list of chore type names
			public static LocString AFFECTED_ERRANDS = "Affected errands: {0}";
			// Help entries
			public static LocString SET_PRIORITY = "Set priority of current cell";
			public static LocString ADJUST_ROW = "Adjust all priorities in row";
			public static LocString ADJUST_COLUMN = "Adjust all priorities in column";
			public static LocString SET_COLUMN = "Set all priorities in column";
			public static LocString ADJUST_CELL = "Adjust priority of current cell";
			public static LocString RESET = "Reset all priorities";
		}

		// Vitals table screen (health, stress, calories)
		public partial class VITALS_SCREEN {
			public static LocString HANDLER_NAME = "Vitals table";
			// Announced when camera focuses on a duplicant
			public static LocString FOCUSED = "focused";
			public static LocString FOCUS_DUPLICANT = "Focus camera on duplicant";
			// {0} = formatted rate of change per time slice (e.g. "-500 kcal/cycle")
			public static LocString CHANGE = "change: {0}";
			// {0} = formatted calories eaten today (e.g. "1,200 kcal")
			public static LocString EATEN_TODAY = "eaten today: {0}";
			public static LocString FULLNESS_HEADER = "Calories remaining before starvation";
			public static LocString DISEASE_HEADER = "Current diseases and time remaining";
		}

		// Consumables permission table screen
		public partial class CONSUMABLES_SCREEN {
			public static LocString HANDLER_NAME = "Consumables table";
			// Per-duplicant permission states for a food/medicine item
			public static LocString PERMITTED = "permitted";
			public static LocString FORBIDDEN = "forbidden";
			public static LocString RESTRICTED = "restricted";
			// {0} = morale bonus value with sign (e.g. "+3", "-1")
			public static LocString MORALE = "morale {0}";
			// Column header state when some duplicants differ
			public static LocString MIXED = "mixed";
			public static LocString ALL_PERMITTED = "all permitted";
			public static LocString ALL_FORBIDDEN = "all forbidden";
			// {0} = game's diet restriction explanation text
			public static LocString DIET_RESTRICTED = "restricted, {0}";
			// Help entries
			public static LocString TOGGLE_ALL = "Toggle all duplicants for this consumable";
			public static LocString TOGGLE_PERMISSION = "Toggle permission";
		}

		// Schedule screen (timetable management)
		public partial class SCHEDULE {
			public static LocString HANDLER_NAME = "Schedule";
			public static LocString SCHEDULES_TAB = "Schedules";
			public static LocString ADD_SCHEDULE = "Add new schedule";
			public static LocString CANNOT_DELETE_LAST = "Cannot delete last schedule";
			public static LocString CANNOT_DELETE_LAST_ROW = "Cannot delete last row";
			public static LocString SCHEDULE_DELETED = "Schedule deleted";
			public static LocString TIMETABLE_ROW_ADDED = "Row added";
			public static LocString TIMETABLE_ROW_DELETED = "Row deleted";
			public static LocString OPTIONS_RENAME = "Rename";
			public static LocString OPTIONS_DUPLICATE = "Duplicate schedule";
			public static LocString OPTIONS_DELETE_SCHEDULE = "Delete schedule";
			public static LocString OPTIONS_ADD_ROW = "Add timetable row";
			public static LocString OPTIONS_DELETE_ROW = "Delete timetable row";
			// {0} = schedule group name (e.g. "Sleep", "Work"), {1} = block/hour number (int, 0-23)
			public static LocString BLOCK_LABEL = "{0}, block {1}";
			// Hours 0–4: Early Bird trait bonus window
			public static LocString MORNING = "morning";
			// Hours 21–23: Night Owl trait bonus window
			public static LocString NIGHT = "night";
			// Announced when painting a block that already has the selected type.
			// {0} = block number (int), {1} = schedule group name
			public static LocString BLOCK_ALREADY = "block {0}, already {1}";
			// {0} = brush/schedule group name (e.g. "Bathtime", "Downtime")
			public static LocString BRUSH_ACTIVE = "Brush: {0}";
			// {0} = schedule group name, {1} = start block number (int), {2} = end block number (int)
			public static LocString PAINTED_RANGE = "Painted {0}, blocks {1} through {2}";
			// {0} = row number (1-indexed int)
			public static LocString ROW_LABEL = "row {0}";
			// {0} = schedule name, {1} = row number (1-indexed int)
			public static LocString SCHEDULE_ROW = "{0}, row {1}";
			public static LocString MOVED_UP = "moved up";
			public static LocString MOVED_DOWN = "moved down";
			// Help entries
			public static LocString HELP_NAVIGATE_BLOCKS = "Navigate blocks";
			public static LocString HELP_JUMP_BLOCK = "Jump to first or last block";
			public static LocString HELP_SELECT_BRUSH = "Select brush";
			public static LocString HELP_PAINT = "Paint current block";
			public static LocString HELP_PAINT_MOVE = "Paint and move";
			public static LocString HELP_PAINT_RANGE = "Paint range to start or end";
			public static LocString HELP_REORDER_SCHEDULE = "Move schedule up or down";
			public static LocString HELP_ROTATE = "Rotate blocks left or right";
			public static LocString HELP_MOVE_ROW = "Move timetable row up or down";
			public static LocString HELP_OPTIONS = "Open schedule options";
			public static LocString HELP_CHANGE_SCHEDULE = "Change schedule assignment";
		}

		// Daily report screen
		public partial class REPORT {
			public static LocString HANDLER_NAME = "Daily report";
			public static LocString COLONY_SUMMARY = "Colony summary";
			// {0} = formatted positive value for the report row
			public static LocString ADDED = "added {0}";
			// {0} = formatted negative value (shown as positive) for the report row
			public static LocString REMOVED = "removed {0}";
			// {0} = formatted net value for the report row
			public static LocString NET = "net {0}";
			// {0} = note description text, {1} = formatted note value
			public static LocString NOTE = "{0} {1}";
			public static LocString HELP_CYCLE = "Previous or next cycle";
			public static LocString NO_LATER_CYCLE = "Latest cycle";
			public static LocString NO_EARLIER_CYCLE = "Earliest cycle";
		}

		// Colony diagnostics readout and browser
		public partial class DIAGNOSTICS {
			public static LocString NO_ALERTS = "no alerts";
			// Opinion words spoken when message is empty
			public static LocString OPINION_CRITICAL = "critical";
			public static LocString OPINION_BAD = "bad";
			public static LocString OPINION_WARNING = "warning";
			public static LocString OPINION_CONCERN = "concern";
			public static LocString OPINION_SUGGESTION = "suggestion";
			public static LocString OPINION_NORMAL = "normal";
			public static LocString OPINION_GOOD = "good";
			// Pin state labels
			public static LocString PIN_ALWAYS = "always";
			public static LocString PIN_ALERT_ONLY = "alert only";
			public static LocString PIN_NEVER = "never";
			public static LocString PIN_TUTORIAL_DISABLED = "tutorial disabled";
			// Help entries
			public static LocString HELP_READ = "Read diagnostic alerts";
			public static LocString HELP_OPEN_BROWSER = "Open diagnostics browser";
			public static LocString HELP_TOGGLE_PIN = "Cycle pin state";
			public static LocString HELP_TOGGLE_CRITERION = "Toggle criterion";
		}

		// Resource browser and pinned resource readout
		public partial class RESOURCES {
			public static LocString BROWSER_TITLE = "Resources";
			public static LocString NO_PINNED = "no pinned resources";
			public static LocString PINNED = "pinned";
			public static LocString UNPINNED = "unpinned";
			public static LocString ALL_UNPINNED = "all unpinned";
			public static LocString NO_INSTANCES = "none available";
			// Resource amount qualifiers
			public static LocString RESERVED = "reserved";
			public static LocString AVAILABLE = "available";
			// Announced when reserved amount exceeds total
			public static LocString OVERDRAWN = "overdrawn";
			// Resource trend direction
			public static LocString RISING = "rising";
			public static LocString FALLING = "falling";
			// {0} = resource name
			public static LocString DISCOVERED = "Discovered: {0}";
			// {0} = amount, {1} = building name, {2} = coordinates
			public static LocString INSTANCE_IN_BUILDING = "{0} in {1} at {2}";
			// {0} = amount, {1} = coordinates
			public static LocString INSTANCE_LOOSE = "{0} at {1}";
			// Help entries
			public static LocString HELP_PIN = "Pin or unpin resource";
			public static LocString HELP_CLEAR_PINS = "Unpin all resources";
			public static LocString HELP_JUMP = "Jump to instance location";
			public static LocString HELP_OPEN = "Open resource browser";
			public static LocString HELP_READ_PINNED = "Read pinned resources";
			public static LocString HELP_NOTIFY = "Notify or stop notifying about resource";
			// The resource's notify toggle in the game's resource browser
			public static LocString NOTIFY_ON = "notify on";
			public static LocString NOTIFY_OFF = "notify off";
		}
	}
}
