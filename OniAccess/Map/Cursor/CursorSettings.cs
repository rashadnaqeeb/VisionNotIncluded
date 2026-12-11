using OniAccess.Settings;

namespace OniAccess.Map.Cursor {
	/// <summary>Where an optional part of the tile readout goes.</summary>
	public enum ReadoutPlacement { Off, Append, Prepend }

	/// <summary>
	/// The cursor area's settings. Three categories of the settings menu are
	/// made here and are open to other areas, which add their own settings to
	/// them with <c>ModSettingsRegistry.EnsureCategory</c>: "tile_cursor", "cursor_skip"
	/// and "utility" (the utility readouts).
	/// </summary>
	public static class CursorSettings {
		public const string TileCursorCategory = "tile_cursor";
		public const string CursorSkipCategory = "cursor_skip";
		public const string UtilityCategory = "utility";

		private sealed class Registered {
			public ChoiceSetting CoordinateMode, RectSizeMode;
			public BoolSetting LockZoom, AnnounceBiomes, FlowReadout, StopAtBridgeMiddles, StopAtPorts;
		}

		private static Registered _settings;

		/// <summary>Coordinates in the tile readout. Default off.</summary>
		public static ReadoutPlacement CoordinateMode => Placement(_settings.CoordinateMode);

		/// <summary>The size of a rectangle being dragged out, in the tile readout. Default off.</summary>
		public static ReadoutPlacement RectSizeMode => Placement(_settings.RectSizeMode);

		/// <summary>Whether a cursor move also sets the camera's zoom. Default on.</summary>
		public static bool LockZoom => _settings.LockZoom.Value;

		/// <summary>Whether an arrow move into another biome says its name. Default on.</summary>
		public static bool AnnounceBiomeChanges => _settings.AnnounceBiomes.Value;

		/// <summary>Whether pipes, rails and wires read their flow and load. Default on.</summary>
		public static bool FlowDirectionReadout => _settings.FlowReadout.Value;

		/// <summary>Whether a skip along a line stops on a bridge's middle. Default off.</summary>
		public static bool SkipStopsAtBridgeMiddles => _settings.StopAtBridgeMiddles.Value;

		/// <summary>Whether a skip along a line stops at a building's port. Default off.</summary>
		public static bool SkipStopsAtPorts => _settings.StopAtPorts.Value;

		private static ReadoutPlacement Placement(ChoiceSetting setting) {
			switch (setting.ValueId) {
				case "append": return ReadoutPlacement.Append;
				case "prepend": return ReadoutPlacement.Prepend;
				default: return ReadoutPlacement.Off;
			}
		}

		private static ChoiceSetting PlacementSetting(string key, LocString label, LocString off, LocString append, LocString prepend) =>
			new ChoiceSetting(key, label, new[] {
				new Choice("off", off),
				new Choice("append", append),
				new Choice("prepend", prepend),
			}, "off");

		internal static void Register() {
			_settings = new Registered();
			var cursor = new CategorySetting(TileCursorCategory, STRINGS.ONIACCESS.CONFIG.SECTION_TILE_CURSOR);
			// The coordinate mode's values say what they place.
			_settings.CoordinateMode = PlacementSetting("coordinate_mode", STRINGS.ONIACCESS.CONFIG.COORDINATE_MODE,
				STRINGS.ONIACCESS.TILE_CURSOR.COORD_OFF, STRINGS.ONIACCESS.TILE_CURSOR.COORD_APPEND, STRINGS.ONIACCESS.TILE_CURSOR.COORD_PREPEND);
			_settings.RectSizeMode = PlacementSetting("rect_size_mode", STRINGS.ONIACCESS.CONFIG.RECT_SIZE_MODE,
				STRINGS.ONIACCESS.CONFIG.MODE_OFF, STRINGS.ONIACCESS.CONFIG.MODE_APPEND, STRINGS.ONIACCESS.CONFIG.MODE_PREPEND);
			_settings.LockZoom = new BoolSetting("lock_zoom", STRINGS.ONIACCESS.CONFIG.LOCK_ZOOM, true);
			_settings.AnnounceBiomes = new BoolSetting("announce_biome_changes", STRINGS.ONIACCESS.CONFIG.ANNOUNCE_BIOME_CHANGES, true);
			cursor.Add(_settings.CoordinateMode);
			cursor.Add(_settings.RectSizeMode);
			cursor.Add(_settings.LockZoom);
			cursor.Add(_settings.AnnounceBiomes);
			ModSettings.Root.Add(cursor);

			var skip = new CategorySetting(CursorSkipCategory, STRINGS.ONIACCESS.CONFIG.SECTION_CURSOR_SKIP);
			_settings.StopAtBridgeMiddles = new BoolSetting("stop_at_bridge_middles", STRINGS.ONIACCESS.CONFIG.SKIP_STOPS_AT_BRIDGE_MIDDLES, false);
			_settings.StopAtPorts = new BoolSetting("stop_at_ports", STRINGS.ONIACCESS.CONFIG.SKIP_STOPS_AT_PORTS, false);
			skip.Add(_settings.StopAtBridgeMiddles);
			skip.Add(_settings.StopAtPorts);
			ModSettings.Root.Add(skip);

			var utility = new CategorySetting(UtilityCategory, STRINGS.ONIACCESS.CONFIG.SECTION_UTILITY);
			_settings.FlowReadout = new BoolSetting("flow_direction_readout", STRINGS.ONIACCESS.CONFIG.FLOW_DIRECTION_READOUT, true);
			utility.Add(_settings.FlowReadout);
			ModSettings.Root.Add(utility);
		}

		internal static void Reset() => _settings = null;
	}
}
