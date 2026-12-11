using OniAccess.Map.Cursor;
using OniAccess.Settings;

namespace OniAccess.Audio {
	/// <summary>
	/// One earcon's two settings: whether it plays, and how loud. The volume is
	/// a percentage of the sound as recorded, 0 to 200.
	/// </summary>
	internal sealed class EarconSetting {
		private readonly BoolSetting _on;
		private readonly IntSetting _volume;

		public EarconSetting(CategorySetting category, string key, LocString label, bool on,
				string volumeKey, LocString volumeLabel, int percent, int sortPriority = 0) {
			_on = new BoolSetting(key, label, on) { SortPriority = sortPriority };
			_volume = new IntSetting(volumeKey, volumeLabel, percent, 0, 200) { Percent = true, SortPriority = sortPriority };
			category.Add(_on).Add(_volume);
		}

		public bool On => _on.Value;

		/// <summary>The FMOD channel volume: 1 for the sound as recorded.</summary>
		public float Volume => _volume.Value / 100f;
	}

	/// <summary>The switch and volume of every earcon, in the categories of the
	/// settings menu they belong to, which other areas own or share.</summary>
	internal static class AudioSettings {
		public const string MiscCategory = "misc";

		public static EarconSetting Passability { get; private set; }
		public static EarconSetting Footsteps { get; private set; }
		public static EarconSetting TemperatureBand { get; private set; }
		public static EarconSetting ScannerDirection { get; private set; }
		public static EarconSetting UtilityPresence { get; private set; }
		public static EarconSetting PipeShape { get; private set; }
		public static EarconSetting Flow { get; private set; }
		public static EarconSetting FollowMovement { get; private set; }
		public static EarconSetting SweeperPickup { get; private set; }

		internal static void Register() {
			var cursor = ModSettingsRegistry.EnsureCategory(CursorSettings.TileCursorCategory, STRINGS.ONIACCESS.CONFIG.SECTION_TILE_CURSOR);
			Passability = new EarconSetting(cursor, "passability_earcons", STRINGS.ONIACCESS.CONFIG.PASSABILITY_EARCONS, false,
				"passability_volume", STRINGS.ONIACCESS.CONFIG.PASSABILITY_VOLUME, 25);
			Footsteps = new EarconSetting(cursor, "footstep_earcons", STRINGS.ONIACCESS.CONFIG.FOOTSTEP_EARCONS, true,
				"footstep_volume", STRINGS.ONIACCESS.CONFIG.FOOTSTEP_VOLUME, 150);
			TemperatureBand = new EarconSetting(cursor, "temperature_band_earcons", STRINGS.ONIACCESS.CONFIG.TEMPERATURE_BAND_EARCONS, false,
				"temperature_band_volume", STRINGS.ONIACCESS.CONFIG.TEMPERATURE_BAND_VOLUME, 25);

			// After the scanner's own settings.
			var scanner = ModSettingsRegistry.EnsureCategory(Map.Scanner.ScannerSettings.CategoryPath, STRINGS.ONIACCESS.CONFIG.SECTION_SCANNER);
			ScannerDirection = new EarconSetting(scanner, "scanner_direction_earcons", STRINGS.ONIACCESS.CONFIG.SCANNER_DIRECTION_EARCONS, false,
				"scanner_direction_volume", STRINGS.ONIACCESS.CONFIG.SCANNER_DIRECTION_VOLUME, 15, sortPriority: 1);

			// Before the flow direction readout.
			var utility = ModSettingsRegistry.EnsureCategory(CursorSettings.UtilityCategory, STRINGS.ONIACCESS.CONFIG.SECTION_UTILITY);
			UtilityPresence = new EarconSetting(utility, "utility_presence_earcons", STRINGS.ONIACCESS.CONFIG.UTILITY_PRESENCE_EARCONS, false,
				"utility_presence_volume", STRINGS.ONIACCESS.CONFIG.UTILITY_PRESENCE_VOLUME, 100, sortPriority: -1);
			PipeShape = new EarconSetting(utility, "pipe_shape_earcons", STRINGS.ONIACCESS.CONFIG.PIPE_SHAPE_EARCONS, false,
				"pipe_shape_volume", STRINGS.ONIACCESS.CONFIG.PIPE_SHAPE_VOLUME, 15, sortPriority: -1);
			Flow = new EarconSetting(utility, "flow_sonification", STRINGS.ONIACCESS.CONFIG.FLOW_SONIFICATION, false,
				"flow_sonification_volume", STRINGS.ONIACCESS.CONFIG.FLOW_SONIFICATION_VOLUME, 5, sortPriority: -1);

			// The sweeper's activity readout (Sweepers) stands between the two earcons.
			var misc = ModSettingsRegistry.EnsureCategory(MiscCategory, STRINGS.ONIACCESS.CONFIG.SECTION_MISC);
			FollowMovement = new EarconSetting(misc, "follow_movement_earcons", STRINGS.ONIACCESS.CONFIG.FOLLOW_MOVEMENT_EARCONS, false,
				"follow_movement_volume", STRINGS.ONIACCESS.CONFIG.FOLLOW_MOVEMENT_VOLUME, 11);
			SweeperPickup = new EarconSetting(misc, "sweeper_pickup_earcons", STRINGS.ONIACCESS.CONFIG.SWEEPER_PICKUP_EARCONS, true,
				"sweeper_pickup_volume", STRINGS.ONIACCESS.CONFIG.SWEEPER_PICKUP_VOLUME, 100, sortPriority: 2);
		}

		internal static void Reset() {
			Passability = Footsteps = TemperatureBand = ScannerDirection = UtilityPresence = PipeShape = Flow
				= FollowMovement = SweeperPickup = null;
		}
	}
}
