using OniAccess.Input;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The details screen: its tabs, the user menu, and one typed section per side screen class.
	///
	/// This area's entry points, called from <see cref="OniAccess.Areas"/> in the
	/// module's load, frame and unload. Everything the area registers is
	/// registered here, so no shared file changes when the area grows. What the
	/// area hooks into the game or the host is undone in <see cref="Dispose"/>,
	/// or a module reload doubles it.
	/// </summary>
	internal static class DetailsRegistration {
		/// <summary>The details screen's own keys. The screen lists it before the
		/// menu keys, so Tab and Shift+Tab are the screen's there.</summary>
		public static readonly InputCategory Keys = new InputCategory("details", () => STRINGS.ONIACCESS.HANDLERS.DETAILS_SCREEN, inMenus: true);

		/// <summary>The area's keys: <c>InputManager.Register(...)</c>, and its own input categories.</summary>
		public static void RegisterInput() {
			InputManager.Register("details.next_tab", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Keys,
				() => EntityDetailsScreen.Instance.CycleTab(1)).AddBinding(KeyCode.Tab).Repeating();
			InputManager.Register("details.prev_tab", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Keys,
				() => EntityDetailsScreen.Instance.CycleTab(-1)).AddBinding(KeyCode.Tab, shift: true).Repeating();
			InputManager.Register("details.next_group", () => STRINGS.ONIACCESS.HELP.SWITCH_SECTION, Keys,
				() => EntityDetailsScreen.Instance.CycleGroup(1)).AddBinding(KeyCode.Tab, ctrl: true).Repeating();
			InputManager.Register("details.prev_group", () => STRINGS.ONIACCESS.HELP.SWITCH_SECTION, Keys,
				() => EntityDetailsScreen.Instance.CycleGroup(-1)).AddBinding(KeyCode.Tab, ctrl: true, shift: true).Repeating();
			// The game's own Copy Settings shortcut (Action.BuildingUtility1,
			// Backslash by default) presses the same user menu button, and does
			// not act while the details screen owns the keyboard.
			InputManager.Register("details.copy_settings", () => STRINGS.ONIACCESS.HELP.COPY_SETTINGS, Keys,
				() => EntityDetailsScreen.Instance.CopySettings()).AddBinding(KeyCode.Backslash).StandsFor(Action.BuildingUtility1);
			// The game's own Copy Building shortcut (Action.CopyBuilding, B by
			// default) presses the same build menu button, and does not act while
			// the details screen owns the keyboard. A bare letter cannot be a key
			// here: letters are this screen's type-ahead search. So Ctrl+B.
			InputManager.Register("details.copy_building", () => STRINGS.ONIACCESS.DETAILS.COPY_BUILDING, Keys,
				() => EntityDetailsScreen.Instance.CopyBuilding()).AddBinding(KeyCode.B, ctrl: true).StandsFor(Action.CopyBuilding);
			RecipeQueueScreen.RegisterInput();
		}

		/// <summary>The area's settings and events, before the saved settings load.</summary>
		public static void RegisterSettings() { }

		/// <summary>The area's screens: <c>ScreenManager.RegisterGame</c> and <c>ScreenManager.Register</c>.</summary>
		public static void RegisterScreens() {
			ScreenManager.RegisterGame<DetailsScreen>(view => new EntityDetailsScreen(view));
			SideScreenCatalog.RegisterAll();
		}

		/// <summary>After the saved settings have loaded and speech is up.</summary>
		public static void Start() { }

		/// <summary>Every frame, after the screens.</summary>
		public static void Tick() => DetailsReturn.Tick();

		/// <summary>Undo what the area hooked. Harmony patches declared with
		/// attributes are removed by the module itself.</summary>
		public static void Dispose() {
			SideScreens.Reset();
			SecondaryScreens.Reset();
			PropertiesSections.Reset();
			DetailsReturn.Reset();
			ActionsTab.Reset();
			EntityDetailsScreen.Instance = null;
		}
	}
}
