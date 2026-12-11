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
			public override void EnsureFocus() => _log.Add("ensure");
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
			public bool RestartOnUpdate;
			public override void OnUpdate() {
				if (!RestartOnUpdate) return;
				RestartOnUpdate = false;
				ScreenManager.Restart(this);
			}
		}

		[Fact]
		public void AScreenWhoseSubjectChangedIsNotReadBeforeItStartsAfresh() {
			// The details screen turned to another thing: its kept lines read the game's
			// panels for the old one, which may be gone.
			var details = Add("details", 0);
			Ticks(1);
			_log.Clear();
			details.RestartOnUpdate = true;
			Ticks(1);
			Assert.Equal(0, Count("ensure"));
			Ticks(1);
			Assert.Equal(1, Count("ensure"));
		}

		// A hook that throws is logged once, however often it throws; a fault not logged before
		// always is, however many came first.
		[Fact]
		public void AFaultIsLoggedOnceAndANewOneIsNeverDropped() {
			var logged = new List<string>();
			var error = OniAccess.Util.Log.ErrorFn;
			OniAccess.Util.Log.ErrorFn = logged.Add;
			try {
				for (int i = 0; i < 2; i++) ScreenManager.Safe(() => throw new InvalidOperationException("first"), null, "hook");
				Assert.Equal(1, logged.Count);
				for (int i = 0; i < 300; i++) {
					int n = i;
					ScreenManager.Safe(() => throw new InvalidOperationException("fault " + n), null, "hook");
				}
				Assert.Equal(301, logged.Count);
			} finally {
				OniAccess.Util.Log.ErrorFn = error;
			}
		}

		public ScreenManagerTests() {
			ScreenManager.Reset();
			ScreenManager.GameScreens = () => null;
			Navigation.Active = new RecordingNavigator(_log);
			// Each frame's speech is taken, as the game's last stage does; the dev
			// server's record of it is what the tests read.
			OniAccess.Speech.SpeechManager.SendOverride = (text, interrupt) => { };
		}

		public void Dispose() {
			OniAccess.Speech.SpeechManager.Silence();
			OniAccess.Speech.SpeechManager.SendOverride = null;
			ScreenManager.Reset();
			Navigation.Active = new GraphNavigator();
		}

		private TestScreen Add(string key, int layer, bool active = true) {
			var screen = new TestScreen(key, layer, _log) { Active = active };
			ScreenManager.Register(screen);
			return screen;
		}

		private void Ticks(int count) {
			for (int i = 0; i < count; i++) {
				ScreenManager.Tick();
				OniAccess.Speech.SpeechManager.Flush();
			}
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

		// A screen that starts unfocused (the map) says its name whenever focus
		// comes back to it, since the name is all there is to hear.
		private sealed class NamedMap: Screen {
			public override string Key => "map";
			public override string ScreenName => "Map name";
			public override bool StartUnfocused => true;
			public override bool IsActive() => true;
		}

		private static string SpokenSince(long cursor) => OniAccess.Dev.DevServer.Instance.SpeechSince(cursor);

		[Fact]
		public void AScreenRegainingFocusSaysItsNameWhenNothingElseWasSaid() {
			ScreenManager.Register(new NamedMap());
			var menu = Add("menu", 300);
			Ticks(1);
			long cursor = OniAccess.Dev.DevServer.Instance.SpeechCursor;
			menu.Active = false;
			Ticks(5);
			Assert.Contains("Map name", SpokenSince(cursor));
		}

		// The key that closed a menu was answered in words (a jump's readout): the
		// name of the screen underneath would only trail that answer.
		[Fact]
		public void AScreenRegainingFocusDropsItsNameAfterAnAnswerToTheKeyThatClosedTheOther() {
			ScreenManager.Register(new NamedMap());
			var menu = Add("menu", 300);
			Ticks(1);
			long cursor = OniAccess.Dev.DevServer.Instance.SpeechCursor;
			// One frame: the key's handler closes the menu and answers, then the manager ticks.
			menu.Active = false;
			OniAccess.Speech.Tts.Speak("jumped to the printing pod", OniAccess.Speech.SpeechKind.KeyAnswer);
			Ticks(5);
			string spoken = SpokenSince(cursor);
			Assert.Contains("jumped to the printing pod", spoken);
			Assert.DoesNotContain("Map name", spoken);
		}

		// Picking a world closes the list now; the readout comes when the game has
		// switched, long after the wait. The handler says so, and the name is not said first.
		[Fact]
		public void APromisedAnswerDropsTheNameThoughTheAnswerComesLater() {
			ScreenManager.Register(new NamedMap());
			var menu = Add("menu", 300);
			Ticks(1);
			long cursor = OniAccess.Dev.DevServer.Instance.SpeechCursor;
			menu.Active = false;
			ScreenManager.PromiseAnswer();
			Ticks(8);
			Assert.DoesNotContain("Map name", SpokenSince(cursor));
		}

		// A promise nothing followed must not silence a later return.
		[Fact]
		public void APromiseLapsesWhenNoFocusChangeFollows() {
			ScreenManager.Register(new NamedMap());
			var menu = Add("menu", 300);
			Ticks(1);
			ScreenManager.PromiseAnswer();
			Ticks(10);
			long cursor = OniAccess.Dev.DevServer.Instance.SpeechCursor;
			menu.Active = false;
			Ticks(5);
			Assert.Contains("Map name", SpokenSince(cursor));
		}

		// An answer spoken before the frame the screen closed in is not about the closing.
		[Fact]
		public void AnAnswerFromAnEarlierFrameDoesNotDropTheName() {
			ScreenManager.Register(new NamedMap());
			var menu = Add("menu", 300);
			Ticks(1);
			OniAccess.Speech.Tts.Speak("moved in the menu", OniAccess.Speech.SpeechKind.KeyAnswer);
			Ticks(1);
			long cursor = OniAccess.Dev.DevServer.Instance.SpeechCursor;
			menu.Active = false;
			Ticks(5);
			Assert.Contains("Map name", SpokenSince(cursor));
		}

		private static Screen ScreenManagerFocus() => ScreenManager.Focused;
	}
}
