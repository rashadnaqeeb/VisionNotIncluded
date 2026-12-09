using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.UI;
using Xunit;

namespace OniAccess.Tests.Screens {
	// The game has a global type of this name.
	using Navigator = OniAccess.UI.Navigator;

	/// <summary>
	/// The screen manager's rules for focus that falls back to a screen and for
	/// a screen that closes, with screens that answer for themselves (no game)
	/// and a navigator that only records.
	/// </summary>
	public class ScreenManagerTests: IDisposable {
		private readonly List<string> _log = new List<string>();

		private sealed class RecordingNavigator: Navigator {
			private readonly List<string> _log;
			public RecordingNavigator(List<string> log) { _log = log; }
			public override bool HasFocus => false;
			public override void Attach(Screen screen) => _log.Add("attach " + (screen == null ? "none" : screen.Key));
			public override void Blur() { }
			public override void EnsureFocus() { }
			public override bool OnInputJustPressed(InputAction action) => false;
			public override void ScreenClosed(Screen screen) => _log.Add("closed " + screen.Key);
		}

		private sealed class TestScreen: Screen {
			private readonly List<string> _log;
			private readonly int _layer;
			public bool Active;
			public TestScreen(string key, int layer, List<string> log) {
				Key = key;
				_layer = layer;
				_log = log;
			}
			public override string Key { get; }
			public override int Layer => _layer;
			public override bool IsActive() => Active;
			public override void OnFocus() => _log.Add("focus " + Key);
		}

		public ScreenManagerTests() {
			ScreenManager.Reset();
			ScreenManager.GameScreens = () => null;
			Navigation.Active = new RecordingNavigator(_log);
		}

		public void Dispose() {
			ScreenManager.Reset();
			Navigation.Active = new GraphNavigator();
		}

		private TestScreen Add(string key, int layer, bool active = true) {
			var screen = new TestScreen(key, layer, _log) { Active = active };
			ScreenManager.Register(screen);
			return screen;
		}

		private void Ticks(int count) {
			for (int i = 0; i < count; i++) ScreenManager.Tick();
		}

		private int Count(string line) => _log.FindAll(l => l == line).Count;

		// Moving through one of the game's flows, a screen closes and the next
		// opens a frame or two later. The screen under both must not be read in between.
		[Fact]
		public void FocusFallingBackToAScreenWaitsAndIsThenGiven() {
			Add("under", 0);
			var over = Add("over", 10);
			Ticks(1);
			Assert.Equal(1, Count("focus over"));
			Assert.Equal(0, Count("focus under"));

			over.Active = false;
			Ticks(2);
			Assert.Equal(0, Count("focus under"));
			Assert.Null(ScreenManagerFocus());
			Ticks(2);
			Assert.Equal(1, Count("focus under"));
		}

		[Fact]
		public void AScreenThatOpensDuringTheWaitTakesTheFocusAndTheOneUnderIsNeverRead() {
			Add("under", 0);
			var first = Add("first", 10);
			var second = Add("second", 10, active: false);
			Ticks(1);
			first.Active = false;
			Ticks(2);
			second.Active = true;
			Ticks(1);
			Assert.Equal(1, Count("focus second"));
			Ticks(5);
			Assert.Equal(0, Count("focus under"));
			Assert.Equal(0, Count("attach under"));
		}

		// A screen with nothing under it to wait for is focused the tick it opens.
		[Fact]
		public void ANewScreenIsFocusedAtOnce() {
			var menu = Add("menu", 10, active: false);
			Add("map", 0);
			Ticks(4);
			menu.Active = true;
			Ticks(1);
			Assert.Equal(1, Count("focus menu"));
		}

		// Closed and opened again, a screen starts at its top: its navigation
		// state is dropped once it has stayed away with nothing over it.
		[Fact]
		public void AScreenThatClosedIsForgottenAndSaysItsFocusAgainWhenReopened() {
			var menu = Add("menu", 10);
			Ticks(1);
			menu.Active = false;
			Ticks(1);
			Assert.Equal(0, Count("closed menu")); // not yet: it may only be covered
			Ticks(4);
			Assert.Equal(1, Count("closed menu"));
			menu.Active = true;
			Ticks(1);
			Assert.Equal(2, Count("focus menu"));
		}

		// A screen that only blinked (the game hid it and showed it again within
		// the wait) keeps its place.
		[Fact]
		public void AScreenThatComesStraightBackKeepsItsState() {
			var menu = Add("menu", 10);
			Ticks(1);
			menu.Active = false;
			Ticks(1);
			menu.Active = true;
			Ticks(6);
			Assert.Equal(0, Count("closed menu"));
		}

		private static Screen ScreenManagerFocus() => ScreenManager.Focused;
	}
}
