using System;
using System.Linq;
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

		private readonly InputAction _left, _home, _settings, _mapRead, _clusterRead, _mapPin;

		public KeyRebindingTests() {
			ModSettings.Reset();
			InputManager.Reset();
			_left = InputManager.Register("ui.left", () => "left", InputCategory.UI)
				.AddBinding(new KeyboardBinding(KeyCode.LeftArrow))
				.AddBinding(new KeyboardBinding(KeyCode.LeftArrow, shift: true))
				.AddBinding(new KeyboardBinding(KeyCode.LeftArrow, ctrl: true))
				.Essential();
			_home = InputManager.Register("ui.home", () => "home", InputCategory.UI)
				.AddBinding(new KeyboardBinding(KeyCode.Home)).Essential();
			_settings = InputManager.Register("mod.settings", () => "settings", InputCategory.Global)
				.AddBinding(new KeyboardBinding(KeyCode.F12)).Essential();
			_mapRead = InputManager.Register("map.read", () => "read", Map)
				.AddBinding(new KeyboardBinding(KeyCode.K, shift: true));
			_clusterRead = InputManager.Register("cluster.read", () => "cluster read", Cluster)
				.AddBinding(new KeyboardBinding(KeyCode.K, shift: true));
			_mapPin = InputManager.Register("map.pin", () => "pin", Map)
				.AddBinding(new KeyboardBinding(KeyCode.P));
			KeyRebinding.NoteDefaults();
			CoreSettings.RegisterBindings();
		}

		public void Dispose() {
			KeyRebinding.Clear();
			ModSettings.Reset();
			InputManager.Reset();
		}

		private static string Keys(InputAction action) => string.Join(" ", action.Bindings.Select(b => b.Serialize()));

		[Fact]
		public void AComboIsTakenFromAKeyThatCanBeLiveWithItAndKeptByOneThatCannot() {
			var taken = KeyRebinding.Apply(_mapPin, new KeyboardBinding(KeyCode.K, shift: true), add: false);
			Assert.Equal(new[] { "map.read" }, taken.Select(a => a.Key).ToArray());
			Assert.Equal("", Keys(_mapRead));
			Assert.Equal("K|shift", Keys(_clusterRead)); // another context's key keeps it
			Assert.Equal("K|shift", Keys(_mapPin));
		}

		[Fact]
		public void ABareKeyBringsTheStepVariantsTheKeyHadByDefault() {
			KeyRebinding.Apply(_left, new KeyboardBinding(KeyCode.J), add: false);
			Assert.Equal("J J|shift J|ctrl", Keys(_left));
			Assert.Equal("J", KeyBindingRows.Keys(_left));
		}

		[Fact]
		public void AddingKeepsTheKeysThereAre() {
			KeyRebinding.Apply(_mapPin, new KeyboardBinding(KeyCode.O), add: true);
			Assert.Equal("P O", Keys(_mapPin));
		}

		[Fact]
		public void AnEssentialKeysLastComboCannotBeTaken() {
			Assert.True(KeyRebinding.IsLastKey(_settings, new KeyboardBinding(KeyCode.F12)));
			// The bare arrow goes with its variants: Left would be left with nothing.
			Assert.True(KeyRebinding.IsLastKey(_left, new KeyboardBinding(KeyCode.LeftArrow)));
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
			var saved = new Newtonsoft.Json.Linq.JArray(new Newtonsoft.Json.Linq.JObject { ["type"] = "keyboard", ["binding"] = "K|shift" });
			KeyRebinding.SettingOf(_mapPin).LoadValue(saved);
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
			KeyRebinding.Apply(_left, new KeyboardBinding(KeyCode.J), add: false);
			KeyRebinding.ResetKeys(KeyRebinding.All());
			Assert.True(KeyRebinding.All().All(s => s.IsDefault));
		}
	}
}
