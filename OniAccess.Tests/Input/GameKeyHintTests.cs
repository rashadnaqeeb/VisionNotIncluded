using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Speech;
using Xunit;

namespace OniAccess.Tests.Input {
	/// <summary>The game's key hint at the end of a tooltip line, as the player hears it under the mod.</summary>
	public class GameKeyHintTests: IDisposable {
		private const string Line = "Halt the use of this building <b><color=#F44A4A>[ENTER]</b></color>";

		private static readonly Func<string, (KKeyCode, Modifier)?> LiveParse = GameKeyHint.Parse;
		private static readonly Func<KKeyCode, Modifier, bool> LiveReceives = GameKeyHint.GameReceives;
		private static readonly Func<KKeyCode, Modifier, IEnumerable<global::Action>> LiveActionsOn = GameKeyHint.ActionsOn;

		internal static void RestoreSeams() {
			GameKeyHint.Parse = LiveParse;
			GameKeyHint.GameReceives = LiveReceives;
			GameKeyHint.ActionsOn = LiveActionsOn;
		}

		private bool _receives;
		private readonly List<global::Action> _onKey = new List<global::Action> { global::Action.ToggleEnabled };

		public GameKeyHintTests() {
			InputManager.Reset();
			InputUtil.IsMacOverride = false;
			GameKeyHint.Parse = name => name == "ENTER" ? (KKeyCode.Return, Modifier.None) : ((KKeyCode, Modifier)?)null;
			GameKeyHint.GameReceives = (key, modifier) => _receives;
			GameKeyHint.ActionsOn = (key, modifier) => _onKey;
		}

		public void Dispose() {
			RestoreSeams();
			InputUtil.IsMacOverride = null;
			InputManager.Reset();
		}

		private static string Heard(string line) => TextFilter.FilterForSpeech(GameKeyHint.Resolve(line));

		[Fact]
		public void AKeyTheGameStillReceivesIsSpokenAsTheGameWroteIt() {
			_receives = true;
			Assert.Equal("Halt the use of this building ENTER", Heard(Line));
		}

		// (The keys here are ones the mod names itself: the game's key name table brings up its
		// tag registry, which other tests must find untouched.)
		// The details screen owns the keyboard, so the game's Copy Building key does nothing
		// there though no mod key has it: the stand-in is named whenever there is one.
		[Fact]
		public void AStandInIsNamedEvenWhereTheGamesKeyIsFree() {
			_receives = true;
			InputManager.Register("test.copy", () => "copy", InputCategory.Global)
				.AddBinding(UnityEngine.KeyCode.UpArrow, ctrl: true).StandsFor(global::Action.ToggleEnabled);
			Assert.DoesNotContain("ENTER", Heard(Line));
		}

		// The speech filter settles a hint that ends a line the same way, where nothing
		// joined the lines first.
		[Fact]
		public void TheFilterAsksTheSameQuestionForAHintAtTheEndOfAText() {
			_receives = true;
			TextFilter.HintKey = GameKeyHint.ForKey;
			try {
				Assert.Equal("Halt the use of this building ENTER", TextFilter.FilterForSpeech(Line));
				_receives = false;
				Assert.Equal("Halt the use of this building", TextFilter.FilterForSpeech(Line));
			} finally {
				TextFilter.HintKey = null;
			}
		}

		[Fact]
		public void AKeyTheModTookIsReplacedByTheModsKeyForTheSameAction() {
			InputManager.Register("test.disable", () => "disable", InputCategory.Global)
				.AddBinding(UnityEngine.KeyCode.UpArrow, ctrl: true).StandsFor(global::Action.ToggleEnabled);
			string heard = Heard(Line);
			Assert.StartsWith("Halt the use of this building ", heard);
			Assert.DoesNotContain("ENTER", heard);
			Assert.EndsWith(InputManager.KeyOf("test.disable"), heard);
		}

		// Nothing stands for the action, two stand-ins disagree, or the name is not a key
		// the game writes: the hint is left out rather than guessed.
		[Fact]
		public void WhereTheModsKeyCannotBeToldTheHintIsLeftOut() {
			Assert.Equal("Halt the use of this building", Heard(Line));

			_onKey.Add(global::Action.DialogSubmit);
			InputManager.Register("test.one", () => "one", InputCategory.Global)
				.AddBinding(UnityEngine.KeyCode.UpArrow, ctrl: true).StandsFor(global::Action.ToggleEnabled);
			InputManager.Register("test.two", () => "two", InputCategory.Global)
				.AddBinding(UnityEngine.KeyCode.DownArrow, ctrl: true).StandsFor(global::Action.DialogSubmit);
			Assert.Equal("Halt the use of this building", Heard(Line));

			GameKeyHint.Parse = name => null;
			_receives = true;
			Assert.Equal("Halt the use of this building", Heard(Line));
		}

		// A key in the middle of a sentence is not a hint: it is never touched.
		// Joined after another line, the line left behind leaves no gap before the join's stop.
		[Fact]
		public void ALeftOutHintLeavesNoGapBeforeWhatFollows() {
			Assert.Equal("Halt the use of this building. Disabled buildings consume no energy",
				TextFilter.FilterForSpeech(GameKeyHint.Resolve(Line) + ". Disabled buildings consume no energy"));
		}

		[Fact]
		public void AKeyInASentenceIsLeftAlone() {
			const string sentence = "I can access the Dig Tool with [G], which allows me to dig";
			Assert.Equal(sentence, GameKeyHint.Resolve(sentence));
		}
	}
}
