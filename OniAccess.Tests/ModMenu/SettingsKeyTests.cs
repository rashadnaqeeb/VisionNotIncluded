using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.Screens.ModMenu;
using OniAccess.UI;
using Xunit;

namespace OniAccess.Tests.ModMenu {
	using Navigator = OniAccess.UI.Navigator;
	using Screen = OniAccess.Screens.Screen;

	/// <summary>
	/// The settings key always ends in settings or out of it: it closes settings
	/// only from settings, closes the help list, and brings settings above another
	/// mod screen that is over it, as 1.8.2 put settings on top.
	/// </summary>
	public class SettingsKeyTests: IDisposable {
		private sealed class SilentNavigator: Navigator {
			public override bool HasFocus => false;
			public override void Attach(Screen screen) { }
			public override void Blur() { }
			public override void EnsureFocus() { }
			public override bool OnInputJustPressed(InputAction action) => false;
		}

		// Stands in for the custom scanner categories: a mod screen of its own over settings.
		private sealed class OtherModScreen: Screen {
			public bool Active;
			public override string Key => "test.other_mod_screen";
			public override int Layer => Layers.Mod + 10;
			public override bool IsActive() => Active;
			public override void OnFocus() { }
		}

		private readonly OtherModScreen _other = new OtherModScreen();
		private readonly System.Action<string> _sound = MenuSound.Play;

		public SettingsKeyTests() {
			MenuSound.Play = name => { };
			ScreenManager.Reset();
			ScreenManager.GameScreens = () => null;
			Navigation.Active = new SilentNavigator();
			InputManager.Reset();
			SettingsScreen.Reset();
			HelpScreen.Reset();
			ScreenManager.Register(new SettingsScreen());
			ScreenManager.Register(new HelpScreen());
			ScreenManager.Register(_other);
		}

		public void Dispose() {
			SettingsScreen.Reset();
			HelpScreen.Reset();
			InputManager.Reset();
			ScreenManager.Reset();
			Navigation.Active = new GraphNavigator();
			MenuSound.Play = _sound;
		}

		// A few frames: the screen under one that left gets the focus only once
		// nothing new has opened for three frames.
		private static string Focused() {
			for (int i = 0; i < 5; i++) ScreenManager.Tick();
			return ScreenManager.Focused?.Key;
		}

		[Fact]
		public void TheKeyOpensAndClosesSettings() {
			SettingsScreen.Toggle();
			Assert.Equal("mod.settings", Focused());
			SettingsScreen.Toggle();
			Assert.Null(Focused());
		}

		[Fact]
		public void UnderAnotherModScreenTheKeyBringsSettingsOnTopAndEscapeGoesBack() {
			SettingsScreen.Toggle();
			Focused();
			_other.Active = true;
			Assert.Equal("test.other_mod_screen", Focused());

			SettingsScreen.Toggle();
			Assert.True(SettingsScreen.IsOpen);
			Assert.Equal("mod.settings", Focused());

			SettingsScreen.Close(); // Escape
			Assert.Equal("test.other_mod_screen", Focused());
		}

		[Fact]
		public void OverTheHelpListTheKeyClosesItAndEndsInSettings() {
			SettingsScreen.Toggle();
			Focused();
			HelpScreen.Toggle();
			Assert.Equal("mod.help", Focused());

			SettingsScreen.Toggle();
			Assert.True(SettingsScreen.IsOpen);
			Assert.Equal("mod.settings", Focused());
		}
	}
}
