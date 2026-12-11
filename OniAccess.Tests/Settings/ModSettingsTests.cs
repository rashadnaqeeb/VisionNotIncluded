using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using OniAccess.Settings;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>The settings tree and its file: every kind of setting changed, saved and loaded, and
	/// what happens to a file the mod cannot use.</summary>
	public class ModSettingsTests: IDisposable {
		private readonly SettingsTestFolder _dir = new SettingsTestFolder();
		private readonly SettingsLogCapture _log = new SettingsLogCapture();

		private CategorySetting _cat;
		private BoolSetting _bool;
		private IntSetting _int;
		private ChoiceSetting _choice;
		private StringSetting _text;
		private NullableBoolSetting _inheritBool, _inheritBoolOn;
		private NullableIntSetting _inheritInt;
		private NullableChoiceSetting _inheritChoice, _inheritChoiceB;
		private JsonSetting _json;

		public ModSettingsTests() {
			ModSettings.Reset();
		}

		public void Dispose() {
			ModSettings.Reset();
			_log.Dispose();
			_dir.Dispose();
		}

		// Register the tree and read the file, as the module does at load.
		private LoadOutcome Load(System.Action beforeTheFileIsRead = null) {
			ModSettings.Reset();
			var choices = new[] { new Choice("a", "A"), new Choice("b", "B") };
			_cat = new CategorySetting("cat", "Cat");
			_cat.Add(_bool = new BoolSetting("bool", "Bool", false));
			_cat.Add(_int = new IntSetting("int", "Int", 50, 0, 100, 5));
			_cat.Add(_choice = new ChoiceSetting("choice", "Choice", choices, "a"));
			_cat.Add(_text = new StringSetting("text", "Text"));
			_cat.Add(_inheritBool = new NullableBoolSetting("ibool", "IBool", _bool));
			_cat.Add(_inheritBoolOn = new NullableBoolSetting("iboolon", "IBoolOn", _bool, defaultValue: true));
			_cat.Add(_inheritInt = new NullableIntSetting("iint", "IInt", _int, 0, 100));
			_cat.Add(_inheritChoice = new NullableChoiceSetting("ichoice", "IChoice", choices));
			_cat.Add(_inheritChoiceB = new NullableChoiceSetting("ichoiceb", "IChoiceB", choices, defaultId: "b"));
			_cat.Add(_json = new JsonSetting("json", "Json", new JArray()));
			ModSettings.Root.Add(_cat);
			beforeTheFileIsRead?.Invoke();
			return ModSettings.Initialize(_dir.Path, null);
		}

		private const string FileName = "settings.json";

		private string[] SavedKeys() => _dir.Json(FileName).Properties().Select(p => p.Name).ToArray();

		// The settings menu shows a category's children in this order: the events'
		// groups are added by whichever area loads first, and are listed by their number.
		[Fact]
		public void ChildrenAreKeptBySortPriorityAndInTheOrderAddedAmongEquals() {
			var parent = new CategorySetting("parent", "parent");
			parent.Add(new CategorySetting("second", "second") { SortPriority = 2 });
			parent.Add(new CategorySetting("first", "first") { SortPriority = 1 });
			parent.Add(new CategorySetting("first_b", "first b") { SortPriority = 1 });
			parent.Add(new CategorySetting("plain", "plain"));
			var keys = new List<string>();
			foreach (var child in parent.Children) keys.Add(child.Key);
			Assert.Equal(new List<string> { "plain", "first", "first_b", "second" }, keys);
		}

		[Fact]
		public void EveryKindSurvivesARestart() {
			Assert.Equal(LoadOutcome.NoFile, Load());
			_bool.Set(true);
			_int.Set(80);
			_choice.Set("b");
			_text.Set("hello");
			_inheritBool.SetExplicit(false);
			_inheritInt.SetExplicit(30);
			_inheritChoice.SetExplicit("b");
			_json.Set(new JArray(1, "two"));

			Assert.Equal(LoadOutcome.Loaded, Load());
			Assert.True(_bool.Value);
			Assert.Equal(80, _int.Value);
			Assert.Equal("b", _choice.ValueId);
			Assert.Equal("B", _choice.Current.Label);
			Assert.Equal("hello", _text.Value);
			Assert.Equal(false, _inheritBool.LocalValue);
			Assert.Equal(30, _inheritInt.LocalValue);
			Assert.Equal("b", _inheritChoice.LocalValue);
			Assert.True(JToken.DeepEquals(new JArray(1, "two"), _json.Get()));
			Assert.Empty(_log.Errors);
			Assert.Empty(_log.Warnings);
			Assert.False(File.Exists(_dir.File(FileName + ".tmp")));
		}

		[Fact]
		public void OnlyChangedSettingsAreWritten() {
			_dir.Write(FileName, "{ \"settings_version\": 1, \"cat.bool\": false, \"cat.int\": 60 }");
			Load();
			Assert.Equal(new[] { "settings_version", "cat.int" }, SavedKeys());
			_int.Set(50);
			Assert.Equal(new[] { "settings_version" }, SavedKeys());
		}

		[Fact]
		public void NumbersStopAtTheirLimits() {
			_dir.Write(FileName, "{ \"settings_version\": 1, \"cat.int\": 500, \"cat.iint\": -7 }");
			Load();
			Assert.Equal(100, _int.Value);
			Assert.Equal(0, _inheritInt.LocalValue);
			_int.Set(-5);
			Assert.Equal(0, _int.Value);
			_inheritInt.SetExplicit(500);
			Assert.Equal(100, _inheritInt.Resolved);
		}

		[Fact]
		public void AnOptionThatIsNotOfferedIsRefused() {
			_dir.Write(FileName, "{ \"settings_version\": 1, \"cat.choice\": \"gone\", \"cat.ichoice\": \"gone\", \"cat.int\": 60 }");
			Load();
			Assert.Equal("a", _choice.ValueId);
			Assert.Null(_inheritChoice.LocalValue);
			Assert.Equal(60, _int.Value);
			Assert.Equal(2, _log.Warnings.Count);
			Assert.Contains("cat.choice", _log.Warnings[0]);
			Assert.Empty(_log.Errors);

			_choice.Set("gone");
			_inheritChoice.SetExplicit("gone");
			Assert.Equal("a", _choice.ValueId);
			Assert.Null(_inheritChoice.LocalValue);
		}

		[Fact]
		public void KeysOfAnotherBuildSurviveASave() {
			_dir.Write(FileName, @"{
				""settings_version"": 1,
				""cat.bool"": true,
				""later.build"": { ""list"": [1, 2.5, null, ""x""], ""on"": true },
				""later.date"": ""2026-12-10T08:00:00Z""
			}");
			Load();
			_int.Set(70);

			var saved = _dir.Json(FileName);
			Assert.True(JToken.DeepEquals(JToken.Parse(@"{ ""list"": [1, 2.5, null, ""x""], ""on"": true }"), saved["later.build"]));
			Assert.Contains("\"2026-12-10T08:00:00Z\"", _dir.Text(FileName));
			Assert.True((bool)saved["cat.bool"]);
			Assert.Equal(70, (int)saved["cat.int"]);
		}

		[Theory]
		[InlineData("{ \"settings_version\": 1, \"cat.bool\": tru")]
		[InlineData("[1, 2]")]
		[InlineData("{ \"settings_version\": 1, \"cat.bool\": true } and more")]
		public void AFileThatCannotBeReadIsSetAsideAndLeftInPlace(string damaged) {
			_dir.Write(FileName, damaged);
			var outcome = Load();

			Assert.Equal(LoadOutcome.Unreadable, outcome);
			Assert.False(_bool.Value);
			Assert.Equal(damaged, _dir.Text(ModSettings.BadFileName));
			Assert.Equal(damaged, _dir.Text(FileName));
			Assert.Contains(ModSettings.BadFileName, ModSettings.LoadMessage(outcome));
			Assert.Empty(_log.Errors);

			// The first real change writes a good file; the copy stays.
			_int.Set(70);
			Assert.Equal(new[] { "settings_version", "cat.int" }, SavedKeys());
			Assert.Equal(damaged, _dir.Text(ModSettings.BadFileName));
		}

		[Fact]
		public void WithNoCopyOfADamagedFileNothingIsSaved() {
			_dir.Write(FileName, "{ damaged");
			// An earlier copy that cannot be written over: the new copy cannot be made.
			_dir.Write(ModSettings.BadFileName, "earlier");
			File.SetAttributes(_dir.File(ModSettings.BadFileName), FileAttributes.ReadOnly);
			try {
				Assert.Equal(LoadOutcome.Unreadable, Load());
				Assert.Single(_log.Errors);
				_int.Set(70);
				Assert.Equal("{ damaged", _dir.Text(FileName));
			} finally {
				File.SetAttributes(_dir.File(ModSettings.BadFileName), FileAttributes.Normal);
			}
		}

		[Theory]
		[InlineData("{ \"settings_version\": 99, \"cat.bool\": true, \"later.build\": 1 }")]
		[InlineData("{ \"cat.bool\": true }")]
		public void AFileOfAnotherVersionIsSetAside(string other) {
			_dir.Write(FileName, other);
			var outcome = Load();

			Assert.Equal(LoadOutcome.OtherVersion, outcome);
			Assert.False(_bool.Value);
			Assert.Equal(other, _dir.Text(ModSettings.OldFileName));
			Assert.Equal(new[] { "settings_version" }, SavedKeys());
			Assert.Contains(ModSettings.OldFileName, ModSettings.LoadMessage(outcome));
		}

		[Fact]
		public void AnEmptyFileIsAFreshStart() {
			_dir.Write(FileName, "\n");
			Assert.Equal(LoadOutcome.Loaded, Load());
			Assert.False(File.Exists(_dir.File(ModSettings.BadFileName)));
			Assert.Equal(new[] { "settings_version" }, SavedKeys());
			Assert.Null(ModSettings.LoadMessage(LoadOutcome.Loaded));
			Assert.Null(ModSettings.LoadMessage(LoadOutcome.NoFile));
		}

		[Theory]
		[InlineData("cat.bool", "\"yes\"")]
		[InlineData("cat.int", "\"7\"")]
		[InlineData("cat.int", "1e99")]
		[InlineData("cat.choice", "3")]
		[InlineData("cat.text", "5")]
		[InlineData("cat.ibool", "\"on\"")]
		[InlineData("cat.iint", "true")]
		[InlineData("cat.ichoice", "null")]
		[InlineData("cat.json", "{}")]
		public void AValueOfTheWrongKindIsAnErrorAndTheRestStillLoad(string key, string value) {
			_dir.Write(FileName, "{ \"settings_version\": 1, \"" + key + "\": " + value + ", \"cat.iboolon\": false }");
			Load();
			Assert.Contains(key, Assert.Single(_log.Errors));
			Assert.True(ModSettings.GetSetting<Setting>(key).IsDefault);
			Assert.Equal(false, _inheritBoolOn.LocalValue);
		}

		[Fact]
		public void ASubtreeBuiltAfterTheLoadTakesItsSavedValues() {
			_dir.Write(FileName, "{ \"settings_version\": 1, \"late.x\": true, \"late.other\": 4 }");
			Load();
			var x = new BoolSetting("x", "X", false);
			ModSettings.Root.Add(new CategorySetting("late", "Late").Add(x));
			ModSettings.Reindex();
			ModSettings.ReapplyUnknown();
			Assert.True(x.Value);

			// Back at its default the key leaves the file; the one still unknown stays.
			x.Set(false);
			Assert.Equal(new[] { "settings_version", "late.other" }, SavedKeys());
		}

		// A file of an earlier build can hold values of settings that are gone: the switches
		// the events once had.
		[Fact]
		public void ValuesOfSettingsThatAreGoneLoadQuietly() {
			_dir.Write(FileName, "{ \"settings_version\": 1, \"events.colony.saved.enabled\": false, \"events.map.sweeper_activity.enabled\": false, \"cat.bool\": true }");
			Assert.Equal(LoadOutcome.Loaded, Load());
			Assert.True(_bool.Value);
			Assert.Empty(_log.Errors);
			Assert.Empty(_log.Warnings);
		}

		[Fact]
		public void ABatchWritesTheFileOnceAtItsEnd() {
			Load();
			string before = _dir.Text(FileName);
			ModSettings.Batch(() => {
				_bool.Set(true);
				_int.Set(60);
				ModSettings.Save();
				Assert.Equal(before, _dir.Text(FileName));
			});
			Assert.Equal(new[] { "settings_version", "cat.bool", "cat.int" }, SavedKeys());
		}

		[Fact]
		public void AnOverrideFollowsItsFallbackUntilItIsSet() {
			Load();
			_bool.Set(true);
			_int.Set(40);
			Assert.True(_inheritBool.Resolved);
			Assert.Equal(40, _inheritInt.Resolved);
			Assert.False(_inheritBool.IsOverridden);

			_inheritBool.ToggleExplicit();
			_inheritInt.SetExplicit(10);
			Assert.False(_inheritBool.Resolved);
			Assert.Equal(10, _inheritInt.Resolved);

			_inheritBool.Reset();
			_inheritInt.Reset();
			Assert.True(_inheritBool.Resolved);
			Assert.Equal(40, _inheritInt.Resolved);

			_inheritChoice.ResolveInherited = () => _choice.ValueId;
			Assert.Equal("A", _inheritChoice.ResolvedLabel);
			_inheritChoice.SetExplicit("b");
			Assert.Equal("B", _inheritChoice.ResolvedLabel);
		}

		[Fact]
		public void AnOverrideThatIsOnByDefaultStaysInheritedAcrossARestart() {
			Load();
			_inheritBoolOn.Reset();
			_inheritChoiceB.Reset();
			Load();
			Assert.False(_inheritBoolOn.IsOverridden);
			Assert.False(_inheritChoiceB.IsOverridden);

			_cat.ResetToDefault();
			Assert.Equal(true, _inheritBoolOn.LocalValue);
			Assert.Equal("b", _inheritChoiceB.LocalValue);
			Assert.Equal(new[] { "settings_version" }, SavedKeys());
		}

		[Fact]
		public void ResettingACategoryRestoresEveryLeafAndTellsItsListeners() {
			Load();
			_bool.Set(true);
			_int.Set(80);
			_choice.Set("b");
			_text.Set("hello");
			_inheritBool.SetExplicit(true);
			_inheritInt.SetExplicit(5);
			_inheritChoice.SetExplicit("b");
			_json.Set(new JArray(1));
			var told = new List<string>();
			_bool.Changed += v => told.Add("bool " + v);
			_int.Changed += v => told.Add("int " + v);
			_choice.Changed += v => told.Add("choice " + v);
			_text.Changed += v => told.Add("text " + v);
			_inheritChoice.Changed += v => told.Add("ichoice " + (v ?? "inherit"));
			_json.Changed += () => told.Add("json");

			ModSettings.Batch(_cat.ResetToDefault);

			Assert.Equal(new[] { "bool False", "int 50", "choice a", "text ", "ichoice inherit", "json" }, told.ToArray());
			Assert.True(_cat.Children.All(c => c.IsDefault));
			Assert.Equal(new[] { "settings_version" }, SavedKeys());
		}

		[Fact]
		public void TheLoadTellsListenersOfSavedValues() {
			_dir.Write(FileName, "{ \"settings_version\": 1, \"cat.bool\": true, \"cat.int\": 50, \"cat.json\": [3] }");
			var told = new List<string>();
			Load(() => {
				_bool.Changed += v => told.Add("bool " + v);
				_int.Changed += v => told.Add("int " + v);
				_json.Changed += () => told.Add("json");
			});
			Assert.Equal(new[] { "bool True", "json" }, told.ToArray());
		}

		[Fact]
		public void AJsonValueChangesOnlyThroughSet() {
			Load();
			var rows = new List<Dictionary<string, string>> { new Dictionary<string, string> { { "Name", "x" } } };
			_json.Set(rows);
			((JArray)_json.Get()).Add("stray");
			rows[0]["Name"] = "changed";

			Assert.Equal("x", _json.Get<List<Dictionary<string, string>>>().Single()["Name"]);
			Assert.Equal("x", (string)_dir.Json(FileName)["cat.json"][0]["Name"]);
		}

		[Fact]
		public void PathsLeaveOutGroupingCategoriesAndButtons() {
			Load();
			var flag = new BoolSetting("flag", "Flag", false);
			var deep = new BoolSetting("x", "X", false);
			ModSettings.Root.Add(new CategorySetting("group", "Group", includeInPath: false).Add(flag));
			_cat.Add(new CategorySetting("sub", "Sub").Add(deep));
			_cat.Add(new ActionSetting("go", "Go"));
			ModSettings.Reindex();
			flag.Set(true);
			deep.Set(true);

			Assert.Equal(new[] { "settings_version", "cat.sub.x", "flag" }, SavedKeys());
			Assert.Same(deep, ModSettings.GetSetting<BoolSetting>("cat.sub.x"));
			Assert.Same(deep.Parent, ModSettings.GetCategory("cat.sub"));
			Assert.Null(ModSettings.GetCategory("cat.nowhere"));
		}

		[Fact]
		public void EnsureCategoryBuildsWhatIsMissingAndReusesWhatIsThere() {
			Load();
			var leaf = ModSettingsRegistry.EnsureCategory("cat.events.alerts", "Never used", "Events");
			Assert.Same(_cat, leaf.Parent.Parent);
			Assert.Equal("Cat", _cat.Label);
			Assert.Equal("Events", leaf.Parent.Label);
			Assert.Equal("alerts", leaf.Label);
			Assert.Equal("cat.events.alerts", leaf.FullPath);
			Assert.Same(leaf, ModSettingsRegistry.EnsureCategory("cat.events.alerts"));
		}

		[Fact]
		public void ALabelIsReadWhenItIsSpoken() {
			const string key = "STRINGS.ONIACCESS.TESTS.SETTINGS_LABEL";
			var registered = new LocString("English", key);
			var setting = new BoolSetting("x", registered) { Description = new LocString("What it does", key + "_DESC") };
			var choice = new Choice("id", registered);
			Assert.Equal("English", setting.Label);
			Assert.Equal("What it does", setting.DescriptionText);

			// What loading a translation does: the table changes, the object handed over does not.
			Strings.Add(key, "Deutsch");
			Strings.Add(key + "_DESC", "Was es tut");
			Assert.Equal("Deutsch", setting.Label);
			Assert.Equal("Was es tut", setting.DescriptionText);
			Assert.Equal("Deutsch", choice.Label);

			string live = "Reed";
			setting.LabelProvider = () => live;
			live = "Flo";
			Assert.Equal("Flo", setting.Label);
			Assert.Null(new BoolSetting("y", "Plain").DescriptionText);
		}

		[Fact]
		public void VisibilityIsAskedEachTime() {
			bool show = false;
			var sometimes = new BoolSetting("sometimes", "Sometimes") { VisibleWhen = () => show };
			Assert.False(sometimes.Visible);
			show = true;
			Assert.True(sometimes.Visible);
			sometimes.Hidden = true;
			Assert.False(sometimes.Visible);
		}

		[Fact]
		public void ResetForgetsTheTreeAndTheFile() {
			Load();
			var old = _bool;
			old.Set(true);
			ModSettings.Reset();
			Assert.Equal(new[] { "settings_version", "cat.bool" }, SavedKeys());
			Assert.Empty(ModSettings.Root.Children);
			Assert.Null(ModSettings.GetSetting<BoolSetting>("cat.bool"));

			// A setting of the unloaded tree no longer reaches the file.
			old.Set(false);
			Assert.Equal(new[] { "settings_version", "cat.bool" }, SavedKeys());
		}
	}
}
