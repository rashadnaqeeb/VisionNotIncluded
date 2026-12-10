namespace STRINGS {
	public partial class ONIACCESS {
		// New strings of thread S3's side screens (rockets, cluster and launch,
		// telescopes, artifacts and the rest). Existing keys stay where they are
		// and are reused; each block below belongs to one group of screens.

		// Rocket modules, launch and crew.

		// (end of rocket modules)

		// Rockets in flight, the cluster map, telescopes, research and the Meteor Blaster.
		public partial class SPACE_SIDESCREENS {
			// A rocket module's name numbered among modules of the same name: {0} the name, {1} the number.
			public static LocString NUMBERED_NAME = "{0} {1}";
		}
		// (end of space)

		// Row pickers, art, the Printing Pod, story buildings.

		// Singulars of released counts whose English is plural ("{0} tuners", "{0} colors").
		public partial class GEOTUNER {
			public static LocString TUNER_COUNT_ONE = "1 tuner";
		}

		public partial class PIXEL_PACK {
			public static LocString PALETTE_COUNT_ONE = "1 color";
		}

		// The last three swatches of the Pixel Pack's pastel row. Approximate
		// labels: translate to the closest natural colour word.
		public partial class COLORS {
			// RGB 184, 248, 216
			public static LocString MINT = "mint";
			// RGB 0, 252, 252
			public static LocString AQUA = "aqua";
			// RGB 216, 216, 216
			public static LocString LIGHT_GRAY = "light gray";
		}

		// The Pixel Pack's three buttons, which are pictures with no text or tooltip.
		public partial class PIXEL_PACK {
			public static LocString COPY_ACTIVE_TO_STANDBY = "Copy active colors to standby";
			public static LocString COPY_STANDBY_TO_ACTIVE = "Copy standby colors to active";
			public static LocString SWAP_COLORS = "Swap active and standby colors";
		}

		public partial class OTHER_SIDESCREENS {
			// The art style screen's clear button, a picture with only a tooltip
			public static LocString CLEAR_ARTWORK = "Clear";
		}

		// (end of the rest)

		// The crew assignment, the module picker and the Workshop reader.
		public partial class WORKSHOP_SIDESCREEN {
			// First line of a side screen added by a mod, read by the generic reader
			public static LocString UNVERIFIED = "unverified mod screen";
		}

		// (end of secondary screens)
	}
}
