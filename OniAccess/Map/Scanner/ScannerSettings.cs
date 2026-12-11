using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using OniAccess.Map.Scanner.Custom;
using OniAccess.Settings;

namespace OniAccess.Map.Scanner {
	/// <summary>
	/// The scanner's settings, in the "scanner" category ("Scanner Settings"),
	/// which the sound area shares for the direction earcon's settings. The
	/// player's own categories are a hidden setting there; their manager and
	/// editor are the scanner's screens.
	/// </summary>
	internal static class ScannerSettings {
		public const string CategoryPath = "scanner";

		private static BoolSetting _autoMove, _mass;
		private static JsonSetting _custom;

		/// <summary>Every scanner step moves the cursor to the entry. Default off.</summary>
		public static bool AutoMove => _autoMove.Value;

		/// <summary>Element clusters say their mass. Default on.</summary>
		public static bool MassReadout => _mass.Value;

		public static void SetAutoMove(bool on) => _autoMove.Set(on);

		internal static void Register() {
			var category = ModSettingsRegistry.EnsureCategory(CategoryPath, STRINGS.ONIACCESS.CONFIG.SECTION_SCANNER);
			_autoMove = new BoolSetting("auto_move_cursor", STRINGS.ONIACCESS.CONFIG.AUTO_MOVE_CURSOR, false);
			_mass = new BoolSetting("mass_readout", STRINGS.ONIACCESS.CONFIG.SCANNER_MASS_READOUT, true);
			// LegacyImport.CustomCategoriesKey names this setting and fills it from an older settings file.
			_custom = new JsonSetting("custom_categories", STRINGS.ONIACCESS.CONFIG.CUSTOM_SCANNER_CATEGORIES, new JArray()) {
				Hidden = true,
			};
			category.Add(_autoMove);
			category.Add(_mass);
			category.Add(_custom);
			CustomCategoryStore.Backing = new JsonBacking();
		}

		internal static void Reset() {
			_autoMove = null;
			_mass = null;
			_custom = null;
			CustomCategoryStore.Backing = null;
		}

		private sealed class JsonBacking: CustomCategoryStore.IBacking {
			public List<CustomScannerCategory> Load() => _custom.Get<List<CustomScannerCategory>>();
			public void Save(List<CustomScannerCategory> categories) => _custom.Set(categories);
		}
	}
}
