using OniAccess.Map.Cursor;
using OniAccess.Settings;

namespace OniAccess.Audio {
	/// <summary>
	/// The switch and volume of every earcon, in the categories they had in
	/// 1.8.2: Tile Cursor Settings, Scanner Settings, Utility Readouts and
	/// Miscellaneous. Not imported from 1.8.2: they start at these defaults.
	///
	/// A volume is a percentage of the sound as recorded, 0 to 200 in steps of
	/// 1 (1.8.2's 0.00 to 2.00 in steps of 0.01), and is the FMOD channel
	/// volume divided by 100.
	/// </summary>
	internal static class AudioSettings {
		public const string MiscCategory = "misc";

		private static BoolSetting _passability, _footsteps, _temperatureBand, _scannerDirection,
			_utilityPresence, _pipeShape, _flow, _followMovement, _sweeperPickup;
		private static IntSetting _passabilityVolume, _footstepVolume, _temperatureBandVolume, _scannerDirectionVolume,
			_utilityPresenceVolume, _pipeShapeVolume, _flowVolume, _followMovementVolume, _sweeperPickupVolume;

		public static bool Passability => _passability.Value;
		public static float PassabilityVolume => Volume(_passabilityVolume);
		public static bool Footsteps => _footsteps.Value;
		public static float FootstepVolume => Volume(_footstepVolume);
		public static bool TemperatureBand => _temperatureBand.Value;
		public static float TemperatureBandVolume => Volume(_temperatureBandVolume);
		public static bool ScannerDirection => _scannerDirection.Value;
		public static float ScannerDirectionVolume => Volume(_scannerDirectionVolume);
		public static bool UtilityPresence => _utilityPresence.Value;
		public static float UtilityPresenceVolume => Volume(_utilityPresenceVolume);
		public static bool PipeShape => _pipeShape.Value;
		public static float PipeShapeVolume => Volume(_pipeShapeVolume);
		public static bool Flow => _flow.Value;
		public static float FlowVolume => Volume(_flowVolume);
		public static bool FollowMovement => _followMovement.Value;
		public static float FollowMovementVolume => Volume(_followMovementVolume);
		public static bool SweeperPickup => _sweeperPickup.Value;
		public static float SweeperPickupVolume => Volume(_sweeperPickupVolume);

		private static float Volume(IntSetting percent) => percent.Value / 100f;

		private static IntSetting Percent(string key, LocString label, int defaultPercent) =>
			new IntSetting(key, label, defaultPercent, 0, 200) { Percent = true };

		internal static void Register() {
			var cursor = ModSettingsRegistry.EnsureCategory(CursorSettings.TileCursorCategory, STRINGS.ONIACCESS.CONFIG.SECTION_TILE_CURSOR);
			_passability = new BoolSetting("passability_earcons", STRINGS.ONIACCESS.CONFIG.PASSABILITY_EARCONS, false);
			_passabilityVolume = Percent("passability_volume", STRINGS.ONIACCESS.CONFIG.PASSABILITY_VOLUME, 25);
			_footsteps = new BoolSetting("footstep_earcons", STRINGS.ONIACCESS.CONFIG.FOOTSTEP_EARCONS, true);
			_footstepVolume = Percent("footstep_volume", STRINGS.ONIACCESS.CONFIG.FOOTSTEP_VOLUME, 150);
			_temperatureBand = new BoolSetting("temperature_band_earcons", STRINGS.ONIACCESS.CONFIG.TEMPERATURE_BAND_EARCONS, false);
			_temperatureBandVolume = Percent("temperature_band_volume", STRINGS.ONIACCESS.CONFIG.TEMPERATURE_BAND_VOLUME, 25);
			cursor.Add(_passability).Add(_passabilityVolume).Add(_footsteps).Add(_footstepVolume)
				.Add(_temperatureBand).Add(_temperatureBandVolume);

			// The scanner's own settings come first in its category; the
			// direction earcon follows them, as in 1.8.2.
			var scanner = ModSettingsRegistry.EnsureCategory(Map.Scanner.ScannerSettings.CategoryPath, STRINGS.ONIACCESS.CONFIG.SECTION_SCANNER);
			_scannerDirection = new BoolSetting("scanner_direction_earcons", STRINGS.ONIACCESS.CONFIG.SCANNER_DIRECTION_EARCONS, false) { SortPriority = 1 };
			_scannerDirectionVolume = Percent("scanner_direction_volume", STRINGS.ONIACCESS.CONFIG.SCANNER_DIRECTION_VOLUME, 15);
			_scannerDirectionVolume.SortPriority = 1;
			scanner.Add(_scannerDirection).Add(_scannerDirectionVolume);

			// Before the flow direction readout, as in 1.8.2.
			var utility = ModSettingsRegistry.EnsureCategory(CursorSettings.UtilityCategory, STRINGS.ONIACCESS.CONFIG.SECTION_UTILITY);
			_utilityPresence = new BoolSetting("utility_presence_earcons", STRINGS.ONIACCESS.CONFIG.UTILITY_PRESENCE_EARCONS, false);
			_utilityPresenceVolume = Percent("utility_presence_volume", STRINGS.ONIACCESS.CONFIG.UTILITY_PRESENCE_VOLUME, 100);
			_pipeShape = new BoolSetting("pipe_shape_earcons", STRINGS.ONIACCESS.CONFIG.PIPE_SHAPE_EARCONS, false);
			_pipeShapeVolume = Percent("pipe_shape_volume", STRINGS.ONIACCESS.CONFIG.PIPE_SHAPE_VOLUME, 15);
			_flow = new BoolSetting("flow_sonification", STRINGS.ONIACCESS.CONFIG.FLOW_SONIFICATION, false);
			_flowVolume = Percent("flow_sonification_volume", STRINGS.ONIACCESS.CONFIG.FLOW_SONIFICATION_VOLUME, 5);
			foreach (var setting in new Setting[] { _utilityPresence, _utilityPresenceVolume, _pipeShape, _pipeShapeVolume, _flow, _flowVolume }) {
				setting.SortPriority = -1;
				utility.Add(setting);
			}

			// The sweeper's activity readout (Sweepers) stands between the two earcons.
			var misc = ModSettingsRegistry.EnsureCategory(MiscCategory, STRINGS.ONIACCESS.CONFIG.SECTION_MISC);
			_followMovement = new BoolSetting("follow_movement_earcons", STRINGS.ONIACCESS.CONFIG.FOLLOW_MOVEMENT_EARCONS, false);
			_followMovementVolume = Percent("follow_movement_volume", STRINGS.ONIACCESS.CONFIG.FOLLOW_MOVEMENT_VOLUME, 11);
			_sweeperPickup = new BoolSetting("sweeper_pickup_earcons", STRINGS.ONIACCESS.CONFIG.SWEEPER_PICKUP_EARCONS, true) { SortPriority = 2 };
			_sweeperPickupVolume = Percent("sweeper_pickup_volume", STRINGS.ONIACCESS.CONFIG.SWEEPER_PICKUP_VOLUME, 100);
			_sweeperPickupVolume.SortPriority = 2;
			misc.Add(_followMovement).Add(_followMovementVolume).Add(_sweeperPickup).Add(_sweeperPickupVolume);
		}

		internal static void Reset() {
			_passability = _footsteps = _temperatureBand = _scannerDirection = _utilityPresence = _pipeShape = _flow
				= _followMovement = _sweeperPickup = null;
			_passabilityVolume = _footstepVolume = _temperatureBandVolume = _scannerDirectionVolume = _utilityPresenceVolume
				= _pipeShapeVolume = _flowVolume = _followMovementVolume = _sweeperPickupVolume = null;
		}
	}
}
