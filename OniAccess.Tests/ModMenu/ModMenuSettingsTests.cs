using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.Events;
using OniAccess.Input;
using OniAccess.Map.Cursor;
using OniAccess.Screens.ModMenu;
using OniAccess.Settings;
using OniAccess.UI;
using OniAccess.UI.Graph;
using Xunit;

namespace OniAccess.Tests.ModMenu {
	/// <summary>
	/// The settings menu over the tree every area registers, as the module's
	/// load builds it: every setting it shows has a line, every key category
	/// has a name, the Interface section sits after Speech without moving a
	/// saved name, and the numbers step by their four sizes.
	/// </summary>
	public class ModMenuSettingsTests: IDisposable {
		private readonly Action<bool> _setIme = Navigation.SetIme;
		private readonly Func<string> _focusedText = OniAccess.Speech.LineReview.FocusedText;
		private readonly Func<object> _focusedIdentity = OniAccess.Speech.LineReview.FocusedIdentity;
		private readonly Func<int> _readSystemRate = OniAccess.Speech.SpeechManager.ReadSystemRate;

		public ModMenuSettingsTests() {
			Navigation.SetIme = on => { };
			InputUtil.IsMacOverride = false;
			OniAccess.Speech.SpeechManager.ReadSystemRate = () => 50;
			Clear();
			// As ModuleMain.Load: the keys, then the settings, then a binding per key.
			CoreInput.Register();
			foreach (var area in Areas.All) area.RegisterInput();
			ModuleMain.BeforeAreaSettings();
			foreach (var area in Areas.All) area.RegisterSettings();
			CoreSettings.RegisterBindings();
		}

		public void Dispose() {
			Clear();
			OniAccess.Speech.SpeechManager.Shutdown();
			OniAccess.Speech.SpeechManager.ReadSystemRate = _readSystemRate;
			Navigation.SetIme = _setIme;
			InputUtil.IsMacOverride = null;
			OniAccess.Speech.LineReview.FocusedText = _focusedText;
			OniAccess.Speech.LineReview.FocusedIdentity = _focusedIdentity;
		}

		private static void Clear() {
			EventsCore.Dispose();
			new ModMenuRegistration().Dispose();
			CoreSettings.Reset();
			ModSettings.Reset();
			MapInput.Reset();
			Navigation.Reset();
			InputManager.Reset();
		}

		private static IEnumerable<Setting> Leaves(Setting setting) {
			if (setting.Hidden) yield break;
			if (!(setting is CategorySetting category)) {
				yield return setting;
				yield break;
			}
			foreach (var child in category.Children)
				foreach (var leaf in Leaves(child)) yield return leaf;
		}

		[Fact]
		public void EverySettingTheMenuShowsHasALine() {
			var unsupported = Leaves(ModSettings.Root).Where(s => !SettingRows.Supported(s)).Select(s => s.FullPath + " (" + s.GetType().Name + ")").ToList();
			Assert.True(unsupported.Count == 0, string.Join(", ", unsupported));
		}

		// The game actions whose keys the mod takes and offers on a key of its own: a hint the
		// game shows for one of them names the mod's key (GameKeyHint). One stand-in each.
		[Fact]
		public void EveryGameActionTheModTakesAndOffersHasOneStandIn() {
			var expected = new[] {
				global::Action.CycleSpeed, global::Action.CameraHome, global::Action.Find,
				global::Action.BuildingUtility1, global::Action.CopyBuilding, global::Action.RotateBuilding,
				global::Action.SetUserNav1, global::Action.SetUserNav10, global::Action.GotoUserNav1, global::Action.GotoUserNav10,
			};
			foreach (var gameAction in expected)
				Assert.True(InputManager.Actions.Count(a => a.GameAction == gameAction) == 1, gameAction + " has not exactly one stand-in");
		}

		[Fact]
		public void EveryKeyCategoryHasAName() {
			var unnamed = InputManager.Actions.Select(a => a.Category).Distinct()
				.Where(c => string.IsNullOrWhiteSpace(c.Name)).Select(c => c.Id).ToList();
			Assert.True(unnamed.Count == 0, string.Join(", ", unnamed));
		}

		[Fact]
		public void InterfaceFollowsSpeechAndKeepsTheSavedNames() {
			var sections = ModSettings.Root.Children.Select(c => c.Key).ToList();
			Assert.Equal(sections.IndexOf("speech") + 1, sections.IndexOf("interface"));
			var section = (CategorySetting)ModSettings.Root.GetByKey("interface");
			Assert.Equal(new[] { "verbose_ui", "check_for_updates" }, section.Children.Select(c => c.FullPath).ToArray());
		}

		// Two areas fill the section; the order is the same whichever registers first.
		[Fact]
		public void TheMiscellaneousSectionIsLastAndInOrder() {
			var section = (CategorySetting)ModSettings.Root.Children.Last(c => !c.Hidden);
			Assert.Equal(new[] { "misc.follow_movement_earcons", "misc.follow_movement_volume", "misc.sweeper_activity_readout",
				"misc.sweeper_pickup_earcons", "misc.sweeper_pickup_volume" }, section.Children.Select(c => c.FullPath).ToArray());
		}

		[Fact]
		public void TheScannerSectionOpensTheCustomCategories() {
			var scanner = ModSettings.GetCategory("scanner");
			Assert.True(scanner.Children.Any(c => c is ActionSetting a && a.Run != null && a.Label == STRINGS.ONIACCESS.CONFIG.CUSTOM_SCANNER_CATEGORIES));
		}

		[Theory]
		[InlineData(false, new[] { 1, 10, 100, 1000 })]
		[InlineData(true, new[] { 1, 10, 25, 50 })]
		public void NumbersStepAs1_8_2Did(bool percent, int[] steps) {
			var sizes = new[] { AdjustStep.Small, AdjustStep.Medium, AdjustStep.Large, AdjustStep.Huge };
			Assert.Equal(steps, sizes.Select(s => SettingRows.StepOf(percent, 1, s)).ToArray());
		}

		// The earcon volumes say they are percents; the voice's rate and volume do not.
		[Fact]
		public void TheEarconVolumesArePercentsAndTheVoicesNumbersAreNot() {
			Assert.True(ModSettings.GetCategory("tile_cursor").Get<IntSetting>("footstep_volume").Percent);
			Assert.False(ModSettings.GetCategory("speech").Get<IntSetting>("rate").Percent);
			Assert.False(ModSettings.GetCategory("speech").Get<IntSetting>("volume").Percent);
		}
	}
}
