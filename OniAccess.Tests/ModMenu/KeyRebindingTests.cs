using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using OniAccess.Input;
using OniAccess.Screens.ModMenu;
using OniAccess.Settings;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.ModMenu {
	/// <summary>
	/// Giving a mod key a new combo: who loses it, what comes along with it, what
	/// is refused, and what a reset takes back.
	/// </summary>
	public class KeyRebindingTests: IDisposable {
		private static readonly InputCategory Map = new InputCategory("map", () => "map", inMenus: false);
		private static readonly InputCategory Cluster = new InputCategory("cluster_test", () => "cluster_test", inMenus: false);

		private readonly InputAction _home, _settings, _mapRead, _clusterRead, _mapPin, _mapScan;

		public KeyRebindingTests() {
			ModSettings.Reset();
			InputManager.Reset();
			_home = InputManager.Register("ui.home", () => "home", InputCategory.UI)
				.AddBinding(new KeyboardBinding(KeyCode.Home)).Fixed();
			_settings = InputManager.Register("mod.settings", () => "settings", InputCategory.Global)
				.AddBinding(new KeyboardBinding(KeyCode.F12)).Essential();
			_mapRead = InputManager.Register("map.read", () => "read", Map)
				.AddBinding(new KeyboardBinding(KeyCode.K, shift: true));
			_clusterRead = InputManager.Register("cluster.read", () => "cluster read", Cluster)
				.AddBinding(new KeyboardBinding(KeyCode.K, shift: true));
			_mapPin = InputManager.Register("map.pin", () => "pin", Map)
				.AddBinding(new KeyboardBinding(KeyCode.P));
			// A key of one screen that gives a menu key's combo a meaning of its own there.
			_mapScan = InputManager.Register("map.scan", () => "scan", Map)
				.AddBinding(new KeyboardBinding(KeyCode.Home));
			CoreSettings.RegisterBindings();
		}

		public void Dispose() {
			ModSettings.Reset();
			InputManager.Reset();
		}

		private static string Keys(InputAction action) => string.Join(" ", action.Bindings.Select(b => b.Serialize()));

		// The saved keys of one action, as the settings file gives them.
		private static void Load(InputAction action, params string[] combos)
			=> KeyRebinding.SettingOf(action).LoadValue(new JArray(combos.Select(c => new JObject { ["type"] = "keyboard", ["binding"] = c })));

		[Fact]
		public void AMenuKeysComboIsRefusedButForAnActionThatHasItByDefault() {
			var home = new KeyboardBinding(KeyCode.Home);
			Assert.False(KeyRebinding.SettingOf(_mapPin).MayHave(home));
			Assert.True(KeyRebinding.SettingOf(_mapPin).MayHave(new KeyboardBinding(KeyCode.Home, shift: true)));
			KeyRebinding.Apply(_mapScan, new KeyboardBinding(KeyCode.J), add: false);
			Assert.True(KeyRebinding.SettingOf(_mapScan).MayHave(home));
		}

		[Fact]
		public void SavedKeysForAMenuKeyAreIgnored() {
			using (var log = new SettingsLogCapture()) {
				Load(_home, "J");
				Assert.Equal("Home", Keys(_home));
				Assert.Contains("ui.home", Assert.Single(log.Warnings));
			}
		}

		[Fact]
		public void ASavedMenuKeyOnAnotherActionIsDropped() {
			using (var log = new SettingsLogCapture()) {
				Load(_mapPin, "Home");
				Assert.Equal("P", Keys(_mapPin)); // its default
				Assert.Contains("map.pin", Assert.Single(log.Warnings));
				Load(_mapPin, "Home", "O");
				Assert.Equal("O", Keys(_mapPin)); // the player's other key
				Load(_mapScan, "Home", "J");
				Assert.Equal("Home J", Keys(_mapScan)); // its own default
			}
		}

		[Fact]
		public void AComboIsTakenFromAKeyThatCanBeLiveWithItAndKeptByOneThatCannot() {
			var taken = KeyRebinding.Apply(_mapPin, new KeyboardBinding(KeyCode.K, shift: true), add: false);
			Assert.Equal(new[] { "map.read" }, taken.Select(a => a.Key).ToArray());
			Assert.Equal("", Keys(_mapRead));
			Assert.Equal("K|shift", Keys(_clusterRead)); // another context's key keeps it
			Assert.Equal("K|shift", Keys(_mapPin));
		}

		[Fact]
		public void AddingKeepsTheKeysThereAre() {
			KeyRebinding.Apply(_mapPin, new KeyboardBinding(KeyCode.O), add: true);
			Assert.Equal("P O", Keys(_mapPin));
		}

		[Fact]
		public void AnEssentialKeysLastComboCannotBeTaken() {
			Assert.True(KeyRebinding.IsLastKey(_settings, new KeyboardBinding(KeyCode.F12)));
			Assert.False(KeyRebinding.IsLastKey(_mapRead, new KeyboardBinding(KeyCode.K, shift: true)));
		}

		[Fact]
		public void ABareLetterIsRefusedOnlyForKeysThatActInMenus() {
			var a = new KeyboardBinding(KeyCode.A);
			Assert.True(KeyRebinding.TypesSearch(_home, a));
			Assert.True(KeyRebinding.TypesSearch(_settings, a));
			Assert.False(KeyRebinding.TypesSearch(_mapPin, a));
			Assert.False(KeyRebinding.TypesSearch(_home, new KeyboardBinding(KeyCode.A, ctrl: true)));
			Assert.False(KeyRebinding.TypesSearch(_home, new KeyboardBinding(KeyCode.F5)));
		}

		[Fact]
		public void AResetTakesTheDefaultBackFromTheKeyThatHadBeenGivenIt() {
			KeyRebinding.Apply(_mapPin, new KeyboardBinding(KeyCode.K, shift: true), add: false);
			KeyRebinding.ResetKeys(new[] { KeyRebinding.SettingOf(_mapRead) });
			Assert.Equal("K|shift", Keys(_mapRead));
			Assert.Equal("", Keys(_mapPin));
			Assert.False(KeyRebinding.SettingOf(_mapPin).IsDefault);
		}

		// A saved key of the player's that a new default also has: the default gives
		// way, and the player is told which key went where.
		[Fact]
		public void AtLoadADefaultGivesWayToThePlayersKeyAndSaysSo() {
			Load(_mapPin, "K|shift");
			var lines = KeyRebinding.GiveWay();
			Assert.Equal("", Keys(_mapRead));
			Assert.Equal("K|shift", Keys(_mapPin));
			var key = new KeyboardBinding(KeyCode.K, shift: true).DisplayName;
			Assert.Equal(new[] { string.Format(STRINGS.ONIACCESS.MOD_MENU.KEY_GIVEN_WAY, key, "pin", "read") }, lines.ToArray());
			Assert.Empty(KeyRebinding.GiveWay()); // once
		}

		[Fact]
		public void ResetAllPutsEveryKeyBack() {
			KeyRebinding.Apply(_mapPin, new KeyboardBinding(KeyCode.K, shift: true), add: false);
			KeyRebinding.Apply(_mapScan, new KeyboardBinding(KeyCode.J), add: false);
			KeyRebinding.ResetKeys(KeyRebinding.All());
			Assert.True(KeyRebinding.All().All(s => s.IsDefault));
		}
	}
}
