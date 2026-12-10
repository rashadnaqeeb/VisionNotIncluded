using System;
using System.Collections.Generic;
using Loadstar.Speech;
using OniAccess.Settings;
using OniAccess.Speech;
using Xunit;

namespace OniAccess.Tests.Speech {
	/// <summary>
	/// The speech manager's one way in, heard through its replaceable way out:
	/// what interrupts, what a frame becomes, what is never spoken.
	/// </summary>
	public sealed class SpeechManagerTests: IDisposable {
		private readonly List<string> _heard = new List<string>();
		private readonly List<bool> _interrupted = new List<bool>();

		public SpeechManagerTests() {
			SpeechManager.SendOverride = (text, interrupt) => {
				_heard.Add(text);
				_interrupted.Add(interrupt);
			};
		}

		public void Dispose() {
			SpeechManager.Silence();
			SpeechManager.SendOverride = null;
			ModToggle.Reset();
		}

		[Fact]
		public void OnlyALineThatAnswersAKeyInterrupts() {
			foreach (SpeechKind kind in Enum.GetValues(typeof(SpeechKind))) {
				SpeechManager.Output("line", kind);
				SpeechManager.Flush();
			}
			Assert.Equal(4, _interrupted.Count);
			for (int i = 0; i < _interrupted.Count; i++)
				Assert.Equal((SpeechKind)i == SpeechKind.KeyAnswer, _interrupted[i]);
		}

		[Fact]
		public void AFrameIsOneUtteranceAndAKeyAnswerDropsWhatItHadBefore() {
			SpeechManager.Output("A notification", SpeechKind.Event);
			SpeechManager.Output("Copper Ore", SpeechKind.KeyAnswer);
			SpeechManager.Output("25 degrees", SpeechKind.LiveChange);
			SpeechManager.Flush();
			Lines.Same(new[] { "Copper Ore. 25 degrees" }, _heard);
			Assert.True(_interrupted[0]);
		}

		// One key, several answers in one frame: a building's name then its materials, a
		// scanner category then its entry. All are heard, in order; what came before the
		// key is still dropped.
		[Fact]
		public void EveryAnswerToTheKeyIsHeardInOrder() {
			SpeechManager.Output("A notification", SpeechKind.Event);
			SpeechManager.Output("Liquid Valve, facing up", SpeechKind.KeyAnswer);
			SpeechManager.Output("Copper Ore, 400 kg", SpeechKind.KeyAnswer);
			SpeechManager.Flush();
			Lines.Same(new[] { "Liquid Valve, facing up. Copper Ore, 400 kg" }, _heard);
			Assert.True(_interrupted[0]);
		}

		// A screen the player's key opened answers that key; one the game opened queues.
		[Fact]
		public void AScreenOpenedByAKeyInterruptsAndOneTheGameOpenedQueues() {
			bool acted = true;
			SpeechManager.PlayerJustActed = () => acted;
			try {
				SpeechManager.Output("Research", SpeechKind.ScreenChange);
				SpeechManager.Flush();
				// Its first line, a frame later: it follows the name, it does not cut it off.
				SpeechManager.Output("Oxygen", SpeechKind.ScreenChange);
				SpeechManager.Flush();
				acted = false;
				SpeechManager.Output("Notification", SpeechKind.ScreenChange);
				SpeechManager.Flush();
			} finally {
				SpeechManager.PlayerJustActed = null;
			}
			Assert.Equal(new[] { true, false, false }, _interrupted.ToArray());
		}

		[Fact]
		public void AFrameThatSaidNothingSpeaksNothing() {
			SpeechManager.Flush();
			SpeechManager.Output("once", SpeechKind.Event);
			SpeechManager.Flush();
			SpeechManager.Flush();
			Lines.Same(new[] { "once" }, _heard);
		}

		[Fact]
		public void TextIsFilteredAndWhatFiltersToNothingIsNotSpoken() {
			SpeechManager.Output("<b>Bold</b> text", SpeechKind.Event);
			SpeechManager.Output("<sprite name=unknownsprite>", SpeechKind.KeyAnswer);
			SpeechManager.Flush();
			// The empty line neither reached the frame nor made it interrupt.
			Lines.Same(new[] { "Bold text" }, _heard);
			Assert.False(_interrupted[0]);
		}

		[Fact]
		public void SilenceDropsWhatTheFrameHasSaid() {
			SpeechManager.Output("gone", SpeechKind.KeyAnswer);
			SpeechManager.Silence();
			SpeechManager.Output("kept", SpeechKind.Event);
			SpeechManager.Flush();
			Lines.Same(new[] { "kept" }, _heard);
			Assert.False(_interrupted[0], "the dropped key answer must not make the next line interrupt");
		}

		[Fact]
		public void SwitchedOffTheModSaysItsOffLineAndNothingAfterIt() {
			ModToggle.Toggle();
			SpeechManager.Output("not heard", SpeechKind.KeyAnswer);
			SpeechManager.Flush();
			Lines.Same(new[] { (string)STRINGS.ONIACCESS.SPEECH.MOD_OFF }, _heard);
		}

#if DEBUG
		[Fact]
		public void TheDevServerRecordsTheFrameAsItIsSent() {
			long before = Dev.DevServer.Instance.SpeechCursor;
			SpeechManager.Output("<i>Dropped</i>", SpeechKind.Event);
			SpeechManager.Output("Liquid Valve", SpeechKind.KeyAnswer);
			SpeechManager.Output("Copper Ore", SpeechKind.KeyAnswer);
			Assert.DoesNotContain("Liquid Valve", Dev.DevServer.Instance.SpeechSince(before));
			SpeechManager.Flush();
			string recorded = Dev.DevServer.Instance.SpeechSince(before);
			Assert.Contains("Liquid Valve. Copper Ore", recorded);
			Assert.DoesNotContain("Dropped", recorded);
			Lines.Same(new[] { "Liquid Valve. Copper Ore" }, _heard);
		}

		[Fact]
		public void SwitchedOffNothingIsRecordedEither() {
			ModToggle.Toggle();
			long before = Dev.DevServer.Instance.SpeechCursor;
			SpeechManager.Output("unrecorded", SpeechKind.Event);
			Assert.Equal(before, Dev.DevServer.Instance.SpeechCursor);
		}
#endif
	}

	/// <summary>The test shim's Equal compares single values; this compares two lists of lines.</summary>
	internal static class Lines {
		public static void Same(IEnumerable<string> expected, IEnumerable<string> actual) =>
			Assert.Equal(string.Join(" | ", expected), string.Join(" | ", actual));
	}

	/// <summary>The frame's batch on its own.</summary>
	public sealed class SpeechBatchTests {
		[Fact]
		public void AScreensNameIsSaidOnceWhenTheLineItLandsOnStartsWithIt() {
			Assert.Equal("SAVE NAME, fixture-midgame", SpeechBatch.Join(new[] { "SAVE NAME", "SAVE NAME, fixture-midgame" }));
			// Only the whole first part: a name inside other words, or two equal lines, are both said.
			Assert.Equal("Save. Save name, my colony", SpeechBatch.Join(new[] { "Save", "Save name, my colony" }));
			Assert.Equal("Oxygen. Oxygen", SpeechBatch.Join(new[] { "Oxygen", "Oxygen" }));
		}

		[Fact]
		public void LinesAreJoinedWithAFullStopUnlessTheyEndInPunctuation() {
			Assert.Equal("Oxygen. Pressure: 2 kg, Building? Yes! Done.",
				SpeechBatch.Join(new[] { "Oxygen", "Pressure:", "2 kg,", "Building?", "Yes!", "Done." }));
		}

		// One key, two answers: both, in order.
		[Fact]
		public void OneKeysAnswersAreAllKept() {
			var batch = new SpeechBatch();
			batch.NextKey();
			batch.Add("Liquid Valve", interrupt: true);
			batch.Add("Copper Ore", interrupt: true);
			Assert.True(batch.Take(out string text, out _));
			Assert.Equal("Liquid Valve. Copper Ore", text);
		}

		// Two keys in one frame (fast typing, a hitch): the second key's answer only, as it
		// would have cut the first off a frame later. An event between them goes with the
		// first; one after the last key's first answer stays.
		[Fact]
		public void ALaterKeysAnswerReplacesAnEarlierKeysInTheSameFrame() {
			var batch = new SpeechBatch();
			batch.NextKey();
			batch.Add("Liquids, Plumbing", interrupt: true);
			batch.Add("an event between", interrupt: false);
			batch.NextKey();
			batch.Add("Pathogen Diagnostics", interrupt: true);
			batch.Add("an event after", interrupt: false);
			batch.NextKey(); // a key with no answer leaves the last answer standing
			Assert.True(batch.Take(out string text, out bool interrupt));
			Assert.Equal("Pathogen Diagnostics. an event after", text);
			Assert.True(interrupt);
		}

		[Fact]
		public void OnlyTheFirstInterruptingLineOfAFrameClearsIt() {
			var batch = new SpeechBatch();
			batch.Add("before the key", interrupt: false);
			batch.Add("category", interrupt: true);
			batch.Add("an event", interrupt: false);
			batch.Add("entry", interrupt: true);
			Assert.True(batch.Take(out string text, out bool interrupt));
			Assert.Equal("category. an event. entry", text);
			Assert.True(interrupt);
		}

		[Fact]
		public void TakingTheFrameResetsItsInterrupt() {
			var batch = new SpeechBatch();
			batch.Add("answer", interrupt: true);
			Assert.True(batch.Take(out _, out bool first));
			batch.Add("later", interrupt: false);
			Assert.True(batch.Take(out string text, out bool second));
			Assert.True(first);
			Assert.False(second);
			Assert.Equal("later", text);
			Assert.False(batch.Take(out _, out _));
		}
	}

	/// <summary>The lines Loadstar was handed, and which of them count as lost.</summary>
	public sealed class UtteranceWatchTests {
		private readonly Dictionary<ulong, UtteranceState> _states = new Dictionary<ulong, UtteranceState>();
		private readonly List<string> _lost = new List<string>();
		private readonly UtteranceWatch _watch = new UtteranceWatch();

		private void Check() => _watch.Check(id => _states[id], _lost.Add);

		[Fact]
		public void ALineTheWorkerCancelledIsLostOnce() {
			_watch.Track(1, "first");
			_watch.Track(2, "second");
			_states[1] = UtteranceState.Cancelled;
			_states[2] = UtteranceState.Speaking;
			Check();
			Check();
			Lines.Same(new[] { "first" }, _lost);
			Assert.Equal(1, _watch.Count);
		}

		[Fact]
		public void ALineTheModCutItselfIsNotLost() {
			_watch.Track(1, "cut by the next key");
			_watch.Forget();
			_states[1] = UtteranceState.Cancelled;
			Check();
			Assert.Empty(_lost);
		}

		[Fact]
		public void AWaitingLineIsWatchedUntilItIsDoneOrForgotten() {
			_watch.Track(1, "queued behind the reader");
			_states[1] = UtteranceState.Pending;
			Check();
			Assert.Equal(1, _watch.Count);
			_states[1] = UtteranceState.Cancelled;
			Check();
			Lines.Same(new[] { "queued behind the reader" }, _lost);
			_watch.Track(2, "spoken");
			_states[2] = UtteranceState.Done;
			_watch.Track(3, "too old to ask about");
			_states[3] = UtteranceState.Unknown;
			Check();
			Assert.Equal(0, _watch.Count);
			Assert.Single(_lost);
		}
	}

	/// <summary>Which way a line goes, from plain facts.</summary>
	public sealed class SpeechRoutingTests {
		private static RouteFacts Windows(bool loadstar = true, bool prism = false) =>
			new RouteFacts { LoadstarOpen = loadstar, PrismOpen = prism };

		private static RouteFacts Mac(bool systemVoice = false, bool loadstarReader = false, bool prismReader = false,
			bool loadstar = true, bool stream = true) =>
			new RouteFacts {
				IsMac = true, SystemVoiceMode = systemVoice, LoadstarOpen = loadstar, LoadstarReader = loadstarReader,
				PrismOpen = prismReader, PrismReader = prismReader, MacVoiceUsable = stream,
			};

		[Fact]
		public void OffTheMacLoadstarSpeaksAndPrismOnlyWithoutIt() {
			Assert.Equal(SpeechRoute.Loadstar, SpeechRouting.Choose(Windows(loadstar: true, prism: true)));
			Assert.Equal(SpeechRoute.Prism, SpeechRouting.Choose(Windows(loadstar: false, prism: true)));
			Assert.Equal(SpeechRoute.None, SpeechRouting.Choose(Windows(loadstar: false, prism: false)));
		}

		[Fact]
		public void TheTolkOverrideTakesEverything() {
			var facts = Windows(loadstar: true, prism: true);
			facts.Tolk = true;
			Assert.Equal(SpeechRoute.Tolk, SpeechRouting.Choose(facts));
			Assert.True(SpeechRouting.IsReader(SpeechRoute.Tolk, facts));
		}

		[Fact]
		public void OnTheMacAScreenReaderSpeaksWhileItIsThePlayersChoice() {
			Assert.Equal(SpeechRoute.Loadstar, SpeechRouting.Choose(Mac(loadstarReader: true)));
			Assert.Equal(SpeechRoute.Prism, SpeechRouting.Choose(Mac(prismReader: true)));
			// Macaw through Loadstar outranks VoiceOver through the direct backend, as in Prism's own ranking.
			Assert.Equal(SpeechRoute.Loadstar, SpeechRouting.Choose(Mac(loadstarReader: true, prismReader: true)));
			// The system voice was chosen: a running reader is passed over.
			Assert.Equal(SpeechRoute.MacVoice, SpeechRouting.Choose(Mac(systemVoice: true, loadstarReader: true, prismReader: true)));
		}

		[Fact]
		public void OnTheMacASystemVoiceGoesToTheStreamAndElsewhereOnlyWhenItFailed() {
			Assert.Equal(SpeechRoute.MacVoice, SpeechRouting.Choose(Mac()));
			Assert.Equal(SpeechRoute.MacVoice, SpeechRouting.Choose(Mac(loadstar: false)));
			Assert.Equal(SpeechRoute.Loadstar, SpeechRouting.Choose(Mac(stream: false)));
			var last = Mac(loadstar: false, stream: false);
			last.PrismOpen = true;
			Assert.Equal(SpeechRoute.Prism, SpeechRouting.Choose(last));
			Assert.False(SpeechRouting.IsReader(SpeechRoute.Prism, last));
			Assert.Equal(SpeechRoute.None, SpeechRouting.Choose(Mac(loadstar: false, stream: false)));
		}

		[Fact]
		public void LoadstarIsAReaderOnlyWhileItsAutomaticVoiceIsOneAndWasChosen() {
			var reader = Mac(loadstarReader: true);
			Assert.True(SpeechRouting.IsReader(SpeechRoute.Loadstar, reader));
			reader.SystemVoiceMode = true;
			Assert.False(SpeechRouting.IsReader(SpeechRoute.Loadstar, reader));
			Assert.False(SpeechRouting.IsReader(SpeechRoute.Loadstar, Windows()));
			Assert.False(SpeechRouting.IsReader(SpeechRoute.MacVoice, Mac()));
		}

		// isMac, systemVoiceMode, loadstarOpen, loadstarReader, voiceOverOn, macawRunning, readersThroughLoadstar, expected
		[Theory]
		[InlineData(true, false, true, false, true, false, true, true)]    // VoiceOver alone: the second context opens
		[InlineData(true, false, true, true, true, false, true, false)]    // Macaw is in Loadstar's reach: no second context
		[InlineData(true, false, true, false, false, true, true, false)]   // Macaw alone, not seen by Loadstar yet: it will be
		[InlineData(true, false, true, false, false, false, true, false)]  // no reader runs
		[InlineData(true, true, true, false, true, true, true, false)]     // the system voice was chosen
		[InlineData(false, false, true, false, true, true, true, false)]   // not a Mac
		[InlineData(true, false, false, false, false, true, true, true)]   // Loadstar is not in use: the direct backend carries Macaw
		[InlineData(true, false, true, false, false, true, false, true)]   // the other arrangement: it carries both
		[InlineData(true, false, true, false, true, false, false, true)]
		[InlineData(true, false, true, false, false, false, false, false)]
		public void TheDirectBackendIsWantedOnlyForAReaderItAloneReaches(bool isMac, bool systemVoiceMode, bool loadstarOpen,
			bool loadstarReader, bool voiceOverOn, bool macawRunning, bool readersThroughLoadstar, bool expected) {
			Assert.Equal(expected, SpeechRouting.WantPrismReader(isMac, systemVoiceMode, loadstarOpen, loadstarReader,
				voiceOverOn, macawRunning, readersThroughLoadstar));
		}

		[Fact]
		public void LoadstarOpensWithoutPrismOnlyOnTheMacInTheOtherArrangement() {
			Assert.True(SpeechRouting.LoadstarLoadsPrism(isMac: true, readersThroughLoadstar: true));
			Assert.False(SpeechRouting.LoadstarLoadsPrism(isMac: true, readersThroughLoadstar: false));
			Assert.True(SpeechRouting.LoadstarLoadsPrism(isMac: false, readersThroughLoadstar: false));
		}
	}

	/// <summary>Voice ids, the saved voice and the settings import.</summary>
	public sealed class SpeechVoiceTests {
		// Measured against the built library (docs/f1-notes/speech-research.md).
		private const string ReedIdentifier = "com.apple.eloquence.en-US.Reed";
		private const string ReedPick = "v:596e810192eaeefd";

		private sealed class Voices: IVoiceControl {
			public readonly List<(string Id, string Name, string Language)> List = new List<(string, string, string)>();
			public int VoiceCount => List.Count;
			public string GetVoiceName(int index) => List[index].Name;
			public string GetVoiceLanguage(int index) => List[index].Language;
			public string GetVoiceIdentifier(int index) => List[index].Id;
			public int CurrentVoice => -1;
			public bool SetVoice(int index) => true;
			public bool SetRate(float rate) => true;
			public float GetRate() => 0.5f;
			public bool SetVolume(float volume) => true;
		}

		private static Voices MacVoices() {
			var voices = new Voices();
			voices.List.Add(("com.apple.voice.compact.en-US.Samantha", "Samantha", "en-US"));
			voices.List.Add(("com.apple.eloquence.fr-FR.Reed", "Reed", "fr-FR"));
			voices.List.Add((ReedIdentifier, "Reed", "en-US"));
			return voices;
		}

		[Fact]
		public void IdsAreLoadstarsHashes() {
			Assert.Equal(0x596e810192eaeefdUL, SpeechVoices.VoiceId("avspeech", ReedIdentifier));
			Assert.Equal(0xa27d171729c2f480UL, SpeechVoices.VoiceId("avspeech", "com.apple.voice.compact.en-US.Samantha"));
			Assert.Equal(0xeaa7964dfe651685UL, SpeechVoices.CategoryAutoId("avspeech"));
			Assert.Equal(0xebded7ecdc910de6UL, SpeechVoices.CategoryAutoId("sapi5"));
			Assert.Equal(0x3915fcd254951958UL, SpeechVoices.CategoryId("avspeech"));
		}

		[Fact]
		public void APickNamesItsVoiceItsCategoryOrTheAutomaticVoice() {
			Assert.Equal(0x596e810192eaeefdUL, SpeechVoices.Resolve(ReedPick));
			Assert.Equal(ReedPick, SpeechVoices.Leaf(0x596e810192eaeefdUL));
			Assert.Equal(SpeechVoices.CategoryAutoId("sapi5"), SpeechVoices.Resolve(SpeechVoices.CategoryAuto("sapi5")));
			Assert.Equal(0UL, SpeechVoices.Resolve(SpeechVoices.Auto));
			Assert.Equal(0UL, SpeechVoices.Resolve(""));
			Assert.Equal(0UL, SpeechVoices.Resolve("v:not hex"));
		}

		[Fact]
		public void APickFindsTheVoiceWhoseIdentifierHashesToIt() {
			Assert.Equal(2, SpeechOutputSelector.FindVoiceByPick(MacVoices(), SpeechVoices.AvSpeechBackend, ReedPick));
			Assert.Equal(-1, SpeechOutputSelector.FindVoiceByPick(MacVoices(), SpeechVoices.AvSpeechBackend, "v:1234"));
			Assert.Equal(-1, SpeechOutputSelector.FindVoiceByPick(MacVoices(), SpeechVoices.AvSpeechBackend, ""));
		}

		[Fact]
		public void ANameFindsItsVoiceInTheSavedLanguageOrTheFirstOfThatName() {
			Assert.Equal(2, SpeechOutputSelector.FindVoice(MacVoices(), null, "Reed", "en-US"));
			Assert.Equal(1, SpeechOutputSelector.FindVoice(MacVoices(), null, "Reed", ""));
			Assert.Equal(-1, SpeechOutputSelector.FindVoice(MacVoices(), null, "Reed", "de-DE"));
			Assert.Equal(0, SpeechOutputSelector.FindVoice(MacVoices(), "com.apple.voice.compact.en-US.Samantha", "Reed", "en-US"));
			Assert.Equal(-1, SpeechOutputSelector.FindVoice(MacVoices(), null, "", ""));
		}

		[Fact]
		public void AVoiceListKeepsTheGamesLanguageOrEverythingWhenNoVoiceSpeaksIt() {
			var all = new List<VoiceOffer> {
				new VoiceOffer("v:1", "Samantha", "en-US"),
				new VoiceOffer("v:2", "Daniel", "en-GB"),
				new VoiceOffer("v:3", "Milena", "ru-RU"),
				new VoiceOffer("v:4", "Nameless", null),
			};
			Lines.Same(new[] { "Samantha", "Daniel" }, SpeechOutputSelector.VoicesForLanguage(all, "en").ConvertAll(v => v.Name));
			Lines.Same(new[] { "Milena" }, SpeechOutputSelector.VoicesForLanguage(all, "ru_klei").ConvertAll(v => v.Name));
			Assert.Equal(4, SpeechOutputSelector.VoicesForLanguage(all, "ko").Count);
			Assert.Equal(4, SpeechOutputSelector.VoicesForLanguage(all, "").Count);
			Assert.Equal("Samantha, en-US", all[0].Label);
			Assert.Equal("Nameless", all[3].Label);
		}

		private static SpeechConfig Config(int systemRate = 85) =>
			new SpeechConfig(new CategorySetting("speech", "Speech"), systemRate);

		[Fact]
		public void TheImportTurnsTheMacsVoiceIdentifierIntoItsPick() {
			var config = Config();
			config.Import(new LegacyImport.SpeechValues(LegacySpeechOutput.SystemVoice, "Reed", "en-US", ReedIdentifier, 40, 70));
			Assert.Equal(SpeechOutputMode.SystemVoice, config.Mode);
			Assert.Equal(ReedPick, config.VoicePick);
			Assert.Equal("Reed", config.VoiceName);
			Assert.Equal("en-US", config.VoiceLanguage);
			Assert.Equal(40, config.Rate);
			Assert.False(config.RateIsSystems);
			Assert.Equal(70, config.Volume);
		}

		[Fact]
		public void TheImportKeepsAnUnsetRateTheSystemsAndAVoiceWithoutIdentifierByName() {
			var config = Config(systemRate: 85);
			config.Import(new LegacyImport.SpeechValues(LegacySpeechOutput.ScreenReader, "Microsoft Zira Desktop", "en-US", "",
				LegacyImport.RateUnset, 100));
			Assert.Equal(SpeechOutputMode.ScreenReader, config.Mode);
			Assert.Equal("", config.VoicePick);
			Assert.True(config.HasSavedVoice, "the name alone is a saved voice");
			Assert.Equal(85, config.Rate);
			Assert.True(config.RateIsSystems);
		}

		[Fact]
		public void FreshSettingsAreTheScreenReaderTheSystemsVoiceAndFullVolume() {
			var config = Config(systemRate: 60);
			Assert.Equal(SpeechOutputMode.ScreenReader, config.Mode);
			Assert.False(config.HasSavedVoice);
			Assert.Equal(60, config.Rate);
			Assert.Equal(100, config.Volume);
		}

		[Fact]
		public void KeepingAVoiceSavesItsPickNameAndLanguageAndIsNoticed() {
			var config = Config();
			int before = config.Serial;
			config.KeepVoice(new VoiceOffer(ReedPick, "Reed", "en-US"));
			Assert.Equal(ReedPick, config.VoicePick);
			Assert.Equal("Reed", config.VoiceName);
			Assert.Equal("en-US", config.VoiceLanguage);
			Assert.NotEqual(before, config.Serial);
		}
	}
}
