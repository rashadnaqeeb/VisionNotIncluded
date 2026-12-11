namespace STRINGS {
	public partial class ONIACCESS {
		// Hotkey action descriptions shown in key binding UI
		public partial class HOTKEYS {
			public static LocString TOGGLE_MOD = "Toggle Vision Not Included on/off";
		}

		// Config screen option labels
		public partial class CONFIG {
			public static LocString SECTION_SPEECH = "Speech";
			public static LocString SPEECH_OUTPUT = "Speech output";
			public static LocString SPEECH_OUTPUT_SCREEN_READER = "screen reader";
			public static LocString SPEECH_OUTPUT_SYSTEM_VOICE = "system voice";
			public static LocString SYSTEM_VOICE = "Voice";
			public static LocString SYSTEM_VOICE_RATE = "Voice rate";
			public static LocString SYSTEM_VOICE_VOLUME = "Voice volume";
			// Status after "system voice" on Mac: which queue is speaking.
			public static LocString SYSTEM_VOICE_STREAMED = "streamed";
			public static LocString SYSTEM_VOICE_AVSPEECH_QUEUE = "AVSpeech queue, pauses between lines";
			public static LocString SECTION_INTERFACE = "Interface";
			public static LocString VERBOSE_UI = "Verbose interface";
			// "Chaosbringer" is a proper name (do not translate).
			public static LocString VERBOSE_UI_TOOLTIP = "for weaklings like Chaosbringer who get lost in \"basic\" UI";
			public static LocString CHECK_FOR_UPDATES = "Check for updates at launch";
			public static LocString SECTION_TILE_CURSOR = "Tile Cursor Settings";
			public static LocString SECTION_CURSOR_SKIP = "Cursor Skip Settings";
			public static LocString SECTION_SCANNER = "Scanner Settings";
			public static LocString SECTION_UTILITY = "Utility Readouts";
			public static LocString SECTION_MISC = "Miscellaneous";
			public static LocString COORDINATE_MODE = "Tile cursor coordinate mode";
			public static LocString RECT_SIZE_MODE = "Rectangle size while selecting";
			// Placement options shared by settings that position a readout
			// relative to the rest of the cursor announcement
			public static LocString MODE_OFF = "off";
			public static LocString MODE_APPEND = "append";
			public static LocString MODE_PREPEND = "prepend";
			public static LocString AUTO_MOVE_CURSOR = "Auto-move cursor when cycling scanner entries";
			public static LocString SCANNER_MASS_READOUT = "Scanner mass readout";
			public static LocString LOCK_ZOOM = "Lock zoom level when moving tile cursor";
			public static LocString UTILITY_PRESENCE_EARCONS = "Utility presence earcons";
			public static LocString PIPE_SHAPE_EARCONS = "Pipe shape earcons";
			public static LocString PASSABILITY_EARCONS = "Passability earcons";
			public static LocString ANNOUNCE_BIOME_CHANGES = "Announce biome changes";
			public static LocString FLOW_SONIFICATION = "Flow sonification";
			public static LocString TEMPERATURE_BAND_EARCONS = "Temperature band earcons";
			public static LocString FOLLOW_MOVEMENT_EARCONS = "Follow movement earcons";
			public static LocString FOOTSTEP_EARCONS = "Footstep earcons";
			public static LocString SWEEPER_PICKUP_EARCONS = "Auto-Sweeper pickup earcons";
			public static LocString SWEEPER_ACTIVITY_READOUT = "Auto-Sweeper activity readout";
			public static LocString UTILITY_PRESENCE_VOLUME = "Utility presence volume";
			public static LocString PIPE_SHAPE_VOLUME = "Pipe shape volume";
			public static LocString PASSABILITY_VOLUME = "Passability volume";
			public static LocString TEMPERATURE_BAND_VOLUME = "Temperature band volume";
			public static LocString FLOW_SONIFICATION_VOLUME = "Flow sonification volume";
			public static LocString FOLLOW_MOVEMENT_VOLUME = "Follow movement volume";
			public static LocString FOOTSTEP_VOLUME = "Footstep volume";
			public static LocString SWEEPER_PICKUP_VOLUME = "Auto-Sweeper pickup volume";
			public static LocString SCANNER_DIRECTION_EARCONS = "Scanner direction earcons";
			public static LocString SCANNER_DIRECTION_VOLUME = "Scanner direction volume";
			public static LocString FLOW_DIRECTION_READOUT = "Flow direction readout";
			public static LocString SKIP_STOPS_AT_BRIDGE_MIDDLES = "Stop skips at bridge middles";
			public static LocString SKIP_STOPS_AT_PORTS = "Stop skips at building ports";
			public static LocString CUSTOM_SCANNER_CATEGORIES = "Custom scanner categories";
		}

		// The mod's own menus: settings, the mod's key list, help
		public partial class MOD_MENU {
			// One line of the help list. {0} = the keys (e.g. "Up, Down"), {1} = what they do
			public static LocString HELP_LINE = "{0}: {1}";
			// The key name in the help list for type-ahead search: any letter key
			public static LocString LETTERS = "Letters";
			// Help line of the key that opens the help list
			public static LocString OPEN_HELP = "Open or close help";
			// The options of one mod key in the key list
			public static LocString CHANGE_KEY = "Change key";
			public static LocString ADD_KEY = "Add key";
			public static LocString REMOVE_KEYS = "Remove keys";
			// A key that types a search in menus cannot be given to a key used in menus. {0} = key name
			public static LocString KEY_TYPES_SEARCH = "{0} types a search in menus";
			// A fixed menu key (an arrow, Tab, Enter) cannot be given to another command. {0} = key name
			public static LocString MENU_KEY = "{0} is a menu key";
			// {0} = key name, {1} = the other action, which would be left without a key
			public static LocString LAST_KEY = "{0} is the only key for {1}";
			// At load, a key the player gave to one action clashed with a new default
			// of another: the player's choice stands. {0} = key name, {1} = the action
			// that keeps it, {2} = the action that lost it
			public static LocString KEY_GIVEN_WAY = "{0} kept for {1}, removed from {2}";
		}

		// Names of the groups of mod keys in the key list
		public partial class KEY_CATEGORIES {
			public static LocString EVERYWHERE = "Everywhere";
			public static LocString MENUS = "Menus";
			public static LocString TEXT_EDIT = "Text editing";
			public static LocString MANAGEMENT_TABLES = "Management tables";
			public static LocString RECIPE_QUEUE = "Recipe queue";
			public static LocString TOOLS = "Tools";
			public static LocString ARMED_TOOL = "Copy settings and move to";
			public static LocString SANDBOX = "Sandbox tools";
			public static LocString BUILD = "Building placement";
			public static LocString KNOWLEDGE_TREE = "Research and skill trees";
		}
	}
}
