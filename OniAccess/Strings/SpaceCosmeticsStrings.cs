namespace STRINGS {
	public partial class ONIACCESS {
		// Supply closet (Klei rewards) screen messages
		public partial class SUPPLY_CLOSET {
			public static LocString NO_ITEMS = "No items to claim";
			public static LocString OFFLINE = "Not connected to server";
		}

		// Inventory (blueprint gallery) screen
		public partial class INVENTORY {
			public static LocString GALLERY_TAB = "Gallery";
			public static LocString DETAIL_TAB = "Details";
			public static LocString OWNED = "owned {0}";
			public static LocString UNOWNED = "unowned";
			public static LocString NOT_FOR_SALE = "not for sale";
			public static LocString NOT_FOR_SALE_YET = "not yet available";
			public static LocString TOO_EXPENSIVE = "too expensive, {0} filaments";
			public static LocString ALREADY_OWNED = "already owned";
			public static LocString BUY = "Buy for {0} filaments";
			public static LocString SELL = "Sell for {0} filaments";
			public static LocString SELL_NONE = "Sell, none owned";
			public static LocString FILAMENTS = "Filaments: {0}";
			public static LocString FACADE_FOR = "Blueprint for {0}";
			public static LocString FILTER_OWNERSHIP_ALL = "all";
			public static LocString FILTER_OWNERSHIP_OWNED = "owned only";
			public static LocString FILTER_OWNERSHIP_DOUBLES = "doubles only";
			public static LocString FILTER_DLC_ALL = "all";
			public static LocString OWNERSHIP_FILTER = "Ownership: {0}";
			public static LocString DLC_FILTER = "Collection: {0}";
			public static LocString CONFIRM_BUY = "Buy {0} for {1} filaments?";
			public static LocString CONFIRM_SELL = "Sell {0} for {1} filaments?";
			public static LocString TRANSACTION_LOADING = "Processing";
		}

		// Wardrobe (outfit browser) screen
		public partial class WARDROBE {
			public static LocString GALLERY_TAB = "Outfits";
			public static LocString DETAIL_TAB = "Details";
			// {0} = slot display name, {1} = item name or "None"
			public static LocString SLOT_ITEM = "{0}: {1}";
			// {0} = type name (Clothing, Atmo Suit, Jet Suit)
			public static LocString OUTFIT_TYPE = "Type: {0}";
			public static LocString TYPE_CLOTHING = "Clothing";
			public static LocString TYPE_ATMO_SUIT = "Atmo Suit";
			public static LocString TYPE_JET_SUIT = "Jet Suit";
			public static LocString TYPE_JOY_RESPONSE = "Overjoyed Response";
			public static LocString CONTAINS_LOCKED = "contains unowned items";
			public static LocString NO_OUTFITS = "No outfits";
			// {0} = current name, {1} = personality name
			public static LocString DUPE_RENAMED = "{0} ({1})";
		}

		// Outfit designer screen
		public partial class OUTFIT_DESIGNER {
			public static LocString SELECTED = "selected";
		}

		// Printerceptor (Hijacked Headquarters "Choose Blueprint") screen
		public partial class PRINTERCEPTOR {
			public static LocString CATALOG_TAB = "Catalog";
			public static LocString DETAILS_TAB = "Details";
		}

		// Starmap screen (base game and Spaced Out DLC cluster map)
		public partial class STARMAP {
			// Announced when the starmap opens (both base game and DLC cluster map)
			public static LocString HANDLER_NAME = "Starmap";
			public static LocString ROCKETS_TAB = "Rockets";
			public static LocString DESTINATIONS_TAB = "Destinations";
			public static LocString DETAILS_TAB = "Destination details";
			// {0} = rocket name
			public static LocString DESTINATIONS_TAB_WITH_ROCKET = "assigning to {0}";
			public static LocString NO_ROCKETS = "no rockets";
			public static LocString NO_DESTINATIONS = "no destinations";
			public static LocString NO_DESTINATION_SELECTED = "no destination selected";
			// {0} = destination name, {1} = rocket name
			public static LocString DESTINATION_ASSIGNED = "{0} assigned to {1}";
			// {0} = rocket name
			public static LocString LAUNCHED = "{0} launched";
			// {0} = rocket name; the game refused the launch and none of its conditions says why
			public static LocString NOT_LAUNCHED = "{0} not launched";
			public static LocString NO_ROCKET_SELECTED = "no rocket selected";
			public static LocString ROCKET_NOT_GROUNDED = "rocket not grounded";
			// Why a destination beyond the explored distances cannot be picked: the game's map gives it no click
			public static LocString TOO_FAR = "too far to select";
			// Announced when a telescope is actively analyzing this destination
			public static LocString ANALYZING_THIS = "telescope analyzing";
			// Confirmation when the player begins telescope analysis
			public static LocString ANALYSIS_STARTED = "analysis started";
			// Confirmation when the player pauses telescope analysis
			public static LocString ANALYSIS_SUSPENDED = "analysis suspended";
			// {0} = research opportunity description, {1} = data point value
			public static LocString RESEARCH_COMPLETE = "complete: {0}, {1} points";
			public static LocString RESEARCH_INCOMPLETE = "incomplete: {0}, {1} points";
			// Variants when a rare resource has been discovered at the destination
			public static LocString RESEARCH_COMPLETE_RARE = "complete: rare {0}, {1} points";
			public static LocString RESEARCH_INCOMPLETE_RARE = "incomplete: rare {0}, {1} points";
			// {0} = a destination's resource line, when the rocket has a cargo bay for it (e.g. "Fossil (can carry)")
			public static LocString LINE_CAN_CARRY = "{0} (can carry)";
			// {0} = a destination's resource line, {1} = the cargo bay the rocket lacks for it
			public static LocString LINE_NEEDS_BAY = "{0} (needs: {1})";
			// {0} = rocket name and status, {1} = cycles left, {2} = percent of the trip done
			public static LocString ROCKET_IN_FLIGHT = "{0}, {1} remaining, {2} complete";
			// {0} = the game's "Time Remaining" label, {1} = cycles left, {2} = percent of the trip done
			public static LocString TIME_LEFT = "{0}: {1}, {2} complete";
			// Launch checklist status prefixes
			public static LocString CHECK_READY = "ready";
			public static LocString CHECK_WARNING = "warning";
			public static LocString CHECK_NOT_READY = "not ready";
			// Help entries
			public static LocString LAUNCH_HELP = "Launch rocket";
		}

		// Cluster map (Spaced Out DLC starmap) handler
		public partial class CLUSTER_MAP {
			public static LocString SELECT_OBJECT = "select object";
			public static LocString SELECT_DESTINATION = "select destination";
			// {0} = path length
			public static LocString DESTINATION_SET = "destination set, {0} hexes";
			public static LocString DESTINATION_SET_ONE = "destination set, 1 hex";
			public static LocString DESTINATION_CANCELLED = "destination cancelled";
			// {0} = hex distance, {1} = compass direction
			public static LocString HEX_COORDINATES = "{0} {1}";
			// {0} = path length
			public static LocString PATH_RESULT = "path: {0}";
			// {0} = total path, {1} = fog count
			public static LocString PATH_THROUGH_FOG = "path: {0}, {1} through fog";
			// {0} = total path, {1} = fog count, {2} = visible-only path
			public static LocString PATH_FOG_WITH_ALT = "path: {0}, {1} through fog. Without scanner: {2}";
			public static LocString NO_PATH = "no path";
			// {0} = the key that sets the pathfinder's start, as the player has bound it
			public static LocString SET_START_FIRST = "set start with {0}";
			public static LocString UNSEEN = "unseen";
			// Ctrl+Enter on a hex with no asteroid to switch to
			public static LocString NO_WORLD = "no asteroid";

			// Compass directions for hex coordinate reading
			public class COMPASS {
				public static LocString NORTH = "north";
				public static LocString NORTHEAST = "northeast";
				public static LocString EAST = "east";
				public static LocString SOUTHEAST = "southeast";
				public static LocString SOUTH = "south";
				public static LocString SOUTHWEST = "southwest";
				public static LocString WEST = "west";
				public static LocString NORTHWEST = "northwest";
			}

			// Scanner categories for cluster map entities
			public class CATEGORIES {
				public static LocString ALL = "All";
				public static LocString ASTEROIDS = "Asteroids";
				public static LocString ROCKETS = "Rockets";
				public static LocString POIS = "Points of interest";
				public static LocString METEORS = "Meteor showers";
				public static LocString UNKNOWN = "Unknown";
			}

			// Help entries
			public class HELP {
				public static LocString HEX_MOVE = "Move cursor on hex grid";
				public static LocString HEX_MOVE_ARROWS = "Move cursor (diagonal varies by row)";
				public static LocString READ_COORDS = "Read hex coordinates";
				public static LocString READ_TOOLTIP = "Read entity details";
				public static LocString SELECT_ENTITY = "Select entity";
				public static LocString SWITCH_WORLD = "Switch to asteroid";
				public static LocString PATHFIND_START = "Set pathfinder start";
				public static LocString PATHFIND_CALC = "Calculate path to cursor";
				public static LocString JUMP_HOME = "Jump to active world";
			}
		}
	}
}
