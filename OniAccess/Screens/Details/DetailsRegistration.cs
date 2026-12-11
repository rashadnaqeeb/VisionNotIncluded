using OniAccess.Input;
using UnityEngine;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// The details screen: its tabs, the user menu, and one typed section per side screen class.
	/// </summary>
	internal sealed class DetailsRegistration: Area {
		public override string Name => "details";

		/// <summary>The details screen's own keys. The screen lists it before the
		/// menu keys, so Tab and Shift+Tab are the screen's there.</summary>
		public static readonly InputCategory Keys = new InputCategory("details", () => STRINGS.ONIACCESS.HANDLERS.DETAILS_SCREEN, inMenus: true);

		public override void RegisterInput() {
			InputManager.Register("details.next_tab", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Keys,
				() => EntityDetailsScreen.Instance.CycleTab(1)).AddBinding(KeyCode.Tab).Repeating();
			InputManager.Register("details.prev_tab", () => STRINGS.ONIACCESS.HELP.SWITCH_PANEL, Keys,
				() => EntityDetailsScreen.Instance.CycleTab(-1)).AddBinding(KeyCode.Tab, shift: true).Repeating();
			InputManager.Register("details.next_group", () => STRINGS.ONIACCESS.HELP.SWITCH_SECTION, Keys,
				() => EntityDetailsScreen.Instance.CycleGroup(1)).AddBinding(KeyCode.Tab, ctrl: true).Repeating().Fixed();
			InputManager.Register("details.prev_group", () => STRINGS.ONIACCESS.HELP.SWITCH_SECTION, Keys,
				() => EntityDetailsScreen.Instance.CycleGroup(-1)).AddBinding(KeyCode.Tab, ctrl: true, shift: true).Repeating().Fixed();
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

		public override void RegisterScreens() {
			ScreenManager.RegisterGame<DetailsScreen>(view => new EntityDetailsScreen(view));
			SideScreenCatalog.RegisterAll();
		}

		public override void Tick() => DetailsReturn.Tick();

		public override void Dispose() {
			SideScreens.Reset();
			PropertiesSections.Reset();
			DetailsReturn.Reset();
			ActionsTab.Reset();
			EntityDetailsScreen.Instance = null;
		}
	}
}
