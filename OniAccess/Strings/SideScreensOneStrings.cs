namespace STRINGS {
	public partial class ONIACCESS {
		// New strings of the side screen sections (thread S1, which also holds
		// S2's and S3's sections from wave 5). Existing keys stay where they are
		// and are reused.
		public partial class SIDESCREENS {
			// A Signal Counter's count and maximum, which the game shows side by side.
			// {0} = the game's count text, which ends in its own space ("3 of ",
			// "3 % " in advanced mode), {1} = the maximum
			public static LocString COUNTER_COUNT = "{0}{1}";
			// The diamond a Drillcone holds, as the game's bar shows it.
			// {0} = the element's name (Diamond), {1} = the mass held
			public static LocString HARVEST_STORED = "{0}: {1}";
		}

		public partial class ACCESS_CONTROL {
			// A door's default permissions for a category, on the category's line.
			// {0} and {2} = a direction (PASS_LEFT, PASS_UP ...), {1} and {3} = ALLOWED or BLOCKED
			public static LocString DEFAULT_PERMISSIONS = "{0} {1}, {2} {3}";
		}
	}
}
