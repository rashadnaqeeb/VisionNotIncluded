namespace STRINGS {
	public partial class ONIACCESS {
		// The settings file and the settings tree
		public partial class SETTINGS {
			// Spoken at launch when the mod's settings file is damaged. {0} = the file name the
			// damaged file was copied to (e.g. "settings.bad.json")
			public static LocString FILE_UNREADABLE = "Settings file unreadable. Settings reset to defaults. Old file kept as {0}";
			// Spoken at launch when the mod's settings file was written by an incompatible version of
			// the mod. {0} = the file name the old file was copied to (e.g. "settings.old.json")
			public static LocString FILE_OTHER_VERSION = "Settings file from another version. Settings reset to defaults. Old file kept as {0}";
			// The first option of a setting that can follow another setting: picking it makes the
			// setting follow again
			public static LocString INHERIT_DEFAULT = "inherit default";
		}
	}
}
