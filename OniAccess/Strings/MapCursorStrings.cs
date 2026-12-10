namespace STRINGS {
	public partial class ONIACCESS {
		// Tile cursor navigation and coordinate display
		public partial class TILE_CURSOR {
			// Announced when cursor enters an unexplored tile or hex (world map and starmap)
			public static LocString UNEXPLORED = "unexplored";
			// {0} = X coordinate (int), {1} = Y coordinate (int)
			public static LocString COORDS = "{0}, {1}";
			// Coordinate display mode labels
			public static LocString COORD_OFF = "coordinates off";
			public static LocString COORD_APPEND = "coordinates append";
			public static LocString COORD_PREPEND = "coordinates prepend";
			public static LocString OVERLAY_NONE = "default view";
			// Announced when cursor tile is not inside any defined room
			public static LocString NO_ROOM = "no room";
			// Announced when cursor has no selectable object (world map and starmap)
			public static LocString NOTHING_TO_SELECT = "nothing to select";
			// Prompt when multiple objects occupy the cursor tile
			public static LocString SELECT_OBJECT = "select an object";
			// Backspace pressed with no earlier jump to return from
			public static LocString NO_RETURN_POINT = "no return point";

			// Spelled-out name of the period/full-stop key (the punctuation mark).
			// Localizers: this is the keyboard key ".", not an abbreviation.
			public static LocString KEY_PERIOD = "period";

			// Help descriptions for base game management screen hotkeys.
			// These are not mod keys — listed here so blind players can discover them.
			public class MANAGEMENT_HELP {
				public static LocString PRIORITIES = "Priorities";
				public static LocString CONSUMABLES = "Consumables";
				public static LocString VITALS = "Vitals";
				public static LocString RESEARCH = "Research";
				public static LocString SCHEDULE = "Schedule";
				public static LocString SKILLS = "Skills";
				public static LocString COLONY_REPORT = "Colony report";
				public static LocString DATABASE = "Database";
				public static LocString STARMAP = "Starmap";
			}
		}

		// Temperature warning labels on tile cursor
		public partial class TEMPERATURE {
			public static LocString NEAR_FREEZING = "near freezing";
			public static LocString NEAR_BOILING = "near boiling";
			public static LocString NEAR_OVERHEAT = "near overheat";
		}

		// Tile cursor glance info: brief summaries of what occupies a tile
		public partial class GLANCE {
			// {0} = plant name (e.g. "Arbor Tree")
			public static LocString PLANT_BRANCH = "{0} branch";
			// {0} = building name being constructed
			public static LocString UNDER_CONSTRUCTION = "constructing {0}";
			// {0} = building name marked for deconstruction
			public static LocString MARKED_DECONSTRUCTION = "deconstructing {0}";
			// {0} = building name queued as replacement
			public static LocString REPLACING_WITH = "replacing with {0}";
			// An item's own temperature, in the Temperature overlay, when it is
			// off the cell's. {0} = item name, {1} = formatted temperature
			public static LocString ITEM_TEMPERATURE = "{0} {1}";
			// An item near a change of state. {0} = item name (with its
			// temperature), {1} = "near freezing" or "near boiling"
			public static LocString ITEM_WARNING = "{0} {1}";

			// Configurable building settings, spoken with the tooltip readouts.
			// {0} = measured quantity (e.g. "Ambient Pressure"), {1} = "Above" or
			// "Below" from the game, {2} = formatted threshold value
			public static LocString SETTING_THRESHOLD = "{0} {1} {2}";
			// {0} = selected element or material name
			public static LocString SETTING_FILTER = "filter {0}";
			public static LocString SETTING_FILTER_NONE = "no filter";
			// {0} and {2} = slider labels from the game, {1} and {3} = their values
			public static LocString SETTING_ACTIVATION_RANGE = "{0} {1}, {2} {3}";
			// {0} = setting name from the game, {1} = value with units
			public static LocString SETTING_SLIDER = "{0} {1}";
			// {0} = formatted mass per second
			public static LocString SETTING_FLOW = "flow {0}";
			// {0} = formatted mass or unit count
			public static LocString SETTING_LIMIT = "limit {0}";
			// {0} = capacity with units
			public static LocString SETTING_CAPACITY = "capacity {0}";
			// {0} = target count the counter sends a signal at
			public static LocString SETTING_COUNT = "count {0}";
			public static LocString SETTING_COUNT_ADVANCED = "advanced counting";
			// {0} = green signal duration, {1} = red signal duration
			public static LocString SETTING_TIMER = "on {0}, off {1}";
			// {0} = start point in the cycle, {1} = length, both as percentages
			public static LocString SETTING_TIME_RANGE = "start {0}, duration {1}";
			public static LocString SETTING_CRITTERS = "counting critters";
			public static LocString SETTING_EGGS = "counting eggs";
			public static LocString SETTING_CRITTERS_AND_EGGS = "counting critters and eggs";
			// {0} = comma separated list of active ribbon bit numbers
			public static LocString SETTING_BITS = "bits {0}";
			public static LocString SETTING_BITS_NONE = "no bits";
			// {0} = player-entered alarm name
			public static LocString SETTING_ALARM = "alarm {0}";
			// {0} = name of the broadcaster this receiver is tuned to
			public static LocString SETTING_CHANNEL = "channel {0}";
			// {0} = compass direction the redirector fires toward
			public static LocString SETTING_AIMED = "aimed {0}";
			public static LocString SETTING_AUTOMATION_ONLY = "automation only";
			// {0} = seed or egg the receptacle is set to accept
			public static LocString SETTING_SELECTED = "selected {0}";
			// {0} = bait element the lure is baited with
			public static LocString SETTING_BAIT = "bait {0}";

			// Building port type labels
			public static LocString POWER_INPUT = "power input";
			public static LocString POWER_OUTPUT = "power output";
			public static LocString GAS_INPUT = "gas input";
			public static LocString GAS_OUTPUT = "gas output";
			public static LocString LIQUID_INPUT = "liquid input";
			public static LocString LIQUID_OUTPUT = "liquid output";
			public static LocString SOLID_INPUT = "conveyor input";
			public static LocString SOLID_OUTPUT = "conveyor output";
			public static LocString INPUT_PORT = "input";
			public static LocString OUTPUT_PORT = "output";

			// Work order labels on tiles
			public static LocString ORDER_BUILD = "build";
			public static LocString ORDER_DIG = "dig";
			// Dig order qualifiers, spoken when the cell has both a solid tile
			// and a natural backwall but the order only digs one of them
			public static LocString ORDER_DIG_TILE = "dig tile";
			public static LocString ORDER_DIG_BACKWALL = "dig backwall";
			public static LocString ORDER_MOP = "mop";
			public static LocString ORDER_SWEEP = "sweep";
			public static LocString ORDER_DECONSTRUCT = "deconstruct";
			public static LocString ORDER_REPLACE = "replace";
			public static LocString ORDER_HARVEST = "harvest";
			public static LocString ORDER_UPROOT = "uproot";
			public static LocString ORDER_DISINFECT = "disinfect";
			public static LocString ORDER_ATTACK = "attack";
			public static LocString ORDER_CAPTURE = "capture";
			public static LocString ORDER_EMPTY_PIPE = "empty pipe";
			// {0} = order type label (e.g. "dig"), {1} = priority level (int)
			public static LocString ORDER_PRIORITY = "{0} {1}";
			// {0} = order label (e.g. "dig priority 5")
			public static LocString ORDER_UNREACHABLE = "unreachable {0}";
			// {0} = order label (e.g. "dig priority 5")
			public static LocString ORDER_NEEDS_SKILL = "needs skill {0}";
			// {0} = order label (e.g. "sweep priority 5")
			public static LocString ORDER_CANT_STORE = "can't store {0}";

			// Auto-Sweeper arm state, read by the tile cursor info key. The
			// arm publishes no status item of its own, so this is the only
			// readout of what it is doing at that moment.
			public static LocString ARM_OFF = "arm off";
			public static LocString ARM_IDLE = "arm idle";
			// {0} = item and amount in the claw, {1} = destination building
			public static LocString ARM_HOLDING = "holding {0}, delivering to {1}";
			// ARM_HOLDING variant for an arm on a delivery run with nothing
			// readable in its storage. {0} = destination building
			public static LocString ARM_DELIVERING = "delivering to {0}";
			// {0} = item and amount being fetched, {1} = the building it is
			// coming out of, or the coordinates it is lying at
			public static LocString ARM_COLLECTING = "collecting {0}, from {1}";

			// Point-of-interest marker on a tile
			public static LocString TILE_OF_INTEREST = "P O I";
			// Rocket access/output point labels
			public static LocString ACCESS_POINT = "access point";
			public static LocString OUTPUT_POINT = "output point";

			// Radbolt (radiation bolt) port labels
			public static LocString RADBOLT_INPUT = "radbolt input";
			public static LocString RADBOLT_OUTPUT = "radbolt output";
			public static LocString RADBOLT_OUTPUT_DIRECTION = "radbolt output, {0}";

			// Conduit/network type labels
			public static LocString CONDUIT_LIQUID = "liquid";
			public static LocString CONDUIT_GAS = "gas";
			public static LocString CONDUIT_SOLID = "solid";
			public static LocString WIRE = "wire";
			public static LocString UNKNOWN_ELEMENT = "unknown";

			// Semantic port qualifiers: {0} = base port label (e.g. "gas output")
			public static LocString FILTERED_PORT = "filtered {0}";
			public static LocString OVERFLOW_PORT = "overflow {0}";
			public static LocString PRIORITY_PORT = "priority {0}";

			// {0} = port type label, {1} = port number (int, when building has multiple ports of same type)
			public static LocString NUMBERED_PORT = "{0} {1}";

			// Building extension cells: {0} = building name
			public static LocString INTAKE_PIPE = "{0} intake pipe";
			public static LocString LURE = "{0} lure";
			// Bridge middle cell (between the two endpoints): {0} = building name
			public static LocString BRIDGE_MIDDLE = "{0} middle";
			// Bridge with its orientation. {0} = flow direction (up/down/left/right)
			// for liquid, gas, and conveyor bridges, or axis (horizontal/vertical)
			// for wire and automation bridges and joint plates; {1} = building name.
			// e.g. "right Liquid Bridge", "vertical Wire Bridge"
			public static LocString BRIDGE_ORIENTATION = "{0} {1}";
			// Wire bridge endpoint where wires attach. Spoken before the building
			// name, e.g. "connection port, Heavy-Watt Joint Plate".
			public static LocString CONNECTION = "connection port";
			// Unoccupied transit tube connection point near an entrance or crossing.
			public static LocString TUBE_CONNECTION = "connection";

			// Decor overlay value. {0} = sign prefix ("+" or ""), {1} = decor value (int)
			public static LocString OVERLAY_DECOR = "{0}{1} decor";
			// Disease overlay: tile is clean
			public static LocString DISEASE_CLEAR = "clean";
			// {0} = disease name, {1} = formatted germ count
			public static LocString DISEASE_ENTRY = "{0}, {1}";
			// {0} = element name, {1} = formatted mass
			public static LocString ELEMENT_MASS = "{0}, {1}";
			// Conduit/wire shape announcements.
			// Describes how a pipe or wire segment connects to its neighbors.
			// Pipe connecting up and down (straight vertical line)
			public static LocString SHAPE_VERTICAL = "vertical";
			// Pipe connecting left and right (straight horizontal line)
			public static LocString SHAPE_HORIZONTAL = "horizontal";
			// Pipe turning a corner. {0} = vertical direction (up/down), {1} = horizontal direction (left/right).
			// Example: "up right corner" for a pipe connecting up and right
			public static LocString SHAPE_CORNER = "{0} {1} corner";
			// Three-way junction (T-shape). {0} = direction the branch extends toward.
			// Example: "right tee junction" for a pipe connecting up, down, and right
			public static LocString SHAPE_T = "{0} tee junction";
			// Four-way junction (pipe connects in all directions)
			public static LocString SHAPE_CROSS = "cross";
			// Dead-end pipe with one connection. {0} = direction the pipe ends toward (opposite of its connection).
			// Example: "ends down" for a pipe that connects upward and has its dead end facing down
			public static LocString SHAPE_END = "ends {0}";
			// Pipe segment with no connections to neighbors
			public static LocString SHAPE_ALONE = "unconnected";

			// Flow direction readout. Appended to pipe glance when enabled
			public static LocString FLOW_EMPTY = "empty";
			public static LocString FLOW_NOT_FLOWING = "not flowing";
			// {0} = percentage, {1} = direction name (e.g. "right")
			public static LocString FLOW_DIRECTION_PERCENT = "{0}% {1}";
			// {0} = element name, {1} = direction percentages (e.g. "80% right 15% up")
			public static LocString FLOW_ELEMENT_DIRECTIONS = "{0}, {1}";
			// Where the pipe network routes contents out of an idle or empty pipe.
			// {0} = one or more direction names (e.g. "right", "down and right")
			public static LocString FLOW_WILL_FLOW = "will flow {0}";
			// Joins the last direction onto the others. {0} = the earlier directions
			// separated by commas, {1} = the last direction. Example: "down, left and right"
			public static LocString FLOW_DIRECTION_AND = "{0} and {1}";

			// {0} = integer percentage of circuit load (can exceed 100)
			public static LocString WIRE_LOAD_PERCENT = "{0} percent";
		}

		// Cursor skip (jump to next tile change)
		public partial class SKIP {
			// {0} = number of tiles skipped (int), {1} = "tile" or "tiles"
			public static LocString COUNT_FORMAT = "{0} {1}";
			public static LocString TILE_SINGULAR = "tile";
			public static LocString TILE_PLURAL = "tiles";
			public static LocString NO_CHANGE_BOUNDARY = "no change till map boundary";
			public static LocString AT_BOUNDARY = "map edge";
			public static LocString HELP_SKIP = "Skip cursor to next change";
			public static LocString HELP_SKIP_DEFAULT = "Skip by building or element (ignore overlay)";
		}

		// Big cursor size keys pressed at either end of the size range.
		// {0} = dimension (int), e.g. "largest, 21x21"
		public partial class BIG_CURSOR {
			public static LocString LARGEST_SIZE = "largest, {0}x{0}";
			public static LocString SMALLEST_SIZE = "smallest, {0}x{0}";
		}

		// Game events the map raises, as listed in the settings
		public partial class EVENTS {
			public static LocString GROUP_MAP = "Map";
			public static LocString OVERLAY_CHANGED = "Overlay changed";
		}

		// World selector (Spaced Out DLC world list)
		public partial class WORLD_SELECTOR {
			// The world list key pressed where there is only one world
			public static LocString ONLY_WORLD = "only one world";
			// Prepended to the world name when it is the currently viewed asteroid
			public static LocString ACTIVE_LABEL = "active";
			public static LocString OPEN = "Open world list";
			// World type label for rocket interior worlds (e.g. "Voyager, rocket")
			public static LocString ROCKET = "rocket";
			// {0} = world name
			public static LocString DISCOVERED = "{0} discovered";
		}

		// Disinfect threshold settings (germ overlay sidebar panel)
		public partial class DISINFECT_SETTINGS {
			// Toggle label: spoken as "auto-disinfect, on" or "auto-disinfect, off"
			public static LocString AUTO_DISINFECT = "auto-disinfect";
			// Text input label: spoken as "threshold, 10000 Germs"
			public static LocString THRESHOLD_INPUT = "threshold";
			// Help screen entry for Shift+G
			public static LocString HELP_OPEN = "Open disinfect settings";
		}
	}
}
