namespace STRINGS {
	public partial class ONIACCESS {
		public partial class SCANNER {
			// Confirmation
			public static LocString REFRESHED = "scanned";
			public static LocString EMPTY = "no results";
			// A backend threw and the whole scan was discarded; distinct from
			// EMPTY so the user knows the scan broke rather than found nothing.
			public static LocString SCAN_FAILED = "scan failed";
			// Announced when a previously scanned entity no longer exists
			public static LocString INVALID = "gone";

			// Announcement format: {0} = name/label, {1} = distance, {2} = index-of-count
			public static LocString INSTANCE_WITH_DISTANCE = "{0}, {1}, {2}";
			// Announcement format: {0} = name/label, {1} = index-of-count
			public static LocString INSTANCE_NO_DISTANCE = "{0}, {1}";
			// {0} = name, {1} = distance, {2} = mass, {3} = index-of-count
			public static LocString INSTANCE_WITH_DISTANCE_MASS = "{0}, {1}, {2}, {3}";
			// {0} = name, {1} = mass, {2} = index-of-count
			public static LocString INSTANCE_NO_DISTANCE_MASS = "{0}, {1}, {2}";
			// {0} = formatted mass string (e.g. "1.2 kg")
			public static LocString MASS_AVERAGE = "{0} average";
			// {0} = tile count, {1} = item name
			public static LocString CLUSTER_LABEL = "{0} {1}";
			// {0} = order type, {1} = target name
			public static LocString ORDER_LABEL = "{0} {1}";
			// {0} = tile count, {1} = order type, {2} = target name
			public static LocString ORDER_CLUSTER_LABEL = "{0} {1} {2}";
			// {0} = tile count, {1} = order type (no target)
			public static LocString ORDER_CLUSTER_COUNT = "{0} {1}";
			// {0} = current index (int), {1} = total count (int)
			public static LocString INSTANCE_OF = "{0} of {1}";
			public static LocString MIXED = "mixed";

			// {0} = biome zone name from game data (e.g. "Forest")
			public static LocString BIOME_NAME = "{0} Biome";
			// {0} = element name (e.g. "Water")
			public static LocString BOTTLE_NAME = "Bottled {0}";
			// {0} = element name (e.g. "Sand")
			public static LocString LOOSE_NAME = "Loose {0}";
			// {0} = element name (e.g. "Granite"), {1} = the game's localized "Backwall" label
			public static LocString BACKWALL_NAME = "{0} {1}";

			// Direction tokens
			public static LocString DIRECTION_UP = "up";
			public static LocString DIRECTION_DOWN = "down";
			public static LocString DIRECTION_LEFT = "left";
			public static LocString DIRECTION_RIGHT = "right";
			public static LocString DIRECTION_UP_LEFT = "up left";
			public static LocString DIRECTION_UP_RIGHT = "up right";
			public static LocString DIRECTION_DOWN_LEFT = "down left";
			public static LocString DIRECTION_DOWN_RIGHT = "down right";

			// Distance templates: {0} = tile count, {1} = direction word
			public static LocString DISTANCE_VERTICAL = "{0} {1}";
			public static LocString DISTANCE_HORIZONTAL = "{0} {1}";
			// {0} = vertical distance, {1} = horizontal distance
			public static LocString DISTANCE_BOTH = "{0} {1}";

			// Scanner category names
			public class CATEGORIES {
				public static LocString SOLIDS = "Solids";
				public static LocString LIQUIDS = "Liquids";
				public static LocString GASES = "Gases";
				public static LocString BUILDINGS = "Buildings";
				public static LocString NETWORKS = "Networks";
				public static LocString AUTOMATION = "Automation";
				public static LocString DEBRIS = "Debris";
				public static LocString ZONES = "Zones";
				public static LocString GEYSERS = "Geysers";
				public static LocString LIFE = "Life";
				public static LocString WARNINGS = "Warnings";
				public static LocString SEARCH = "Search";
			}

			// Scanner subcategory names within each category
			public class SUBCATEGORIES {
				public static LocString ALL = "all";

				// Solids
				public static LocString ORES = "Ores";
				public static LocString STONE = "Stone";
				public static LocString CONSUMABLES = "Consumables";
				public static LocString ORGANICS = "Organics";
				public static LocString ICE = "Ice";
				public static LocString REFINED = "Refined";
				public static LocString TILES = "Tiles";

				// Liquids
				public static LocString WATERS = "Waters";
				public static LocString FUELS = "Fuels";
				public static LocString MOLTEN = "Molten";
				public static LocString MISC = "Misc";

				// Gases
				public static LocString SAFE = "Safe";
				public static LocString UNSAFE = "Unsafe";

				// Buildings
				public static LocString OXYGEN = "Oxygen";
				public static LocString GENERATORS = "Generators";
				public static LocString FARMING = "Farming";
				public static LocString PRODUCTION = "Production";
				public static LocString STORAGE = "Storage";
				public static LocString REFINING = "Refining";
				public static LocString TEMPERATURE = "Temperature";
				public static LocString WELLNESS = "Wellness";
				public static LocString MORALE = "Morale";
				public static LocString INFRASTRUCTURE = "Infrastructure";
				public static LocString ROCKETRY = "Rocketry";
				public static LocString GRAVITAS = "Gravitas";

				// Networks
				public static LocString POWER = "Power";
				public static LocString LIQUID = "Liquid";
				public static LocString GAS = "Gas";
				public static LocString CONVEYOR = "Conveyor";
				public static LocString TRANSPORT = "Transport";

				// Automation
				public static LocString SENSORS = "Sensors";
				public static LocString GATES = "Gates";
				public static LocString CONTROLS = "Controls";
				public static LocString WIRES = "Wires";

				// Debris
				public static LocString MATERIALS = "Materials";
				public static LocString FOOD = "Food";
				public static LocString ITEMS = "Items";
				public static LocString BOTTLES = "Bottles";

				// Zones
				public static LocString ORDERS = "Orders";
				public static LocString ROOMS = "Rooms";
				public static LocString BIOMES = "Biomes";

				// Geysers
				public static LocString GEOTHERMAL = "Geothermal";

				// Life
				public static LocString DUPLICANTS = "Duplicants";
				public static LocString ROBOTS = "Robots";
				public static LocString TAME_CRITTERS = "Tame Critters";
				public static LocString WILD_CRITTERS = "Wild Critters";
				public static LocString WILD_PLANTS = "Wild Plants";
				public static LocString FARM_PLANTS = "Farm Plants";

				// Warnings
				public static LocString DAMAGE = "Damage";
				public static LocString PLUMBING = "Plumbing";
				public static LocString PLACEMENT = "Placement";
				public static LocString LIVING = "Life";
				public static LocString UNCONFIGURED = "Unconfigured";
			}

			// Problems the Warnings category finds that the game has no status for
			public class WARNINGS {
				// {0} = warning name, {1} = what has it, e.g. "Broken, Manual Generator"
				public static LocString LABEL = "{0}, {1}";
				// An electrical network built from wires or bridges of different wattage ratings
				public static LocString MIXED_WIRES = "Mixed wire ratings";
				// A battery holding no charge
				public static LocString DEAD_BATTERY = "Dead battery";
				// A pipe or rail network with no building putting anything in and none taking anything out
				public static LocString NO_INPUT_OR_OUTPUT = "No input or output";
				// A conveyor rail network that buildings feed but no building takes from
				public static LocString CONVEYOR_NO_INTAKE = "Conveyor Network Requires Building Intake";
			}

			// Auto-move toggle
			public static LocString AUTO_MOVE_ON = "auto-move on";
			public static LocString AUTO_MOVE_OFF = "auto-move off";

			// Spoken when the target is at the cursor position (scanner, pathability, building ports)
			public static LocString HERE = "here";

			// Orient announcement for Shift+Home: distance/direction first, then item name.
			// {0} = distance text or "here", {1} = item name
			public static LocString ORIENT = "{0}, {1}";

			// Search
			public class SEARCH {
				public static LocString PROMPT = "search";
			}

			// Help entries
			public class HELP {
				public static LocString REFRESH = "Refresh scanner";
				public static LocString TELEPORT = "Jump to selected scanner entry";
				public static LocString TOGGLE_AUTO_MOVE = "Toggle auto-move cursor";
				public static LocString CYCLE_CATEGORY = "Scanner: cycle category";
				public static LocString CYCLE_SUBCATEGORY = "Scanner: cycle subcategory";
				public static LocString CYCLE_ITEM = "Scanner: cycle item";
				public static LocString CYCLE_INSTANCE = "Scanner: cycle instance";
				public static LocString ORIENT_ITEM = "Distance to current item";
				public static LocString SEARCH = "Search scanner";
				public static LocString TELEPORT_BACK = "Return to pre-teleport position";
			}
		}

		// User-defined custom scanner categories (manager and editor menus)
		public partial class CUSTOM_CATEGORY {
			// Manager menu title
			public static LocString TITLE = "Custom scanner categories";
			// Bottom-of-list row that creates a new category
			public static LocString CREATE_NEW = "Create new";
			// Default name a new category gets until renamed. {0} = number
			public static LocString DEFAULT_NAME = "Custom category {0}";
			// Per-category actions (editor rows)
			public static LocString RENAME = "Rename";
			public static LocString DELETE = "Delete";
			// Editor row that adds a search keyword as a subcategory
			public static LocString ADD_KEYWORD = "Add search keyword";
			// Prompt title spoken when entering a keyword
			public static LocString KEYWORD_PROMPT = "Search keyword";
			// Prompt title spoken when renaming
			public static LocString RENAME_PROMPT = "Rename custom category";
			// Confirmations. {0} = name
			public static LocString RENAMED = "Renamed to {0}";
			public static LocString DELETED = "Deleted {0}";
			// Keyword confirmations. {0} = keyword
			public static LocString KEYWORD_ADDED = "Added {0}";
			public static LocString KEYWORD_REMOVED = "Removed {0}";
			// Spoken when a keyword the user typed is already in the category
			public static LocString KEYWORD_DUPLICATE = "{0} already added";
			// Help entries
			public static LocString HELP_EDIT = "Edit category";
			public static LocString HELP_TOGGLE = "Toggle filter";
		}
	}
}
