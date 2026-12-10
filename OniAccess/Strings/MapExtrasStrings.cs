namespace STRINGS {
	public partial class ONIACCESS {
		// Big cursor area survey
		public partial class BIG_CURSOR {
			public static LocString HELP_CYCLE_SIZE = "Increase or decrease cursor size";
			public static LocString HELP_RESET_SIZE = "Reset cursor to 1x1";
			// {0} = dimension (int), e.g. "3x3"
			public static LocString SIZE_FORMAT = "{0}x{0}";
			// {0} = percent (int)
			public static LocString UNEXPLORED_PCT = "{0}% unexplored";
			// {0} = element name (string), {1} = percent (int)
			public static LocString ELEMENT_PCT = "{0} {1}%";
			// {0} = element name (string), {1} = percent (int), {2} = formatted mass (string)
			public static LocString ELEMENT_MASS_PCT = "{0} {1}%: {2}";
			// {0} = count (int), {1} = building name (string)
			public static LocString BUILDING_COUNT = "{0} {1}";
			// {0} = count (int)
			public static LocString DUPE_SINGULAR = "{0} dupe";
			// {0} = count (int). Used in area surveys and colony status
			public static LocString DUPE_PLURAL = "{0} dupes";
			// {0} = count (int)
			public static LocString CRITTER_SINGULAR = "{0} critter";
			// {0} = count (int)
			public static LocString CRITTER_PLURAL = "{0} critters";
			// {0} = count (int), {1} = order type (string)
			public static LocString ORDER_COUNT = "{0} {1}";
			// {0} = formatted temperature (string)
			public static LocString AVG_TEMPERATURE = "average {0}";
			// {0} = formatted lux (string)
			public static LocString AVG_LUX = "average {0}";
			// {0} = sign+value (string, e.g. "+12" or "-5")
			public static LocString AVG_DECOR = "average {0} decor";
			// {0} = formatted rads (string)
			public static LocString AVG_RADS = "average {0}";
			// {0} = germ type name (string), {1} = formatted germ count (string)
			public static LocString AVG_DISEASE = "{0} {1}";
			public static LocString DISEASE_CLEAR = "no germs";
			// {0} = count (int), {1} = plant name (string), {2} = avg growth percent (int)
			public static LocString PLANT_ENTRY = "{0} {1}, {2}% grown";
			public static LocString NO_PLANTS = "no plants";
			// {0} = count (int)
			public static LocString UNCATEGORIZED_ROOMS = "{0} uncategorized";
			public static LocString NO_ROOMS = "no rooms";
			// Several rooms of one type. {0} = count (int), {1} = room type name
			public static LocString ROOM_COUNT = "{0} {1}";
			public static LocString EMPTY = "empty";
			public static LocString SCAN_ERROR = "scan error";
			public static LocString SOLID = "solid";
			public static LocString LIQUID = "liquid";
			public static LocString GAS = "gas";
			public static LocString VACUUM = "vacuum";
		}

		// Game events this area raises, as listed in the settings under "Game events"
		public partial class EVENTS {
			public static LocString GROUP_GAME_STATE = "Speed and alerts";
			public static LocString PAUSED = "Paused";
			public static LocString UNPAUSED = "Unpaused";
			public static LocString SPEED_CHANGED = "Game speed changed";
			public static LocString NEW_CYCLE = "New cycle";
			public static LocString RED_ALERT = "Red alert on or off";
			public static LocString YELLOW_ALERT = "Yellow alert on or off";
			public static LocString WORLD_ALERT = "Alert on arriving at a world";
			// While the camera follows a duplicant, critter or bot
			public static LocString GROUP_FOLLOWING = "Following";
			public static LocString FOLLOW_STATUS = "Status changes";
			public static LocString FOLLOW_ERRAND = "New errand";
			public static LocString FOLLOW_SUIT = "Suit put on or taken off";
		}

		// Disinfect threshold settings (germ overlay sidebar panel)
		public partial class DISINFECT_SETTINGS {
			// Shift+G pressed outside the germ overlay
			public static LocString NEEDS_OVERLAY = "only in the germ overlay";
		}

		// Auto-Sweeper activity lines
		public partial class SWEEPER {
			// {0} = item name, {1} = amount, e.g. "Sandstone, 100 kg"
			public static LocString ITEM_AMOUNT = "{0}, {1}";
			// {0} = building name, {1} = its coordinates, e.g. "Storage Bin, -59, 41"
			public static LocString BUILDING_AT = "{0}, {1}";
		}

		// Dupe cycle navigator ([ / ] / \ keys)
		public partial class DUPES {
			public static LocString NO_DUPLICANTS = "no duplicants";
			public static LocString IDLE = "idle";
			public static LocString INCAPACITATED = "incapacitated";
			public static LocString HEALTH_CRITICAL = "critical health";
			public static LocString HEALTH_INJURED = "injured";
			public static LocString SICK = "sick";
			public static LocString KEY_BRACKETS = "Left bracket / Right bracket";

			public static LocString HELP_CYCLE = "Cycle through duplicants";
			public static LocString HELP_JUMP = "Jump cursor to current duplicant, or open details";
			public static LocString HELP_CHECK_PATH = "Check if current duplicant can reach cursor tile";

			public class PATHABILITY {
				// {0} = cost (int)
				public static LocString REACHABLE = "reachable, cost {0}";
				// {0} = offset description (e.g. "3 right 1 up")
				public static LocString UNREACHABLE_NEAREST = "unreachable, nearest reachable {0}";
				public static LocString UNREACHABLE_NO_NEARBY = "unreachable, no reachable tiles nearby";
			}

			public class FOLLOW {
				// {0} = dupe name
				public static LocString FOLLOWING = "following {0}";
				// {0} = status item name
				public static LocString STATUS_ENDED = "ended {0}";
				public static LocString HELP_FOLLOW = "Follow current duplicant with camera";
			}
		}

		// Bot cycle navigator (Shift+[ / Shift+] keys)
		public partial class BOTS {
			public static LocString NO_BOTS = "no bots";
			// Two bots of one name told apart. {0} = name, {1} = number (int), e.g. "Sweepy 2"
			public static LocString NUMBERED = "{0} {1}";
			public static LocString KEY_SHIFT_BRACKETS = "Shift+Left bracket / Shift+Right bracket";
			public static LocString HELP_CYCLE = "Cycle through bots";
		}

		// Game clock and speed announcements
		public partial class GAME_STATE {
			// {0} = speed name (e.g. "1x", "2x", "3x")
			public static LocString UNPAUSED = "unpaused, {0}";
			// {0} = cycle number (int)
			public static LocString CYCLE = "Cycle {0}";
			// {0} = cycle number (int), {1} = schedule block/hour (int, 0-23)
			public static LocString CYCLE_STATUS = "Block {1}, cycle {0}";
			public static LocString READ_CYCLE_STATUS = "Read cycle status";
			public static LocString READ_TIME_PLAYED = "Read total playtime";
			public static LocString RED_ALERT_OFF = "Red Alert off";
			public static LocString YELLOW_ALERT_OFF = "Yellow Alert off";
			public static LocString TOGGLE_RED_ALERT = "Toggle red alert";
			public static LocString READ_COLONY_STATUS = "Read colony status";
			public static LocString SAVED = "Saved";
			// {0} = local world dupe count, {1} = total dupe count
			public static LocString DUPES_CLUSTER = "{0}/{1} dupes";
			// {0} = sick count
			public static LocString SICK = "{0} sick";
			// {0} = formatted kcal string from GameUtil.GetFormattedCalories
			public static LocString RATIONS = "{0}";
			// {0} = stress percentage (int)
			public static LocString STRESS = "{0}% stress";
			// {0} = formatted joules string from GameUtil.GetFormattedJoules
			public static LocString ELECTROBANKS = "{0}";
			// The colony status of one world among several. {0} = world name, {1} = the status
			public static LocString WORLD_STATUS = "{0}: {1}";
		}

		// Measurement ruler tool on tile cursor
		public partial class RULER {
			public static LocString PLACED = "ruler set";
			public static LocString CLEARED = "ruler cleared";
			public static LocString HELP_PLACE = "Place ruler at cursor";
			public static LocString HELP_CLEAR = "Clear ruler";
		}

		// Named fast-travel bookmarks (Shift+V menu)
		public partial class FAST_TRAVEL {
			// Spoken when the menu opens with no points on the active world
			public static LocString EMPTY = "no fast travel points";
			// Bottom-of-list entry that creates a new point at the cursor
			public static LocString CREATE_NEW = "Create new";
			// Submenu actions on a bookmark
			public static LocString RENAME = "Rename";
			public static LocString RELOCATE = "Relocate";
			public static LocString DELETE = "Delete";
			// Format for a level-0 bookmark row. {0} = name, {1} = grid coordinates
			public static LocString ENTRY = "{0}, {1}";
			// Prompt title spoken when entering a name for a new point
			public static LocString CREATE_PROMPT = "Name for new fast travel point";
			// Prompt title spoken when renaming a point
			public static LocString RENAME_PROMPT = "Rename fast travel point";
			// Confirmation after creation. {0} = name
			public static LocString CREATED = "Created {0}";
			// Confirmation after rename. {0} = new name
			public static LocString RENAMED = "Renamed to {0}";
			// Confirmation after moving a point's location to the cursor. {0} = name
			public static LocString RELOCATED = "Relocated {0}";
			// Confirmation after delete. {0} = name
			public static LocString DELETED = "Deleted {0}";
			// Help screen entry for Shift+V
			public static LocString HELP_OPEN = "Open fast travel menu";
		}

		// Tile cursor bookmarks for quick navigation
		public partial class BOOKMARKS {
			// {0} = bookmark slot number (1-indexed int)
			public static LocString BOOKMARK_SET = "bookmark {0} set";
			public static LocString NO_BOOKMARK = "no bookmark";
			// Announced when the Printing Pod can't be found
			public static LocString NO_HOME = "no printing pod";
			// Cursor is at the bookmark location. {0} = grid coordinates
			public static LocString ORIENT_HERE = "here. {0}";
			// Cursor is away from the bookmark. {0} = distance/direction text, {1} = grid coordinates
			public static LocString ORIENT_DISTANCE = "{0}. {1}";
			// Help entries
			public static LocString HELP_HOME = "Jump to Printing Pod";
			public static LocString HELP_ORIENT_HOME = "Distance to Printing Pod";
			public static LocString HELP_SET_BOOKMARK = "Set bookmark";
			public static LocString HELP_GOTO_BOOKMARK = "Jump to bookmark";
			public static LocString HELP_ORIENT_BOOKMARK = "Distance to bookmark";
		}
	}
}
