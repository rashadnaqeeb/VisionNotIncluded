using System;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.UI;
using Xunit;

namespace OniAccess.Tests.Map {
	/// <summary>
	/// When the map says its name on getting the focus back: only when nothing
	/// answered the key that closed the screen over it. The orders here are the
	/// ones the map's prompts and menus produce, frame by frame.
	/// </summary>
	public class MapNameTests: IDisposable {
		private sealed class Map: Screen {
			public override string Key => "map";
			public override string ScreenName => "Colony View";
			public override bool StartUnfocused => true;
			public override bool Exclusive => false;
			public override bool IsActive() => true;
		}

		private sealed class Over: Screen {
			public bool Active = true;
			public override string Key => "over";
			public override int Layer => Layers.Overlay;
			public override bool IsActive() => Active;
		}

		// The navigator without the game: these tests are about the manager's choice.
		private sealed class QuietNavigator: OniAccess.UI.Navigator {
			public override bool HasFocus => false;
			public override void Attach(Screen screen) { }
			public override void Blur() { }
			public override void EnsureFocus() { }
			public override bool OnInputJustPressed(InputAction action) => false;
			public override void ScreenClosed(Screen screen) { }
		}

		public MapNameTests() {
			ScreenManager.Reset();
			ScreenManager.GameScreens = () => null;
			Navigation.Active = new QuietNavigator();
			OniAccess.Speech.SpeechManager.SendOverride = (text, interrupt) => { };
		}

		public void Dispose() {
			OniAccess.Speech.SpeechManager.Silence();
			OniAccess.Speech.SpeechManager.SendOverride = null;
			ScreenManager.Reset();
			Navigation.Active = new GraphNavigator();
		}

		private static string SpokenSince(long cursor) => OniAccess.Dev.DevServer.Instance.SpeechSince(cursor);

		// A frame as the game runs it: the manager's tick, then the frame's speech
		// sent to the engine, which is what the dev server's log records.
		private static void Frames(int count) {
			for (int i = 0; i < count; i++) {
				ScreenManager.Tick();
				OniAccess.Speech.SpeechManager.Flush();
			}
		}

		private static Over OpenOverMap() {
			ScreenManager.Register(new Map());
			var over = new Over();
			ScreenManager.Register(over);
			ScreenManager.Tick();
			ScreenManager.Tick();
			return over;
		}

		// A prompt's field can end the edit by itself (its own Enter), which the
		// edit notices in the area ticks, after the screen manager's tick of that
		// frame: the answer comes after that tick, and the prompt leaves the
		// stack on the next one.
		[Fact]
		public void AnAnswerAfterTheManagersTickOfTheClosingFrameStillDropsTheName() {
			var prompt = OpenOverMap();
			long cursor = OniAccess.Dev.DevServer.Instance.SpeechCursor;
			ScreenManager.Tick();
			prompt.Active = false;
			OniAccess.Speech.Tts.Speak("Hatch, 3 up", OniAccess.Speech.SpeechKind.KeyAnswer);
			Frames(6);
			Assert.DoesNotContain("Colony View", SpokenSince(cursor));
		}

		// Escape on a prompt answers "Cancelled": the map is not named after it.
		[Fact]
		public void ACancelledPromptDoesNotNameTheMap() {
			var prompt = OpenOverMap();
			long cursor = OniAccess.Dev.DevServer.Instance.SpeechCursor;
			OniAccess.Speech.Tts.Speak("Cancelled", OniAccess.Speech.SpeechKind.KeyAnswer);
			prompt.Active = false;
			Frames(6);
			Assert.DoesNotContain("Colony View", SpokenSince(cursor));
		}

		// A menu closed with nothing said (the disinfect panel's Escape): the map says its name.
		[Fact]
		public void AMenuClosedInSilenceNamesTheMap() {
			var menu = OpenOverMap();
			long cursor = OniAccess.Dev.DevServer.Instance.SpeechCursor;
			menu.Active = false;
			Frames(6);
			Assert.Contains("Colony View", SpokenSince(cursor));
		}
	}
}
