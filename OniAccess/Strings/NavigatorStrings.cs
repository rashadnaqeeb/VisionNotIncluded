namespace STRINGS {
	public partial class ONIACCESS {
		public partial class HELP {
			// Help lines for the Left and Right keys in a menu. Each key does one
			// of three things, depending on what is focused.
			public static LocString MENU_LEFT = "Previous column, leave group, or decrease value";
			public static LocString MENU_RIGHT = "Next column, open group, or increase value";
		}

		public partial class VERBOSE {
			// Role words, spoken after the item only when the Verbose interface
			// setting is on.
			public static LocString ROLE_TAB = "tab";
			public static LocString ROLE_HEADING = "heading";
			// Spoken on entering a part of a screen that holds several lines
			// and has no name of its own.
			public static LocString ROLE_LIST = "list";
		}

		// Names of keys the game has no name for, spoken in the key list and
		// wherever a line tells the player which key to press.
		public partial class KEY_NAMES {
			public static LocString UP = "Up";
			public static LocString DOWN = "Down";
			public static LocString LEFT = "Left";
			public static LocString RIGHT = "Right";
			public static LocString HOME = "Home";
			public static LocString END = "End";
			public static LocString PAGE_UP = "Page Up";
			public static LocString PAGE_DOWN = "Page Down";
			public static LocString DELETE = "Delete";
		}

		// Menu navigation feedback
		public partial class NAVIGATOR {
			// Spoken when the player tries to open a group that has nothing in it
			public static LocString EMPTY_GROUP = "empty";
		}
	}
}
