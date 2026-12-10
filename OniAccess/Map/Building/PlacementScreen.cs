using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using KeyCode = UnityEngine.KeyCode;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Building {
	/// <summary>
	/// Placement as a mode over the map: up while one of the game's building
	/// tools is active. It has no lines of its own and shares the keyboard
	/// with the map: its keys shadow the map's keys of the same chord, the
	/// arrows and every other map key stay live, and every key it does not
	/// take (Escape among them) is the game's.
	/// </summary>
	internal sealed class PlacementScreen: Screen {
		public static readonly InputCategory Category = new InputCategory("build", () => STRINGS.ONIACCESS.KEY_CATEGORIES.BUILD, inMenus: false);
		private static readonly InputCategory[] Categories = { Category };

		public override string Key => "Placement";
		public override int Layer => Layers.Base + 1;
		public override bool Exclusive => false;
		public override bool StartUnfocused => true;
		public override bool AllowsTypeahead => false;
		public override IReadOnlyList<InputCategory> InputCategories => Categories;

		public override bool IsActive() => Placement.Active;

		/// <summary>The building is spoken by <see cref="Placement"/> when the game's tool comes on.</summary>
		public override void OnFocus() { }

		internal void OpenInfo() => PushChild(new BuildInfoScreen());

		private static PlacementScreen _instance;

		internal static void RegisterScreens() {
			_instance = new PlacementScreen();
			ScreenManager.Register(_instance);
		}

		internal static void Reset() => _instance = null;

		/// <summary>The placement keys, in its own context, and Tab on the map.</summary>
		internal static void RegisterInput() {
			// Tab on the map: the game's CycleSpeed, which the mod gives to backtick.
			InputManager.Register("map.action_menu", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_OPEN_ACTION_MENU, MapInput.Category, OpenMenuFromMap)
				.AddBinding(KeyCode.Tab);

			// Space: the game's TogglePause; pausing mid-placement is not wanted.
			BuildKey("build.place", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_PLACE, Placement.Place)
				.AddBinding(KeyCode.Space);
			BuildKey("build.place_and_exit", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_PLACE_AND_EXIT, Placement.Confirm)
				.AddBinding(KeyCode.Return).AddBinding(KeyCode.KeypadEnter);
			BuildKey("build.clear", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_CANCEL_CONSTRUCTION, Placement.Clear)
				.AddBinding(KeyCode.Space, shift: true);
			// R: the game's ManageResearch, whose screen is not open while placing.
			BuildKey("build.rotate", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_ROTATE, () => Placement.Rotate(reverse: false))
				.AddBinding(KeyCode.R).StandsFor(Action.RotateBuilding);
			BuildKey("build.rotate_back", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_ROTATE_REVERSE, () => Placement.Rotate(reverse: true))
				.AddBinding(KeyCode.R, shift: true);
			// Tab: as on the map.
			BuildKey("build.menu", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_BUILDING_LIST, BackToMenu)
				.AddBinding(KeyCode.Tab);
			// I: the game's Disinfect tool hotkey; a tool is not wanted mid-placement.
			BuildKey("build.info", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_INFO, () => _instance.OpenInfo())
				.AddBinding(KeyCode.I);
			// Shift+P: no game binding; bare P stays the game's Prioritize tool.
			BuildKey("build.ports", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_PORTS, Placement.Ports)
				.AddBinding(KeyCode.P, shift: true);
			// Ctrl+G: the game's Dig tool hotkey is bare G.
			BuildKey("build.rectangle_mode", () => STRINGS.ONIACCESS.BUILD_MENU.HELP_RECT_MODE, Placement.CycleRectangleMode)
				.AddBinding(KeyCode.G, ctrl: true);
			// 0 to 9: the game's build category hotkeys, which the mod blocks.
			for (int digit = 0; digit <= 9; digit++) {
				int value = digit;
				BuildKey("build.priority_" + digit, () => STRINGS.ONIACCESS.HELP.TOOLS_HELP.SET_PRIORITY, () => Placement.SetPriority(value))
					.Grouped("build.priority")
					.AddBinding(KeyCode.Alpha0 + digit).AddBinding(KeyCode.Keypad0 + digit);
			}
		}

		// A placement key acts only while the game's tool is still the one the
		// mode follows.
		private static InputAction BuildKey(string id, System.Func<string> help, System.Action handler) =>
			InputManager.Register(id, help, Category, () => {
				if (Placement.Current) handler();
			});

		private static void OpenMenuFromMap() {
			// Another tool's mode ends as the game's select tool comes on.
			if (!(PlayerController.Instance.ActiveTool is SelectTool)) SelectTool.Instance.Activate();
			ActionMenu.Open();
		}

		private static void BackToMenu() {
			var def = Placement.Def;
			Placement.ExitQuietly(sound: false);
			ActionMenu.OpenOn(def);
		}
	}
}
