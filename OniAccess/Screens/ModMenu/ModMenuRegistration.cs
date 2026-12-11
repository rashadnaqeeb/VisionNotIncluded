using System.Collections.Generic;
using System.IO;
using OniAccess.Input;
using OniAccess.Modularity;
using OniAccess.Settings;
using OniAccess.Speech;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.ModMenu {
	/// <summary>
	/// The mod's own menus: settings, key rebinding, generated help, the voice
	/// list, the update check.
	/// </summary>
	internal sealed class ModMenuRegistration: Area {
		public override string Name => "mod menu";

		public const string SettingsKey = "mod.settings";
		public const string HelpKey = "mod.help";

		private static BoolSetting _checkForUpdates;

		/// <summary>The settings key and the help key, live everywhere but in a
		/// text being typed (<see cref="Screen.BlocksGlobalKeys"/>); and the key that
		/// cancels capturing a new key, live only there.</summary>
		public override void RegisterInput() {
			// F12 and Shift+/ have no game binding.
			InputManager.Register(SettingsKey, () => STRINGS.ONIACCESS.HELP.OPEN_CONFIG, InputCategory.Global, SettingsScreen.Toggle)
				.AddBinding(KeyCode.F12)
				.Essential(); // the way back here to repair the keys
			InputManager.Register(HelpKey, () => STRINGS.ONIACCESS.MOD_MENU.OPEN_HELP, InputCategory.Global, HelpScreen.Toggle)
				.AddBinding(KeyCode.Slash, shift: true);
			InputManager.Register(KeyCaptureScreen.CancelKey, () => STRINGS.ONIACCESS.HELP.CLOSE, KeyCaptureScreen.Category, KeyCaptureScreen.Cancel)
				.AddBinding(KeyCode.Escape)
				.Essential();
		}

		/// <summary>The Interface section, the rows that open the voice list and the
		/// custom scanner categories. The keys are all registered by now and still
		/// have their defaults, which rebinding needs to know.</summary>
		public override void RegisterSettings() {
			KeyRebinding.NoteDefaults();

			// The verbose switch is the settings layer's own, at the top of the tree;
			// the menu shows it under Interface, after Speech. The section adds
			// nothing to the saved names.
			var root = ModSettings.Root;
			var verbose = root.GetByKey("verbose_ui");
			var speech = root.GetByKey("speech");
			var interfaceSection = new CategorySetting("interface", STRINGS.ONIACCESS.CONFIG.SECTION_INTERFACE, includeInPath: false);
			_checkForUpdates = new BoolSetting("check_for_updates", STRINGS.ONIACCESS.CONFIG.CHECK_FOR_UPDATES, true) {
				// Steam updates a Workshop copy itself.
				VisibleWhen = () => !UpdateCheck.IsWorkshopInstall,
			};
			root.Remove(verbose);
			interfaceSection.Add(verbose).Add(_checkForUpdates);
			PlaceAfter(root, speech, interfaceSection);

			SpeechManager.Default.VoiceRow.Run = VoicePickerScreen.Open;
			SettingRows.Extras["speech.output"] = () => SpeechManager.SpeakingThrough;

			var scanner = ModSettingsRegistry.EnsureCategory(Map.Scanner.ScannerSettings.CategoryPath, STRINGS.ONIACCESS.CONFIG.SECTION_SCANNER);
			scanner.Add(new ActionSetting("custom_categories_open", STRINGS.ONIACCESS.CONFIG.CUSTOM_SCANNER_CATEGORIES,
				Map.Scanner.ScannerRegistration.OpenCustomCategories) { SortPriority = 10 });
		}

		// Put a section right after another among the root's sections, keeping
		// every other section where its area put it.
		private static void PlaceAfter(CategorySetting root, Setting before, Setting section) {
			var after = new List<Setting>();
			bool past = before == null;
			foreach (var child in root.Children) {
				if (past) after.Add(child);
				if (child == before) past = true;
			}
			foreach (var child in after) root.Remove(child);
			root.Add(section);
			foreach (var child in after) root.Add(child);
		}

		public override void RegisterScreens() {
			ScreenManager.Register(new SettingsScreen());
			ScreenManager.Register(new HelpScreen());
		}

		/// <summary>The saved keys have loaded: a default another key has taken gives
		/// way. On the first load of a session, the update check starts.</summary>
		public override void Start() {
			KeyRebinding.GiveWay();
			if (ModuleLoader.Generation == 1) StartUpdateCheck();
		}

		private static void StartUpdateCheck() {
			if (!_checkForUpdates.Value) {
				Log.Info("Update check: off in the settings");
				return;
			}
			if (UpdateCheck.IsWorkshopInstall) {
				Log.Info("Update check: skipped for a Steam Workshop copy, which Steam updates");
				return;
			}
			System.Func<string> fetch = UpdateCheck.FetchLatest;
#if DEBUG
			string stand = Path.Combine(Mod.DataDir, UpdateCheck.DevReleaseFile);
			if (File.Exists(stand)) {
				Log.Info("Update check: reading the release from " + UpdateCheck.DevReleaseFile + ", not GitHub");
				fetch = () => File.ReadAllText(stand);
			}
#endif
			UpdateCheck.Start(Mod.Version, fetch);
			UpdateAnnouncer.Arm();
		}

		public override void Tick() => UpdateAnnouncer.Tick();

		public override void Dispose() {
			UpdateAnnouncer.Reset();
			UpdateCheck.Reset();
			SettingsScreen.Reset();
			HelpScreen.Reset();
			KeyRebinding.Clear();
			SettingRows.Extras.Clear();
			_checkForUpdates = null;
		}
	}
}
