using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using OniAccess.Settings;
using Xunit;
using YamlDotNet.Serialization;

namespace OniAccess.Tests {
	/// <summary>The one-time import from version 1.8.2's oni-access-config.yml.</summary>
	public class LegacyImportTests: IDisposable {
		private readonly SettingsTestFolder _dir = new SettingsTestFolder();
		private readonly SettingsLogCapture _log = new SettingsLogCapture();

		public LegacyImportTests() {
			ModSettings.Reset();
		}

		public void Dispose() {
			ModSettings.Reset();
			_log.Dispose();
			_dir.Dispose();
		}

		// A file as 1.8.2 wrote it: every key of its config, most of them not taken over.
		private const string Sample = @"SpeechOutput: SystemVoice
SystemVoice: Reed
SystemVoiceLanguage: en-US
SystemVoiceIdentifier: com.apple.eloquence.en-US.Reed
SystemVoiceRate: 90
SystemVoiceVolume: 60
VerboseUi: false
CheckForUpdates: true
CoordinateMode: Off
RectSizeMode: Off
AutoMoveCursor: false
ScannerMassReadout: true
LockZoom: true
UtilityPresenceEarcons: false
FootstepEarcons: true
UtilityPresenceVolume: 1
PipeShapeVolume: 0.150000006
FootstepVolume: 1.5
CustomScannerCategories:
- Id: 0f8fad5bd9cb469fa16570867728950e
  Name: 'Power: ""main"" grid #1'
  Selectors:
  - Category: Buildings
    Subcategory: all
  - Category: Debris
    Subcategory: Ores
  Keywords:
  - coal
  - 'hydrogen generator'
- Id: 7c9e6679742540de944be07fc1f90ae7
  Name: Empty
  Selectors: []
  Keywords: []
";

		private const string SampleCategories = @"[
			{ ""Id"": ""0f8fad5bd9cb469fa16570867728950e"", ""Name"": ""Power: \""main\"" grid #1"",
			  ""Selectors"": [ { ""Category"": ""Buildings"", ""Subcategory"": ""all"" }, { ""Category"": ""Debris"", ""Subcategory"": ""Ores"" } ],
			  ""Keywords"": [ ""coal"", ""hydrogen generator"" ] },
			{ ""Id"": ""7c9e6679742540de944be07fc1f90ae7"", ""Name"": ""Empty"", ""Selectors"": [], ""Keywords"": [] }
		]";

		private const string SettingsFile = "settings.json";

		private static void SameJson(string expected, JToken actual)
			=> Assert.True(JToken.DeepEquals(JToken.Parse(expected), actual), "got " + actual);

		[Fact]
		public void TakesTheSpeechValuesAndTheCategoriesFromAnOldFile() {
			var result = LegacyImport.Parse(Sample);

			Assert.Equal(LegacySpeechOutput.SystemVoice, result.Speech.SpeechOutput);
			Assert.Equal("Reed", result.Speech.SystemVoice);
			Assert.Equal("en-US", result.Speech.SystemVoiceLanguage);
			Assert.Equal("com.apple.eloquence.en-US.Reed", result.Speech.SystemVoiceIdentifier);
			Assert.Equal(90, result.Speech.SystemVoiceRate);
			Assert.Equal(60, result.Speech.SystemVoiceVolume);
			SameJson(SampleCategories, result.CustomScannerCategories);
		}

		[Theory]
		[InlineData("")]
		[InlineData("VerboseUi: true\nFootstepVolume: 1.5\n")]
		[InlineData("SystemVoice: ''\nSystemVoiceLanguage: \nCustomScannerCategories: \n")]
		public void WhatAnOldFileLacksTakesTheOldDefault(string yaml) {
			var result = LegacyImport.Parse(yaml);

			Assert.Equal(LegacySpeechOutput.ScreenReader, result.Speech.SpeechOutput);
			Assert.Equal("", result.Speech.SystemVoice);
			Assert.Equal("", result.Speech.SystemVoiceLanguage);
			Assert.Equal("", result.Speech.SystemVoiceIdentifier);
			Assert.Equal(LegacyImport.RateUnset, result.Speech.SystemVoiceRate);
			Assert.Equal(100, result.Speech.SystemVoiceVolume);
			Assert.Empty(result.CustomScannerCategories);
		}

		// The shape of 1.8.2's config classes, for writing a file with the serializer 1.8.2 used.
		public class WrittenConfig {
			public LegacySpeechOutput SpeechOutput { get; set; }
			public string SystemVoice { get; set; }
			public bool LockZoom { get; set; }
			public List<WrittenCategory> CustomScannerCategories { get; set; } = new List<WrittenCategory>();
		}

		public class WrittenCategory {
			public string Id { get; set; }
			public string Name { get; set; }
			public List<WrittenSelector> Selectors { get; set; } = new List<WrittenSelector>();
			public List<string> Keywords { get; set; } = new List<string>();
		}

		public class WrittenSelector {
			public string Category { get; set; }
			public string Subcategory { get; set; }
		}

		[Fact]
		public void NamesComeThroughAsTheOldSerializerWroteThem() {
			string[] names = { "Über: wässrig, #1 - 'x' \"y\"", " leading space", "true", "123", "- dash", "line\nbreak", "" };
			var config = new WrittenConfig { SpeechOutput = LegacySpeechOutput.SystemVoice, SystemVoice = "Grandma (Enhanced): fr-CA" };
			foreach (string name in names)
				config.CustomScannerCategories.Add(new WrittenCategory {
					Id = Guid.NewGuid().ToString("N"),
					Name = name,
					Selectors = { new WrittenSelector { Category = "Life", Subcategory = name } },
					Keywords = { name },
				});
			var writer = new StringWriter();
			new SerializerBuilder().EmitDefaults().Build().Serialize(writer, config);

			var result = LegacyImport.Parse(writer.ToString());

			Assert.Equal("Grandma (Enhanced): fr-CA", result.Speech.SystemVoice);
			var read = result.CustomScannerCategories.ToObject<List<WrittenCategory>>();
			Assert.Equal(config.CustomScannerCategories.Select(c => c.Id).ToArray(), read.Select(c => c.Id).ToArray());
			Assert.Equal(names, read.Select(c => c.Name).ToArray());
			Assert.Equal(names, read.Select(c => c.Selectors.Single().Subcategory).ToArray());
			Assert.Equal(names, read.Select(c => c.Keywords.Single()).ToArray());
		}

		[Fact]
		public void TheImportRunsOnceAndLeavesTheOldFileAsItWas() {
			_dir.Write(LegacyImport.FileName, Sample);
			var stamp = new System.DateTime(2026, 9, 25, 10, 24, 0, System.DateTimeKind.Utc);
			File.SetLastWriteTimeUtc(_dir.File(LegacyImport.FileName), stamp);

			// The first run: the scanner has no setting yet, so its categories wait in the file.
			var speech = new StringSetting("voice", "Voice");
			ModSettings.Root.Add(new CategorySetting("speech", "Speech").Add(speech));
			var imported = LegacyImport.Read(_dir.Path);
			speech.Set(imported.Speech.SystemVoice);
			Assert.Equal(LoadOutcome.NoFile, ModSettings.Initialize(_dir.Path, imported));

			SameJson(SampleCategories, _dir.Json(SettingsFile)[LegacyImport.CustomCategoriesKey]);
			Assert.Equal("Reed", (string)_dir.Json(SettingsFile)["speech.voice"]);

			// A later run, with the scanner's setting registered: nothing is imported again, and the
			// categories come out of the new file.
			ModSettings.Reset();
			var categories = new JsonSetting("custom_categories", "Custom scanner categories", new JArray());
			ModSettings.Root.Add(new CategorySetting("scanner", "Scanner").Add(categories));
			Assert.Null(LegacyImport.Read(_dir.Path));
			Assert.Equal(LoadOutcome.Loaded, ModSettings.Initialize(_dir.Path, null));

			var read = categories.Get<List<WrittenCategory>>();
			Assert.Equal(new[] { "Power: \"main\" grid #1", "Empty" }, read.Select(c => c.Name).ToArray());
			Assert.Equal(new[] { "Buildings/all", "Debris/Ores" }, read[0].Selectors.Select(s => s.Category + "/" + s.Subcategory).ToArray());
			Assert.Equal("Reed", (string)_dir.Json(SettingsFile)["speech.voice"]); // kept, though no setting claims it now

			Assert.Equal(Sample, _dir.Text(LegacyImport.FileName));
			Assert.Equal(stamp, File.GetLastWriteTimeUtc(_dir.File(LegacyImport.FileName)));
			Assert.Equal(new[] { LegacyImport.FileName, SettingsFile },
				Directory.GetFiles(_dir.Path).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray());
			Assert.Empty(_log.Errors);
		}

		[Fact]
		public void WithTheScannerRegisteredTheCategoriesGoStraightIntoItsSetting() {
			_dir.Write(LegacyImport.FileName, Sample);
			var categories = new JsonSetting("custom_categories", "Custom scanner categories", new JArray());
			ModSettings.Root.Add(new CategorySetting("scanner", "Scanner").Add(categories));
			int told = 0;
			categories.Changed += () => told++;

			ModSettings.Initialize(_dir.Path, LegacyImport.Read(_dir.Path));

			SameJson(SampleCategories, categories.Get());
			Assert.Equal(1, told);
			SameJson(SampleCategories, _dir.Json(SettingsFile)[LegacyImport.CustomCategoriesKey]);
		}

		[Fact]
		public void NothingIsImportedWithoutAnOldFileOrOverNewSettings() {
			Assert.Null(LegacyImport.Read(_dir.Path));
			Assert.Null(LegacyImport.Read(_dir.File("no such folder")));

			_dir.Write(LegacyImport.FileName, Sample);
			_dir.Write(SettingsFile, "{ \"settings_version\": 1 }");
			Assert.Null(LegacyImport.Read(_dir.Path));
			Assert.Empty(_log.Errors);
		}

		[Fact]
		public void APlayerWithNoCategoriesGetsNoKeyForThem() {
			_dir.Write(LegacyImport.FileName, "SpeechOutput: ScreenReader\nSystemVoiceRate: -1\nCustomScannerCategories: []\n");
			ModSettings.Initialize(_dir.Path, LegacyImport.Read(_dir.Path));
			Assert.Equal(new[] { "settings_version" }, _dir.Json(SettingsFile).Properties().Select(p => p.Name).ToArray());
		}

		[Theory]
		[InlineData("SpeechOutput: [\n")]
		[InlineData("SpeechOutput: Loud\n")]
		[InlineData("SystemVoiceRate: fast\n")]
		[InlineData("CustomScannerCategories: none\n")]
		public void AnOldFileThatCannotBeReadIsAnErrorAndStaysAsItIs(string yaml) {
			_dir.Write(LegacyImport.FileName, yaml);

			Assert.Null(LegacyImport.Read(_dir.Path));
			Assert.Contains(LegacyImport.FileName, Assert.Single(_log.Errors));
			Assert.Equal(yaml, _dir.Text(LegacyImport.FileName));
		}
	}
}
