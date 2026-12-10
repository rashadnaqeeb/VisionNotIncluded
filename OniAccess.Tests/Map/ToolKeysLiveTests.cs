using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Map.Tools;
using OniAccess.Screens;
using OniAccess.UI;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Map {
	using Navigator = OniAccess.UI.Navigator;
	using Screen = OniAccess.Screens.Screen;

	/// <summary>
	/// The tool modes' keys are live only while a tool's mode is current: on
	/// the plain map the game keeps F (its consumables table), Space (pause),
	/// Enter and the digits.
	/// </summary>
	public class ToolKeysLiveTests: IDisposable {
		private sealed class SilentNavigator: Navigator {
			public override bool HasFocus => false;
			public override void Attach(Screen screen) { }
			public override void Blur() { }
			public override void EnsureFocus() { }
			public override bool OnInputJustPressed(InputAction action) => false;
		}

		// The plain map: its own category, sharing the keyboard with the game.
		private sealed class PlainMap: Screen {
			private static readonly InputCategory[] Categories = { MapInput.Category };
			public override string Key => "test.map";
			public override bool Exclusive => false;
			public override bool StartUnfocused => true;
			public override bool IsActive() => true;
			public override IReadOnlyList<InputCategory> InputCategories => Categories;
			public override void OnFocus() { }
		}

		// Registering the keys starts the navigator, which hooks itself into the
		// input method and line review; these are put back afterwards.
		private readonly Action<bool> _setIme = Navigation.SetIme;
		private readonly Func<string> _focusedText = OniAccess.Speech.LineReview.FocusedText;
		private readonly Func<object> _focusedIdentity = OniAccess.Speech.LineReview.FocusedIdentity;

		public ToolKeysLiveTests() {
			Navigation.SetIme = on => { };
			// The platform is read from Unity, which the tests do not run. Windows
			// chords: on a Mac a Command chord is also claimed as the bare key the
			// game sees (KeyboardBinding.IsGameChord), which is the input layer's.
			InputUtil.IsMacOverride = false;
			MapInput.Reset();
			Navigation.Reset();
			InputManager.Reset();
			ScreenManager.Reset();
			ScreenManager.GameScreens = () => null;
			// Every key, as the module's load registers them.
			CoreInput.Register();
			foreach (var area in Areas.All) area.RegisterInput();
			Navigation.Active = new SilentNavigator();
			ScreenManager.Register(new PlainMap());
			ScreenManager.Register(new ToolModeScreen());
		}

		public void Dispose() {
			MapInput.Reset();
			Navigation.Reset();
			InputManager.Reset();
			ScreenManager.Reset();
			InputUtil.IsMacOverride = null;
			Navigation.SetIme = _setIme;
			OniAccess.Speech.LineReview.FocusedText = _focusedText;
			OniAccess.Speech.LineReview.FocusedIdentity = _focusedIdentity;
		}

		private static readonly InputCategory[] ToolCategories = { DragToolMode.Keys, SandboxMode.Keys, ArmedToolMode.Keys };

		[Fact]
		public void NoToolKeyIsLiveOnThePlainMap() {
			ScreenManager.Tick();
			InputManager.RebuildLive();
			Assert.DoesNotContain(DragToolMode.Keys, InputManager.LiveCategories);
			foreach (var action in InputManager.Actions) {
				if (Array.IndexOf(ToolCategories, action.Category) < 0) continue;
				foreach (var binding in action.Bindings) Assert.False(InputManager.IsLive(binding), action.Key);
			}
			Assert.False(InputManager.Claims(KeyCode.F, false, false, false), Owner(KeyCode.F));
			Assert.False(InputManager.Claims(KeyCode.Space, false, false, false), Owner(KeyCode.Space));
			Assert.False(InputManager.Claims(KeyCode.Alpha5, false, false, false), Owner(KeyCode.Alpha5));
		}

		// The live actions on a bare key, for a failure's message.
		private static string Owner(KeyCode key) {
			var owners = new List<string>();
			foreach (var action in InputManager.Actions)
				foreach (var binding in action.Bindings)
					if (InputManager.IsLive(binding) && binding is KeyboardBinding k && k.Key == key && !k.Ctrl && !k.Shift && !k.Alt)
						owners.Add(action.Key);
			return key + " is live for: " + string.Join(", ", owners);
		}
	}
}
