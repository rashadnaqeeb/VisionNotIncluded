using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.UI;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Input {
	using Navigator = OniAccess.UI.Navigator;
	using Screen = OniAccess.Screens.Screen;

	/// <summary>Whether the game's key still works under the mod, as a tooltip's hint asks it.</summary>
	public class GameReceivesTests: IDisposable {
		private static readonly InputCategory Map = new InputCategory("test.map", () => "map", inMenus: false);

		private sealed class SilentNavigator: Navigator {
			public override bool HasFocus => false;
			public override void Attach(Screen screen) { }
			public override void Blur() { }
			public override void EnsureFocus() { }
			public override bool OnInputJustPressed(InputAction action) => false;
		}

		private sealed class TestScreen: Screen {
			private readonly InputCategory[] _categories;
			private readonly bool _menu;
			public TestScreen(string key, bool menu, int layer, params InputCategory[] categories) {
				Key = key;
				_menu = menu;
				Layer = layer;
				_categories = categories;
			}
			public override string Key { get; }
			public override int Layer { get; }
			public override bool Exclusive => _menu;
			public override bool IsActive() => true;
			public override IReadOnlyList<InputCategory> InputCategories => _categories;
			public override void OnFocus() { }
		}

		private readonly Func<BindingEntry[]> _liveBindings = ModInputRouter.GameBindings;

		public GameReceivesTests() {
			InputUtil.IsMacOverride = false;
			ScreenManager.Reset();
			ScreenManager.GameScreens = () => null;
			Navigation.Active = new SilentNavigator();
			InputManager.Reset();
			InputManager.Register("test.menu_enter", () => "enter", InputCategory.UI).AddBinding(KeyCode.Return);
			InputManager.Register("test.map_f", () => "f", Map).AddBinding(KeyCode.F);
			ScreenManager.Register(new TestScreen("map", menu: false, layer: 0, Map));
			ScreenManager.Register(new TestScreen("menu", menu: true, layer: 10, InputCategory.UI));
			ScreenManager.Tick();
			ModInputRouter.GameBindings = () => new[] {
				new BindingEntry("Root", GamepadButton.NumButtons, KKeyCode.Return, Modifier.None, global::Action.DialogSubmit),
				new BindingEntry("Root", GamepadButton.NumButtons, KKeyCode.F, Modifier.None, global::Action.ManageConsumables),
				new BindingEntry("Root", GamepadButton.NumButtons, KKeyCode.W, Modifier.None, global::Action.PanUp),
			};
		}

		public void Dispose() {
			ModInputRouter.GameBindings = _liveBindings;
			InputManager.Reset();
			ScreenManager.Reset();
			Navigation.Active = new GraphNavigator();
			InputUtil.IsMacOverride = null;
		}

		// Read in a menu, a hint keeps the game's key unless something outside the menus has it:
		// the menu's own Enter lasts only while it is open. The map's own key, a key the router
		// blocks and a key the game does not bind are not the game's.
		[Fact]
		public void AMenusOwnKeysDoNotHideTheGamesKey() {
			Assert.True(ModInputRouter.GameReceives(KKeyCode.Return, Modifier.None));
			Assert.False(ModInputRouter.GameReceives(KKeyCode.F, Modifier.None));
			Assert.False(ModInputRouter.GameReceives(KKeyCode.W, Modifier.None));
			Assert.False(ModInputRouter.GameReceives(KKeyCode.Q, Modifier.None));
		}
	}
}
