using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.UI;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Input {
	// The game has global types of these names.
	using Navigator = OniAccess.UI.Navigator;
	using Screen = OniAccess.Screens.Screen;

	/// <summary>
	/// Which keys are live for the screens that are up: the rule for a screen
	/// the player types into.
	/// </summary>
	public class LiveKeysTests: IDisposable {
		private static readonly InputCategory TextEdit = new InputCategory("test.text_edit", () => "test.text_edit", inMenus: true);

		private sealed class SilentNavigator: Navigator {
			public override bool HasFocus => false;
			public override void Attach(Screen screen) { }
			public override void Blur() { }
			public override void EnsureFocus() { }
			public override bool OnInputJustPressed(InputAction action) => false;
		}

		private sealed class TestScreen: Screen {
			private readonly InputCategory[] _categories;
			private readonly bool _typing;
			public bool Active;
			public TestScreen(string key, bool typing, params InputCategory[] categories) {
				Key = key;
				_typing = typing;
				_categories = categories;
			}
			public override string Key { get; }
			public override int Layer => _typing ? 10 : 0;
			public override bool IsActive() => Active;
			public override IReadOnlyList<InputCategory> InputCategories => _categories;
			public override bool BlocksGlobalKeys => _typing;
			public override void OnFocus() { }
		}

		private readonly InputBinding _toggle = new KeyboardBinding(KeyCode.F12, ctrl: true, shift: true);
		private readonly InputBinding _settings = new KeyboardBinding(KeyCode.F12);
		private readonly InputBinding _confirm = new KeyboardBinding(KeyCode.Return);
		private readonly InputBinding _menuDown = new KeyboardBinding(KeyCode.DownArrow);
		private readonly TestScreen _menu = new TestScreen("menu", false, InputCategory.UI) { Active = true };
		private readonly TestScreen _field = new TestScreen("field", true, TextEdit);

		public LiveKeysTests() {
			ScreenManager.Reset();
			ScreenManager.GameScreens = () => null;
			Navigation.Active = new SilentNavigator();
			InputManager.Reset();
			InputManager.Register("test.toggle", () => "toggle", InputCategory.Always).AddBinding(_toggle);
			InputManager.Register("test.settings", () => "settings", InputCategory.Global).AddBinding(_settings);
			InputManager.Register("test.confirm", () => "confirm", TextEdit).AddBinding(_confirm);
			InputManager.Register("test.down", () => "down", InputCategory.UI).AddBinding(_menuDown);
			ScreenManager.Register(_menu);
			ScreenManager.Register(_field);
		}

		public void Dispose() {
			InputManager.Reset();
			ScreenManager.Reset();
			Navigation.Active = new GraphNavigator();
		}

		// The priorities table binds 0 to 5, the details screen Backslash: on such a
		// screen the key acts and its character is not text for the search. On a
		// screen that binds nothing there, the key joins a search that is under
		// way, and the game does not get it.
		[Fact]
		public void AKeyThatTypesBelongsToItsLiveActionOrElseToARunningSearch() {
			var five = new KeyboardBinding(KeyCode.Alpha5);
			InputManager.Register("test.priority5", () => "priority 5", InputCategory.UI).AddBinding(five);
			ScreenManager.Tick();
			InputManager.TakesTypedText = () => true;
			bool searching = true;
			InputManager.Searching = () => searching;
			KeyCode down = KeyCode.None;
			InputManager.IsDown = binding => binding.Key == down;
			string typed = "";
			TypedText.Reset();
			TypedText.Source = () => typed;
			TypedText.KeyDown = () => down != KeyCode.None;
			TypedText.BackspaceDown = () => false;
			try {
				// The digit has a live action: it stays live, the game is kept from it,
				// and what it typed is withheld.
				down = KeyCode.Alpha5;
				typed = "5";
				InputManager.BeginFrame();
				Assert.True(InputManager.IsLive(five));
				Assert.True(InputManager.Claims(KeyCode.Alpha5, false, false, false));
				Assert.Equal("", TypedText.Take());

				// The key is released; a hyphen has no action: it reaches the search.
				down = KeyCode.None;
				typed = "";
				TypedText.EndFrame();
				InputManager.BeginFrame();
				down = KeyCode.Minus;
				typed = "-";
				TypedText.EndFrame();
				InputManager.BeginFrame();
				Assert.Equal("-", TypedText.Take());
				Assert.True(InputManager.Claims(KeyCode.Minus, false, false, false));

				// A key with no action that types a character is kept from the game
				// while a search runs, with Shift too (a symbol), and not otherwise.
				Assert.True(InputManager.Claims(KeyCode.Slash, false, false, false));
				Assert.True(InputManager.Claims(KeyCode.Equals, false, true, false));
				Assert.False(InputManager.Claims(KeyCode.Slash, true, false, false));
				searching = false;
				Assert.False(InputManager.Claims(KeyCode.Slash, false, false, false));
				Assert.False(InputManager.Claims(KeyCode.F5, false, false, false));
			} finally {
				TypedText.Reset();
			}
		}

		private void Frame() {
			ScreenManager.Tick();
			InputManager.RebuildLive();
		}

		// While the player types into a screen, the settings key and the help key
		// must not fire on what they type; the edit's own keys run the edit, and
		// the mod's on and off key stays reachable.
		[Fact]
		public void AScreenThePlayerTypesIntoSwitchesGlobalKeysOffAndKeepsItsOwnAndTheToggle() {
			Frame();
			Assert.True(InputManager.IsLive(_settings));
			Assert.True(InputManager.IsLive(_menuDown));

			_field.Active = true;
			Frame();
			Assert.False(InputManager.IsLive(_settings));
			Assert.DoesNotContain(InputCategory.Global, InputManager.LiveCategories);
			Assert.True(InputManager.IsLive(_confirm));
			Assert.True(InputManager.IsLive(_toggle));
			Assert.False(InputManager.IsLive(_menuDown)); // the field's screen owns the keyboard

			_field.Active = false;
			Frame();
			Assert.True(InputManager.IsLive(_settings));
		}
	}
}
