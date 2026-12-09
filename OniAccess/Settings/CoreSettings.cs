using OniAccess.Input;

namespace OniAccess.Settings {
	/// <summary>
	/// The settings no single area owns: the verbose interface switch, and a
	/// binding setting for every registered key.
	/// </summary>
	internal static class CoreSettings {
		public const string KeysCategory = "keys";

		public static void Register() {
			var verbose = new BoolSetting("verbose_ui", STRINGS.ONIACCESS.CONFIG.VERBOSE_UI, false) {
				Description = STRINGS.ONIACCESS.CONFIG.VERBOSE_UI_TOOLTIP,
			};
			ModSettings.Root.Add(verbose);
			Verbosity.Source = () => verbose.Value;
		}

		/// <summary>One binding setting per key, so rebound keys are saved. After
		/// every area has registered its input, before the saved settings load.</summary>
		public static void RegisterBindings() {
			var keys = new CategorySetting(KeysCategory, STRINGS.ONIACCESS.HANDLERS.KEY_BINDINGS) { Hidden = true };
			ModSettings.Root.Add(keys);
			foreach (var action in InputManager.Actions) keys.Add(new BindingSetting(action));
			InputManager.CloseRegistration();
		}

		public static void Reset() => Verbosity.Source = null;
	}
}
